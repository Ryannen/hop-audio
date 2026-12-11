// Copyright 2026 ryannen. SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;

// Looks for a newer Hop on GitHub, and puts it in place of this one only if you say so.
static class Update {
  public class Found { public Version Version; public string Url, Sha; }
  public const string Page = "https://github.com/ryannen/hop-audio/releases";
  const string Api = "https://api.github.com/repos/ryannen/hop-audio/releases?per_page=20", From = Page + "/download/";
  static string Exe { get { return Assembly.GetExecutingAssembly().Location; } }
  public static Version Mine { get { var v = Assembly.GetExecutingAssembly().GetName().Version; return new Version(v.Major, v.Minor, v.Build); } }

  static WebClient Web() { ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072; var c = new WebClient(); c.Headers[HttpRequestHeader.UserAgent] = "Hop"; return c; } // TLS 1.2
  // The newest version after this one; null if there isn't any.
  public static Found Latest(Version after) {
    string json; using (var c = Web()) json = c.DownloadString(Api);
    var all = new List<Found>();
    foreach (var r in ((IEnumerable)new JavaScriptSerializer { MaxJsonLength = 20000000 }.DeserializeObject(json)).OfType<Dictionary<string, object>>()) {
      var tag = Regex.Match(r["tag_name"] as string ?? "", @"^v(\d+\.\d+\.\d+)$"); if (!tag.Success) continue;
      foreach (var a in ((IEnumerable)r["assets"]).OfType<Dictionary<string, object>>()) {
        object sha; string url = a["browser_download_url"] as string ?? "", hash = a.TryGetValue("digest", out sha) ? sha as string ?? "" : "";
        if ((string)a["name"] == "Hop.exe" && url.StartsWith(From, StringComparison.OrdinalIgnoreCase) && hash.StartsWith("sha256:")) all.Add(new Found { Version = new Version(tag.Groups[1].Value), Url = url, Sha = hash.Substring(7) });
      }
    }
    return all.Where(f => f.Version > after).OrderByDescending(f => f.Version).FirstOrDefault();
  }
  // Downloads it and checks that it arrived whole and is what it says it is.
  public static bool Download(Found f, string to) {
    using (var c = Web()) c.DownloadFile(f.Url, to);
    string sha; using (var h = SHA256.Create()) using (var s = File.OpenRead(to)) sha = BitConverter.ToString(h.ComputeHash(s)).Replace("-", "");
    var v = FileVersionInfo.GetVersionInfo(to);
    if (string.Equals(sha, f.Sha, StringComparison.OrdinalIgnoreCase) && v.ProductName == "Hop" && new Version(v.FileMajorPart, v.FileMinorPart, v.FileBuildPart) == f.Version) return true;
    File.Delete(to); return false;
  }
  // A running program can be renamed, not overwritten.
  public static bool Install(Found f) {
    string fresh = Path.ChangeExtension(Exe, ".new"), old = Path.ChangeExtension(Exe, ".old");
    if (!Download(f, fresh)) return false;
    File.Delete(old); File.Move(Exe, old);
    try { File.Move(fresh, Exe); } catch { File.Move(old, Exe); throw; }
    return true;
  }
  public static void Restart() { Process.Start(new ProcessStartInfo(Exe, "--after " + Process.GetCurrentProcess().Id) { UseShellExecute = false }); }
  public static void Clean() { try { File.Delete(Path.ChangeExtension(Exe, ".old")); } catch { } } // still in use: next time
}
