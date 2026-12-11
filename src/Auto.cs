// Copyright 2026 ryannen. SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Runtime.InteropServices;
using System.Threading;
using Microsoft.Win32;

// Automatic PC <-> iPhone handoff. The pairing is never removed, only the audio link moves.
//  To the PC:     hungrily. Touch the mouse or keyboard, open the lid, wake or unlock the PC, and it connects at once,
//                 even if the iPhone is playing. Never during a phone call.
//  To the iPhone: at once when you pick it up, whatever is playing, or when you lock the PC. Never while an app is recording.
//  The last thing you touched wins.
class Auto {
  [StructLayout(LayoutKind.Sequential)] struct Lii { public uint Size, Time; }
  [DllImport("user32.dll")] static extern bool GetLastInputInfo(ref Lii i);
  public static double Idle() { var i = new Lii { Size = 8 }; GetLastInputInfo(ref i); return unchecked((uint)Environment.TickCount - i.Time) / 1000.0; }
  const float Silence = 0.0005f;

  // Windows reports the screen turning on: the lid opens, or the PC wakes up.
  delegate uint PowerCall(IntPtr context, uint type, IntPtr setting);
  [StructLayout(LayoutKind.Sequential)] struct PowerSub { public PowerCall Call; public IntPtr Context; }
  [DllImport("powrprof.dll")] static extern uint PowerSettingRegisterNotification(ref Guid setting, uint flags, ref PowerSub sub, out IntPtr handle);
  PowerSub screen; int screenWas = -1;

  public volatile bool ManualOff; volatile bool locked;
  bool wasConnected, wasLocked; double idleWas; DateTime lost, lastSound, soundSince, nextTry, lastTick, asked, heard, freed; bool truce; // asked: since when it has been trying to connect AirPods it can hear
  long hungry; readonly AutoResetEvent wake = new AutoResetEvent(false);

  // For half a minute it looks for the AirPods everywhere, even before hearing them.
  void Hungry() { wake.Set(); Interlocked.Exchange(ref hungry, DateTime.Now.AddSeconds(30).Ticks); }
  bool IsHungry { get { return DateTime.Now.Ticks < Interlocked.Read(ref hungry); } }

  public void Start() {
    SystemEvents.SessionSwitch += (s, e) => {
      if (e.Reason == SessionSwitchReason.SessionLock) { Interlocked.Exchange(ref hungry, 0); locked = true; wake.Set(); }
      else if (e.Reason == SessionSwitchReason.SessionUnlock) { locked = false; Hungry(); }
    };
    SystemEvents.PowerModeChanged += (s, e) => { if (e.Mode == PowerModes.Resume) Hungry(); };
    screen = new PowerSub { Call = (c, t, p) => { try { int on = Marshal.ReadInt32(p, 20); if (on == 1 && screenWas == 0) Hungry(); screenWas = on; } catch { } return 0; } };
    try { var g = new Guid("6fe69556-704a-47a0-8f24-c28d936fda47"); IntPtr h; PowerSettingRegisterNotification(ref g, 2, ref screen, out h); } catch { }
    try { Audio.Watch(() => wake.Set()); } catch (Exception x) { Diary.Error("watch", x); } Phone.Heard += () => wake.Set();
    Hungry();
    var th = new Thread(() => { try { Link.Repair(); } catch (Exception x) { Diary.Error("repair", x); } while (true) { try { Tick(); } catch (Exception x) { Diary.Error("auto", x); } Rest(); } }) { IsBackground = true };
    th.SetApartmentState(ApartmentState.MTA); th.Start();
  }

