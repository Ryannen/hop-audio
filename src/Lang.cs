// Copyright 2026 ryannen. All rights reserved except as granted by the PolyForm Strict License 1.0.0: see LICENSE.md.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;

// Texts. Each file in src/lang is one language: to add one, copy en.txt, translate it, and rebuild.
static class L {
  static Dictionary<string, string> texts = new Dictionary<string, string>(); static readonly Dictionary<string, string> english = Load("en");
  public static string Code = "en";
  // English first, then the others.
  public static string[] Codes { get { return Assembly.GetExecutingAssembly().GetManifestResourceNames().Where(n => n.StartsWith("lang.")).Select(n => n.Substring(5)).OrderBy(c => c == "en" ? "" : c).ToArray(); } }

  static Dictionary<string, string> Load(string code) {
    var d = new Dictionary<string, string>();
    using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("lang." + code)) {
      if (s == null) return d;
      using (var r = new StreamReader(s)) for (string line; (line = r.ReadLine()) != null; ) { int i = line.IndexOf('='); if (i > 0) d[line.Substring(0, i)] = line.Substring(i + 1); }
    }
    return d;
  }
  public static string NameOf(string code) { string n; return Load(code).TryGetValue("name", out n) ? n : code; }
  public static void Set(string code) { var d = Load(code); if (d.Count == 0) { code = "en"; d = english; } texts = d; Code = code; }
  public static string T(string key) { string v; return texts.TryGetValue(key, out v) || english.TryGetValue(key, out v) ? v : key; }
  public static string F(string key, params object[] args) { return string.Format(T(key), args); }
}
