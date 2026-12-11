// Copyright 2026 ryannen. SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Collections.Generic;
using System.Linq;

// Have you just picked up your iPhone or iPad? Over Bluetooth each one says what its screen is doing. Its address
// says nothing about whose it is, so only the ones near you count. Nothing is sent, and no address is ever written down.
static class Phone {
  const int Dark = 3, Lit = 7; // all of this is reverse-engineered, not official
  const int Waking = 7, On = 11; static readonly int[] All = { 3, 5, Waking, 10, On }; // off, off with music, lit up but locked, left alone with a watch on, in use: touched in the last half minute
  // The best signal of the last ten seconds. Most of it fades, by forty decibels or more, so an average says little.
  class Strength {
    readonly List<KeyValuePair<DateTime, int>> heard = new List<KeyValuePair<DateTime, int>>();
    public void Add(int rssi) { var now = DateTime.Now; heard.Add(new KeyValuePair<DateTime, int>(now, rssi)); heard.RemoveAll(x => (now - x.Key).TotalSeconds > 10); }
    public int Best { get { var now = DateTime.Now; heard.RemoveAll(x => (now - x.Key).TotalSeconds > 10); return heard.Count == 0 ? -127 : heard.Max(x => x.Value); } }
  }
  class Dev { public Strength Rssi = new Strength(); public int Says; public DateTime At, Since, First; public int[] Maybe; public bool Rested; }
  static readonly object gate = new object(); static readonly Dictionary<ulong, Dev> near = new Dictionary<ulong, Dev>();
  static readonly Strength air = new Strength(); static DateTime picked, left;

  // Is it with you? You wear the AirPods, so what you hold is about as strong as they are: at the desk, or two floors up.
  // Weaker, it is further from you; much stronger, it is by the PC and you are not. Every PC hears signals at its own strength.
  static bool WithYou(Dev d) { int phone = d.Rssi.Best, a = air.Best; return a != -127 && phone >= a - 18 && phone <= a + (a > -45 ? 60 : 35); } // AirPods not heard for ten seconds: they are in their case, or far away

  public static void Air(int rssi) {
    if (rssi == -127) return; // Windows repeating an old packet
    lock (gate) { air.Add(rssi); }
  }
  // What it says: the first half of the byte goes from 3 to 7 when the screen of an iPhone lights up, locked or not. The second half
  // is what you are doing with it, hidden behind a number that changes with the address: only the difference from before can be read.
  // An iPhone counts as soon as its screen lights up; an iPad, which has no first half, when you unlock it.
  public static void Hear(ulong id, int rssi, int says) {
    if (rssi == -127) return;
    lock (gate) {
      var now = DateTime.Now; foreach (var k in near.Where(x => (now - x.Value.At).TotalSeconds > 60).Select(x => x.Key).ToList()) near.Remove(k);
      Dev d; if (!near.TryGetValue(id, out d)) {
        near[id] = d = new Dev { Says = says, Since = now, First = now, Maybe = All }; d.Rssi.Add(rssi);
        if ((now - left).TotalSeconds < 10) Used(d);
      }
      d.Rssi.Add(rssi); d.At = now; if (says == d.Says) return;
      double t = (now - d.Since).TotalSeconds; bool woke = false;
      if (d.Says >> 4 == Dark && says >> 4 == Lit) { woke = d.Rested = true; d.Maybe = d.Maybe.Where(x => x != On).ToArray(); if (d.Maybe.Length == 0) d.Maybe = All.Where(x => x != On).ToArray(); } // its screen was off: it was not in use
      int hop = (d.Says ^ says) & 15; if (hop != 0) {
        var from = d.Maybe.Where(x => (x != Waking || t < 10 || d.Maybe.Length == 1) && All.Contains(x ^ hop)).ToArray(); // a screen rarely stays lit and locked for long
        if (from.Length > 0 && from.All(x => x == On)) d.Rested = false; else if (t >= 3) d.Rested = true; // it was like that for a while: sometimes the signal flickers
        woke |= d.Rested && from.Length > 0 && from.All(x => x != On && (x ^ hop) == On); // certain, or nothing
        d.Maybe = from.Length == 0 ? All : from.Select(x => x ^ hop).ToArray();
      }
      if (woke && WithYou(d)) { d.Rested = false; picked = now; var h = Heard; if (h != null) h(); }
      d.Says = says; d.Since = now;
    }
  }
  // When it takes the AirPods, an iPhone or iPad changes address. One that shows up right then, as close as they are, is in use.
  static void Used(Dev d) { if ((d.Says >> 4 == Lit || d.Says >> 4 == 0) && WithYou(d)) d.Maybe = new[] { On }; }
  public static void Left() { lock (gate) { left = DateTime.Now; foreach (var d in near.Values.Where(x => x.First == x.Since && (left - x.First).TotalSeconds < 5)) Used(d); } }
  public static event Action Heard;
  // True once for every time you pick it up.
  public static bool Picked() { lock (gate) { bool p = Waiting; picked = DateTime.MinValue; return p; } }
  public static bool Waiting { get { lock (gate) return (DateTime.Now - picked).TotalSeconds < 5; } }
}
