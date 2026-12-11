// Copyright 2026 ryannen. All rights reserved except as granted by the PolyForm Strict License 1.0.0: see LICENSE.md.
using System;
using System.Runtime.InteropServices;
using System.Threading;

[ComImport, Guid("1CB9AD4C-DBFA-4C32-B178-C2F568A703B2"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IClient {
  [PreserveSig] int Initialize(int mode, int flags, long buffer, long period, IntPtr format, IntPtr session);
  [PreserveSig] int GetBufferSize(out int n); void a();
  [PreserveSig] int GetCurrentPadding(out int n); void b();
  [PreserveSig] int GetMixFormat(out IntPtr format); void c();
  [PreserveSig] int Start(); [PreserveSig] int Stop();
}

// When you choose Calls, opens the AirPods microphone for a moment so Bluetooth is already in call mode if a call starts now.
// Then it lets go: sound goes back to high quality until an app really uses the microphone.
// The audio is never read, recorded or sent.
static class MicLink {
  static volatile bool want, live; static Thread thread; static DateTime until;
  public static bool Live { get { return live; } }
  public static bool Waiting { get { return want && !live; } }
  public static void Set(bool on) {
    until = DateTime.Now.AddSeconds(20); want = on; if (!on || thread != null && thread.IsAlive) return;
    thread = new Thread(Run) { IsBackground = true }; thread.SetApartmentState(ApartmentState.MTA); thread.Start();
  }
  static void Run() {
    while (want) {
      IClient c = null;
      try {
        var s = Audio.Read(); if (!s.Connected) { want = false; return; }
        c = s.MicOn ? Open(s.Mic.Id) : null; int n;
        if (c != null) { live = true; while (want && DateTime.Now < until && c.GetCurrentPadding(out n) == 0) Thread.Sleep(150); }
      } catch { } finally { live = false; if (c != null) { c.Stop(); Marshal.FinalReleaseComObject(c); } }
      if (DateTime.Now >= until) want = false;
      if (want) Thread.Sleep(400);
    }
  }
  public static IClient Open(string id) {
    var c = Audio.Client(id); if (c == null) return null;
    IntPtr f; if (c.GetMixFormat(out f) != 0) return null;
    int hr = c.Initialize(0, 0, 2000000, 0, f, IntPtr.Zero); Marshal.FreeCoTaskMem(f); // 200 ms buffer
    return hr == 0 && c.Start() == 0 ? c : null;
  }
}
