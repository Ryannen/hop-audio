// Copyright 2026 ryannen. SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;

// How well Hop connects, written down on this PC only: times, results and kinds of error.
// No names, no addresses, nothing about what you listen to. It leaves the PC only inside a report you choose to send.
static class Diary {
  const int Promise = 5; // seconds to connect, 99 times out of 100
  static readonly string path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Hop", "diary.txt");
  static readonly object gate = new object(); static readonly Dictionary<string, DateTime> said = new Dictionary<string, DateTime>();
  public static bool On; // off in the development modes

  public static void Write(string what) {
    if (!On) return;
    try {
      lock (gate) {
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        if (File.Exists(path) && new FileInfo(path).Length > 100000) { var l = File.ReadAllLines(path); File.WriteAllLines(path, l.Skip(l.Length / 2)); }
        File.AppendAllText(path, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss ", CultureInfo.InvariantCulture) + what + "\r\n");
      }
    } catch { } // a full disk must not stop Hop
  }
  public static void Connected(string how, DateTime since) { Write(string.Format(CultureInfo.InvariantCulture, "connect ok {0:F1} {1} x{2}", (DateTime.Now - since).TotalSeconds, how, Link.Asked)); }
  public static void Failed(string how, string why) { Write("connect fail " + how + " " + why); }
  // The kind of error only, never its message, which may contain names. The same one at most once an hour.
  public static void Error(string where, Exception x) {
    while (x.InnerException != null) x = x.InnerException;
    string what = "error " + where + " " + x.GetType().Name + " 0x" + x.HResult.ToString("X8");
    lock (gate) { DateTime t; if (said.TryGetValue(what, out t) && (DateTime.Now - t).TotalHours < 1) return; said[what] = DateTime.Now; }
    Write(what);
  }

  // The last thirty days, in a few lines.
  public static string Summary() {
    string[] all; try { lock (gate) all = File.Exists(path) ? File.ReadAllLines(path) : new string[0]; } catch { return "-"; }
    string from = DateTime.Now.AddDays(-30).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    var rows = all.Where(l => l.Length > 20 && string.CompareOrdinal(l, from) >= 0).Select(l => l.Substring(20)).ToArray();
    var times = rows.Where(r => r.StartsWith("connect ok ")).Select(r => { double d; return double.TryParse(r.Split(' ')[2], NumberStyles.Float, CultureInfo.InvariantCulture, out d) ? d : -1; }).Where(d => d >= 0).OrderBy(d => d).ToArray();
    var fails = rows.Where(r => r.StartsWith("connect fail ")).ToArray(); int n = times.Length + fails.Length;
    string s = n == 0 ? "none yet" : string.Format(CultureInfo.InvariantCulture, "{0} of {1}, {2:F0}% within {3} s", times.Length, n, 100.0 * times.Count(t => t <= Promise) / n, Promise);
    if (times.Length > 0) s += string.Format(CultureInfo.InvariantCulture, ", usually {0:F1} s, at most {1:F1} s", times[times.Length / 2], times.Last());
    foreach (var g in fails.Concat(rows.Where(r => r.StartsWith("error "))).GroupBy(r => r).OrderByDescending(g => g.Count()).Take(6)) s += "\n  " + g.Count() + "x " + g.Key;
    return s;
  }
}
