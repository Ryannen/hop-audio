// Copyright 2026 ryannen. SPDX-License-Identifier: GPL-3.0-only
using System;
using System.IO;

// The headphone test: a warm chord on the right, its answer on the left, then a climb from ear to ear and one big hit. Made on the spot, no recordings.
static class Chime {
  const int Rate = 48000; public const double Left = 1.4, Both = 2.8, Length = 7, Lead = 0.6; // seconds at which each part starts; the right one is first. Lead: silence while the headphones finish waking up (see App.Warm)
  static float[] near, far; // left and right ear

  static double Smooth(double x) { x = Math.Max(0, Math.Min(1, x)); return x * x * (3 - 2 * x); }
  // A note heard from a direction: -1 left, 0 ahead, 1 right. The farther ear hears it a little later, softer and duller, as with a real sound.
  static void Note(double at, double hz, double gain, double decay, double side, bool bass) {
    int start = (int)(at * Rate), n = (int)(Math.Min(decay * 6, Length - at) * Rate); double lowL = 0, lowR = 0, pan = Math.Abs(side);
    Func<double, double> sound = t => {
      if (t <= 0) return 0; double w = 2 * Math.PI * hz * t, env = Smooth(t / (bass ? 0.025 : 0.012)) * Math.Exp(-t / decay);
      return env * (bass ? Math.Sin(w) + 0.4 * Math.Sin(2 * w) * Math.Exp(-t / 0.4) + 0.12 * Math.Sin(3 * w) * Math.Exp(-t / 0.2) : Math.Sin(w) + 0.32 * Math.Sin(2 * w) * Math.Exp(-t / 0.35) + 0.07 * Math.Sin(3 * w) * Math.Exp(-t / 0.15));
    };
    for (int i = 0; i < n; i++) {
      double t = (double)i / Rate, l = sound(t - Math.Max(0, side) * 0.00066), r = sound(t - Math.Max(0, -side) * 0.00066); lowL += (l - lowL) * 0.1; lowR += (r - lowR) * 0.1;
      Add(near, start + i, gain * (side > 0 ? l * (1 - pan) + lowL * pan * 0.15 : l)); Add(far, start + i, gain * (side < 0 ? r * (1 - pan) + lowR * pan * 0.15 : r));
    }
  }
  // A drum you feel more than hear: a low note that falls quickly.
  static void Kick(double at, double gain, double decay) {
    int start = (int)(at * Rate), n = (int)(Math.Min(decay * 6, Length - at) * Rate); double phase = 0;
    for (int i = 0; i < n; i++) { double t = (double)i / Rate; phase += 2 * Math.PI * (46 + 95 * Math.Exp(-t / 0.035)) / Rate; double v = Math.Tanh(1.6 * Math.Sin(phase)) * Smooth(t / 0.003) * Math.Exp(-t / decay) * gain; Add(near, start + i, v); Add(far, start + i, v); }
  }
  static void Add(float[] ear, int i, double v) { if (i < ear.Length) ear[i] += (float)v; }

  // A small room, different in each ear.
  static void Room(float[] ear, int[] delays) {
    var wet = new float[ear.Length];
    foreach (int d in delays) { var line = new float[d]; double low = 0; int p = 0; for (int i = 0; i < ear.Length; i++) { double y = line[p]; low += (y - low) * 0.35; line[p] = (float)(ear[i] + low * 0.74); wet[i] += (float)y; if (++p == d) p = 0; } }
    for (int i = 0; i < ear.Length; i++) ear[i] += wet[i] * 0.055f;
  }

  // Made once, ahead of time: it takes a moment.
  static byte[] ready; static readonly object gate = new object();
  public static Stream Wave() { lock (gate) { if (ready == null) ready = Make(); return new MemoryStream(ready); } }
  static byte[] Make() {
    near = new float[(int)(Length * Rate)]; far = new float[near.Length];
    Action<double, double, double[], double> chord = (at, bassHz, notes, side) => {
      Note(at, bassHz, 0.6, 0.6, side, true); Note(at, bassHz, 0.12, 0.6, 0, true);
      for (int i = 0; i < notes.Length; i++) Note(at + i * 0.09, notes[i], 0.26 - i * 0.02, 0.5, side, false);
    };
    chord(0.05, 73.42, new[] { 293.66, 369.99, 440.0, 587.33 }, 1);          // D, right
    chord(Left + 0.05, 61.74, new[] { 246.94, 293.66, 369.99, 493.88 }, -1); // B minor, left
    for (int i = 0; i < 4; i++) Kick(0.05 + i * 0.7, 0.34 + i * 0.05, 0.16); // a soft beat underneath, from the start
    double[] climb = { 196.0, 246.94, 293.66, 329.63, 369.99, 440.0, 493.88, 554.37 }; // up, from ear to ear, faster and faster
    double at0 = Both; for (int i = 0; i < climb.Length; i++) { Note(at0, climb[i], 0.17 + i * 0.012, 0.32, i % 2 == 0 ? 1 : -1, false); if (i % 2 == 0) Kick(at0, 0.4 + i * 0.05, 0.1); at0 += 0.17 - i * 0.009; }
    Kick(at0, 1.0, 0.34); Note(at0, 36.71, 0.55, 1.3, 0, true); Note(at0, 73.42, 0.5, 1.2, 0, true); // the hit
    double[] big = { 146.83, 220.0, 293.66, 369.99, 440.0, 587.33 }; for (int i = 0; i < big.Length; i++) Note(at0 + i * 0.012, big[i], 0.22 - i * 0.018, 1.25, (i % 2 == 0 ? 1 : -1) * (i == 0 ? 0 : 0.75), false);
    Room(near, new[] { 1687, 2089, 2531, 3037 }); Room(far, new[] { 1753, 2153, 2609, 3109 });

    double top = 0; for (int i = 0; i < near.Length; i++) top = Math.Max(top, Math.Max(Math.Abs(near[i]), Math.Abs(far[i])));
    var m = new MemoryStream(); var b = new BinaryWriter(m); int bytes = (near.Length + (int)(Lead * Rate)) * 4;
    b.Write(new[] { 'R', 'I', 'F', 'F' }); b.Write(36 + bytes); b.Write("WAVEfmt ".ToCharArray()); b.Write(16); b.Write((short)1); b.Write((short)2); b.Write(Rate); b.Write(Rate * 4); b.Write((short)4); b.Write((short)16); b.Write("data".ToCharArray()); b.Write(bytes); m.SetLength(44 + (int)(Lead * Rate) * 4); m.Position = m.Length;
    for (int i = 0; i < near.Length; i++) { double fade = Math.Min(1, (near.Length - i) / (0.6 * Rate)), k = fade * 0.75 * 32767; b.Write((short)(Math.Tanh(1.8 * near[i] / top) / Math.Tanh(1.8) * k)); b.Write((short)(Math.Tanh(1.8 * far[i] / top) / Math.Tanh(1.8) * k)); }
    near = far = null; return m.ToArray();
  }
}
