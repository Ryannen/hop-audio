// Copyright 2026 ryannen. SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Runtime.InteropServices;

[ComImport, Guid("1CB9AD4C-DBFA-4C32-B178-C2F568A703B2"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IClient {
  [PreserveSig] int Initialize(int mode, int flags, long buffer, long period, IntPtr format, IntPtr session);
  [PreserveSig] int GetBufferSize(out int n); void a();
  [PreserveSig] int GetCurrentPadding(out int n); void b();
  [PreserveSig] int GetMixFormat(out IntPtr format); void c();
  [PreserveSig] int Start(); [PreserveSig] int Stop();
}

// Opens an audio device without playing or reading anything. Used to make the AirPods update their status (see Ear.Nudge).
static class Silence {
  public static IClient Open(string id) {
    var c = Audio.Client(id); if (c == null) return null;
    IntPtr f; if (c.GetMixFormat(out f) != 0) return null;
    int hr = c.Initialize(0, 0, 2000000, 0, f, IntPtr.Zero); Marshal.FreeCoTaskMem(f); // 200 ms buffer
    return hr == 0 && c.Start() == 0 ? c : null;
  }
}
