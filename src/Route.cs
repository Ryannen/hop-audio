// Copyright 2026 ryannen. SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Threading;
using Microsoft.Win32;

// Keeps all PC sound on one output: the Windows default, which becomes the AirPods as soon as they connect.
// Some apps (Webex) remember their own output and ignore the Windows default. Any output such an app sticks to is
// hidden until the output changes, so the app has to follow. The AirPods are never hidden. Hidden outputs are saved
// in the registry and restored on change, on exit, at startup, and by a small guard process if this app is killed.
static class Route {
  const string Key = @"Software\Hop";
  static readonly object gate = new object(); static readonly List<string> hidden = Load();
  static volatile bool stopped; static bool guard, onAir; static string last; static DateTime hold;
  static int misses; static bool applyMode, inCall, carried; static float vol = -1, seenVol = -1, callVol = -1; static DateTime volSince, callStart, callEnd, calm;

  static List<string> Load() { using (var k = Registry.CurrentUser.CreateSubKey(Key)) return ((string[])k.GetValue("Hidden", new string[0])).ToList(); }
  static void Save() { using (var k = Registry.CurrentUser.CreateSubKey(Key)) k.SetValue("Hidden", hidden.ToArray(), RegistryValueKind.MultiString); }
  public static bool IsHidden(string id) { lock (gate) return hidden.Contains(id); }

  static void StartGuard() { if (guard) return; Process.Start(new ProcessStartInfo(Assembly.GetExecutingAssembly().Location, "--guard " + Process.GetCurrentProcess().Id) { UseShellExecute = false }); guard = true; }
  static void Hide(string id) {
    lock (gate) {
      if (stopped || DateTime.Now < hold || hidden.Contains(id)) return;
      StartGuard();
      hidden.Add(id); Save();
      if (Audio.Visible(id, false) != 0) { hidden.Remove(id); Save(); }
    }
  }
  public static bool CallMode {
    get { using (var k = Registry.CurrentUser.CreateSubKey(Key)) return (int)k.GetValue("Call", 0) == 1; }
    set { using (var k = Registry.CurrentUser.CreateSubKey(Key)) k.SetValue("Call", value ? 1 : 0); }
  }
  // Pauses hiding for a moment so apps can follow the change on their own.
  public static void Hold(double seconds) { lock (gate) hold = DateTime.Now.AddSeconds(seconds); }
  public static DateTime LastUsed(string id) { using (var k = Registry.CurrentUser.CreateSubKey(Key + @"\Used")) return new DateTime((long)k.GetValue(id, 0L)); }
  static void Used(string id) { using (var k = Registry.CurrentUser.CreateSubKey(Key + @"\Used")) k.SetValue(id, DateTime.Now.Ticks, RegistryValueKind.QWord); }
  public static void Restore() { lock (gate) { if (hidden.Count == 0) return; foreach (var id in hidden.ToArray()) if (Audio.Visible(id, true) == 0) hidden.Remove(id); Save(); } }
  public static void Stop() { stopped = true; Restore(); ShowMic(); }
  public static void Guard(int pid) { try { Process.GetProcessById(pid).WaitForExit(); } catch (ArgumentException) { } hidden.Clear(); hidden.AddRange(Load()); Restore(); ShowMic(); }

