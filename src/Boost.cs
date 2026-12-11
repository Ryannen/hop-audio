// Copyright 2026 ryannen. SPDX-License-Identifier: GPL-3.0-only
using System;
using Microsoft.Win32;

// Boost: an effect that is already part of Windows evens out loud and quiet parts, so voices and details stand out.
// It adds no delay, and it is put back when Boost is off or Hop quits.
static class Boost {
  static string done = ""; // the output it is on
  public static bool On {
    get { using (var k = Registry.CurrentUser.CreateSubKey(@"Software\Hop")) return (int)k.GetValue("Boost", 0) == 1; }
    set { using (var k = Registry.CurrentUser.CreateSubKey(@"Software\Hop")) k.SetValue("Boost", value ? 1 : 0); }
  }
  public static void Tick(Snap s) {
    string want = On && s.Connected && s.OutAir ? s.Music.Id : "";
    if (want == done) return;
    if (done != "") Audio.Loudness(done, false);
    done = want; if (want != "") Audio.Loudness(want, true);
  }
  public static void Restore() { try { foreach (var e in Audio.Endpoints()) if (e.Air && e.Flow == 0 && e.Bus != "BTHHFENUM") Audio.Loudness(e.Id, false); } catch { } done = ""; }
}
