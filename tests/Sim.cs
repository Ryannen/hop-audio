// Copyright 2026 ryannen. SPDX-License-Identifier: GPL-3.0-only
// Everyday situations, simulated. Hop's real logic runs on a make-believe PC with make-believe AirPods: no sound, Bluetooth or setting is touched.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;

static class World {
  public static volatile bool Paired = true, Linked, Near = true, Adapter = true, Radio = true, RadioStuck, BleBroken, AudioDown, Recording, Disabled, BadPairing, Autoswitch = true, OtherHeadphones, Loud;
  public static volatile int Use = 4, Asked, Dropped, Paused, VolumeSet; public static int Lose; public static double Takes = 1.5, Idle; public static float Vol = 0.5f;
  public static volatile string Out = "pc", Mic = "pcmic"; public static string Stuck; // an app that insists on this output
  public static readonly List<string> Hidden = new List<string>(), MicUsers = new List<string>();
  public static string Home = Path.Combine(Path.GetTempPath(), "HopSim-" + Guid.NewGuid().ToString("N")), Api = "";
  public static string DiaryFile { get { return Path.Combine(Home, "diary.txt"); } } public static readonly string Key = @"Software\HopSim\" + Guid.NewGuid().ToString("N");
  // The iPhone: its state (3 locked, 7 in use, 5 lit up but locked, -1 not there), how strong its signal is, and its address, which keeps changing.
  public static volatile int Phone = -1, PhoneRssi = -40, AirRssi = -35; public static ulong PhoneId = 1; public static volatile bool Ipad, Fading; static int turn; public static volatile int Tablet = -1; static bool calling;
  // As heard from a real one: 36 off, 76 lit up, and 77 a second later if you unlock it; 37, then 36, when you lock it.
  static DateTime phoneAt; static int phoneWas = -1;
  static int Says() { bool soon = (DateTime.Now - phoneAt).TotalSeconds < 0.6; return Phone == 7 ? soon && phoneWas == 3 ? 0x76 : 0x77 : Phone == 5 ? 0x76 : Phone == 3 ? soon && phoneWas == 7 ? 0x37 : 0x36 : Phone << 4; }
  public static void PhoneIs(int state) { phoneWas = Phone; phoneAt = DateTime.Now; Phone = state; if (calling) return; calling = true; new Thread(() => { while (true) { global::Phone.Air(AirRssi); if (Ipad) global::Phone.Hear(99, DateTime.Now.Second % 4 < 2 ? -48 : -25, 0x75); if (Tablet >= 0) global::Phone.Hear(50, -40, Tablet); if (Phone >= 0) global::Phone.Hear(PhoneId, PhoneRssi - (Fading && turn++ % 4 != 0 ? 40 : 0), Says()); Thread.Sleep(200); } }) { IsBackground = true }.Start(); }
  public static void Link() { Linked = true; if (Autoswitch) Out = "air"; Mic = "airmic"; }
  public static void Unlink() { Linked = false; if (Out == "air") Out = "pc"; if (Mic == "airmic") Mic = "pcmic"; }
}
static class Audio {
  static readonly object gate = new object();
  public static List<Ep> Endpoints() {
    if (World.AudioDown) throw new COMException("audio service stopped");
    lock (gate) {
      var l = new List<Ep> { new Ep { Id = "pc", Flow = 0, State = World.Hidden.Contains("pc") ? 2 : 1, Form = 1, Iface = "Speakers" }, new Ep { Id = "pcmic", Flow = 1, State = 1, Form = 4, Iface = "Microphone" } };
      if (World.OtherHeadphones) l.Add(new Ep { Id = "wired", Flow = 0, State = 1, Form = 3, Iface = "Headphones" });
      if (World.Paired) { l.Add(new Ep { Id = "air", Flow = 0, State = World.Disabled ? 2 : World.Linked ? 1 : 8, Form = 3, Model = "AirPods Pro 2", Bus = "BTHENUM" }); l.Add(new Ep { Id = "airmic", Flow = 1, State = World.Linked ? 1 : 8, Form = 5, Model = "AirPods Pro 2" }); }
      return l;
    }
  }
  public static void Watch(Action told) { }
  public static Snap Read(bool all = true) {
    var l = Endpoints(); var s = new Snap { Music = l.FirstOrDefault(e => e.Id == "air"), Mic = l.FirstOrDefault(e => e.Id == "airmic"), PcMic = l.First(e => e.Id == "pcmic"), Vol = World.Vol };
    string o = World.Out; if (!l.Any(e => e.Id == o && e.State == 1)) o = l.Where(e => e.Flow == 0 && e.State == 1).Select(e => e.Id).FirstOrDefault() ?? "";
    s.OutId = o; s.Out = l.FirstOrDefault(e => e.Id == o); s.OutAir = o == "air"; s.Connected = s.Music != null && s.Music.State == 1; s.MicOn = World.Linked; s.MicDefault = World.Linked && World.Mic == "airmic"; if (World.Linked) s.MicUsers = World.MicUsers.ToList(); return s;
  }
  public static int Bluetooth(bool on) {
    if (!World.Paired) return 0; if (!on) { World.Dropped++; World.Unlink(); return 1; }
    World.Asked++; if (World.Lose > 0) { World.Lose--; return 1; }
    if (World.Adapter && World.Radio && World.Near && !World.BadPairing) new Thread(() => { Thread.Sleep((int)(World.Takes * 1000)); if (World.Near && !World.Linked) World.Link(); }) { IsBackground = true }.Start();
    return 1;
  }
  public static int SetDefault(string id) { if (id.EndsWith("mic")) World.Mic = id; else World.Out = id; return 0; }
  public static string Default(int flow, int role) { return flow == 0 ? Read().OutId : World.Mic; }
  public static int Visible(string id, bool show) { lock (gate) { if (id == "air") World.Disabled = !show; else if (show) World.Hidden.Remove(id); else World.Hidden.Add(id); } return 0; }
  public static List<string> Users(string id) { return id == World.Stuck ? new List<string> { "App" } : new List<string>(); }
  public static float Peak(int looks = 5) { return World.Loud ? 1 : 0; } public static bool Recording() { return World.Recording; }
  public static void SetLevel(string id, float v) { } public static void SetVol(float v) { World.VolumeSet++; World.Vol = v; }
}
static class Bt {
  public static int Near() { return World.Near && World.Radio && !World.BleBroken && !World.Linked ? World.Use : -1; }
  public static void Listen(bool on) { if (World.BleBroken) throw new COMException("not ready", unchecked((int)0x800710DF)); }
  public static void PauseMedia() { World.Paused++; }
}
static class Ear { public static int State = -1; public static void Tick(Snap s) { } public static void Restore() { } }
static class Health {
  public static bool TurnOn() { if (!World.Radio && !World.RadioStuck) World.Radio = true; return World.Radio; }
  public static string Why() { return !World.Radio ? "off" : !World.Adapter ? "none" : World.BadPairing ? "pair" : "far"; }
}

