// Copyright 2026 ryannen. All rights reserved except as granted by the PolyForm Strict License 1.0.0: see LICENSE.md.
using System;
using System.Linq;
using System.Threading;
using Windows.Devices.Bluetooth;
using Windows.Devices.Bluetooth.Advertisement;
using Windows.Devices.Enumeration;
using Windows.Media.Control;
using Windows.Storage.Streams;

class Batt { public int L = -1, R = -1, C = -1, Use = -1; public bool LC, RC, CC; }

static class Bt {
  static T W<T>(Windows.Foundation.IAsyncOperation<T> op) { while (op.Status == Windows.Foundation.AsyncStatus.Started) Thread.Sleep(50); return op.GetResults(); }

  // The broadcast carries the Bluetooth product id, low byte first. Windows lists it for every paired Apple (VID 004C) device.
  static string[] paired; static DateTime pairedAt;
  static bool Mine(byte[] b) {
    if (paired == null || (DateTime.Now - pairedAt).TotalMinutes > 1) {
      using (var k = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Enum\BTHENUM"))
        paired = k == null ? new string[0] : k.GetSubKeyNames().Where(n => n.IndexOf("VID&0001004C_PID&", StringComparison.OrdinalIgnoreCase) >= 0).Select(n => n.Substring(n.Length - 4).ToUpperInvariant()).Distinct().ToArray();
      pairedAt = DateTime.Now;
    }
    return paired.Contains(b[4].ToString("X2") + b[3].ToString("X2"));
  }

  // Reads the battery from Apple's public proximity broadcast.
  // Only the models paired with this PC count, so other people's are ignored; the strongest signal wins.
  public static Batt Scan(int ms, bool stopAtFirst = false) {
    byte[] best = null; int bestRssi = -80; object gate = new object();
    var w = new BluetoothLEAdvertisementWatcher(); w.ScanningMode = BluetoothLEScanningMode.Passive;
    w.Received += (s, e) => {
      foreach (var m in e.Advertisement.ManufacturerData) {
        if (m.CompanyId != 0x4C || m.Data.Length != 27) continue;
        var b = new byte[27]; DataReader.FromBuffer(m.Data).ReadBytes(b);
        if (b[0] != 7 || b[1] != 0x19 || b[2] != 1 || !Mine(b)) continue;
        lock (gate) { if (e.RawSignalStrengthInDBm >= bestRssi) { bestRssi = e.RawSignalStrengthInDBm; best = b; } }
      }
    };
    w.Start();
    for (int t = 0; t < ms; t += 100) { Thread.Sleep(100); if (stopAtFirst) lock (gate) { if (best != null) break; } }
    w.Stop();
    lock (gate) { return best == null ? null : Parse(best); }
  }
  // What the AirPods are doing: 0 disconnected, 4 idle, 5 music, 6 call, 7 ringing; -1 not nearby. Reverse-engineered, not official.
  // Listens continuously while the AirPods are away, so the handoff can react at once.
  static BluetoothLEAdvertisementWatcher ear; static volatile int use = -1; static long seen;
  public static int Near() { return (DateTime.UtcNow.Ticks - Interlocked.Read(ref seen)) < TimeSpan.FromSeconds(4).Ticks ? use : -1; }
  public static void Listen(bool on) {
    if (on == (ear != null)) { if (!on || ear.Status == BluetoothLEAdvertisementWatcherStatus.Started) return; }
    if (ear != null) { try { ear.Stop(); } catch { } ear = null; }
    Interlocked.Exchange(ref seen, 0); if (!on) return;
    ear = new BluetoothLEAdvertisementWatcher(); ear.ScanningMode = BluetoothLEScanningMode.Passive;
    ear.Received += (s, e) => {
      if (e.RawSignalStrengthInDBm < -78) return;
      foreach (var m in e.Advertisement.ManufacturerData) {
        if (m.CompanyId != 0x4C || m.Data.Length != 27) continue;
        var b = new byte[27]; DataReader.FromBuffer(m.Data).ReadBytes(b);
        if (b[0] == 7 && b[1] == 0x19 && b[2] == 1 && Mine(b)) { use = b[10]; Interlocked.Exchange(ref seen, DateTime.UtcNow.Ticks); }
      }
    };
    ear.Start();
  }
  public static void PauseMedia() {
    foreach (var s in W(GlobalSystemMediaTransportControlsSessionManager.RequestAsync()).GetSessions())
      if (s.GetPlaybackInfo().PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing) W(s.TryPauseAsync());
  }
  static int Pct(int n) { return n <= 10 ? n * 10 : -1; } // 10% steps; 15 = unknown
  static Batt Parse(byte[] b) {
    bool flip = (b[5] & 0x20) == 0; int hi = b[6] >> 4, lo = b[6] & 15, ch = b[7] >> 4;
    return new Batt {
      L = Pct(flip ? hi : lo), R = Pct(flip ? lo : hi), C = Pct(b[7] & 15), Use = b[10],
      LC = (ch & (flip ? 2 : 1)) != 0, RC = (ch & (flip ? 1 : 2)) != 0, CC = (ch & 4) != 0
    };
  }

  static DeviceInformation[] Find(bool paired) {
    return W(DeviceInformation.FindAllAsync(BluetoothDevice.GetDeviceSelectorFromPairingState(paired)))
      .Where(d => d.Name.IndexOf("airpods", StringComparison.OrdinalIgnoreCase) >= 0).ToArray();
  }
  public static string Pair(Action<string> say) {
    if (Find(true).Length > 0) return L.T("already");
    for (int i = 1; i <= 5; i++) {
      say(L.T("searching"));
      var f = Find(false);
      if (f.Length > 1) return L.T("many");
      if (f.Length == 0) continue;
      say(L.T("pairing"));
      var c = f[0].Pairing.Custom; c.PairingRequested += (s, e) => e.Accept();
      var st = W(c.PairAsync(DevicePairingKinds.ConfirmOnly)).Status;
      if (st == DevicePairingResultStatus.Paired || st == DevicePairingResultStatus.AlreadyPaired) return L.T("paired");
    }
    return L.T("notFound");
  }
}
