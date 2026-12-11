// Copyright 2026 ryannen. SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Linq;
using System.Threading;
using Windows.Devices.Bluetooth;
using Windows.Devices.Bluetooth.Advertisement;
using Windows.Devices.Enumeration;
using Windows.Media.Control;
using Windows.Storage.Streams;

class Batt { public int L = -1, R = -1, C = -1, Use = -1; public bool LC, RC, CC; public int Lid = -1; } // Lid: 1 open, 0 closed

static class Bt {
  public static T W<T>(Windows.Foundation.IAsyncOperation<T> op) { while (op.Status == Windows.Foundation.AsyncStatus.Started) Thread.Sleep(50); return op.GetResults(); }

  // The broadcast carries the Bluetooth product id, low byte first. Windows lists it for every paired Apple (VID 004C) device.
  static string[] paired; static DateTime pairedAt;
  static bool Mine(byte[] b) {
    if (paired == null || (DateTime.Now - pairedAt).TotalMinutes > 1) {
      using (var k = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Enum\BTHENUM"))
        paired = k == null ? new string[0] : k.GetSubKeyNames().Where(n => n.IndexOf("VID&0001004C_PID&", StringComparison.OrdinalIgnoreCase) >= 0 || n.IndexOf("VID&000205AC_PID&", StringComparison.OrdinalIgnoreCase) >= 0).Select(n => n.Substring(n.Length - 4).ToUpperInvariant()).Distinct().ToArray();
      pairedAt = DateTime.Now;
    }
    return paired.Contains(b[4].ToString("X2") + b[3].ToString("X2"));
  }

  // Apple's proximity broadcast, if it comes from a model paired with this PC.
  public static byte[] Packet(BluetoothLEAdvertisementReceivedEventArgs e) {
    foreach (var m in e.Advertisement.ManufacturerData) {
      if (m.CompanyId != 0x4C) continue;
      var b = new byte[m.Data.Length]; DataReader.FromBuffer(m.Data).ReadBytes(b);
      for (int i = 0; i + 1 < b.Length; i += 2 + b[i + 1]) if (b[i] == 0x10 && b[i + 1] >= 1 && i + 2 < b.Length) Phone.Hear(e.BluetoothAddress, e.RawSignalStrengthInDBm, b[i + 2] >> 4); // an iPhone, or another Apple device
      if (b.Length == 27 && b[0] == 7 && b[1] == 0x19 && b[2] == 1 && Mine(b)) { Phone.Air(e.RawSignalStrengthInDBm); if (e.RawSignalStrengthInDBm > -78) Tell(b); return b; }
    }
    return null;
  }
  // The battery, at every broadcast: whoever is listening, the window knows at once.
  public static event Action<Batt> Level; 
  static void Tell(byte[] b) { var h = Level; if (h != null) h(Parse(b)); }

  // Reads the battery from Apple's public proximity broadcast.
  // Only the models paired with this PC count, so other people's are ignored; the strongest signal wins.
  public static Batt Scan(int ms, bool stopAtFirst = false) {
    byte[] best = null; int bestRssi = -80; object gate = new object();
    var w = new BluetoothLEAdvertisementWatcher(); w.ScanningMode = BluetoothLEScanningMode.Passive;
    w.Received += (s, e) => {
      var b = Packet(e); if (b == null) return;
      lock (gate) { if (e.RawSignalStrengthInDBm >= bestRssi) { bestRssi = e.RawSignalStrengthInDBm; best = b; } }
    };
    w.Start();
    for (int t = 0; t < ms; t += 100) { Thread.Sleep(100); if (stopAtFirst) lock (gate) { if (best != null) break; } }
    w.Stop();
    lock (gate) { return best == null ? null : Parse(best); }
  }
  // What the AirPods are doing: 0 disconnected, 4 idle, 5 music, 6 call, 7 ringing; -1 not nearby. Reverse-engineered, not official.
  // Listens continuously while the AirPods are away, so the handoff can react at once.
  static BluetoothLEAdvertisementWatcher ear; static DateTime listened; static volatile int use = -1; static long seen;
  public static int Near() { return (DateTime.UtcNow.Ticks - Interlocked.Read(ref seen)) < TimeSpan.FromSeconds(4).Ticks ? use : -1; }
  public static void Listen(bool on) {
    if (on == (ear != null)) { if (!on || ear.Status == BluetoothLEAdvertisementWatcherStatus.Started) return; }
    if (on && (DateTime.Now - listened).TotalSeconds < 3) return; // Bluetooth off or missing: no hurry
    if (ear != null) { try { ear.Stop(); } catch { } ear = null; }
    Interlocked.Exchange(ref seen, 0); if (!on) return; listened = DateTime.Now;
    ear = new BluetoothLEAdvertisementWatcher(); ear.ScanningMode = BluetoothLEScanningMode.Passive;
    ear.Received += (s, e) => {
      if (e.RawSignalStrengthInDBm < -78) return;
      var b = Packet(e); if (b != null) { use = b[10]; Interlocked.Exchange(ref seen, DateTime.UtcNow.Ticks); }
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
      LC = (ch & (flip ? 2 : 1)) != 0, RC = (ch & (flip ? 1 : 2)) != 0, CC = (ch & 4) != 0, Lid = (b[7] & 15) > 10 ? -1 : (b[8] & 8) == 0 ? 1 : 0
    };
  }

  // Pairing. It keeps looking for headphones made by Apple that are ready to pair, and takes them the moment they show up.
  // Only headphones put in pairing mode on purpose can be found this way, so a neighbour's AirPods are never taken by mistake.
  static readonly string[] Names = { "airpods", "beats" };
  const string Kind = "System.Devices.Aep.Bluetooth.Cod.Major"; // 4: headphones and speakers
  static bool Apple(DeviceInformation d) {
    if (Names.Any(n => d.Name.IndexOf(n, StringComparison.OrdinalIgnoreCase) >= 0)) return true;
    object kind; int k; if (!d.Properties.TryGetValue(Kind, out kind) || kind == null || !int.TryParse(kind.ToString(), out k) || k != 4) return false;
    return d.Name != "" && (DateTime.UtcNow.Ticks - Interlocked.Read(ref appleNear)) < TimeSpan.FromSeconds(10).Ticks; // renamed by its owner, but Apple headphones are right here
  }
  static long appleNear; static int hunting;
  // Calls back "pairing", "paired" or "retry"; stops when told to.
  public static void Hunt(Func<bool> wanted, Action<string> say) {
    if (Interlocked.Exchange(ref hunting, 1) == 1) return;
    BluetoothLEAdvertisementWatcher le = null;
    try {
      try {
        le = new BluetoothLEAdvertisementWatcher(); le.ScanningMode = BluetoothLEScanningMode.Passive;
        le.Received += (s, e) => { if (e.RawSignalStrengthInDBm > -65 && e.Advertisement.ManufacturerData.Any(m => { if (m.CompanyId != 0x4C || m.Data.Length < 20) return false; var b = new byte[1]; DataReader.FromBuffer(m.Data).ReadBytes(b); return b[0] == 7; })) Interlocked.Exchange(ref appleNear, DateTime.UtcNow.Ticks); };
        le.Start();
      } catch { } // no Bluetooth LE: names alone will do
      while (wanted()) {
        var found = new System.Collections.Concurrent.ConcurrentDictionary<string, DeviceInformation>(); var ended = new ManualResetEvent(false);
        var w = DeviceInformation.CreateWatcher(BluetoothDevice.GetDeviceSelectorFromPairingState(false), new[] { Kind });
        w.Added += (s, d) => found[d.Id] = d; w.Updated += (s, u) => { DeviceInformation d; if (found.TryGetValue(u.Id, out d)) d.Update(u); }; w.Removed += (s, u) => { DeviceInformation d; found.TryRemove(u.Id, out d); }; w.EnumerationCompleted += (s, o) => ended.Set(); w.Stopped += (s, o) => ended.Set();
        w.Start(); var since = DateTime.Now; bool done = false;
        while (wanted() && !done && (DateTime.Now - since).TotalSeconds < 45) {
          Thread.Sleep(300);
          foreach (var d in found.Values.Where(Apple).ToList()) {
            DeviceInformation gone; found.TryRemove(d.Id, out gone); say("pairing");
            try {
              var c = d.Pairing.Custom; c.PairingRequested += (s, e) => e.Accept(); var st = W(c.PairAsync(DevicePairingKinds.ConfirmOnly)).Status;
              if (st == DevicePairingResultStatus.Paired || st == DevicePairingResultStatus.AlreadyPaired) { say("paired"); done = true; break; }
            } catch (Exception x) { Diary.Error("pair", x); }
            say("retry");
          }
        }
        try { w.Stop(); ended.WaitOne(2000); } catch { }
        if (done) return;
      }
    } finally { if (le != null) try { le.Stop(); } catch { } Interlocked.Exchange(ref hunting, 0); }
  }
}
