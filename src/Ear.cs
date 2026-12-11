// Copyright 2026 ryannen. SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using Microsoft.Win32;
using Windows.Devices.Bluetooth.Advertisement;

// Take an AirPod out and the sound moves to the PC; put it back and it returns to the AirPods.
// Apps that insist on the AirPods are silenced there meanwhile. The volume is never touched.
// One of the two AirPods broadcasts for both, but is up to date only about itself: news of the other can be two minutes
// late, unless sound starts or stops on the AirPods, which makes them update at once. So while the sound is on the PC,
// Hop plays a moment of silence on them now and then, to see whether the other one is back. When in doubt, the sound stays on.
static class Ear {
  const string Key = @"Software\Hop\Ears";
  static readonly object gate = new object(), apply = new object(); static readonly AutoResetEvent kick = new AutoResetEvent(false);
  static BluetoothLEAdvertisementWatcher watcher; static DateTime tried; static Thread thread; static volatile bool off;
  static bool worn, quiet; static string output = ""; static ulong source; static long heard; static int cells, doubt;
  static string moved = ""; static DateTime movedAt; static bool waiting, alone; static long idle; // the PC output the sound was sent to
  static Dictionary<string, float> silenced; // app and channel, with the level to bring back; also in the registry, in case Hop or the app is closed

  // What to show: 1 left in the ear, 2 right in the ear, 4 sound off; -1 unknown.
  static volatile int state = -1; public static int State { get { return state; } } public static event Action Changed;
  static void Set(int s) { if (state == s) return; state = s; var h = Changed; if (h != null) h(); }

  static TimeSpan Since(long t) { return TimeSpan.FromTicks(DateTime.UtcNow.Ticks - t); }

  // Called twice a second. It also catches apps that start playing while the AirPods are out.
  public static void Tick(Snap s) {
    if (off) return;
    bool away; lock (gate) {
      if (moved != "" && (DateTime.Now - movedAt).TotalSeconds > 3 && s.OutId != moved) { moved = ""; worn = quiet = false; } // you picked an output yourself
      away = moved != "";
    }
    if (!s.Connected || !s.OutAir && !away) { Stop(); return; }
    bool lost; lock (gate) {
      output = s.Music.Id; lost = !away && source != 0 && Since(heard).TotalSeconds > 20;
      if (lost) { worn = quiet = false; source = 0; } // no signal: never leave the user without sound
    }
    if (lost) Set(-1);
    var st = watcher == null ? BluetoothLEAdvertisementWatcherStatus.Aborted : watcher.Status;
    if ((st == BluetoothLEAdvertisementWatcherStatus.Aborted || st == BluetoothLEAdvertisementWatcherStatus.Stopped) && (DateTime.Now - tried).TotalSeconds > 5) {
      tried = DateTime.Now; var w = new BluetoothLEAdvertisementWatcher { ScanningMode = BluetoothLEScanningMode.Passive };
      w.Received += (x, e) => Got(e); watcher = w; w.Start();
    }
    if (thread == null) { // reacts at once, without waiting for the next tick
      thread = new Thread(() => { while (true) { kick.WaitOne(); try { string id; lock (gate) id = output; if (id != "") { Apply(id); Move(id); } } catch (Exception x) { Diary.Error("ear", x); } } }) { IsBackground = true };
      thread.SetApartmentState(ApartmentState.MTA); thread.Start();
      var n = new Thread(Nudge) { IsBackground = true }; n.SetApartmentState(ApartmentState.MTA); n.Start();
    }
    Apply(s.Music.Id);
  }
  static void Stop() {
    if (watcher != null) { try { watcher.Stop(); } catch { } watcher = null; tried = DateTime.MinValue; }
    string id; lock (gate) { id = output; output = moved = ""; worn = quiet = false; source = 0; }
    Set(-1); if (id != "") Apply(id);
  }
  static void Move(string air) {
    string to; bool q; lock (gate) { q = quiet; to = moved; }
    if (q && to == "") {
      var s = Audio.Read(); var e = s.OutAir ? s.Outs.Where(o => !o.Air).OrderBy(o => o.Head ? 0 : 1).FirstOrDefault() : null; if (e == null) return;
      Route.Hold(4); Route.Restore(); for (int i = 0; i < 10 && Audio.Endpoints().Any(x => x.Id == e.Id && x.State != 1); i++) Thread.Sleep(100);
      lock (gate) { if (!quiet) return; moved = e.Id; movedAt = DateTime.Now; }
      Audio.SetDefault(e.Id);
    } else if (!q && to != "") {
      if (Audio.Default(0, 1) == to) Audio.SetDefault(air);
      lock (gate) moved = "";
    }
  }
  // On exit, and from the guard if Hop is killed.
  public static void Restore() {
    off = true; try { string id, to; lock (gate) { id = output; to = moved; } if (to != "" && Audio.Default(0, 1) == to) Audio.SetDefault(id); Stop(); lock (apply) silenced = null; foreach (var e in Audio.Endpoints().Where(x => x.Air && x.Flow == 0 && x.State == 1)) Apply(e.Id); } catch { }
  }