  public static void Start() {
    var now = Audio.Read(); if (!now.Connected) Restore(); else { if (!now.OutAir) Audio.SetDefault(now.Music.Id); if (hidden.Count > 0 || HiddenMic != "") StartGuard(); } // already routed: no gap when the app restarts
    var t = new Thread(() => { bool was = now.Connected; while (!stopped) { try { Tick(ref was); } catch { } Thread.Sleep(500); } }) { IsBackground = true };
    t.SetApartmentState(ApartmentState.MTA); t.Start();
  }
  // The AirPods microphone while it is hidden, so it can always be brought back.
  public static string HiddenMic {
    get { using (var k = Registry.CurrentUser.CreateSubKey(Key)) return (string)k.GetValue("HiddenMic", ""); }
    set { using (var k = Registry.CurrentUser.CreateSubKey(Key)) k.SetValue("HiddenMic", value); }
  }
  static void ShowMic() { string id = HiddenMic; if (id != "" && Audio.Visible(id, true) == 0) HiddenMic = ""; }
  // Showing or hiding the microphone makes the AirPods blink. Hide the other outputs first, so the sound cannot jump to them.
  public static void Shield() {
    lock (gate) { calm = DateTime.Now.AddSeconds(4); hold = DateTime.MinValue; }
    if (Audio.Read().OutAir) foreach (var e in Audio.Endpoints().Where(o => o.Flow == 0 && o.State == 1 && !o.Air)) Hide(e.Id);
  }
  // Cuts off whoever is recording from the AirPods and hides their microphone until Calls.
  public static void DropMic(string id) {
    Shield(); lock (gate) StartGuard();
    if (Audio.Users(id).Count > 0) Audio.Cut(id);
    if (Audio.Visible(id, false) == 0) HiddenMic = id;
  }
  static void Tick(ref bool was) {
    var s = Audio.Read();
    bool gone = !s.Connected && was || s.OutId == "";
    if (gone && (DateTime.Now < calm || ++misses < 3)) return; // a short Bluetooth blink must not throw the sound onto the speakers
    if (!gone) misses = 0;
    if (!s.Connected && was) { was = false; if (onAir) try { Bt.PauseMedia(); } catch { } } // like a Mac: music pauses instead of jumping to the speakers
    if (s.Connected && !was) { was = applyMode = true; if (CallMode) ShowMic(); if (!s.OutAir) { Audio.SetDefault(s.Music.Id); return; } }
    if (applyMode && s.Mic != null && s.Mic.State == 2 && !CallMode) applyMode = false; // already hidden
    if (applyMode && s.MicOn) { applyMode = false; Audio.SetMode(s, CallMode); } // Windows may change the microphone on connect
    onAir = s.OutAir && s.Connected; KeepVolume(s);
    if (s.OutId != last) {
      bool first = last == null; last = s.OutId;
      if (!first || !s.Connected) { Hold(1.5); Restore(); }
    }
    if (s.OutId == "") { Restore(); return; } // nothing left to play on
    if ((DateTime.Now - LastUsed(s.OutId)).TotalMinutes > 10) Used(s.OutId);
    foreach (var e in Audio.Endpoints().Where(x => x.Flow == 0 && x.State == 1 && !x.Air && x.Form != 9 && x.Id != s.OutId)) if (Audio.Users(e.Id).Count > 0) Hide(e.Id);
  }
  // At the same volume setting, Bluetooth calls are louder than music. A call starts at a share of your music volume;
  // change the volume during a call and that share is remembered. Nothing else touches the volume.
  static float CallShare {
    get { using (var k = Registry.CurrentUser.CreateSubKey(Key)) return (int)k.GetValue("CallVolume", 70) / 100f; }
    set { using (var k = Registry.CurrentUser.CreateSubKey(Key)) k.SetValue("CallVolume", (int)Math.Round(Math.Max(0.1f, Math.Min(1.5f, value)) * 100)); }
  }
  static void KeepVolume(Snap s) {
    var now = DateTime.Now; bool call = s.OutAir && (s.MicUsers.Count > 0 || MicLink.Live);
    if (call && !inCall) { callStart = now; carried = false; callVol = -1; Audio.SetLevel(s.Mic.Id, 1); }
    if (!call && inCall) callEnd = now;
    inCall = call;
    if (call) {
      seenVol = -1; double t = (now - callStart).TotalSeconds; if (vol <= 0) return;
      if (!carried) { if (t >= 1) { carried = true; Audio.SetVol(vol * CallShare); } } // one second for Windows to switch to the call volume
      else if (t > 3) { if (callVol >= 0 && Math.Abs(s.Vol - callVol) > 0.01f) CallShare = s.Vol / vol; callVol = s.Vol; }
      return;
    }
    if (!s.OutAir || (now - callEnd).TotalSeconds < 8) { seenVol = -1; return; } // Windows leaves call mode, and its volume, a few seconds late
    if (Math.Abs(s.Vol - seenVol) > 0.01f) { seenVol = s.Vol; volSince = now; } else if ((now - volSince).TotalSeconds >= 1.2) vol = s.Vol;
  }
}
