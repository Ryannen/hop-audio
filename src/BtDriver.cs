// Copyright 2026 ryannen. SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Runtime.InteropServices;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Win32;

// Finds a newer driver for this PC's Bluetooth adapter in Microsoft's driver catalog, and installs it if you say so.
// Nothing is sent or downloaded until you ask, and then only the adapter's model. Only drivers certified by Microsoft
// and made for this very adapter are offered; Windows checks them again, asks for permission, and can roll them back.
static class BtDriver {
  public class Adapter { public string Name = "", Id = "", Version = "", Maker = ""; public DateTime Date; }
  public class Offer { public string Id, Version, Date; }

  [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode)] static extern int CM_Locate_DevNodeW(out uint node, string id, uint flags);
  const string BtClass = "{e0cbf06c-cd8b-4647-bb8a-263b43f0f974}", Catalog = "https://www.catalog.update.microsoft.com/";
  static string Sys(string exe) { return Path.Combine(Environment.SystemDirectory, exe); }

  // The Bluetooth adapter this PC is using.
  public static Adapter Find() {
    foreach (var bus in new[] { "USB", "PCI" }) using (var b = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Enum\" + bus)) {
      if (b == null) continue;
      foreach (var hw in b.GetSubKeyNames()) using (var h = b.OpenSubKey(hw)) foreach (var inst in h.GetSubKeyNames()) using (var k = h.OpenSubKey(inst)) {
        uint node; string id = bus + "\\" + hw, cls = k.GetValue("ClassGUID") as string, drv = k.GetValue("Driver") as string;
        if (drv == null || !string.Equals(cls, BtClass, StringComparison.OrdinalIgnoreCase) || CM_Locate_DevNodeW(out node, id + "\\" + inst, 0) != 0) continue;
        var a = new Adapter { Id = id, Name = ((k.GetValue("FriendlyName") ?? k.GetValue("DeviceDesc")) as string ?? "").Split(';').Last() };
        using (var d = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\Class\" + drv)) if (d != null) {
          a.Version = d.GetValue("DriverVersion") as string ?? ""; a.Maker = d.GetValue("ProviderName") as string ?? "";
          var t = d.GetValue("DriverDateData") as byte[]; if (t != null && t.Length == 8) a.Date = DateTime.FromFileTimeUtc(BitConverter.ToInt64(t, 0));
        }
        return a;
      }
    }
    return null;
  }
  public static string Version() { var a = Find(); return a == null ? "" : a.Version; }

  static string Web(string page, string form) {
    ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072; // TLS 1.2
    using (var c = new WebClient { Encoding = Encoding.UTF8 }) {
      c.Headers[HttpRequestHeader.UserAgent] = "Mozilla/5.0"; if (form == null) return c.DownloadString(Catalog + page);
      c.Headers[HttpRequestHeader.ContentType] = "application/x-www-form-urlencoded"; return c.UploadString(Catalog + page, form);
    }
  }
  static Version Ver(string s) { var m = Regex.Match(s ?? "", @"\d+(\.\d+){1,3}"); return m.Success ? new Version(m.Value) : new Version(0, 0); }

  // The newest driver for this adapter and this Windows; null if what you have is the newest. Known: whether the catalog lists this adapter at all.
  public static Offer Latest(Adapter a, out bool known) {
    string win, release; using (var k = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion")) { win = int.Parse((string)k.GetValue("CurrentBuild")) >= 22000 ? "Windows 11" : "Windows 10"; release = k.GetValue("DisplayVersion") as string ?? ""; }
    var found = new List<Offer>();
    foreach (var q in new[] { a.Id, Regex.Replace(a.Id, "&(MI|SUBSYS)_.*", "") }.Distinct())
      foreach (Match row in Regex.Matches(Web("Search.aspx?q=" + Uri.EscapeDataString(q), null), @"<tr id=""([0-9a-f-]{36})_R\d+"".*?</tr>", RegexOptions.Singleline | RegexOptions.IgnoreCase)) {
        var c = Regex.Matches(row.Value, "<td.*?</td>", RegexOptions.Singleline).Cast<Match>().Select(m => Regex.Replace(WebUtility.HtmlDecode(Regex.Replace(m.Value, "<[^>]+>", "")), @"\s+", " ").Trim()).Where(x => x != "").ToArray();
        if (c.Length < 4 || c[0].IndexOf("bluetooth", StringComparison.OrdinalIgnoreCase) < 0 || !c[1].Contains(win)) continue;
        var r = Regex.Match(c[1], @"\d\dH\d"); if (r.Success && string.CompareOrdinal(r.Value, release) > 0) continue; // for a later Windows
        var v = Regex.Match(c[0], @"\d+(\.\d+){2,3}"); DateTime date; if (!v.Success) continue;
        found.Add(new Offer { Id = row.Groups[1].Value, Version = v.Value, Date = DateTime.TryParse(c[3], System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out date) ? date.ToString("d", new System.Globalization.CultureInfo(L.Code)) : "" });
      }
    known = found.Count > 0; var best = found.OrderByDescending(o => Ver(o.Version)).FirstOrDefault();
    bool generic = a.Maker.StartsWith("Microsoft"); // Windows' own basic driver: any real one is better
    return best != null && (generic || Ver(best.Version) > Ver(a.Version)) ? best : null;
  }

  // Downloads a driver and checks it. Returns its .inf file, or null if it isn't certified by Microsoft or isn't for this adapter.
  public static string Download(Adapter a, Offer o) {
    string form = "updateIDs=" + Uri.EscapeDataString("[{\"size\":0,\"languages\":\"\",\"uidInfo\":\"" + o.Id + "\",\"updateID\":\"" + o.Id + "\"}]");
    var link = Regex.Match(Web("DownloadDialog.aspx", form), @"\.url = '(https?://([^/']+)/[^']+\.cab)'"); if (!link.Success) return null;
    string host = link.Groups[2].Value; if (!host.EndsWith(".windowsupdate.com") && !host.EndsWith(".microsoft.com")) return null;
    string dir = Path.Combine(Path.GetTempPath(), "HopDriver-" + Guid.NewGuid().ToString("N")), cab = dir + ".cab"; Directory.CreateDirectory(dir);
    try {
      using (var c = new WebClient()) c.DownloadFile(Regex.Replace(link.Groups[1].Value, "^http:", "https:"), cab);
      using (var p = Process.Start(new ProcessStartInfo(Sys("expand.exe"), "\"" + cab + "\" -F:* \"" + dir + "\"") { UseShellExecute = false, CreateNoWindow = true })) p.WaitForExit();
    } finally { File.Delete(cab); }
    var cats = Directory.GetFiles(dir, "*.cat", SearchOption.AllDirectories); string id = Regex.Replace(a.Id, "&(MI|SUBSYS)_.*", "");
    if (cats.Length == 0 || !cats.All(Certified)) return null;
    return Directory.GetFiles(dir, "*.inf", SearchOption.AllDirectories).FirstOrDefault(f => File.ReadAllText(f).IndexOf(id, StringComparison.OrdinalIgnoreCase) >= 0);
  }
  static bool Certified(string cat) { try { return X509Certificate.CreateFromSignedFile(cat).Subject.Contains("CN=Microsoft Windows Hardware Compatibility Publisher"); } catch { return false; } }

  // Windows asks for permission, checks the driver and keeps the old one. 0 done, 3010 restart needed, -1 you said no, anything else is an error.
  public static int Install(string inf) {
    try { using (var p = Process.Start(new ProcessStartInfo(Sys("pnputil.exe"), "/add-driver \"" + inf + "\" /install") { Verb = "runas", UseShellExecute = true, WindowStyle = ProcessWindowStyle.Hidden })) { p.WaitForExit(); return p.ExitCode; } }
    catch (Win32Exception) { return -1; }
    finally { try { Directory.Delete(Path.GetDirectoryName(inf), true); } catch { } }
  }

  // When the catalog has nothing: a web search with this PC and this adapter already filled in.
  public static void SearchWeb(Adapter a) {
    string pc = ""; using (var k = Registry.LocalMachine.OpenSubKey(@"HARDWARE\DESCRIPTION\System\BIOS")) if (k != null) pc = k.GetValue("SystemManufacturer") + " " + k.GetValue("SystemProductName");
    Process.Start("https://www.google.com/search?q=" + Uri.EscapeDataString((pc + " " + (a == null ? "" : a.Name) + " Bluetooth driver download Windows").Trim()));
  }
}