static class Sim {
  const double Promise = 5;
  static readonly Dictionary<string, Func<string>> all = new Dictionary<string, Func<string>>();
  static Auto auto;
  static void Go() { auto = new Auto(); auto.Start(); }
  static void Set(string field, object v) { typeof(Auto).GetField(field, BindingFlags.NonPublic | BindingFlags.Instance).SetValue(auto, v); }
  static void Hungry() { typeof(Auto).GetMethod("Hungry", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(auto, null); }
  static void Sleep(double s) { Thread.Sleep((int)(s * 1000)); }
  static double Until(Func<bool> f, double s) { var t = DateTime.Now; while ((DateTime.Now - t).TotalSeconds < s) { if (f()) return (DateTime.Now - t).TotalSeconds; Thread.Sleep(30); } return -1; }
  static string Connects(double within) { double t = Until(() => World.Linked, 25); return t < 0 ? "never connected" : t > within ? string.Format("took {0:F1} s", t) : null; }
  static string Is(bool ok, string otherwise) { return ok ? null : otherwise; }
  static string Click(bool on, string expected, double within) { var t = DateTime.Now; string r = Link.Ask(on); double s = (DateTime.Now - t).TotalSeconds; return r != expected ? "said " + (r ?? "ok") : s > within ? string.Format("took {0:F1} s", s) : null; }
  static string Found(string json) { Directory.CreateDirectory(World.Home); string f = Path.Combine(World.Home, "r.json"); File.WriteAllText(f, json); World.Api = new Uri(f).AbsoluteUri; var u = Update.Latest(new Version(0, 2, 0)); return u == null ? "none" : u.Version.ToString(); }
  static string Rel(string tag, string url, string sha) { return "{\"tag_name\":\"" + tag + "\",\"assets\":[{\"name\":\"Hop.exe\",\"digest\":" + sha + ",\"browser_download_url\":\"" + url + "\"}]}"; }
  // Connected, the PC untouched for a while, the iPhone locked beside it.
  static void Desk() { World.Link(); World.Idle = 10; World.PhoneIs(3); Go(); Sleep(4); }
  static bool Left(double within) { return Until(() => !World.Linked, within) >= 0; }
  static string Picked() { Desk(); World.PhoneIs(7); return Is(Left(2), "did not let go"); }
  static void Touch() { World.Idle = 0; Sleep(0.6); World.Idle = 5; }
  static string Stays(Action what) { what(); Sleep(6); return Is(World.Linked && World.Dropped == 0, "let go"); }
  static string Away(double s) { return Is(Until(() => World.Linked, s) < 0, "took them back"); }
  const string Ours = "https://github.com/ryannen/hop-audio/releases/download/v1/Hop.exe", Sha = "\"sha256:00\"";

  static void List() {
    all["auto: you open the PC, AirPods nearby"] = () => { Go(); return Connects(Promise); };
    all["auto: the iPhone is playing music"] = () => { World.Use = 5; Go(); return Connects(Promise); };
    all["auto: phone call on the iPhone"] = () => { World.Use = 6; Go(); Sleep(9); return Is(World.Asked == 0, "interrupted a call"); };
    all["auto: a phone call begins while connecting"] = () => { World.Takes = 60; Go(); Sleep(1); World.Use = 6; Sleep(0.5); int n = World.Asked; Sleep(7); return Is(World.Asked == n, "kept trying during a call"); };
    all["auto: the first request gets lost"] = () => { World.Lose = 1; Go(); return Connects(Promise); };
    all["auto: two requests in a row get lost"] = () => { World.Lose = 2; Go(); return Connects(8); };
    all["auto: slow AirPods, 7 seconds"] = () => { World.Takes = 7; Go(); return Connects(9); };
    all["auto: in the case, then taken out"] = () => { World.Near = false; Go(); Sleep(4); World.Near = true; return Connects(Promise); };
    all["auto: taken out after a long time"] = () => { World.Near = false; Go(); Set("hungry", 0L); Sleep(3); World.Near = true; return Connects(Promise); };
    all["auto: adapter without Bluetooth LE"] = () => { World.BleBroken = true; Go(); return Connects(Promise); };
    all["auto: Windows audio restarts"] = () => { World.AudioDown = true; Go(); Sleep(4); World.AudioDown = false; return Connects(Promise); };
    all["auto: Bluetooth off, then on again"] = () => { World.Radio = false; Go(); Sleep(5); World.Radio = true; return Connects(Promise); };
    all["auto: turned off in the sound settings"] = () => { World.Disabled = true; Go(); string r = Connects(Promise); return r ?? Is(Audio.Read().Connected, "still turned off"); };
    all["auto: you disconnected them"] = () => { auto = new Auto { ManualOff = true }; auto.Start(); Sleep(6); return Is(World.Asked == 0, "reconnected anyway"); };
    all["auto: listening on other headphones"] = () => { World.OtherHeadphones = true; World.Out = "wired"; Go(); Sleep(6); return Is(World.Asked == 0, "took the sound away"); };
    all["auto: connection drops while you work"] = () => { World.Link(); Go(); Sleep(1); World.Unlink(); return Connects(Promise); };
    all["auto: drops while you are away, then you return"] = () => { World.Link(); Go(); Sleep(1); Set("hungry", 0L); World.Idle = 120; Sleep(1); World.Unlink(); Sleep(4); if (World.Linked) return "took them while you were away"; World.Idle = 0; return Connects(Promise); };
    all["auto: the iPhone takes them back, you keep typing"] = () => { World.Link(); Go(); Sleep(1); World.Use = 5; World.Unlink(); return Connects(Promise); };
    all["auto: three drops in a row"] = () => { World.Link(); Go(); Sleep(1); for (int i = 0; i < 3; i++) { World.Unlink(); string r = Connects(Promise); if (r != null) return "drop " + (i + 1) + ": " + r; Sleep(0.5); } return null; };
    all["auto: you lock the PC"] = () => { World.Link(); Go(); Sleep(1); Set("hungry", 0L); Set("locked", true); double t = Until(() => !World.Linked, 6); Sleep(4); return Is(t >= 0 && !World.Linked, "did not let go"); };
    all["auto: you lock the PC during a call"] = () => { World.Link(); World.Recording = true; Go(); Sleep(1); Set("hungry", 0L); Set("locked", true); Sleep(4); return Is(World.Linked, "cut the call"); };
    all["auto: you unlock the PC"] = () => { World.Link(); Go(); Sleep(1); Set("hungry", 0L); Set("locked", true); Until(() => !World.Linked, 6); Set("locked", false); Hungry(); return Connects(Promise); };
    all["auto: no AirPods paired yet"] = () => { World.Paired = false; Go(); Sleep(4); World.Paired = true; return Connects(Promise); };

    all["phone: you pick it up"] = () => Picked() ?? Away(6);
    all["phone: you pick it up while typing"] = () => { Desk(); World.Idle = 1; World.PhoneIs(7); return Is(Left(2), "did not let go"); };
    all["phone: music or a film on the PC"] = () => { World.Loud = true; string r = Picked(); return r ?? Is(World.Paused > 0, "jumped to the speakers") ?? Away(6); };
    all["phone: you pick it up during a call on the PC"] = () => { World.Recording = true; Desk(); World.PhoneIs(7); Sleep(6); if (!World.Linked) return "cut the call"; World.Recording = false; Sleep(2); return Is(World.Linked, "let go when the call ended"); };
    all["phone: already in use on the table"] = () => Stays(() => { World.Link(); World.Idle = 10; World.PhoneIs(7); Go(); });
    all["phone: you only light up its screen"] = () => { Desk(); World.PhoneIs(5); return Is(Left(2), "did not let go") ?? Away(4); };
    all["phone: you touch the PC before unlocking it"] = () => { Desk(); World.PhoneIs(5); if (!Left(2)) return "did not let go"; Sleep(2); new Thread(Touch).Start(); string r = Connects(2.5); if (r != null) return r; Sleep(2); World.PhoneIs(7); return Is(Left(2), "did not let go when unlocked"); };
    all["phone: you light it up twice, and then unlock it"] = () => { Desk(); World.PhoneIs(5); Sleep(2); World.PhoneIs(3); Sleep(1); World.PhoneIs(5); Sleep(1); World.PhoneIs(7); return Is(Left(2), "did not let go"); };
    // It stays unlocked all the time: 76 when you leave it alone for a while, 77 when you touch it again.
    all["unlocked: you go back to it"] = () => { string r = Picked(); if (r != null) return r; Sleep(2); new Thread(Touch).Start(); r = Connects(2.5); if (r != null) return r; Sleep(1); World.PhoneIs(5); Sleep(5); if (!World.Linked) return "let go by itself"; World.PhoneIs(7); return Is(Left(2), "did not let go"); };
    all["unlocked: you go back to it, its address changed"] = () => { string r = Picked(); if (r != null) return r; Sleep(2); World.PhoneId = 2; Sleep(1); new Thread(Touch).Start(); r = Connects(2.5); if (r != null) return r; Sleep(1); World.PhoneIs(5); Sleep(5); if (!World.Linked) return "let go by itself"; World.PhoneIs(7); return Is(Left(2), "did not let go"); };
    all["unlocked: the phone took them by itself"] = () => { World.Link(); World.Idle = 10; Go(); Sleep(3); World.PhoneIs(7); Sleep(1); World.Use = 5; World.Unlink(); Sleep(2); new Thread(Touch).Start(); string r = Connects(3.5); if (r != null) return r; Sleep(1); World.PhoneIs(5); Sleep(5); World.PhoneIs(7); return Is(Left(2), "did not let go"); };
    all["unlocked: somebody else's shows up"] = () => { string r = Picked(); if (r != null) return r; World.Phone = -1; World.PhoneRssi = -60; World.PhoneId = 2; World.PhoneIs(7); Sleep(2); new Thread(Touch).Start(); r = Connects(2.5); if (r != null) return r; Sleep(1); World.PhoneIs(5); Sleep(5); World.PhoneIs(7); Sleep(4); return Is(World.Linked, "let go"); };
    all["phone: you lock it, then unlock it without a pause"] = () => { World.Link(); World.Idle = 10; World.PhoneIs(7); Go(); Sleep(4); World.PhoneIs(3); Sleep(4); if (!World.Linked) return "let go when locked"; World.PhoneIs(7); return Is(Left(2), "did not let go"); };
    all["phone: you lock it with its button"] = () => { World.Tablet = 0x71; Desk(); World.Tablet = 0x30; Sleep(0.7); World.Tablet = 0x31; Sleep(5); if (!World.Linked) return "let go when locked"; World.Tablet = 0x71; Sleep(1); World.Tablet = 0x70; return Is(Left(2), "did not let go"); };
    all["phone: its signal comes and goes"] = () => { World.Fading = true; Desk(); World.PhoneIs(7); return Is(Left(2), "did not let go"); };
    all["phone: you lock it"] = () => Stays(() => { World.Link(); World.Idle = 10; World.PhoneIs(7); Go(); Sleep(4); World.PhoneIs(3); });
    all["phone: you light it up again at once"] = () => { World.Link(); World.Idle = 10; World.PhoneIs(7); Go(); Sleep(4); World.PhoneIs(3); Sleep(1); World.PhoneIs(5); return Is(Left(2), "did not let go"); };
    all["phone: its signal is weak right when it lights up"] = () => { Desk(); World.PhoneRssi = -80; World.PhoneIs(5); return Is(Left(2), "did not let go"); };
    all["phone: somebody else's, further away"] = () => Stays(() => { World.PhoneRssi = -72; Desk(); World.PhoneIs(7); });
    all["phone: a friend's, across the room"] = () => Stays(() => { World.PhoneRssi = -55; Desk(); World.PhoneIs(7); });
    all["far: upstairs with AirPods and iPhone"] = () => { Desk(); World.AirRssi = -82; World.PhoneRssi = -80; Sleep(11); World.PhoneIs(7); return Is(Left(2), "did not let go"); };
    all["far: the iPhone is upstairs, you are at the PC"] = () => Stays(() => { World.PhoneRssi = -82; Desk(); World.PhoneIs(7); });
    all["far: you are upstairs, somebody unlocks the iPhone by the PC"] = () => Stays(() => { Desk(); World.AirRssi = -82; World.PhoneRssi = -30; Sleep(11); World.PhoneIs(7); });
    all["far: you are upstairs, somebody unlocks the iPad by the PC"] = () => Stays(() => { World.Tablet = 0; Desk(); World.AirRssi = -82; Sleep(12); World.Tablet = 4; Sleep(2); World.Tablet = 8; });
    all["phone: the AirPods are not heard"] = () => Stays(() => { Desk(); World.AirRssi = -127; World.PhoneRssi = -30; Sleep(11); World.PhoneIs(5); });
    all["far: you come back down to the PC"] = () => { Desk(); World.AirRssi = -82; World.PhoneRssi = -80; Sleep(4); World.AirRssi = -35; World.PhoneRssi = -40; Sleep(4); World.PhoneIs(7); return Is(Left(2), "did not let go"); };
    all["phone: an iPad that is always on"] = () => Stays(() => { World.Ipad = true; Desk(); });
    all["phone: you pick it up, beside the iPad"] = () => { World.Ipad = true; return Picked(); };
    all["phone: a watch"] = () => Stays(() => { Desk(); World.PhoneIs(2); });
    all["phone: you had disconnected them"] = () => { World.PhoneIs(3); auto = new Auto { ManualOff = true }; auto.Start(); Sleep(3.5); World.PhoneIs(7); Sleep(3); Touch(); return Away(4); };
    all["phone: you pick it up while the PC is connecting"] = () => { World.Takes = 4; World.PhoneIs(3); Sleep(3.5); Go(); Sleep(1); World.PhoneIs(7); World.Idle = 5; Sleep(1); int n = World.Asked; Sleep(8); return Is(World.Asked == n && !World.Linked, "kept it from the phone"); };
    // As heard from a real iPad: 8 in use, 0 off, 4 lit up but locked; then with another address.
    all["iPad: a notification lights it up"] = () => Stays(() => { World.Tablet = 0; Desk(); Sleep(9); World.Tablet = 4; Sleep(5); World.Tablet = 0; });
    all["iPad: you unlock it"] = () => { World.Tablet = 0; Desk(); Sleep(9); World.Tablet = 4; Sleep(2); World.Tablet = 8; return Is(Left(2), "did not let go") ?? Away(4); };
    all["iPad: you read the lock screen, then unlock it"] = () => { World.Tablet = 0; Desk(); Sleep(9); World.Tablet = 4; Sleep(14); World.Tablet = 8; return Is(Left(2), "did not let go"); };
    all["iPad: you lock it, then unlock it"] = () => { World.Tablet = 8; Desk(); Sleep(9); World.Tablet = 0; Sleep(4); if (!World.Linked) return "let go when locked"; World.Tablet = 4; Sleep(2); World.Tablet = 8; return Is(Left(2), "did not let go"); };
    all["iPad: you lock it after using it"] = () => { World.Tablet = 0; Desk(); Sleep(9); World.Tablet = 4; Sleep(2); World.Tablet = 8; if (!Left(2)) return "did not let go"; Sleep(9); World.Link(); Sleep(2); World.Tablet = 0; Sleep(4); return Is(World.Linked, "let go when locked"); };
    all["iPad: it dims and locks by itself"] = () => Stays(() => { World.Tablet = 15; Desk(); Sleep(9); World.Tablet = 3; Sleep(6); World.Tablet = 7; });
    all["iPad: awake without the in-between"] = () => { World.Tablet = 8; Desk(); Sleep(9); World.Tablet = 0; Sleep(4); World.Tablet = 4; Sleep(2); World.Tablet = 8; if (!Left(2)) return "did not let go"; Sleep(4); World.Tablet = 0; Sleep(2); World.Idle = 0; string r = Connects(4); if (r != null) return r; World.Idle = 10; Sleep(2); World.Tablet = 8; return Is(Left(2), "did not let go the second time"); };
    all["iPad: an unclear signal"] = () => Stays(() => { World.Tablet = 8; Desk(); World.Tablet = 0; });
    all["back: one touch"] = () => { string r = Picked(); if (r != null) return r; Sleep(2); new Thread(Touch).Start(); return Connects(2.5); };
    all["back: one touch, the phone is playing"] = () => { string r = Picked(); if (r != null) return r; World.Use = 5; Sleep(2); new Thread(Touch).Start(); return Connects(2.5); };
    all["back: one touch, the first request gets lost"] = () => { string r = Picked(); if (r != null) return r; Sleep(2); World.Lose = 1; new Thread(Touch).Start(); return Connects(Promise); };
    all["back: one touch after two minutes away"] = () => { string r = Picked(); if (r != null) return r; World.Idle = 120; Sleep(2); new Thread(Touch).Start(); return Connects(2.5); };
    all["back: not during a call on the phone"] = () => { string r = Picked(); if (r != null) return r; World.Use = 6; Sleep(2); World.Idle = 0; return Away(6); };
    all["back: you open the lid"] = () => { string r = Picked(); if (r != null) return r; Sleep(2); Hungry(); return Connects(2.5); };
    all["back: you unlock the PC"] = () => { string r = Picked(); if (r != null) return r; Set("locked", true); Sleep(2); Set("locked", false); Hungry(); return Connects(2.5); };
    all["back and forth, three times"] = () => { string r = Picked(); for (int i = 0; i < 3 && r == null; i++) { Sleep(2); new Thread(Touch).Start(); r = Connects(2.5); if (r != null) break; World.PhoneIs(3); Sleep(4); World.PhoneIs(7); if (!Left(2)) r = "did not let go"; } return r; };

    all["click: connect"] = () => Click(true, null, Promise);
    all["click: the request gets lost"] = () => { World.Lose = 1; return Click(true, null, Promise); };
    all["click: Bluetooth is off"] = () => { World.Radio = false; return Click(true, null, Promise); };
    all["click: Bluetooth won't turn on"] = () => { World.Radio = false; World.RadioStuck = true; return Click(true, "errOff", 6); };
    all["click: no Bluetooth adapter"] = () => { World.Adapter = false; return Click(true, "errStuck", 14); };
    all["click: AirPods too far"] = () => { World.Near = false; return Click(true, "errConnect", 14); };
    all["click: the pairing no longer works"] = () => { World.BadPairing = true; return Click(true, "errPair", 14); };
    all["click: turned off in the sound settings"] = () => { World.Disabled = true; return Click(true, null, Promise); };
    all["click: disconnect"] = () => { World.Link(); return Click(false, null, Promise) ?? Is(World.Paused > 0, "music would jump to the speakers"); };

    all["sound: Windows stays on the speakers"] = () => { World.Autoswitch = false; Route.Start(); Sleep(1); World.Link(); return Is(Until(() => World.Out == "air", 4) >= 0, "never moved"); };
    all["sound: Windows picks the AirPods microphone"] = () => { Route.Start(); Sleep(1); World.Link(); return Is(Until(() => World.Mic == "pcmic", 4) >= 0, "calls would sound bad"); };
    all["sound: an app insists on the speakers"] = () => { World.Stuck = "pc"; World.Link(); Route.Start(); if (Until(() => World.Hidden.Contains("pc"), 5) < 0) return "app not moved"; World.Stuck = null; World.Unlink(); return Is(Until(() => World.Hidden.Count == 0, 8) >= 0, "speakers left hidden"); };
    all["sound: AirPods gone, music pauses"] = () => { World.Link(); Route.Start(); Sleep(2); World.Unlink(); return Is(Until(() => World.Paused > 0, 5) >= 0, "music jumped to the speakers"); };
    all["sound: a short Bluetooth blink"] = () => { World.Link(); Route.Start(); Sleep(2); World.Unlink(); Sleep(0.7); World.Link(); Sleep(3); return Is(World.Paused == 0 && World.Out == "air", "music stopped for nothing"); };
    all["sound: you choose the speakers"] = () => { World.Link(); Route.Start(); Sleep(8); World.Out = "pc"; Sleep(5); return Is(World.Out == "pc", "overruled you"); };
    all["sound: your volume"] = () => { World.Link(); Route.Start(); Sleep(3); World.Vol = 0.2f; Sleep(4); World.Unlink(); Sleep(3); World.Link(); Sleep(3); return Is(World.VolumeSet == 0, "changed your volume"); };
    all["sound: Windows audio restarts"] = () => { World.Link(); Route.Start(); Sleep(1); World.AudioDown = true; Sleep(3); World.AudioDown = false; World.Out = "pc"; World.Unlink(); Sleep(3); World.Link(); return Is(Until(() => World.Out == "air", 4) >= 0, "never recovered"); };
    all["sound: Hop quits"] = () => { World.Stuck = "pc"; World.Link(); Route.Start(); Until(() => World.Hidden.Contains("pc"), 5); Route.Stop(); Sleep(2); return Is(World.Hidden.Count == 0, "speakers left hidden"); };

    all["update: a newer version"] = () => Is(Found("[" + Rel("v0.9.0", Ours, Sha) + "," + Rel("v0.10.0", Ours, Sha) + "]") == "0.10.0", "wrong one");
    all["update: none"] = () => Is(Found("[]") == "none" && Found("[" + Rel("v0.2.0", Ours, Sha) + "]") == "none", "found one");
    all["update: a test version, or without a checksum"] = () => Is(Found("[" + Rel("v0.9.0-beta", Ours, Sha) + "," + Rel("v0.9.0", Ours, "null") + "]") == "none", "accepted it");
    all["update: a download from somewhere else"] = () => Is(Found("[" + Rel("v0.9.0", "https://example.com/Hop.exe", Sha) + "]") == "none", "accepted it");
    all["update: GitHub answers nonsense"] = () => { try { Found("<html>"); return "accepted it"; } catch (ArgumentException) { return null; } };
    all["diary: counts and times"] = () => { Diary.On = true; Diary.Connected("auto", DateTime.Now.AddSeconds(-2)); Diary.Connected("auto", DateTime.Now.AddSeconds(-8)); Diary.Failed("click", "far"); string s = Diary.Summary(); return Is(s.StartsWith("2 of 3, 33% within 5 s"), s); };
    all["diary: damaged file"] = () => { Diary.On = true; Diary.Write("x"); File.AppendAllText(World.DiaryFile, "\0\0garbage\r\n\r\n2099-01-01 00:00:00 connect ok\r\n2099-01-01 00:00:00 connect ok abc auto\r\n"); Diary.Connected("auto", DateTime.Now); return Is(Diary.Summary().StartsWith("1 of 1"), Diary.Summary()); };
    all["diary: file in use"] = () => { Diary.On = true; Diary.Write("x"); using (File.Open(World.DiaryFile, FileMode.Open, FileAccess.ReadWrite, FileShare.None)) { Diary.Write("y"); return Is(Diary.Summary() == "-", Diary.Summary()); } };
  }

  static int Main(string[] a) {
    if (a.Length > 0 && a[0] == "--guard") return 0;
    List(); int n;
    if (a.Length == 0) { Console.WriteLine(all.Count); return 0; }
    n = int.Parse(a[0]); var t = all.ElementAt(n); string r;
    try { r = t.Value(); } catch (Exception x) { r = x.GetType().Name + " " + x.Message; }
    Console.WriteLine((r == null ? "ok    " : "FAIL  ") + t.Key + (r == null ? "" : ": " + r));
    try { Directory.Delete(World.Home, true); Microsoft.Win32.Registry.CurrentUser.DeleteSubKeyTree(World.Key, false); } catch { }
    return r == null ? 0 : 1;
  }
}