  // Half a second, but it wakes at once if you pick up the phone, unlock the PC or the sound moves, and it keeps an eye on your hands.
  void Rest() {
    if (!wasConnected && (IsHungry || Idle() < 2)) { wake.WaitOne(150); return; }
    for (int i = 0; i < 10; i++) { if (wake.WaitOne(50) || !wasConnected && Idle() < 2) return; }
  }
  void Tick() {
    var now = DateTime.Now; double idle = Idle();
    if (lastTick != default(DateTime) && (now - lastTick).TotalSeconds > 20 || idleWas > 60 && idle < 2) Hungry(); // the PC was asleep, or you were away
    lastTick = now; idleWas = idle;
    var s = Audio.Read(false); bool connected = s.Connected, touched = idle < 2 && now.AddSeconds(-idle) > freed.AddSeconds(1); // touched: the PC, after picking up the phone
    try { Bt.Listen(!connected); } catch (Exception x) { Diary.Error("listen", x); } // no Bluetooth LE: it still connects when you come back to the PC
    if (connected || ManualOff || locked) { if (connected && asked != DateTime.MinValue) Diary.Connected("auto", asked); asked = DateTime.MinValue; } else if (asked != DateTime.MinValue && (now - heard).TotalSeconds > 30) { asked = DateTime.MinValue; Diary.Failed("auto", Health.Why()); }
    if (locked) { wasLocked = true; if (!IsHungry) { if (connected && !Audio.Recording()) Release(); return; } } // at the lock screen after waking: connect already, before you sign in
    else if (wasLocked) { wasLocked = wasConnected = ManualOff = truce = false; lost = nextTry = DateTime.MinValue; }
    if (connected) {
      wasConnected = true; if (touched || (now - freed).TotalSeconds > 8) truce = false; // until then, a connection already under way is undone
      if (Phone.Picked() && !Audio.Recording()) Truce();
      if (truce && !Audio.Recording()) LetGo();
      return;
    }

    if (wasConnected) { wasConnected = false; lost = now; Phone.Left(); if (!ManualOff) Diary.Write("gone"); }
    if (Phone.Picked()) Truce();
    if (ManualOff || s.Out != null && s.Out.Head && !s.Out.Air) return; // you are listening on other headphones
    if (truce && touched) Hungry();
    if (IsHungry) truce = false;
    if (!truce && (idle < 2 || IsHungry) && now > lost.AddSeconds(1) && now >= nextTry) { if (Grab(IsHungry)) return; } // you are using the PC
    if (locked) return;
    if (Audio.Peak(1) > Silence) { if ((now - lastSound).TotalSeconds > 4) soundSince = now; lastSound = now; }
    // Something you started on the PC after the AirPods left; one second, so short notification sounds do not count.
    bool playing = idle < 20 && (now - lastSound).TotalSeconds < 2 && soundSince > lost.AddSeconds(1) && (now - soundSince).TotalSeconds >= 1 && !truce;
    if (playing && now >= nextTry) Grab(false);
  }

  // You picked up the phone: the AirPods are its own until you touch the PC again.
  void Truce() { truce = true; freed = DateTime.Now; Interlocked.Exchange(ref hungry, 0); Diary.Write("phone picked up"); }
  // Pausing can be slow: it gets a moment's head start, so the sound doesn't jump to the speakers, and no more.
  void LetGo() {
    var start = DateTime.Now; var pause = new Thread(() => { try { Bt.PauseMedia(); } catch { } }) { IsBackground = true }; pause.SetApartmentState(ApartmentState.MTA); pause.Start(); pause.Join(200);
    double asked = (DateTime.Now - start).TotalSeconds; Audio.Bluetooth(false); double told = (DateTime.Now - start).TotalSeconds; bool off = Wait(false);
    Diary.Write(string.Format(System.Globalization.CultureInfo.InvariantCulture, off ? "let go {0:F1} {1:F1} {2:F1}" : "did not let go", asked, told, (DateTime.Now - start).TotalSeconds));
  }
  void Release() {
    if (Audio.Peak() > Silence) { Bt.PauseMedia(); bool quiet = false; for (int i = 0; i < 4 && !quiet; i++) quiet = Audio.Peak() <= Silence; if (!quiet) return; } // or the sound would jump to the speakers
    Audio.Bluetooth(false); Wait(false);
  }
  bool Grab(bool blind) {
    int use = Bt.Near();
    if (use < 0 && !blind) return false; // not nearby, or inside the closed case
    if (use == 6 || use == 7) return false; // on a phone call
    var start = DateTime.Now; if (use >= 0) { heard = start; if (asked == DateTime.MinValue) asked = start; }
    Func<bool> stop = () => { int n = Bt.Near(); return n == 6 || n == 7 || Phone.Waiting || use < 0 && n >= 0; }; // a phone call began, you picked up the phone, or now it can hear them
    if (Link.Try(6, stop)) { Diary.Connected("auto", asked == DateTime.MinValue ? start : asked); asked = DateTime.MinValue; var s = Audio.Read(false); if (s.Connected && !s.OutAir) Audio.SetDefault(s.Music.Id); return true; }
    nextTry = DateTime.Now.AddSeconds(use < 0 && Bt.Near() < 0 ? 1.5 : 0.5); return false;
  }
  static bool Wait(bool connected) { for (int i = 0; i < 40; i++) { if (Audio.Read(false).Connected == connected) return true; Thread.Sleep(150); } return false; }
}
