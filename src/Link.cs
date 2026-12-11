// Copyright 2026 ryannen. SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Threading;

// Connecting, and not giving up.
static class Link {
  // Asks for the AirPods every two seconds, because a request can get lost. Stops early if told to.
  public static int Asked; // how many times, for the diary
  public static bool Try(double seconds, Func<bool> stop) {
    DateTime start = DateTime.Now, asked = DateTime.MinValue; Asked = 0;
    while ((DateTime.Now - start).TotalSeconds < seconds) {
      if ((DateTime.Now - asked).TotalSeconds >= 2) { asked = DateTime.Now; Asked++; if (Audio.Bluetooth(true) == 0 && stop != null) return false; }
      if (Audio.Read(false).Connected) return true;
      if (stop != null && stop()) return false;
      Thread.Sleep(150);
    }
    return false;
  }
  // You clicked. Null if it worked, or the text to show.
  public static string Ask(bool on) {
    if (!on) {
      try { Bt.PauseMedia(); } catch { } // keeps music from jumping to the PC speakers
      if (Audio.Bluetooth(false) > 0) for (int i = 0; i < 48; i++) { Thread.Sleep(250); if (!Audio.Read(false).Connected) return null; }
      return "errDisconnect";
    }
    var start = DateTime.Now; if (!Health.TurnOn()) { Diary.Failed("click", "off"); return "errOff"; }
    Repair(); if (Try(12, null)) { Diary.Connected("click", start); return null; }
    string why = Health.Why(); Diary.Failed("click", why);
    return why == "off" ? "errOff" : why == "far" ? "errConnect" : why == "pair" ? "errPair" : "errStuck";
  }
  // AirPods turned off in the Windows sound settings can't connect, and Windows doesn't say why.
  public static void Repair() {
    var m = Audio.Read().Music; if (m == null || m.State != 2) return;
    Audio.Visible(m.Id, true); Diary.Write("repair output");
  }
}
