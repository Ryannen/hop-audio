// Copyright 2026 ryannen. SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;

// Windows Core Audio COM interfaces. Method order matters; unused slots are single letters.
[ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IEnumr {
  [PreserveSig] int EnumAudioEndpoints(int flow, int mask, out IColl c);
  [PreserveSig] int GetDefaultAudioEndpoint(int flow, int role, out IDev d);
  [PreserveSig] int GetDevice([MarshalAs(UnmanagedType.LPWStr)] string id, out IDev d);
  [PreserveSig] int RegisterEndpointNotificationCallback(INotify n);
}
[ComImport, Guid("7991EEC9-7E89-4D85-8390-6C703CEC60C0"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface INotify {
  [PreserveSig] int OnDeviceStateChanged([MarshalAs(UnmanagedType.LPWStr)] string id, int state);
  [PreserveSig] int OnDeviceAdded([MarshalAs(UnmanagedType.LPWStr)] string id);
  [PreserveSig] int OnDeviceRemoved([MarshalAs(UnmanagedType.LPWStr)] string id);
  [PreserveSig] int OnDefaultDeviceChanged(int flow, int role, [MarshalAs(UnmanagedType.LPWStr)] string id);
  [PreserveSig] int OnPropertyValueChanged([MarshalAs(UnmanagedType.LPWStr)] string id, PKey k);
}
[ComImport, Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IColl { [PreserveSig] int GetCount(out int n); [PreserveSig] int Item(int i, out IDev d); }
[ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IDev {
  [PreserveSig] int Activate(ref Guid iid, int ctx, IntPtr p, [MarshalAs(UnmanagedType.IUnknown)] out object o);
  [PreserveSig] int OpenPropertyStore(int access, out IStore s);
  [PreserveSig] int GetId([MarshalAs(UnmanagedType.LPWStr)] out string id);
  [PreserveSig] int GetState(out int s);
}
[StructLayout(LayoutKind.Sequential)] struct PKey { public Guid F; public int P; public PKey(string g, int p) { F = new Guid(g); P = p; } }
[StructLayout(LayoutKind.Explicit, Size = 24)] struct PVar { [FieldOffset(0)] public ushort vt; [FieldOffset(8)] public IntPtr p; [FieldOffset(16)] public IntPtr blob; }
[ComImport, Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IStore { [PreserveSig] int GetCount(out int n); [PreserveSig] int GetAt(int i, out PKey k); [PreserveSig] int GetValue(ref PKey k, out PVar v); }
[ComImport, Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IMgr { void A(); void B(); [PreserveSig] int GetSessionEnumerator(out ISesEnum e); }
[ComImport, Guid("E2F5BB11-0570-40CA-ACDD-3AA01277DEE8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface ISesEnum { [PreserveSig] int GetCount(out int n); [PreserveSig] int GetSession(int i, [MarshalAs(UnmanagedType.IUnknown)] out object s); }
[ComImport, Guid("BFB7FF88-7239-4FC9-8FA2-07C950BE9C6D"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface ICtl2 {
  [PreserveSig] int GetState(out int s); void a(); void b(); void c(); void d(); void e(); void f(); void g(); void h(); [PreserveSig] int GetSessionIdentifier([MarshalAs(UnmanagedType.LPWStr)] out string id); void j();
  [PreserveSig] int GetProcessId(out uint p);
}
// Undocumented interface used by the Windows sound panel itself.
[ComImport, Guid("F8679F50-850A-41CF-9C72-430F290290C8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IPol {
  void R1(); void R2(); void R3(); void R4(); void R5(); void R6(); void R7(); void R8(); void R9();
  [PreserveSig] int SetProperty([MarshalAs(UnmanagedType.LPWStr)] string id, int effects, ref PKey k, ref PVar v);
  [PreserveSig] int SetDefaultEndpoint([MarshalAs(UnmanagedType.LPWStr)] string id, int role);
  [PreserveSig] int SetEndpointVisibility([MarshalAs(UnmanagedType.LPWStr)] string id, int visible);
}
[ComImport, Guid("5CDF2C82-841E-4546-9722-0CF74078229A"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IVol {
  void a(); void b(); void c(); void d();
  [PreserveSig] int SetScalar(float v, ref Guid ctx); void e();
  [PreserveSig] int GetScalar(out float v); void f(); void g(); void h(); void i();
  [PreserveSig] int SetMute(int m, ref Guid ctx); [PreserveSig] int GetMute(out int m);
}
[ComImport, Guid("2A07407E-6497-4A18-9787-32F79BD0D98F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface ITopo { [PreserveSig] int GetConnectorCount(out int n); [PreserveSig] int GetConnector(int i, out IConn c); }
[ComImport, Guid("9C2C4058-23F5-41DE-877A-DF3AF236A09E"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IConn { void a(); void b(); void c(); void d(); void e(); void f(); void g(); [PreserveSig] int GetDeviceIdConnectedTo([MarshalAs(UnmanagedType.LPWStr)] out string id); }
[StructLayout(LayoutKind.Sequential)] struct KsProp { public Guid Set; public int Id; public int Flags; }
[ComImport, Guid("28F54685-06FD-11D2-B27A-00A0C9223196"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IKs { [PreserveSig] int KsProperty(ref KsProp p, int len, IntPtr data, int dlen, out int ret); }

[ComImport, Guid("C02216F6-8C67-4B5D-9D00-D008E73E0064"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IMeter { [PreserveSig] int GetPeakValue(out float v); }

[ComImport, Guid("1C158861-B533-4B30-B1CF-E853E51C59B8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IChan { [PreserveSig] int GetChannelCount(out int n); [PreserveSig] int SetChannel(int i, float v, ref Guid ctx); [PreserveSig] int GetChannel(int i, out float v); }

class Ep {
  public Ep Copy() { return (Ep)MemberwiseClone(); }
  public string Id, Name = "", Iface = ""; public int Flow, State; // State: 1 active, 2 disabled, 4 not present, 8 unplugged
  public Guid Cont; public string Model = "", Pid = ""; // the physical device, its name if it is a known model, and its product id if it is made by Apple but unknown
  public string Desc = "", Bus = ""; public int Form = -1; // Form: 1 speakers, 3 headphones, 5 headset, 9 screen or TV
  public bool Head { get { return Form == 3 || Form == 5; } }
  public string Given { get { return Iface.Replace(" - Find My", ""); } } // the name its owner gave it
  public string Title { get {
    if (Air) return Model != "" ? Model : Pid == "" || Iface == "" || Iface.IndexOf("airpods", StringComparison.OrdinalIgnoreCase) >= 0 ? "AirPods" : Given;
    if (Bus == "INTELAUDIO" || Bus == "HDAUDIO") return Form == 1 ? L.T("speakers") : Head ? L.T("wired") : Desc;
    return Iface != "" ? Iface : Desc;
  } }
  public string Icon { get { return Head ? "\uE7F6" : Form == 1 && (Bus == "INTELAUDIO" || Bus == "HDAUDIO") ? "\uE7F8" : "\uE7F5"; } }
  public bool Air { get { return Model != "" || Pid != "" || Iface.IndexOf("airpods", StringComparison.OrdinalIgnoreCase) >= 0; } }
}
class Snap {
  public Ep Music, Mic, PcMic, Out; public string OutId = ""; public List<Ep> Outs, Past; public bool Connected, MicOn, MicDefault, OutAir, Mute; public float Vol = -1; public int CallRate; // Hz in calls: 16000 is the best AirPods can do on Windows, 8000 is poor
  public List<string> MicUsers = new List<string>(), Elsewhere = new List<string>(); // Elsewhere: apps playing on a device that is not the default one
}

static class Audio {
  static object Com(string clsid) { return Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid(clsid))); }
  static IEnumr En() { return (IEnumr)Com("BCDE0395-E52F-467C-8E3D-C4579291692E"); }
  static IPol Pol() { return (IPol)Com("870AF99C-171D-4F9E-AF0D-E63DF40C2BC9"); }
  static IDev Dev(string id) { IDev d; return !string.IsNullOrEmpty(id) && En().GetDevice(id, out d) == 0 ? d : null; }
  static T Act<T>(IDev d) where T : class { if (d == null) return null; Guid g = typeof(T).GUID; object o; return d.Activate(ref g, 23, IntPtr.Zero, out o) == 0 ? (T)o : null; }

  [DllImport("ole32.dll")] static extern int PropVariantClear(ref PVar v);
  static string Prop(IStore s, string g, int p) {
    PKey k = new PKey(g, p); PVar v; if (s.GetValue(ref k, out v) != 0) return "";
    string r = v.vt == 31 ? Marshal.PtrToStringUni(v.p) : ""; PropVariantClear(ref v); return r;
  }
  static int PropInt(IStore s, string g, int p) { PKey k = new PKey(g, p); PVar v; return s.GetValue(ref k, out v) == 0 && v.vt == 19 ? unchecked((int)v.p.ToInt64()) : -1; }
  static Guid PropGuid(IStore s, string g, int p) { PKey k = new PKey(g, p); PVar v; if (s.GetValue(ref k, out v) != 0) return Guid.Empty; var r = v.vt == 72 ? (Guid)Marshal.PtrToStructure(v.p, typeof(Guid)) : Guid.Empty; PropVariantClear(ref v); return r; }

  // Apple's Bluetooth product ids.
  static readonly Dictionary<string, string> Models = new Dictionary<string, string> {
    { "2002", "AirPods" }, { "200F", "AirPods 2" }, { "2013", "AirPods 3" }, { "2019", "AirPods 4" }, { "201B", "AirPods 4 ANC" }, { "2030", "AirPods 5" }, { "2036", "AirPods 5" },
    { "200E", "AirPods Pro" }, { "2014", "AirPods Pro 2" }, { "2024", "AirPods Pro 2" }, { "2027", "AirPods Pro 3" },
    { "200A", "AirPods Max" }, { "201F", "AirPods Max" } };
  static readonly Dictionary<string, string> known = new Dictionary<string, string>();
  static readonly Dictionary<string, DateTime> missed = new Dictionary<string, DateTime>();
  static string ModelOf(string id, int state) {
    string m; lock (known) if (known.TryGetValue(id, out m)) return m;
    DateTime t; lock (known) if (missed.TryGetValue(id + state, out t) && (DateTime.Now - t).TotalSeconds < 5) return "";
    string dev = DeviceOf(id); if (dev == null) { lock (known) missed[id + state] = DateTime.Now; return ""; } // not reachable right now: try again soon
    var x = System.Text.RegularExpressions.Regex.Match(dev, @"vid&(?:0001004c|000205ac)_pid&([0-9a-f]{4})", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
    string pid = x.Groups[1].Value.ToUpperInvariant();
    if (!x.Success) m = ""; else if (!Models.TryGetValue(pid, out m)) m = dev.IndexOf("0000110b", StringComparison.OrdinalIgnoreCase) >= 0 ? "?" + pid : ""; // a newer model, or Beats: headphones, not an iPhone
    lock (known) known[id] = m; return m;
  }
  // What a device is called and how it is made hardly ever changes: it is read again every minute, or when Windows says so.
  class Known { public Ep Ep; public DateTime At; }
  static readonly Dictionary<string, Known> read = new Dictionary<string, Known>();
  // Windows tells when devices come, go or change.
  class Watcher : INotify {
    public Action Told;
    void Tell(string id) { try { lock (read) { if (id != null) read.Remove(id); changes++; list = null; } if (Told != null) Told(); } catch { } }
    public int OnDeviceStateChanged(string id, int state) { Tell(id); return 0; }
    public int OnDeviceAdded(string id) { Tell(id); return 0; }
    public int OnDeviceRemoved(string id) { Tell(id); return 0; }
    public int OnDefaultDeviceChanged(int flow, int role, string id) { Tell(null); return 0; }
    public int OnPropertyValueChanged(string id, PKey k) { try { lock (read) { read.Remove(id); changes++; list = null; } } catch { } return 0; }
  }
  static IEnumr watched; static Watcher watcher; static volatile bool watching;
  public static void Watch(Action told) { watcher = new Watcher { Told = told }; watched = En(); watching = watched.RegisterEndpointNotificationCallback(watcher) == 0; }
  // The whole list, good until Windows says that something changed, and never for more than a second.
  static List<Ep> list; static DateTime listAt; static int changes;

  public static List<Ep> Endpoints() {
    int seen; lock (read) { if (watching && list != null && (DateTime.Now - listAt).TotalSeconds < 1) return list.Select(e => e.Copy()).ToList(); seen = changes; }
    var l = new List<Ep>(); var en = En();
    foreach (int f in new[] { 0, 1 }) {
      IColl c; if (en.EnumAudioEndpoints(f, 15, out c) != 0) continue;
      int n; c.GetCount(out n);
      for (int i = 0; i < n; i++) {
        IDev d; if (c.Item(i, out d) != 0) continue;
        var e = new Ep { Flow = f }; d.GetId(out e.Id); d.GetState(out e.State);
        Known k; lock (read) if (read.TryGetValue(e.Id, out k) && k.Ep.State == e.State && (DateTime.Now - k.At).TotalSeconds < 60) { l.Add(k.Ep.Copy()); continue; }
        IStore s; if (d.OpenPropertyStore(0, out s) == 0) { e.Name = Prop(s, "a45c254e-df1c-4efd-8020-67d146a850e0", 14); e.Iface = Prop(s, "026e516e-b814-414b-83cd-856d6fef4822", 2); if (e.Iface == "") e.Iface = Prop(s, "b3f8fa53-0004-438e-9003-51a46e139bfc", 6); if (e.Iface == "") e.Iface = e.Name; e.Desc = Prop(s, "a45c254e-df1c-4efd-8020-67d146a850e0", 2); e.Bus = Prop(s, "a45c254e-df1c-4efd-8020-67d146a850e0", 24); e.Cont = PropGuid(s, "8c7ed206-3f8a-4827-b3ab-ae9e1faefc6c", 2); e.Form = PropInt(s, "1da5d803-d492-4edd-8c23-e0c0ffee7f0e", 0); }
        lock (read) read[e.Id] = new Known { Ep = e.Copy(), At = DateTime.Now };
        l.Add(e);
      }
    }
    foreach (var e in l.Where(x => x.Bus == "BTHENUM").ToList()) { string m = ModelOf(e.Id, e.State); if (m != "") foreach (var o in l.Where(x => x.Cont == e.Cont)) if (m[0] == '?') o.Pid = m.Substring(1); else o.Model = m; }
    lock (read) if (seen == changes) { list = l.Select(e => e.Copy()).ToList(); listAt = DateTime.Now; }
    return l;
  }
  // The sound quality Windows has agreed with a device, in Hz. It can be read without opening or even enabling it.
  static int Rate(string id) {
    IStore s; var d = Dev(id); if (d == null || d.OpenPropertyStore(0, out s) != 0) return 0;
    PKey k = new PKey("f19f064d-082c-4e27-bc73-6882a1bb8e4c", 0); PVar v; if (s.GetValue(ref k, out v) != 0) return 0;
    int r = v.vt == 65 && v.blob != IntPtr.Zero ? Marshal.ReadInt32(v.blob, 4) : 0; PropVariantClear(ref v); return r;
  }
  public static string Default(int flow, int role) { IDev d; if (En().GetDefaultAudioEndpoint(flow, role, out d) != 0) return ""; string id; d.GetId(out id); return id; }
  static Ep Best(IEnumerable<Ep> l) { return l.OrderBy(e => e.State == 1 ? 0 : e.State == 2 ? 1 : e.State == 8 ? 2 : 3).FirstOrDefault(); }

  public static Snap Read(bool all = true) { // not all: only where the sound goes
    var s = new Snap(); var eps = Endpoints();
    s.Music = Best(eps.Where(e => e.Air && e.Flow == 0 && e.Bus != "BTHHFENUM"));
    s.Connected = s.Music != null && s.Music.State == 1; string outId = s.OutId = Default(0, 1); s.Out = eps.FirstOrDefault(e => e.Id == outId); s.OutAir = s.Music != null && outId == s.Music.Id; if (!all) return s;
    s.Mic = Best(eps.Where(e => e.Air && e.Flow == 1 && (s.Music == null || e.Cont == s.Music.Cont))) ?? Best(eps.Where(e => e.Air && e.Flow == 1));
    // Outputs you can pick now, then the ones this PC has known before.
    var outs = eps.Where(e => e.Flow == 0 && e.Form != 9 && e.Form != 10 && e.Bus != "BTHHFENUM").ToList();
    s.Outs = outs.Where(e => e.State == 1 || Route.IsHidden(e.Id)).OrderBy(e => e.Air ? 0 : 1).ThenByDescending(e => Route.LastUsed(e.Id)).ThenBy(e => e.Title).ToList();
    s.Past = outs.Where(e => !e.Air && (e.State == 4 || e.State == 8) && !s.Outs.Any(o => o.Title == e.Title)).OrderByDescending(e => Route.LastUsed(e.Id)).GroupBy(e => e.Title).Select(g => g.First()).Take(4).ToList();
    s.PcMic = eps.Where(e => !e.Air && e.Flow == 1 && e.State == 1).OrderBy(e => e.Form == 4 ? 0 : 1).ThenBy(e => e.Bus == "INTELAUDIO" || e.Bus == "HDAUDIO" ? 0 : 1).FirstOrDefault();
    s.MicOn = s.Mic != null && s.Mic.State == 1; if (s.Mic != null) s.CallRate = Rate(s.Mic.Id);
    s.MicDefault = s.MicOn && (Default(1, 2) == s.Mic.Id || Default(1, 0) == s.Mic.Id);
    var v = Act<IVol>(Dev(outId)); if (v != null) { int m; v.GetScalar(out s.Vol); v.GetMute(out m); s.Mute = m != 0; }
    if (s.MicOn) s.MicUsers = Users(s.Mic.Id);
    s.Elsewhere = eps.Where(e => e.Flow == 0 && e.State == 1 && !e.Air && e.Form != 9 && e.Id != outId).SelectMany(e => Users(e.Id)).Distinct().ToList();
    return s;
  }
  // Apps using this device right now.
  public static List<string> Users(string id) {
    var l = new List<string>(); var mg = Act<IMgr>(Dev(id)); if (mg == null) return l;
    ISesEnum se; if (mg.GetSessionEnumerator(out se) != 0) return l;
    int n; se.GetCount(out n);
    for (int i = 0; i < n; i++) {
      object o; if (se.GetSession(i, out o) != 0) continue;
      var c = (ICtl2)o; int st; c.GetState(out st); if (st != 1) continue;
      uint pid; c.GetProcessId(out pid); string name = Nice((int)pid); if (pid == 0 || pid == Process.GetCurrentProcess().Id || name == "audiodg") continue; // Windows itself
      if (!l.Contains(name)) l.Add(name);
    }
    return l;
  }
  // Every app that has opened this device, playing or not.
  public static List<object> Sessions(string id) {
    var l = new List<object>(); var mg = Act<IMgr>(Dev(id)); ISesEnum se; if (mg == null || mg.GetSessionEnumerator(out se) != 0) return l;
    int n; se.GetCount(out n); for (int i = 0; i < n; i++) { object o; if (se.GetSession(i, out o) == 0) l.Add(o); }
    return l;
  }
  static string Nice(int pid) {
    string n; try { n = Process.GetProcessById(pid).ProcessName; } catch { return L.T("app"); }
    switch (n) {
      case "CiscoCollabHost": case "WebexHost": return "Webex";
      case "brave": return "Brave"; case "chrome": return "Chrome"; case "msedge": return "Edge"; case "ms-teams": return "Teams";
    }
    return n.StartsWith("WhatsApp") ? "WhatsApp" : n;
  }

  // Loudest level on the default output: five looks take about half a second.
  public static float Peak(int looks = 5) {
    var m = Act<IMeter>(Dev(Default(0, 1))); float top = 0; if (m == null) return 0;
    for (int i = 0; i < looks; i++) { if (i > 0) System.Threading.Thread.Sleep(100); float v; if (m.GetPeakValue(out v) == 0 && v > top) top = v; }
    return top;
  }
  // True while any app records from any microphone: a call or an online lesson.
  public static bool Recording() { return Endpoints().Any(e => e.Flow == 1 && e.State == 1 && Users(e.Id).Count > 0); }

  public static IClient Client(string id) { return Act<IClient>(Dev(id)); }
  public static float Level(string id) { var v = Act<IVol>(Dev(id)); float x = -1; if (v != null) v.GetScalar(out x); return x; }
  public static void SetLevel(string id, float x) { var v = Act<IVol>(Dev(id)); Guid g = Guid.Empty; if (v != null) v.SetScalar(x, ref g); }
  public static bool SetDefault(string id) { var p = Pol(); return (p.SetDefaultEndpoint(id, 0) | p.SetDefaultEndpoint(id, 1) | p.SetDefaultEndpoint(id, 2)) == 0; }
  public static int Visible(string id, bool on) { int r = Pol().SetEndpointVisibility(id, on ? 1 : 0); lock (read) { changes++; list = null; } return r; }
  public static void SetVol(float v) { var d = Act<IVol>(Dev(Default(0, 1))); Guid g = Guid.Empty; if (d != null) d.SetScalar(Math.Max(0, Math.Min(1, v)), ref g); }
  public static void SetMute(bool m) { var d = Act<IVol>(Dev(Default(0, 1))); Guid g = Guid.Empty; if (d != null) d.SetMute(m ? 1 : 0, ref g); }

  // The Bluetooth device behind an audio output or microphone.
  static string DeviceOf(string id) {
    var t = Act<ITopo>(Dev(id)); if (t == null) return null;
    IConn c; if (t.GetConnector(0, out c) != 0) return null;
    string to; return c.GetDeviceIdConnectedTo(out to) == 0 ? to : null;
  }
  static IKs KsOf(string id) { return Act<IKs>(Dev(DeviceOf(id))); }
  public static bool CanKs(string id) { return KsOf(id) != null; }
  // One-shot Bluetooth audio request: 0 = reconnect, 1 = disconnect. Returns how many devices accepted it.
  public static int Bluetooth(bool connect) {
    var ids = Endpoints().Where(x => x.Air && x.State != 4).Select(x => x.Id).ToList(); if (connect) return ids.Count(id => Ask(id, true));
    // Music and calls are two connections, and Windows can take a second or more to drop each: both at the same time.
    int ok = 0; var all = ids.Select(id => new System.Threading.Thread(() => { if (Ask(id, false)) System.Threading.Interlocked.Increment(ref ok); }) { IsBackground = true }).ToList();
    foreach (var t in all) { t.SetApartmentState(System.Threading.ApartmentState.MTA); t.Start(); }
    foreach (var t in all) t.Join(5000);
    return ok;
  }
  static bool Ask(string id, bool connect) {
    try {
      var k = KsOf(id); if (k == null) return false;
      var p = new KsProp { Set = new Guid("7FA06C40-B8F6-4C7E-8556-E8C33A12E54D"), Id = connect ? 0 : 1, Flags = 1 };
      int r; return k.KsProperty(ref p, Marshal.SizeOf(typeof(KsProp)), IntPtr.Zero, 0, out r) >= 0;
    } catch { return false; }
  }
}
