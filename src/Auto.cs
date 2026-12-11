// Copyright 2026 ryannen. All rights reserved except as granted by the PolyForm Strict License 1.0.0: see LICENSE.md.
using System;
using System.Runtime.InteropServices;
using System.Threading;
using Microsoft.Win32;

// Automatic PC <-> iPhone handoff. The pairing is never removed, only the audio link moves.
//  To the PC:     you use mouse or keyboard and the AirPods are nearby and not playing elsewhere,
//                 or you start something playing on the PC (the latest playback wins, except over a phone call).
//  To the iPhone: the iPhone takes them when it plays, or at once when you lock the PC (never while an app is recording).
class Auto {
  [StructLayout(LayoutKind.Sequential)] struct Lii { public uint Size, Time; }
  [DllImport("user32.dll")] static extern bool GetLastInputInfo(ref Lii i);
  public static double Idle() { var i = new Lii { Size = 8 }; GetLastInputInfo(ref i); return unchecked((uint)Environment.TickCount - i.Time) / 1000.0; }
  const float Silence = 0.0005f;

  public volatile bool On, ManualOff; volatile bool locked;
  bool wasConnected, wasLocked; DateTime lost, lastSound, soundSince, nextTry;

  public void Start() {
    SystemEvents.SessionSwitch += (s, e) => { if (e.Reason == SessionSwitchReason.SessionLock) locked = true; else if (e.Reason == SessionSwitchReason.SessionUnlock) locked = false; };
    var t = new Thread(() => { while (true) { try { Tick(); } catch { } Thread.Sleep(300); } }) { IsBackground = true };
    t.SetApartmentState(ApartmentState.MTA); t.Start();
  }

  void Tick() {
    if (!On) { wasConnected = false; Bt.Listen(false); return; }
    var s = Audio.Read(); bool connected = s.Connected;
    Bt.Listen(!connected && !locked);
    if (locked) { wasLocked = true; if (connected && !Audio.Recording()) Release(); return; }
    if (wasLocked) { wasLocked = wasConnected = ManualOff = false; lost = nextTry = DateTime.MinValue; }
    if (connected) { wasConnected = true; return; }

    var now = DateTime.Now;
    if (wasConnected) { wasConnected = false; lost = now; }
    if (ManualOff || s.Out != null && s.Out.Head && !s.Out.Air) return; // you are listening on other headphones
    if (Idle() < 2 && now > lost.AddSeconds(2) && now >= nextTry) { Grab(false); if (Audio.Read().Connected) return; } // you are using the PC
    if (Audio.Peak() > Silence) { if ((now - lastSound).TotalSeconds > 4) soundSince = now; lastSound = now; }
    // Something you started on the PC after the AirPods left; one second, so short notification sounds do not count.
    bool playing = Idle() < 20 && (now - lastSound).TotalSeconds < 2 && soundSince > lost.AddSeconds(1) && (now - soundSince).TotalSeconds >= 1;
    if (playing && now >= nextTry) Grab(true);
  }

  void Release() {
    if (Audio.Peak() > Silence) { Bt.PauseMedia(); bool quiet = false; for (int i = 0; i < 4 && !quiet; i++) quiet = Audio.Peak() <= Silence; if (!quiet) return; } // or the sound would jump to the speakers
    Audio.Bluetooth(false); Wait(false);
  }
  void Grab(bool playing) {
    int use = Bt.Near();
    if (use < 0) return; // not nearby, or inside the closed case
    if (use == 6 || use == 7) return; // on a phone call
    if (use == 5 && !playing) return;
    if (Audio.Bluetooth(true) == 0 || !Wait(true)) nextTry = DateTime.Now.AddSeconds(2);
  }
  static bool Wait(bool connected) { for (int i = 0; i < 24; i++) { if (Audio.Read().Connected == connected) return true; Thread.Sleep(250); } return false; }
}
