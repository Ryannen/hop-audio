// Copyright 2026 ryannen. SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Media;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;
using Microsoft.Win32;

[assembly: AssemblyTitle("Hop")]
[assembly: AssemblyProduct("Hop")]
[assembly: AssemblyCompany("ryannen")]
[assembly: AssemblyCopyright("Copyright 2026 ryannen")]
[assembly: AssemblyVersion("0.3.0")]

class App {
  const string RepoUrl = "https://github.com/ryannen/hop-audio", ReportUrl = RepoUrl + "/issues/new?template=problem.yml";
  static readonly Brush Grey = B("#A3A8B3"); // black, white and grey; color only for the battery and the status dot
  static Brush B(string c) { var b = (Brush)new BrushConverter().ConvertFromString(c); b.Freeze(); return b; }
  Window w; Snap snap = new Snap(); bool rendering, busy, playing; string shot; SoundPlayer player; DateTime volTouched, nearSince;
  Auto auto; System.Windows.Forms.NotifyIcon tray; volatile bool visible; bool exiting; string outSig;
  readonly List<Action> texts = new List<Action>(); Batt lastBatt;
  volatile bool switching; bool hadElse; string wantId; DateTime switchStart; int lampNow, lampGoal;
  readonly SolidColorBrush lampBrush = new SolidColorBrush(); readonly DispatcherTimer lampTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(0.45) };
  const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run", CfgKey = @"Software\Hop";
  readonly AutoResetEvent battKick = new AutoResetEvent(false), pollKick = new AutoResetEvent(false);
  [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int a, ref int v, int n);
  T G<T>(string n) where T : class { return (T)w.FindName(n); }

  [STAThread] static int Main(string[] a) {
    L.Set(System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName); // the language of Windows, or English
    if (a.Length == 2 && a[0] == "--dump") { Dump(a[1]); return 0; }
    if (a.Length == 2 && a[0] == "--driver") { DriverCheck(a[1]); return 0; }
    if (a.Length == 2 && a[0] == "--update") { UpdateCheck(a[1]); return 0; }
    if (a.Length == 2 && a[0] == "--after") { try { Process.GetProcessById(int.Parse(a[1])).WaitForExit(15000); } catch (ArgumentException) { } Thread.Sleep(1500); } // just updated: the old version goes first
    if (a.Length == 2 && a[0] == "--guard") { Route.Guard(int.Parse(a[1])); return 0; }
    string shot = a.Length == 2 && a[0] == "--shot" ? a[1] : null; bool first = true; Mutex mx = null;
    if (shot == null) mx = new Mutex(true, "Hop_single", out first);
    var showEv = new EventWaitHandle(false, EventResetMode.AutoReset, "Hop_show");
    if (!first) { showEv.Set(); return 0; } // already running: bring that window up
    var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
    app.SessionEnding += (s, e) => Route.Stop();
    if (shot == null) { Diary.On = true; Diary.Write("start " + Update.Mine); }
    AppDomain.CurrentDomain.UnhandledException += (s, e) => { var x = e.ExceptionObject as Exception; if (x != null) Diary.Error("crash", x); };
    app.DispatcherUnhandledException += (s, e) => { Diary.Error("window", e.Exception); MessageBox.Show(e.Exception.Message, "Hop"); e.Handled = true; };
    var me = new App { shot = shot }; me.Build();
    if (shot == null) Loop(() => { while (true) { showEv.WaitOne(); me.Ui(me.Open); } });
    if (!(a.Length == 1 && a[0] == "--tray")) me.Open();
    app.Run(); GC.KeepAlive(mx); return 0;
  }
  // Looks for the newest Hop on GitHub and checks the download, without installing anything.
  static void UpdateCheck(string path) {
    using (var f = new StreamWriter(path)) {
      f.WriteLine("mine={0} newer={1}", Update.Mine, (Update.Latest(Update.Mine) ?? new Update.Found()).Version); var o = Update.Latest(new Version(0, 0)); if (o == null) return;
      string file = path + ".download"; f.WriteLine("newest={0} verified={1}", o.Version, Update.Download(o, file)); o.Sha = new string('0', 64); f.WriteLine("tampered accepted={0}", Update.Download(o, file));
    }
  }
  // Looks for a Bluetooth driver and checks the download, without installing anything.
  static void DriverCheck(string path) {
    using (var f = new StreamWriter(path)) {
      var a = BtDriver.Find(); if (a == null) { f.WriteLine("no adapter"); return; } f.WriteLine("adapter={0} id={1} version={2} date={3:yyyy-MM-dd} maker={4}", a.Name, a.Id, a.Version, a.Date, a.Maker);
      bool known; var o = BtDriver.Latest(a, out known); f.WriteLine("newer={0} known={1}", o == null ? "-" : o.Version, known);
      a.Version = ""; o = BtDriver.Latest(a, out known); f.WriteLine("newest={0} {1} verified={2}", o == null ? "-" : o.Version, o == null ? "" : o.Date, o == null ? "-" : BtDriver.Download(a, o) ?? "no");
    }
  }
  // Read-only self-check, written to a file.
  static void Dump(string path) {
    var s = Audio.Read();
    using (var f = new StreamWriter(path)) {
      f.WriteLine("bluetooth={0} adapters={1}", Health.Why(), Health.Adapters().Count); f.WriteLine("connections={0}", Diary.Summary());
      foreach (var e in Audio.Endpoints().Where(x => x.State != 4)) f.WriteLine("{0} state={1} air={2} ks={3} {4}", e.Flow == 0 ? "out" : "in ", e.State, e.Air, e.Air && Audio.CanKs(e.Id), e.Name);
      f.WriteLine("connected={0} micOn={1} micDefault={2} outAir={3} vol={4} mute={5} micUsers=[{6}]", s.Connected, s.MicOn, s.MicDefault, s.OutAir, s.Vol, s.Mute, string.Join(",", s.MicUsers));
      f.WriteLine("elsewhere=[{0}]", string.Join(",", s.Elsewhere));
      f.WriteLine("outs=[{0}] past=[{1}]", string.Join(", ", s.Outs.Select(x => x.Title)), string.Join(", ", s.Past.Select(x => x.Title)));
      f.WriteLine("pcMic={0}", s.PcMic == null ? "-" : s.PcMic.Name);
      if (s.MicOn) f.WriteLine("visibility no-op hr=0x{0:X8}", Audio.Visible(s.Mic.Id, true)); // already visible: only tests permission
      Batt b = null; try { b = Bt.Scan(12000); } catch (Exception x) { f.WriteLine("scan={0}", x.GetType().Name); } // no Bluetooth LE
      f.WriteLine("peak={0:F4} recording={1} idle={2:F0}s use={3}", Audio.Peak(), Audio.Recording(), Auto.Idle(), b == null ? -1 : b.Use);
      f.WriteLine(b == null ? "battery=none" : string.Format("battery L={0} R={1} C={2} charging={3}/{4}/{5}", b.L, b.R, b.C, b.LC, b.RC, b.CC));
    }
  }

  void Build() {
    using (var st = Assembly.GetExecutingAssembly().GetManifestResourceStream("ui.xaml")) w = (Window)XamlReader.Load(st);
    if (shot != null) { w.WindowStartupLocation = WindowStartupLocation.Manual; w.Left = -6000; w.Top = 0; w.ShowActivated = false; w.ShowInTaskbar = false; }
    w.SourceInitialized += (s, e) => { // dark title bar, same black as the window
      int on = 1, black = 0x0D0B0B; var h = new WindowInteropHelper(w).Handle; DwmSetWindowAttribute(h, 20, ref on, 4); DwmSetWindowAttribute(h, 35, ref black, 4);
    };
    using (var st = Assembly.GetExecutingAssembly().GetManifestResourceStream("app.ico")) w.Icon = BitmapFrame.Create(st, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
    Collect(w); w.Language = XmlLanguage.GetLanguage(L.Code);
    G<Image>("CoinBtc").Source = Donate.Coin(false); G<Image>("CoinLn").Source = Donate.Coin(true);
    G<TextBox>("TxtBtc").Text = Donate.Bitcoin; G<TextBox>("TxtLn").Text = Donate.Lightning;
    foreach (var n in new[] { "Support", "Donate", "Pair", "Driver", "Update" }) { string k = n; G<Button>("Btn" + k + "Close").Click += (s, e) => G<Border>(k + "Panel").Visibility = Visibility.Collapsed; }
    G<Button>("BtnMore").Click += (s, e) => More();
    G<Button>("BtnCopyBtc").Click += (s, e) => Copy("BtnCopyBtc", "copy", Donate.Bitcoin);
    G<Button>("BtnCopyLn").Click += (s, e) => Copy("BtnCopyLn", "copy", Donate.Lightning);
    G<Button>("BtnDriver").Click += (s, e) => { G<Border>("SupportPanel").Visibility = Visibility.Collapsed; UpdateBluetooth(); };
    G<Button>("BtnReport").Click += (s, e) => Process.Start(ReportUrl + "&diagnostics=" + Uri.EscapeDataString(Diagnostics())); // opens the form already filled in
    G<Ellipse>("Lamp").Fill = lampBrush; lampTimer.Tick += (s, e) => LampStep();
    G<Button>("BtnConn").Click += (s, e) => { if (snap.Music == null) Panel("Pair"); else Connect(true); };
    G<Button>("BtnFix").Click += (s, e) => { Fix(); pollKick.Set(); }; G<Button>("BtnDriverGo").Click += (s, e) => driverGo(); G<Button>("BtnUpdateGo").Click += (s, e) => updateGo();
    G<Slider>("Vol").ValueChanged += (s, e) => { if (rendering) return; volTouched = DateTime.Now; if (snap.Mute) Audio.SetMute(snap.Mute = false); Audio.SetVol((float)(e.NewValue / 100)); };
    G<System.Windows.Controls.ToolTip>("AncTip").Opened += (s, e) => { foreach (var f in new[] { "FingerL", "FingerR" }) G<TranslateTransform>(f).BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(0, f == "FingerL" ? 6 : -6, TimeSpan.FromSeconds(0.5)) { AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever, EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut } }); }; // the fingers press the stem
    G<Button>("BtnAuto").Click += (s, e) => { var t = G<System.Windows.Controls.ToolTip>("AutoTip"); t.PlacementTarget = G<Button>("BtnAuto"); t.IsOpen = true; };
    w.IsVisibleChanged += (s, e) => { visible = w.IsVisible; pollKick.Set(); battKick.Set(); };
    w.Closing += (s, e) => { if (!exiting && shot == null) { e.Cancel = true; w.Hide(); } else Quit(); }; // it keeps working near the clock
    auto = new Auto();
    if (shot == null) { AtStartup(); Route.Start(); auto.Start(); Tray(); }
    Ear.Changed += () => { Ui(ShowEar); pollKick.Set(); }; ShowEar();
    Bt.Level += b => Ui(() => { battAt = DateTime.Now; if (lastBatt != null && Same(b, lastBatt)) return; lastBatt = b; ShowBatt(); });
    Loop(PollLoop); Loop(BattLoop); if (shot == null) Loop(UpdateLoop);
  }

  // Texts written as @key in ui.xaml are filled in from the current language.
  void Collect(DependencyObject o) {
    var tb = o as TextBlock; if (tb != null) Bind(tb.Text, v => tb.Text = v);
    var cc = o as ContentControl; if (cc != null) Bind(cc.Content as string, v => cc.Content = v);
    var fe = o as FrameworkElement; if (fe != null) { Bind(fe.ToolTip as string, v => fe.ToolTip = v); var tip = fe.ToolTip as DependencyObject; if (tip != null) Collect(tip); }
    Bind(AutomationProperties.GetName(o), v => AutomationProperties.SetName(o, v));
    foreach (var c in LogicalTreeHelper.GetChildren(o).OfType<DependencyObject>().ToList()) Collect(c);
  }
  void Bind(string text, Action<string> set) {
    if (text == null || !text.Contains("@")) return;
    Action a = () => set(Regex.Replace(text, "@([A-Za-z0-9]+)", m => L.T(m.Groups[1].Value))); texts.Add(a); a();
  }
  // Everything you rarely need, behind one button. Built each time it opens, in the current language.
  void More() {
    var pop = G<Popup>("MorePop"); var list = G<StackPanel>("MoreList"); list.Children.Clear();
    var items = new List<KeyValuePair<string, Action>>(); Action<string, Action> add = (t, a) => items.Add(new KeyValuePair<string, Action>(t, a));
    if (snap.Connected) add(L.T("disconnect"), () => Connect(false));
    if (snap.Connected) { add(L.T(playing ? "stop" : "test"), TestSound); if (!playing) Warm(snap.Music.Id); }
    add(L.T("pair"), () => Panel("Pair")); add(null, null);
    add(newer != null ? L.F("updNew", newer.Version) : L.T("update"), UpdateHop);
    add(L.T("support"), () => Panel("Support")); add(L.T("donate"), () => Panel("Donate"));
    foreach (var i in items) {
      if (i.Key == null) { list.Children.Add(new Border { Height = 1, Background = B("#34343A"), Margin = new Thickness(8, 4, 8, 4) }); continue; }
      var act = i.Value; var b = MenuItem(i.Key); b.Click += (s, e) => { pop.IsOpen = false; Ui(act); }; list.Children.Add(b);
    }
    pop.IsOpen = true;
  }
  Button MenuItem(string text) { return new Button { Content = text, Style = (Style)w.FindResource("Link"), HorizontalContentAlignment = HorizontalAlignment.Left }; }
  void Panel(string name) { G<Border>(name + "Panel").Visibility = Visibility.Visible; if (name == "Pair") Hunt(); }
  // While the pairing page is open Hop looks for your AirPods by itself: nothing to click.
  bool noPair; // the page opened by itself and you closed it
  void Hunt() {
    G<TextBlock>("TxtPair").Text = L.T("searching"); var page = G<Border>("PairPanel"); bool open = true;
    G<Ellipse>("PairLamp").BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(1, 0.25, TimeSpan.FromSeconds(0.7)) { AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever });
    DependencyPropertyChangedEventHandler closed = null; closed = (s, e) => { if (page.Visibility != Visibility.Visible) { open = false; noPair = true; page.IsVisibleChanged -= closed; } }; page.IsVisibleChanged += closed;
    Loop(() => Bt.Hunt(() => open, k => {
      Ui(() => G<TextBlock>("TxtPair").Text = L.T(k == "retry" ? "searching" : k));
      if (k != "paired") return;
      for (int i = 0; i < 20 && !Audio.Read().Connected; i++) { Audio.Bluetooth(true); Thread.Sleep(500); } // and connects them
      Ui(() => { pollKick.Set(); battKick.Set(); var t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1.2) }; t.Tick += (s, e) => { t.Stop(); page.Visibility = Visibility.Collapsed; }; t.Start(); });
    }));
  }
  void SetLang(string code) {
    L.Set(code); w.Language = XmlLanguage.GetLanguage(code);
    foreach (var t in texts) t();
    outSig = null; Render(snap); ShowBatt(); ShowEar();
  }
  void Copy(string button, string key, string text) {
    try { Clipboard.SetText(text); } catch (COMException) { return; } // another app is holding the clipboard
    var b = G<Button>(button); b.Content = L.T("copied");
    var t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1.5) }; t.Tick += (s, e) => { t.Stop(); b.Content = L.T(key); }; t.Start();
  }
  // Technical details only: no names, no addresses.
  string Diagnostics() {
    return string.Format("Hop {0}\nWindows {1}\nModel: {2}\nConnected: {3}\nIn a call: {4}\nCalls: {7} Hz\nBluetooth driver: {8}\nOutputs: {5}\nLanguage: {6}\nBluetooth: {9}\nConnections: {10}",
      Assembly.GetExecutingAssembly().GetName().Version, Environment.OSVersion.Version, snap.Music == null ? "-" : snap.Music.Model != "" ? snap.Music.Model : snap.Music.Pid != "" ? "Apple " + snap.Music.Pid : "AirPods", snap.Connected, snap.MicUsers.Count > 0,
      snap.Outs == null ? "-" : string.Join(", ", snap.Outs.Select(x => x.Bus + "/" + x.Form)), L.Code, snap.CallRate, BtDriver.Version(), Health.Why(), Diary.Summary());
  }

  void Open() { w.Show(); if (shot != null) return; Loop(() => Chime.Wave()); CheckDriver(); if (w.WindowState == WindowState.Minimized) w.WindowState = WindowState.Normal; w.Activate(); }
  void Quit() { if (exiting) return; exiting = true; if (shot == null) Route.Stop(); if (tray != null) tray.Dispose(); Application.Current.Shutdown(); }
  // Start with Windows, so the AirPods follow you without opening anything. It can be turned off in Windows Settings, Startup Apps.
  static void AtStartup() { using (var k = Registry.CurrentUser.CreateSubKey(RunKey)) k.SetValue("Hop", "\"" + Assembly.GetExecutingAssembly().Location + "\" --tray"); }
  void Tray() {
    var menu = new System.Windows.Forms.ContextMenuStrip();
    menu.Opening += (s, e) => { // rebuilt each time, in the current language
      menu.Items.Clear(); e.Cancel = false;
      var items = new Dictionary<string, Action> { { "open", Open } };
      if (snap.Connected) items["disconnect"] = () => Connect(false); else if (snap.Music != null) items["connect"] = () => Connect(true);
      items["quit"] = Quit;
      foreach (var i in items) { var act = i.Value; menu.Items.Add(new System.Windows.Forms.ToolStripMenuItem(L.T(i.Key), null, (x, y) => act())); }
    };
    trayOn = System.Drawing.Icon.ExtractAssociatedIcon(Assembly.GetExecutingAssembly().Location); trayOff = Faint(trayOn);
    tray = new System.Windows.Forms.NotifyIcon { Text = "Hop", ContextMenuStrip = menu, Visible = true, Icon = trayOn };
    tray.MouseClick += (s, e) => { if (e.Button == System.Windows.Forms.MouseButtons.Left) Open(); };
  }

  void Ui(Action a) { w.Dispatcher.BeginInvoke(a); }
  static void Loop(ThreadStart t) { var th = new Thread(() => { try { t(); } catch (Exception x) { Diary.Error("thread", x); } }) { IsBackground = true }; th.SetApartmentState(ApartmentState.MTA); th.Start(); }
  void Bg(Func<string> work, Action<string> done) { Loop(() => { string r; try { r = work(); } catch (Exception x) { Diary.Error("action", x); r = x.Message; } Ui(() => done(r)); }); }
  void Msg(string m) { var t = G<TextBlock>("TxtMsg"); t.Text = m; t.Visibility = m == "" ? Visibility.Collapsed : Visibility.Visible; }
  // One action at a time; text appears only if something goes wrong. Then refresh so the buttons show the real state.
  void Run(Func<string> work) { if (busy) return; busy = true; Msg(""); Bg(work, r => { busy = false; outSig = null; Msg(r ?? ""); pollKick.Set(); }); }
  void PollLoop() {
    while (true) {
      try { var s = Audio.Read(); Ui(() => Render(s)); } catch (Exception x) { Diary.Error("audio", x); Ui(() => Msg(L.T("errAudio"))); }
      pollKick.WaitOne(switching ? 200 : visible ? 400 : 15000);
    }
  }
  void BattLoop() {
    while (true) {
      Batt b = null; try { b = Bt.Scan(10000, true); } catch { }
      Batt b2 = b; Ui(() => RenderBatt(b2));
      battKick.WaitOne(visible ? 60000 : 300000);
    }
  }

  void Render(Snap s) {
    snap = s; rendering = true;
    try {
      ShowName(s); ShowEar();
      ShowConnect(s); if (s.Music == null && !noPair && shot == null && w.IsVisible && G<Border>("PairPanel").Visibility != Visibility.Visible) Panel("Pair"); // nothing paired yet: that is the one thing to do
      bool used = s.Connected && s.MicUsers.Count > 0; var mic = G<TextBlock>("CallIcon"); // an app is using the AirPods microphone: the sound is call quality
      mic.Visibility = used ? Visibility.Visible : Visibility.Collapsed; mic.ToolTip = used ? L.F("using", string.Join(", ", s.MicUsers)) : null;
      G<Border>("AncBadge").Visibility = s.Connected && (s.Music.Model.Contains("Pro") || s.Music.Model.EndsWith("ANC")) ? Visibility.Visible : Visibility.Collapsed; // how to switch it, on the models that have it
      ShowCallQuality(s, used); RenderOutputs(s); LampUpdate(s);
      G<Slider>("Vol").Tag = s.Mute ? "\uE74F" : "\uE767"; G<Slider>("Vol").Opacity = s.Mute ? 0.5 : 1;
      if (s.Vol >= 0 && (DateTime.Now - volTouched).TotalSeconds > 1.5) G<Slider>("Vol").Value = Math.Round(s.Vol * 100);
    } finally { rendering = false; }
  }
  // Calls that sound muffled: Hop says so only then, and only until the Bluetooth driver has been updated once.
  void ShowCallQuality(Snap s, bool used) {
    bool poor = s.CallRate > 0 && s.CallRate < 16000, tried = poor && Tried(), invite = poor && !tried && used;
    G<StackPanel>("CallBox").Visibility = invite ? Visibility.Visible : Visibility.Collapsed;
    G<TextBlock>("TxtCalls").Text = s.CallRate == 0 ? "" : L.T(!poor ? "callsBest" : tried ? "callsLimit" : "callsPoor");
  }
  static bool Tried() { using (var k = Registry.CurrentUser.CreateSubKey(CfgKey)) { var v = k.GetValue("CallsFix") as string; return v != null && (v != BtDriver.Version() || (DateTime.Now - new DateTime((long)k.GetValue("CallsFixAt", 0L))).TotalDays > 7); } }
  void Fix() {
    using (var k = Registry.CurrentUser.CreateSubKey(CfgKey)) { k.SetValue("CallsFix", BtDriver.Version()); k.SetValue("CallsFixAt", DateTime.Now.Ticks, RegistryValueKind.QWord); }
    UpdateBluetooth();
  }
  // Looks for a newer Bluetooth driver and installs it, one button at a time. If there is none, a web search is ready instead.
  Action driverGo;
  void DriverSay(string key, string button, Action go, params object[] args) {
    G<TextBlock>("TxtDriver").Text = L.F(key, args); driverGo = go; var b = G<Button>("BtnDriverGo");
    b.Visibility = button == null ? Visibility.Collapsed : Visibility.Visible; if (button != null) b.Content = L.T(button);
  }
  void UpdateBluetooth() {
    var a = BtDriver.Find(); Panel("Driver"); DriverSay("btChecking", null, null); Action search = () => BtDriver.SearchWeb(a);
    AdapterSay(a); G<Button>("BtnDriverClose").Content = L.T("done");
    Loop(() => {
      bool known = false, failed = a == null; BtDriver.Offer o = null; try { if (a != null) o = BtDriver.Latest(a, out known); } catch { failed = true; }
      Ui(() => { if (o != null) DriverSay("btFound", "btInstall", () => InstallDriver(a, o), o.Version, o.Date); else if (failed || !known || snap.CallRate > 0 && snap.CallRate < 16000) DriverSay("btNone", "btSearch", search); else DriverSay("btLatest", null, null); });
    });
  }
  // Once a month, when you open Hop: an old Bluetooth driver is the first cause of trouble. You can always go on without updating,
  // and Hop doesn't ask again for the same driver.
  bool checking;
  void CheckDriver() {
    if (checking) return;
    using (var k = Registry.CurrentUser.CreateSubKey(CfgKey)) { if ((DateTime.Now - new DateTime((long)k.GetValue("DriverAt", 0L))).TotalDays < 30) return; }
    checking = true;
    Loop(() => {
      try {
        var a = BtDriver.Find(); bool known; var o = a == null ? null : BtDriver.Latest(a, out known);
        string skip; using (var k = Registry.CurrentUser.CreateSubKey(CfgKey)) { k.SetValue("DriverAt", DateTime.Now.Ticks, RegistryValueKind.QWord); skip = k.GetValue("DriverSkip") as string; }
        if (o != null && o.Version != skip) Ui(() => {
          AdapterSay(a); DriverSay("btFound", "btInstall", () => InstallDriver(a, o), o.Version, o.Date); G<TextBlock>("TxtDriver").Text += " " + L.T("btAdvice");
          var b = G<Button>("BtnDriverClose"); b.Content = L.T("btSkip"); RoutedEventHandler once = null;
          once = (s, e) => { b.Click -= once; b.Content = L.T("done"); using (var k = Registry.CurrentUser.CreateSubKey(CfgKey)) k.SetValue("DriverSkip", o.Version); };
          b.Click += once; Panel("Driver");
        });
      } catch { } finally { checking = false; } // offline: next time
    });
  }
  void AdapterSay(BtDriver.Adapter a) { G<TextBlock>("TxtAdapter").Text = a == null ? "" : a.Name + "  ·  " + a.Version + (a.Date.Year < 2000 ? "" : "  ·  " + a.Date.ToString("d", new System.Globalization.CultureInfo(L.Code))); }
  void InstallDriver(BtDriver.Adapter a, BtDriver.Offer o) {
    DriverSay("btInstalling", null, null);
    Loop(() => {
      int r = -2; try { var inf = BtDriver.Download(a, o); if (inf != null) r = BtDriver.Install(inf); } catch { }
      Ui(() => { if (r == 0) { UpdateBluetooth(); pollKick.Set(); } else if (r == 3010) DriverSay("btRestart", null, null); else if (r == -1) DriverSay("btFound", "btInstall", () => InstallDriver(a, o), o.Version, o.Date); else DriverSay("btFail", "btSearch", () => BtDriver.SearchWeb(a)); });
    });
  }
  // New versions. Hop looks once a day; a dot on the menu button says there is one, and nothing else happens until you want it.
  Update.Found newer; Action updateGo;
  void UpdateLoop() {
    Thread.Sleep(20000); Update.Clean();
    while (true) { try { var f = Update.Latest(Update.Mine); Ui(() => Newer(f)); } catch (Exception x) { Diary.Error("update", x); } Thread.Sleep(TimeSpan.FromDays(1)); } // offline: tomorrow
  }
  void Newer(Update.Found f) { newer = f; G<Ellipse>("MoreDot").Visibility = f == null ? Visibility.Collapsed : Visibility.Visible; }
  void UpdateSay(string text, string button, Action go) {
    G<TextBlock>("TxtUpdate").Text = text; updateGo = go; var b = G<Button>("BtnUpdateGo");
    b.Visibility = button == null ? Visibility.Collapsed : Visibility.Visible; if (button != null) b.Content = L.T(button);
  }
  void UpdateHop() {
    Panel("Update"); UpdateSay(L.T("updChecking"), null, null);
    Loop(() => {
      Update.Found f = null; bool failed = false; try { f = Update.Latest(Update.Mine); } catch (Exception x) { Diary.Error("update", x); failed = true; }
      Ui(() => { if (failed) { UpdateFailed(); return; } Newer(f); if (f == null) UpdateSay(L.F("updLatest", Update.Mine), null, null); else UpdateSay(L.F("updFound", f.Version), "updGo", () => InstallUpdate(f)); });
    });
  }
  void UpdateFailed() { UpdateSay(L.T("updFail"), "open", () => Process.Start(Update.Page)); }
  void InstallUpdate(Update.Found f) {
    UpdateSay(L.T("updBusy"), null, null);
    Loop(() => {
      bool ok = false; try { ok = Update.Install(f); } catch (Exception x) { Diary.Error("install", x); }
      Ui(() => { if (!ok) { UpdateFailed(); return; } Update.Restart(); Quit(); });
    });
  }
  // One button, and only when there is something to do: the AirPods come back by themselves,
  // unless you disconnected them, they are busy on another device, you are listening on other headphones, or it is taking too long.
  void ShowConnect(Snap s) {
    int near = s.Connected ? -1 : Bt.Near(); if (near < 0) nearSince = default(DateTime); else if (nearSince == default(DateTime)) nearSince = DateTime.Now;
    bool needed = auto.ManualOff || near >= 5 || s.Out != null && s.Out.Head && !s.Out.Air || nearSince != default(DateTime) && (DateTime.Now - nearSince).TotalSeconds > 10;
    var c = G<Button>("BtnConn"); c.Visibility = !s.Connected && (s.Music == null || needed || busy) ? Visibility.Visible : Visibility.Collapsed;
    c.Content = L.T(busy ? "checking" : s.Music == null ? "pair" : "connect"); c.IsEnabled = !busy;
  }
  // The AirPods and their case. The icon near the clock fades when the sound is off.
  System.Drawing.Icon trayOn, trayOff; int earShown = -2;
  void ShowEar() {
    int s = testing >= 0 ? testing : shot != null || snap.Connected && Ear.State < 0 ? 3 : Ear.State < 0 ? 0 : Ear.State; bool off = s >= 4; var b = G<StackPanel>("Buds");
    b.ToolTip = s == 0 ? null : L.T(off ? "outEar" : "inEar"); AutomationProperties.SetName(b, (string)b.ToolTip ?? "");
    // In the case: the AirPod slips inside and shows through it. Out of it: the two gather around the case, which steps back.
    bool inL = lastBatt != null && lastBatt.LC, inR = lastBatt != null && lastBatt.RC, stored = inL && inR, box = lastBatt != null && lastBatt.C >= 0 || inL || inR, open = box && (lastBatt.Lid == 1 ? snap.Connected || (DateTime.Now - battAt).TotalSeconds < 6 : lastBatt.Lid < 0 && !stored), hug = !inL && !inR; // silent and disconnected: the lid is down
    bool rings = (snap.Connected || stored) && lastBatt != null && Math.Max(lastBatt.L, lastBatt.R) >= 0; int look = (inL ? 1600 : 0) + (inR ? 3200 : 0) + s + (rings ? 100 : 0) + (box ? 200 : 0) + (open ? 400 : 0) + (snap.Connected ? 800 : 0);
    if (look == earShown) return; bool wasOff = earShown >= 0 && earShown % 100 >= 4; earShown = look;
    if (testing < 0 && off != wasOff && snap.Connected && Ear.State >= 0) Switching(off ? "pc" : "air");
    if (tray != null) tray.Icon = off ? trayOff : trayOn;
    // One rule: the brightness of a thing is its state, in use, resting or away; its battery is always readable. One time and one curve for everything.
    // The case is there only when it has something to say.
    foreach (var side in new[] { "L", "R", "C" }) {
      bool on = side == "L" ? (s & 1) != 0 : side == "R" ? (s & 2) != 0 : box, inside = side == "L" ? inL : side == "R" && inR, shown = side != "C" || box && rings;
      double light = side == "C" ? 1 : !snap.Connected && testing < 0 ? 0.2 : on ? 1 : 0.35;
      Glide(G<FrameworkElement>("Bud" + side), UIElement.OpacityProperty, inside || !shown ? 0 : light, inside ? 0.3 : 0); // an AirPod fades only once it is inside
      Glide(G<TranslateTransform>("Bud" + side + "Move"), TranslateTransform.XProperty, !inside ? 0 : side == "L" ? 50 : -50);
      Glide(G<TranslateTransform>("Bud" + side + "Move"), TranslateTransform.YProperty, (rings ? 0 : 34) + (side != "C" ? 0 : hug ? -8 : 9));
      Glide(G<Grid>(side + "Ring"), UIElement.OpacityProperty, rings && shown ? 1 : 0);
      if (side == "C") continue;
      foreach (var axis in new[] { ScaleTransform.ScaleXProperty, ScaleTransform.ScaleYProperty }) Glide(G<ScaleTransform>("Bud" + side + "Size"), axis, inside ? 0.46 : 1);
      Glide(G<TranslateTransform>(side + "RingMove"), TranslateTransform.YProperty, inside ? -27 : 0);
      Glide(G<Canvas>("Xray" + side), UIElement.OpacityProperty, inside ? 0.8 : 0, inside ? 0.25 : 0);
      Glide(G<Canvas>("Head" + side), UIElement.OpacityProperty, inside && open ? 1 : 0, inside ? 0.25 : 0); // white where it comes out of the case
    }
    Glide(G<TranslateTransform>("CellLMove"), TranslateTransform.XProperty, G<StackPanel>("CellR").Visibility != Visibility.Visible ? 0 : !box ? 46 : inL ^ inR ? 31 : 45); Glide(G<TranslateTransform>("CellRMove"), TranslateTransform.XProperty, !box ? -46 : inL ^ inR ? -31 : -45); G<StackPanel>("CellC").IsHitTestVisible = box;
    foreach (var axis in new[] { ScaleTransform.ScaleXProperty, ScaleTransform.ScaleYProperty }) Glide(G<ScaleTransform>("CaseSize"), axis, hug ? 0.84 : 1.06);
    Glide(G<TranslateTransform>("CRingMove"), TranslateTransform.YProperty, hug ? 0 : -10); Glide(G<TranslateTransform>("CaseLid"), TranslateTransform.YProperty, open ? -7 : 0);
  }
  static void Glide(IAnimatable what, DependencyProperty p, double to, double wait = 0) { what.BeginAnimation(p, new DoubleAnimation(to, TimeSpan.FromSeconds(0.35)) { BeginTime = TimeSpan.FromSeconds(wait), EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } }); }
  static System.Drawing.Icon Faint(System.Drawing.Icon i) {
    using (var from = i.ToBitmap()) using (var to = new System.Drawing.Bitmap(from.Width, from.Height)) {
      using (var g = System.Drawing.Graphics.FromImage(to)) using (var a = new System.Drawing.Imaging.ImageAttributes()) {
        a.SetColorMatrix(new System.Drawing.Imaging.ColorMatrix { Matrix33 = 0.35f });
        g.DrawImage(from, new System.Drawing.Rectangle(0, 0, from.Width, from.Height), 0, 0, from.Width, from.Height, System.Drawing.GraphicsUnit.Pixel, a);
      }
      return System.Drawing.Icon.FromHandle(to.GetHicon()); // made once, kept until Hop quits
    }
  }
  // Its own name; below, the model and whether it is connected.
  void ShowName(Snap s) {
    var e = s.Music; string name = e == null ? "AirPods" : shot != null ? "My AirPods" : e.Given; G<TextBlock>("TxtName").Text = name;
    string m = e == null ? "" : e.Model, look = m.Contains("Max") ? "Max" : m.Contains("Pro") ? "Pro" : m == "AirPods 3" || m == "AirPods 5" || m.StartsWith("AirPods 4") ? "Short" : m == "AirPods" || m == "AirPods 2" ? "Classic" : "Pro";
    G<Image>("PodL").Source = G<Image>("PodR").Source = (ImageSource)w.FindResource(look); G<TextBlock>("LetterL").Visibility = look == "Max" ? Visibility.Collapsed : Visibility.Visible;
    G<TextBlock>("TxtState").Text = (e == null || e.Model == "" || e.Model == name ? "" : e.Model + " · ") + L.T(s.Connected ? "connected" : e == null ? "unpaired" : lastBatt != null && lastBatt.LC && lastBatt.RC ? "charging" : "disconnected");
  }
  // A ring around the level, as in Apple's battery widget: green, or red when low.
  int caseLast = -1; // the case speaks only when it is open or charging the AirPods: until then, its last known level
  void Cell(string k, int v, bool charging) {
    G<Grid>(k + "Ring").Visibility = v < 0 ? Visibility.Hidden : Visibility.Visible; if (v < 0) return;
    G<TextBlock>(k + "T").Text = v + "%"; var arc = G<System.Windows.Shapes.Path>(k + "Arc"); arc.Stroke = v <= 20 && !charging ? RingRed : RingGreen; arc.Data = Arc(v / 100.0, 19, 17);
    var n = G<Border>(k + "N"); n.Visibility = charging ? Visibility.Visible : Visibility.Collapsed; n.ToolTip = L.T("charging");
  }
  static readonly Brush RingGreen = B("#30D158"), RingRed = B("#FF453A");
  static Geometry Arc(double share, double centre, double radius) {
    if (share >= 1) return new EllipseGeometry(new Point(centre, centre), radius, radius);
    if (share <= 0) return Geometry.Empty;
    double a = share * 2 * Math.PI; var end = new Point(centre + radius * Math.Sin(a), centre - radius * Math.Cos(a));
    return new PathGeometry(new[] { new PathFigure(new Point(centre, centre - radius), new[] { new ArcSegment(end, new Size(radius, radius), 0, share > 0.5, SweepDirection.Clockwise, true) }, false) });
  }
  DateTime battAt;
  static bool Same(Batt a, Batt b) { return a.L == b.L && a.R == b.R && a.C == b.C && a.LC == b.LC && a.RC == b.RC && a.CC == b.CC && a.Lid == b.Lid; }
  void RenderBatt(Batt b) {
    if (b != null) { lastBatt = b; battAt = DateTime.Now; } else if ((DateTime.Now - battAt).TotalMinutes > 10) lastBatt = null; // an old level would be misleading
    ShowBatt();
    if (shot != null) { var d = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) }; d.Tick += (s, e) => { d.Stop(); Shot(); }; d.Start(); }
  }
  void ShowBatt() {
    var b = lastBatt ?? new Batt(); bool max = snap.Music != null && snap.Music.Title == "AirPods Max"; // one battery, no case
    G<StackPanel>("CellR").Visibility = max ? Visibility.Collapsed : Visibility.Visible; G<StackPanel>("CellC").Visibility = max ? Visibility.Collapsed : Visibility.Visible;
    Cell("L", max ? Math.Max(b.L, b.R) : b.L, max ? b.LC || b.RC : b.LC); Cell("R", b.R, b.RC); if (b.C >= 0) caseLast = b.C; Cell("C", caseLast, b.CC);
    if (tray != null && b.L >= 0 && b.R >= 0) tray.Text = "AirPods  " + b.L + "%  " + b.R + "%";
    ShowEar();
  }

  void Connect(bool on) {
    if (busy) return; if (on && snap.Music != null) Switching(snap.Music.Id); auto.ManualOff = !on; // a manual disconnect is respected until you lock or leave the PC
    Run(() => {
      string k = Link.Ask(on); return k == null ? null : L.T(k);
    });
  }

  // The dot next to the status: green while connected. When the sound moves it goes red, yellow, then green again.
  static readonly Color DotGreen = C("#30D158"), DotGrey = C("#6E737D"); Color? dot;
  static Color C(string c) { return (Color)ColorConverter.ConvertFromString(c); }
  bool Arrived(Snap s) { return wantId == "air" ? s.OutAir : wantId == "pc" ? !s.OutAir : s.OutId == wantId; }
  void Switching(string id) { wantId = id; switching = true; switchStart = DateTime.Now; lampNow = 0; lampGoal = 1; LampStep(); lampTimer.Start(); pollKick.Set(); }
  void LampUpdate(Snap s) {
    if (s.Elsewhere.Count > 0 && !hadElse && !switching) Switching(s.OutId);
    hadElse = s.Elsewhere.Count > 0;
    if (switching) {
      double t = (DateTime.Now - switchStart).TotalSeconds;
      if (!busy && Arrived(s)) { lampGoal = hadElse && t < 15 ? 2 : 3; if (lampGoal == 3) switching = false; }
      else if (!busy && t > 3) { switching = false; lampTimer.Stop(); dot = null; }
    }
    Color rest = s.Connected ? DotGreen : DotGrey; if (switching || lampTimer.IsEnabled || dot == rest) return;
    dot = rest; lampBrush.BeginAnimation(SolidColorBrush.ColorProperty, new ColorAnimation(rest, TimeSpan.FromSeconds(0.35))); Steady();
  }
  void Steady() { G<Ellipse>("Lamp").BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(1, TimeSpan.FromSeconds(0.2))); }
  void LampStep() {
    if (lampNow >= lampGoal) return; lampNow++;
    var c = lampNow == 1 ? C("#FF453A") : lampNow == 2 ? C("#FFD60A") : DotGreen; dot = null;
    lampBrush.BeginAnimation(SolidColorBrush.ColorProperty, lampNow == 1 ? new ColorAnimation(c, c, TimeSpan.FromSeconds(0.1)) : new ColorAnimation(c, TimeSpan.FromSeconds(0.35)));
    if (lampNow == 3) { lampTimer.Stop(); Steady(); return; }
    G<Ellipse>("Lamp").BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(1, 0.4, TimeSpan.FromSeconds(0.45)) { AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever });
  }
  void RenderOutputs(Snap s) {
    if (s.Outs == null) return;
    string sig = string.Join("|", s.Outs.Select(e => e.Id + e.State)) + s.OutId + busy + L.Code;
    if (sig == outSig) return; outSig = sig;
    var list = G<StackPanel>("OutList"); list.Children.Clear();
    foreach (var x in s.Outs) { var e = x; list.Children.Add(OutRow(e, e.Id == s.OutId)); }
  }
  RadioButton OutRow(Ep e, bool on) {
    var rb = new RadioButton { GroupName = "o", Style = (Style)w.FindResource("Row"), Tag = e.Icon, IsChecked = on, IsEnabled = !busy, ToolTip = shot != null ? null : e.Name, Content = new TextBlock { Text = e.Air && e.Pid == "" ? "AirPods" : e.Title, TextTrimming = TextTrimming.CharacterEllipsis } };
    rb.Click += (s, x) => { outSig = null; Output(e); }; return rb;
  }
  void Output(Ep e) {
    if (busy) { Render(snap); return; }
    Switching(e.Id);
    Run(() => {
      Route.Hold(4); Route.Restore(); for (int i = 0; i < 10 && Audio.Endpoints().Any(x => x.Id == e.Id && x.State != 1); i++) Thread.Sleep(200);
      Audio.SetDefault(e.Id); return Audio.Default(0, 1) == e.Id ? null : L.T("errOutput");
    });
  }
  // Right, left, then all around; the AirPod you should be hearing lights up.
  int testing = -1; DispatcherTimer testClock; int warm;
  // The AirPods take a second to wake up. While the menu is open Hop plays them silence, so the test starts as soon as you click.
  void Warm(string id) {
    if (Interlocked.Exchange(ref warm, 1) == 1) return;
    Loop(() => { try { var c = Silence.Open(id); if (c != null) { Thread.Sleep(8000); c.Stop(); Marshal.FinalReleaseComObject(c); } } finally { Interlocked.Exchange(ref warm, 0); } });
  }
  void TestSound() {
    if (playing) { EndTest(); return; }
    playing = true;
    Loop(() => { var wave = Chime.Wave(); Ui(() => {
      if (!playing) return; EndTest(); playing = true; player = new SoundPlayer(wave); player.Play(); var start = DateTime.Now; testClock = new DispatcherTimer { Interval = TimeSpan.FromSeconds(0.1) };
      testClock.Tick += (s, e) => { double t = (DateTime.Now - start).TotalSeconds - Chime.Lead; int part = t < Chime.Left ? 2 : t < Chime.Both ? 1 : 3; if (t > Chime.Length) EndTest(); else if (part != testing) { testing = part; ShowEar(); } };
      testClock.Start();
    }); });
  }
  void EndTest() { playing = false; testing = -1; if (testClock != null) testClock.Stop(); if (player != null) player.Stop(); ShowEar(); }

  // Development only: renders the off-screen window, in every language, to PNG files.
  void Shot() {
    var r = G<Grid>("Root"); string name = shot.Replace(".png", "-");
    foreach (var c in L.Codes) { SetLang(c); w.UpdateLayout(); Save(r, name + c + ".png"); }
    SetLang("en"); foreach (var p in new[] { "Pair", "Support", "Donate", "Update" }) { var b = G<Border>(p + "Panel"); b.Visibility = Visibility.Visible; w.UpdateLayout(); Save(r, name + p.ToLower() + ".png"); b.Visibility = Visibility.Collapsed; }
    w.Close();
  }
  static void Save(FrameworkElement r, string path) {
    var bmp = new RenderTargetBitmap((int)(r.ActualWidth * 1.5), (int)(r.ActualHeight * 1.5), 144, 144, PixelFormats.Pbgra32); bmp.Render(r);
    var enc = new PngBitmapEncoder(); enc.Frames.Add(BitmapFrame.Create(bmp)); using (var f = File.Create(path)) enc.Save(f);
  }
}
