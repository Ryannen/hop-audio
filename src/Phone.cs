// Copyright 2026 ryannen. SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Collections.Generic;
using System.Linq;

// Have you just picked up your iPhone or iPad? Over Bluetooth each one says what its screen is doing. Its address
// says nothing about whose it is, so only the ones near you count. Nothing is sent, and no address is ever written down.
static class Phone {
  const int Locked = 3, Open = 7; // all of this is reverse-engineered, not official
  const int Waking = 7, On = 11; static readonly int[] All = { 3, 5, Waking, 10, On }; // off, off with music, lit up but locked, off with a watch on, in use
  class Dev { public double Rssi; public int Says; public DateTime At, Since; public int[] Maybe; public bool Rested; }
  static readonly object gate = new object(); static readonly Dictionary<ulong, Dev> near = new Dictionary<ulong, Dev>();
  static double air; static DateTime airAt, picked;

  // Is it with you? You wear the AirPods, so what you hold is about as strong as they are: at the desk, or two floors up.
  // Weaker, it is further from you; much stronger, it is by the PC and you are not. Every PC hears signals at its own strength.
  static bool WithYou(double phone) { return (DateTime.Now - airAt).TotalSeconds < 60 ? phone >= air - 12 && phone <= air + (air > -45 ? 60 : 35) : phone >= -50; }
  static double Blend(double old, int rssi) { return old * 0.7 + rssi * 0.3; }

  public static void Air(int rssi) {
    if (rssi == -127) return; // Windows repeating an old packet
    lock (gate) { air = (DateTime.Now - airAt).TotalSeconds < 60 ? Blend(air, rssi) : rssi; airAt = DateTime.Now; }
  }
  // What it says: the first half of the byte is 7 while an iPhone is unlocked, and 3 while it is locked. The second half is what
  // the screen is doing, hidden behind a number that changes with the address: only the difference from before can be read.
  public static void Hear(ulong id, int rssi, int says) {
    if (rssi == -127) return;
    lock (gate) {
      var now = DateTime.Now; foreach (var k in near.Where(x => (now - x.Value.At).TotalSeconds > 60).Select(x => x.Key).ToList()) near.Remove(k);
      Dev d; if (!near.TryGetValue(id, out d)) near[id] = d = new Dev { Rssi = rssi, Says = says, Since = now, Maybe = All };
      d.Rssi = Blend(d.Rssi, rssi); d.At = now; if (says == d.Says) return;
      double t = (now - d.Since).TotalSeconds; bool woke = t >= 3 && d.Says >> 4 == Locked && says >> 4 == Open; // really locked before: sometimes the signal flickers
      int hop = (d.Says ^ says) & 15; if (hop != 0) {
        var from = d.Maybe.Where(x => (x != Waking || t < 10 || d.Maybe.Length == 1) && All.Contains(x ^ hop)).ToArray(); // a screen rarely stays lit and locked for long
        if (from.Length > 0 && from.All(x => x == On)) d.Rested = false; else if (t >= 3) d.Rested = true;
        woke |= d.Rested && from.Length > 0 && from.All(x => x != On && (x ^ hop) == On); // certain, or nothing
        d.Maybe = from.Length == 0 ? All : from.Select(x => x ^ hop).ToArray();
      }
      if (woke) { d.Rested = false; if (WithYou(d.Rssi)) picked = now; }
      d.Says = says; d.Since = now;
    }
  }
  // True once for every time you pick it up.
  public static bool Picked() { lock (gate) { bool p = Waiting; picked = DateTime.MinValue; return p; } }
  public static bool Waiting { get { lock (gate) return (DateTime.Now - picked).TotalSeconds < 5; } }
}
