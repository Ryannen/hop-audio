// Copyright 2026 ryannen. SPDX-License-Identifier: GPL-3.0-only
using System;
using System.IO;

// The headphone test: a warm chord on the right, its answer on the left, then both around you. Made on the spot, no recordings.
static class Chime {
  const int Rate = 48000; public const double Left = 1.7, Both = 3.4, Length = 7; // seconds at which each part starts; the right one is first
  static float[] near, far; // left and right ear

  // A note heard from a direction: -1 left, 0 ahead, 1 right; it can move to another one while it sounds.
  // As with a real sound, the farther ear hears it a little later, softer and duller.
  static void Note(double at, double hz, double gain, double decay, double from, double to, bool bass) {
    int start = (int)(at * Rate), n = (int)(Math.Min(decay * 5, Length - at) * Rate); double dull = 0;
    for (int i = 0; i < n; i++) {
      double t = (double)i / Rate, attack = Math.Min(1, t / (bass ? 0.03 : 0.006)), env = attack * attack * (3 - 2 * attack) * Math.Exp(-t / decay), w = 2 * Math.PI * hz * t;
      double s = bass ? Math.Sin(w) + 0.45 * Math.Sin(2 * w) * Math.Exp(-t / 0.5) + 0.18 * Math.Sin(3 * w) * Math.Exp(-t / 0.25)
        : Math.Sin(w) + 0.5 * Math.Sin(w * 1.0025 + 0.4) + 0.28 * Math.Sin(2 * w) * Math.Exp(-t / 0.5) + 0.10 * Math.Sin(3 * w) * Math.Exp(-t / 0.25) + 0.05 * Math.Sin(5 * w) * Math.Exp(-t / 0.08);
      s *= env * gain;
      double side = from + (to - from) * Math.Min(1, t / 1.6), away = Math.Abs(side); int late = (int)(0.00066 * away * Rate);
      dull += (s - dull) * 0.12; // what goes around the head loses its highs
      double soft = s * (1 - away) + dull * away * 0.15;
      Add(side > 0 ? far : near, start + i, s); Add(side > 0 ? near : far, start + i + late, soft);
    }
  }
  static void Add(float[] ear, int i, double v) { if (i < ear.Length) ear[i] += (float)v; }

  // A small room, different in each ear.
  static void Room(float[] ear, int[] delays) {
    var wet = new float[ear.Length];
    foreach (int d in delays) { var line = new float[d]; double low = 0; int p = 0; for (int i = 0; i < ear.Length; i++) { double y = line[p]; low += (y - low) * 0.35; line[p] = (float)(ear[i] + low * 0.74); wet[i] += (float)y; if (++p == d) p = 0; } }
    for (int i = 0; i < ear.Length; i++) ear[i] += wet[i] * 0.055f;
  }

  public static Stream Wave() {
    near = new float[(int)(Length * Rate)]; far = new float[near.Length];
    Action<double, double, double[], double> chord = (at, bassHz, notes, side) => {
      Note(at, bassHz, 0.62, 0.75, side, side, true);
      for (int i = 0; i < notes.Length; i++) Note(at + i * 0.11, notes[i], 0.26 - i * 0.02, 0.55, side, side, false);
    };
    chord(0.05, 73.42, new[] { 293.66, 369.99, 440.0, 587.33 }, 1);          // D, right
    chord(Left + 0.05, 61.74, new[] { 246.94, 293.66, 369.99, 493.88 }, -1); // B minor, left
    Note(Both, 49.0, 0.6, 1.3, 0, 0, true); Note(Both, 98.0, 0.22, 1.1, 0, 0, true); // G, all around
    double[] last = { 196.0, 293.66, 369.99, 493.88, 587.33, 739.99 };
    for (int i = 0; i < last.Length; i++) { double s = i % 2 == 0 ? 1 : -1; Note(Both + i * 0.13, last[i], 0.2 - i * 0.012, 1.1, s, -s, false); } // each one crosses in front of you
    Room(near, new[] { 1687, 2089, 2531, 3037 }); Room(far, new[] { 1753, 2153, 2609, 3109 });

    double top = 0; for (int i = 0; i < near.Length; i++) top = Math.Max(top, Math.Max(Math.Abs(near[i]), Math.Abs(far[i])));
    var m = new MemoryStream(); var b = new BinaryWriter(m); int bytes = near.Length * 4;
    b.Write(new[] { 'R', 'I', 'F', 'F' }); b.Write(36 + bytes); b.Write("WAVEfmt ".ToCharArray()); b.Write(16); b.Write((short)1); b.Write((short)2); b.Write(Rate); b.Write(Rate * 4); b.Write((short)4); b.Write((short)16); b.Write("data".ToCharArray()); b.Write(bytes);
    for (int i = 0; i < near.Length; i++) { double fade = Math.Min(1, (near.Length - i) / (0.6 * Rate)), k = 0.45 / top * fade * 32767; b.Write((short)(near[i] * k)); b.Write((short)(far[i] * k)); }
    near = far = null; m.Position = 0; return m;
  }
}
