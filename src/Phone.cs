// Copyright 2026 ryannen. SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Collections.Generic;
using System.Linq;

// Have you just picked up your iPhone? Over Bluetooth every iPhone and iPad says whether it is locked or in use. Its address
// says nothing about whose it is, so only the ones near you count. Nothing is sent, and no address is ever written down.
static class Phone {
  const int Locked = 3, Open = 7; // reverse-engineered, not official. A watch says 2
  class Dev { public double Rssi; public int State; public DateTime At, Since; }
  static readonly object gate = new object(); static readonly Dictionary<ulong, Dev> near = new Dictionary<ulong, Dev>();
  static double air; static DateTime airAt, picked;

  // How close counts as near you: compared with the AirPods, because every PC hears signals at its own strength.
  static double Reach { get { return (DateTime.Now - airAt).TotalSeconds < 60 ? Math.Max(-65, Math.Min(-35, air - 20)) : -55; } }
  static double Blend(double old, int rssi) { return old * 0.7 + rssi * 0.3; }

  public static void Air(int rssi) {
    if (rssi == -127) return; // Windows repeating an old packet
    lock (gate) { air = (DateTime.Now - airAt).TotalSeconds < 60 ? Blend(air, rssi) : rssi; airAt = DateTime.Now; }
  }
  public static void Hear(ulong id, int rssi, int state) {
    if (rssi == -127) return;
    lock (gate) {
      var now = DateTime.Now; foreach (var k in near.Where(x => (now - x.Value.At).TotalSeconds > 60).Select(x => x.Key).ToList()) near.Remove(k);
      Dev d; if (!near.TryGetValue(id, out d)) near[id] = d = new Dev { Rssi = rssi, State = state, Since = now };
      d.Rssi = Blend(d.Rssi, rssi); d.At = now; if (state == d.State) return;
      if (d.State == Locked && state == Open && (now - d.Since).TotalSeconds >= 3 && d.Rssi >= Reach) picked = now; // really locked before: sometimes the signal flickers
      d.State = state; d.Since = now;
    }
  }
  // True once for every time you pick it up.
  public static bool Picked() { lock (gate) { bool p = Waiting; picked = DateTime.MinValue; return p; } }
  public static bool Waiting { get { lock (gate) return (DateTime.Now - picked).TotalSeconds < 5; } }
}