  // A moment of silence on the AirPods, only while waiting for the other one to come back; less and less often.
  static void Nudge() {
    while (!off) {
      string id; double t; bool go; lock (gate) { id = output; go = moved != "" && waiting; t = (DateTime.Now - movedAt).TotalSeconds; }
      if (!go) { Thread.Sleep(500); continue; }
      try { var c = Silence.Open(id); if (c != null) { Thread.Sleep(1000); c.Stop(); System.Runtime.InteropServices.Marshal.FinalReleaseComObject(c); } } catch { }
      Thread.Sleep(t < 60 ? 2500 : t < 300 ? 8000 : 30000);
    }
  }

  // Byte 5: 0x02 means that the AirPod that broadcasts is in the ear, 0x08 the other one; 0x10 and 0x40 that one is in
  // the case: then the one you are wearing is enough. Byte 10: 4 when no sound reaches them. Reverse-engineered, not official.
  static void Got(BluetoothLEAdvertisementReceivedEventArgs e) {
    if (e.RawSignalStrengthInDBm == -127) return; // Windows repeating an old packet to say the device went quiet
    var b = Bt.Packet(e); if (b == null) return;
    bool cased = (b[5] & 0x50) != 0, own = (b[5] & 2) != 0, other = (b[5] & 8) != 0, inEar, change;
    bool swap = (b[5] & 0x20) != 0 != ((b[5] & 0x40) != 0), left = (b[5] & (swap ? 2 : 8)) != 0, right = (b[5] & (swap ? 8 : 2)) != 0;
    int stamp = BitConverter.ToInt32(b, 11), show; // changes every time the AirPods update what they say
    int c = Math.Max(b[6] >> 4, b[6] & 15) << 4 | Math.Min(b[6] >> 4, b[6] & 15);
    lock (gate) {
      if (output == "") return;
      if (e.BluetoothAddress != source) {
        // Left and right broadcast in turn, from different addresses. Someone else's identical AirPods would be further
        // away, or show other battery levels: they count only if ours have gone quiet.
        if (e.RawSignalStrengthInDBm < -78 || source != 0 && c != cells && Since(heard).TotalSeconds < 4) return;
        source = e.BluetoothAddress;
      }
      cells = c; heard = DateTime.UtcNow.Ticks;
      if (b[10] == 4) idle = DateTime.UtcNow.Ticks;
      if (stamp != doubt) doubt = 0;
      if (!own || other) alone = false;
      inEar = cased ? own || other : own && (other || doubt != 0 || alone);
      // If some app keeps the AirPods busy, silence cannot make them update: the one that speaks is enough to come back.
      if (quiet && !cased && own && !other && Since(idle).TotalSeconds > 10 && (DateTime.Now - movedAt).TotalSeconds > 10) inEar = alone = true;
      waiting = !cased && own && !other;
      if (inEar) worn = true; // nothing is silenced until they have been worn once
      change = quiet != (worn && !inEar); quiet = worn && !inEar;
      if (inEar && change) doubt = stamp; // old news about the other one must not send the sound away again
      if (inEar && !cased && doubt != 0 && !alone) left = right = true;
      show = (left ? 1 : 0) | (right ? 2 : 0) | (quiet ? 4 : 0);
    }
    if (change) kick.Set();
    Set(show);
  }

  static void Apply(string id) {
    lock (apply) {
      bool q; lock (gate) q = quiet;
      if (silenced == null) Load();
      if (!q && silenced.Count == 0) return;
      if (q) Route.NeedGuard();
      var back = new HashSet<string>(); Guid g = Guid.Empty;
      foreach (var o in Audio.Sessions(id)) {
        uint pid; ((ICtl2)o).GetProcessId(out pid); if (pid == System.Diagnostics.Process.GetCurrentProcess().Id) continue;
        var c = o as IChan; int k; string app; if (c == null || c.GetChannelCount(out k) != 0 || ((ICtl2)o).GetSessionIdentifier(out app) != 0) continue;
        for (int i = 0; i < k; i++) {
          string key = i + "|" + app; float v, level; if (c.GetChannel(i, out v) != 0) continue;
          if (q && v > 0) { if (!silenced.ContainsKey(key)) Save(key, v); c.SetChannel(i, 0, ref g); }
          else if (!q && silenced.TryGetValue(key, out level)) { if (v == 0) c.SetChannel(i, level, ref g); back.Add(key); }
        }
      }
      foreach (var key in back) Forget(key);
    }
  }
  static void Load() {
    silenced = new Dictionary<string, float>(); using (var k = Registry.CurrentUser.OpenSubKey(Key)) if (k != null)
      foreach (var n in k.GetValueNames()) { float v; silenced[n] = float.TryParse(k.GetValue(n) as string, NumberStyles.Float, CultureInfo.InvariantCulture, out v) && v > 0 && v <= 1 ? v : 1; }
  }
  static void Save(string key, float v) { silenced[key] = v; using (var k = Registry.CurrentUser.CreateSubKey(Key)) k.SetValue(key, v.ToString(CultureInfo.InvariantCulture)); }
  static void Forget(string key) { silenced.Remove(key); using (var k = Registry.CurrentUser.CreateSubKey(Key)) k.DeleteValue(key, false); }
}
