// Copyright 2026 ryannen. SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Collections.Generic;
using System.Diagnostics.Eventing.Reader;
using System.Linq;
using System.Runtime.InteropServices;
using Windows.Devices.Radios;

// Whether this PC's Bluetooth works, whatever bus its adapter is on: USB, PCI or built into the board.
static class Health {
  [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode)] static extern int CM_Get_Device_ID_List_SizeW(out uint length, string filter, uint flags);
  [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode)] static extern int CM_Get_Device_ID_ListW(string filter, [Out] char[] ids, uint length, uint flags);
  [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode)] static extern int CM_Locate_DevNodeW(out uint node, string id, uint flags);
  [DllImport("cfgmgr32.dll")] static extern int CM_Get_DevNode_Status(out uint status, out uint problem, uint node, uint flags);
  public const string BtClass = "{e0cbf06c-cd8b-4647-bb8a-263b43f0f974}";

  // The Bluetooth adapters in this PC now. What Windows builds on top of them (BTH…, SWD…) doesn't count.
  public static List<string> Adapters() {
    uint n; const uint present = 0x100, byClass = 0x200; if (CM_Get_Device_ID_List_SizeW(out n, BtClass, byClass | present) != 0 || n < 2) return new List<string>();
    var c = new char[n]; if (CM_Get_Device_ID_ListW(BtClass, c, n, byClass | present) != 0) return new List<string>();
    return new string(c).Split('\0').Where(id => id != "" && !id.StartsWith("BTH", StringComparison.OrdinalIgnoreCase) && !id.StartsWith("SWD", StringComparison.OrdinalIgnoreCase)).ToList();
  }
  static uint Problem(string id) { uint node, status, problem; return CM_Locate_DevNodeW(out node, id, 0) == 0 && CM_Get_DevNode_Status(out status, out problem, node, 0) == 0 ? problem : 0; }

  static bool Off() { return Bt.W(Radio.GetRadiosAsync()).Any(r => r.Kind == RadioKind.Bluetooth && r.State != RadioState.On); }
  // You asked to connect: if Bluetooth is off, turns it on. True once it is on.
  public static bool TurnOn() {
    try {
      if (!Off()) return true;
      foreach (var r in Bt.W(Radio.GetRadiosAsync())) if (r.Kind == RadioKind.Bluetooth) Bt.W(r.SetStateAsync(RadioState.On));
      for (int i = 0; i < 20; i++) { if (!Off()) return true; System.Threading.Thread.Sleep(250); }
      return false;
    } catch (Exception x) { Diary.Error("radio", x); return true; } // can't tell: try anyway
  }
  // What Windows wrote about Bluetooth in its own log, in the last minute. 16: a device refused this PC. 17: the adapter failed.
  static bool Logged(int id) {
    using (var r = new EventLogReader(new EventLogQuery("System", PathType.LogName, "*[System[Provider[@Name='BTHUSB'] and (EventID=" + id + ") and TimeCreated[timediff(@SystemTime) <= 60000]]]"))) using (var e = r.ReadEvent()) return e != null;
  }
  // Why it couldn't connect: "off", "none" (no adapter), "stuck" (Windows can't start it), "pair" (the AirPods refused this PC) or "far" (Bluetooth works).
  public static string Why() {
    try { if (Off()) return "off"; } catch { }
    try { var a = Adapters(); return a.Count == 0 ? "none" : a.All(id => Problem(id) != 0) || Logged(17) ? "stuck" : Logged(16) ? "pair" : "far"; } catch { return "far"; }
  }
}
