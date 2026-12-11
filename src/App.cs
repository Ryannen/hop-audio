// Copyright 2026 ryannen. All rights reserved except as granted by the PolyForm Strict License 1.0.0: see LICENSE.md.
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
[assembly: AssemblyVersion("0.1.1")]

class App {
  const string RepoUrl = "https://github.com/ryannen/hop-audio", ReportUrl = RepoUrl + "/issues/new?template=problem.yml";
  static readonly Brush Green = B("#3CCB7F"), Amber = B("#F5B84B"), Red = B("#F26B6B"), Grey = B("#A3A8B3");
  static Brush B(string c) { var b = (Brush)new BrushConverter().ConvertFromString(c); b.Freeze(); return b; }
  Window w; Snap snap = new Snap(); bool rendering, busy, playing; string shot; SoundPlayer player; DateTime caseAt, volTouched;
  Auto auto; System.Windows.Forms.NotifyIcon tray; volatile bool visible; bool exiting; string outSig;
  readonly List<Action> texts = new List<Action>(); Batt lastBatt; bool battErr; DateTime battAt;
  volatile bool switching; bool hadElse; string wantId; DateTime switchStart; int lampNow, lampGoal;
  readonly SolidColorBrush lampBrush = new SolidColorBrush(); readonly DispatcherTimer lampTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(0.45) };
  const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run", CfgKey = @"Software\Hop";
  readonly AutoResetEvent battKick = new AutoResetEvent(false), pollKick = new AutoResetEvent(false);
  [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int a, ref int v, int n);
  T G<T>(string n) where T : class { return (T)w.FindName(n); }

  [STAThread] static int Main(string[] a) {
    using (var k = Registry.CurrentUser.CreateSubKey(CfgKey)) L.Set((string)k.GetValue("Lang", "en"));
    if (a.Length == 2 && a[0] == "--dump") { Dump(a[1]); return 0; }
    if (a.Length == 2 && a[0] == "--mode") { Audio.SetMode(Audio.Read(), a[1] == "call"); return 0; }
    if (a.Length == 2 && a[0] == "--guard") { Route.Guard(int.Parse(a[1])); return 0; }
    string shot = a.Length == 2 && a[0] == "--shot" ? a[1] : null; bool first = true; Mutex mx = null;
    if (shot == null) mx = new Mutex(true, "Hop_single", out first);
    var showEv = new EventWaitHandle(false, EventResetMode.AutoReset, "Hop_show");
    if (!first) { showEv.Set(); return 0; } // already running: bring that window up
    var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
    app.SessionEnding += (s, e) => Route.Stop();
    app.DispatcherUnhandledException += (s, e) => { MessageBox.Show(e.Exception.Message, "Hop"); e.Handled = true; };
    var me = new App { shot = shot }; me.Build();
    if (shot == null) Loop(() => { while (true) { showEv.WaitOne(); me.Ui(me.Open); } });
    if (!(a.Length == 1 && a[0] == "--tray")) me.Open();
    app.Run(); GC.KeepAlive(mx); return 0;
  }
  // Read-only self-check, written to a file.
  static void Dump(string path) {
    var s = Audio.Read();
    using (var f = new StreamWriter(path)) {
      foreach (var e in Audio.Endpoints().Where(x => x.State != 4)) f.WriteLine("{0} state={1} air={2} ks={3} {4}", e.Flow == 0 ? "out" : "in ", e.State, e.Air, e.Air && Audio.CanKs(e.Id), e.Name);
      f.WriteLine("connected={0} micOn={1} micDefault={2} outAir={3} vol={4} mute={5} micUsers=[{6}]", s.Connected, s.MicOn, s.MicDefault, s.OutAir, s.Vol, s.Mute, string.Join(",", s.MicUsers));
      f.WriteLine("elsewhere=[{0}]", string.Join(",", s.Elsewhere));
      f.WriteLine("outs=[{0}] past=[{1}]", string.Join(", ", s.Outs.Select(x => x.Title)), string.Join(", ", s.Past.Select(x => x.Title)));
      f.WriteLine("pcMic={0}", s.PcMic == null ? "-" : s.PcMic.Name);
      if (s.MicOn) f.WriteLine("visibility no-op hr=0x{0:X8}", Audio.Visible(s.Mic.Id, true)); // already visible: only tests permission
      var b = Bt.Scan(12000);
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
    using (var st = Assembly.GetExecutingAssembly().GetManifestResourceStream("logo.png")) G<Image>("Logo").Source = BitmapFrame.Create(st, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
    Collect(w); Languages(); w.Language = XmlLanguage.GetLanguage(L.Code);
    G<Image>("CoinSmall").Source = G<Image>("CoinBtc").Source = Donate.Coin(false); G<Image>("CoinLn").Source = Donate.Coin(true);
    G<TextBox>("TxtBtc").Text = Donate.Bitcoin; G<TextBox>("TxtLn").Text = Donate.Lightning;
    Panel("BtnSupport", "SupportPanel", "BtnSupportClose"); Panel("BtnDonate", "DonatePanel", "BtnDonateClose"); Panel("BtnPair", "PairPanel", "BtnPairClose");
    G<Button>("BtnPair").Click += (s, e) => G<TextBlock>("TxtPair").Text = "";
    G<Button>("BtnCopyBtc").Click += (s, e) => Copy("BtnCopyBtc", "copy", Donate.Bitcoin);
    G<Button>("BtnCopyLn").Click += (s, e) => Copy("BtnCopyLn", "copy", Donate.Lightning);
    G<Button>("BtnDiag").Click += (s, e) => Copy("BtnDiag", "diagnostics", Diagnostics());
    G<Button>("BtnReport").Click += (s, e) => Process.Start(ReportUrl + "&diagnostics=" + Uri.EscapeDataString(Diagnostics())); // opens the form already filled in
    G<Button>("BtnLink").Content = RepoUrl.Replace("https://", "") + "/issues"; G<Button>("BtnLink").Click += (s, e) => Process.Start(ReportUrl);
    G<Ellipse>("Lamp").Fill = lampBrush; lampTimer.Tick += (s, e) => LampStep();
    G<Button>("BtnConn").Click += (s, e) => ToggleConn();
    G<Button>("BtnBatt").Click += (s, e) => { G<TextBlock>("TxtBatt").Text = L.T("updating"); battKick.Set(); };
    G<RadioButton>("RbMusic").Click += (s, e) => Mode(false);
    G<RadioButton>("RbCall").Click += (s, e) => Mode(true);
    G<Slider>("Vol").ValueChanged += (s, e) => { if (rendering) return; volTouched = DateTime.Now; Audio.SetVol((float)(e.NewValue / 100)); G<TextBlock>("TxtVol").Text = Math.Round(e.NewValue) + "%"; };
    G<Button>("BtnMute").Click += (s, e) => { Audio.SetMute(!snap.Mute); pollKick.Set(); };
    G<Button>("BtnTest").Click += (s, e) => TestSound();
    G<Button>("BtnSet").Click += (s, e) => Process.Start("ms-settings:bluetooth");
    G<Button>("BtnPairGo").Click += (s, e) => {
      var b = G<Button>("BtnPairGo"); b.IsEnabled = false;
      Bg(() => Bt.Pair(m => Ui(() => G<TextBlock>("TxtPair").Text = m)), r => { b.IsEnabled = true; G<TextBlock>("TxtPair").Text = r; pollKick.Set(); battKick.Set(); });
    };
    G<CheckBox>("ChkTray").Click += (s, e) => Cfg("CloseToTray", G<CheckBox>("ChkTray").IsChecked == true ? 1 : 0);
    G<CheckBox>("ChkAuto").Click += (s, e) => SetAuto(G<CheckBox>("ChkAuto").IsChecked == true);
    w.IsVisibleChanged += (s, e) => { visible = w.IsVisible; pollKick.Set(); battKick.Set(); };
    w.Closing += (s, e) => { if (!exiting && shot == null && G<CheckBox>("ChkTray").IsChecked == true) { e.Cancel = true; w.Hide(); } else Quit(); };
    auto = new Auto();
    using (var k = Registry.CurrentUser.CreateSubKey(CfgKey)) { auto.On = (int)k.GetValue("Auto", 0) == 1; G<CheckBox>("ChkTray").IsChecked = (int)k.GetValue("CloseToTray", 1) == 1; }
    G<CheckBox>("ChkAuto").IsChecked = auto.On;
    if (shot == null) { SetAuto(auto.On); Route.Start(); auto.Start(); Tray(); }
    Loop(PollLoop); Loop(BattLoop);
  }

  // Texts written as @key in ui.xaml are filled in from the current language.
  void Collect(DependencyObject o) {
    var tb = o as TextBlock; if (tb != null) Bind(tb.Text, v => tb.Text = v);
    var cc = o as ContentControl; if (cc != null) Bind(cc.Content as string, v => cc.Content = v);
    Bind(AutomationProperties.GetName(o), v => AutomationProperties.SetName(o, v));
    foreach (var c in LogicalTreeHelper.GetChildren(o).OfType<DependencyObject>().ToList()) Collect(c);
  }
  void Bind(string text, Action<string> set) {
    if (text == null || !text.Contains("@")) return;
    Action a = () => set(Regex.Replace(text, "@([A-Za-z0-9]+)", m => L.T(m.Groups[1].Value))); texts.Add(a); a();
  }
  void Languages() {
    var btn = G<Button>("BtnLang"); var pop = G<Popup>("LangPop"); btn.Content = L.NameOf(L.Code) + "  ▾"; btn.Click += (s, e) => pop.IsOpen = true;
    foreach (var c in L.Codes) {
      string code = c; var b = new Button { Content = L.NameOf(c), Style = (Style)w.FindResource("Link"), HorizontalContentAlignment = HorizontalAlignment.Left };
      b.Click += (s, e) => { pop.IsOpen = false; SetLang(code); using (var k = Registry.CurrentUser.CreateSubKey(CfgKey)) k.SetValue("Lang", code); };
      G<StackPanel>("LangList").Children.Add(b);
    }
  }
  void SetLang(string code) {
    L.Set(code); w.Language = XmlLanguage.GetLanguage(code); G<Button>("BtnLang").Content = L.NameOf(code) + "  ▾";
    foreach (var t in texts) t();
    if (playing) G<Button>("BtnTest").Content = L.T("stop");
    outSig = null; Render(snap); ShowBatt();
  }
  void Panel(string open, string panel, string close) {
    G<Button>(open).Click += (s, e) => G<Border>(panel).Visibility = Visibility.Visible;
    G<Button>(close).Click += (s, e) => G<Border>(panel).Visibility = Visibility.Collapsed;
  }
  void Copy(string button, string key, string text) {
    try { Clipboard.SetText(text); } catch (COMException) { return; } // another app is holding the clipboard
    var b = G<Button>(button); b.Content = L.T("copied");
    var t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1.5) }; t.Tick += (s, e) => { t.Stop(); b.Content = L.T(key); }; t.Start();
  }
  // Technical details only: no names, no addresses.
  string Diagnostics() {
    return string.Format("Hop {0}\nWindows {1}\nModel: {2}\nConnected: {3}\nMode: {4}\nAutomatic Switching: {5}\nOutputs: {6}\nLanguage: {7}",
      Assembly.GetExecutingAssembly().GetName().Version, Environment.OSVersion.Version, snap.Music == null ? "-" : snap.Music.Title, snap.Connected, snap.MicDefault ? "Calls" : "Music", auto.On,
      snap.Outs == null ? "-" : string.Join(", ", snap.Outs.Select(x => x.Bus + "/" + x.Form)), L.Code);
  }

  void Open() { w.Show(); if (shot != null) return; if (w.WindowState == WindowState.Minimized) w.WindowState = WindowState.Normal; w.Activate(); }
  void Quit() { if (exiting) return; exiting = true; MicLink.Set(false); if (shot == null) Route.Stop(); if (tray != null) tray.Dispose(); Application.Current.Shutdown(); }
  static void Cfg(string n, int v) { using (var k = Registry.CurrentUser.CreateSubKey(CfgKey)) k.SetValue(n, v); }
  void SetAuto(bool on) {
    auto.On = on; Cfg("Auto", on ? 1 : 0); G<CheckBox>("ChkAuto").IsChecked = on;
    using (var k = Registry.CurrentUser.CreateSubKey(RunKey)) { // start with Windows only while the handoff is on
      if (on) k.SetValue("Hop", "\"" + Assembly.GetExecutingAssembly().Location + "\" --tray"); else k.DeleteValue("Hop", false);
    }
  }
  void Tray() {
    var menu = new System.Windows.Forms.ContextMenuStrip();
    var items = new Dictionary<string, Action> { { "open", Open }, { "toIphone", () => Connect(false) }, { "toPc", () => Connect(true) }, { "auto", () => SetAuto(!auto.On) }, { "quit", Quit } };
    menu.Opening += (s, e) => { // rebuilt each time, in the current language
      menu.Items.Clear(); e.Cancel = false;
      foreach (var i in items) { var act = i.Value; menu.Items.Add(new System.Windows.Forms.ToolStripMenuItem(L.T(i.Key), null, (x, y) => act()) { Checked = i.Key == "auto" && auto.On }); }
    };
    tray = new System.Windows.Forms.NotifyIcon { Text = "Hop", ContextMenuStrip = menu, Visible = true, Icon = System.Drawing.Icon.ExtractAssociatedIcon(Assembly.GetExecutingAssembly().Location) };
    tray.MouseClick += (s, e) => { if (e.Button == System.Windows.Forms.MouseButtons.Left) Open(); };
  }

  void Ui(Action a) { w.Dispatcher.BeginInvoke(a); }
  static void Loop(ThreadStart t) { var th = new Thread(t) { IsBackground = true }; th.SetApartmentState(ApartmentState.MTA); th.Start(); }
  void Bg(Func<string> work, Action<string> done) { Loop(() => { string r; try { r = work(); } catch (Exception x) { r = x.Message; } Ui(() => done(r)); }); }
  void Msg(string m) { G<TextBlock>("TxtMsg").Text = m; }
  // One action at a time; text appears only if something goes wrong. Then refresh so the buttons show the real state.
  void Run(Func<string> work) { if (busy) return; busy = true; Msg(""); Bg(work, r => { busy = false; outSig = null; Msg(r ?? ""); pollKick.Set(); }); }
  void PollLoop() {
    while (true) {
      try { var s = Audio.Read(); Ui(() => Render(s)); } catch { Ui(() => Msg(L.T("errAudio"))); }
      pollKick.WaitOne(switching || MicLink.Waiting ? 300 : visible ? 2500 : 15000);
    }
  }
  void BattLoop() {
    while (true) {
      Batt b = null; string err = null;
      try { b = Bt.Scan(10000); } catch { err = "x"; }
      Batt b2 = b; string e2 = err; Ui(() => RenderBatt(b2, e2));
      battKick.WaitOne(visible ? 60000 : 300000);
    }
  }

  void Render(Snap s) {
    snap = s; rendering = true;
    try {
      ShowName(s.Music);
      G<Ellipse>("Dot").Fill = s.Connected ? Green : Grey;
      G<TextBlock>("TxtState").Text = L.T(s.Connected ? "connected" : s.Music == null ? "unpaired" : "disconnected");
      var c = G<Button>("BtnConn"); c.Content = L.T(s.Connected ? "disconnect" : "connect"); c.IsEnabled = s.Music != null && !busy;
      var rm = G<RadioButton>("RbMusic"); var rc = G<RadioButton>("RbCall");
      rm.IsEnabled = rc.IsEnabled = s.Connected && s.Mic != null && !busy;
      rc.IsChecked = s.MicDefault; rm.IsChecked = s.Connected && !s.MicDefault;
      var q = G<TextBlock>("TxtQual");
      if (!s.Connected) { q.Foreground = Grey; q.Text = L.T("begin"); }
      else if (s.MicUsers.Count > 0) { q.Foreground = Amber; q.Text = L.F("using", string.Join(", ", s.MicUsers)); }
      else if (s.MicDefault && MicLink.Waiting) { q.Foreground = Grey; q.Text = L.T("checking"); }
      else { q.Foreground = Green; q.Text = L.T(s.MicDefault ? "ready" : "hq"); }
      RenderOutputs(s); LampUpdate(s);
      G<Button>("BtnMute").Content = s.Mute ? "🔇" : "🔊";
      if (s.Vol >= 0 && (DateTime.Now - volTouched).TotalSeconds > 1.5) { G<Slider>("Vol").Value = Math.Round(s.Vol * 100); G<TextBlock>("TxtVol").Text = Math.Round(s.Vol * 100) + "%"; }
    } finally { rendering = false; }
  }
  // Its own name, then the model in parentheses.
  void ShowName(Ep e) {
    string name = e == null ? "AirPods" : shot != null ? "My AirPods" : e.Given, model = e == null || e.Model == name ? "" : e.Model; var t = G<TextBlock>("TxtName"); string sig = name + "|" + model;
    if ((t.Tag as string) == sig) return; t.Tag = sig; t.ToolTip = model == "" ? name : name + " (" + model + ")";
    t.Inlines.Clear(); t.Inlines.Add(new Run(name)); if (model != "") t.Inlines.Add(new Run("  (" + model + ")") { FontSize = 15, FontWeight = FontWeights.Normal, Foreground = Grey });
  }
  void Cell(string k, int v, bool charging) {
    if (v >= 0) { G<TextBlock>(k + "T").Text = v + "%"; var p = G<ProgressBar>(k + "B"); p.Value = v; p.Foreground = v <= 20 ? Red : v <= 40 ? Amber : Green; }
    G<TextBlock>(k + "N").Text = charging ? L.T("charging") : "";
  }
  void RenderBatt(Batt b, string err) {
    lastBatt = b ?? lastBatt; battErr = err != null; if (b != null) { battAt = DateTime.Now; if (b.C >= 0) caseAt = battAt; }
    ShowBatt(); if (b == null) G<TextBlock>("TxtBatt").Text = L.T(battErr ? "noBattery" : "closer");
    if (shot != null) { var d = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) }; d.Tick += (s, e) => { d.Stop(); Shot(); }; d.Start(); }
  }
  void ShowBatt() {
    var b = lastBatt; if (b == null) { G<TextBlock>("TxtBatt").Text = L.T("updating"); return; }
    bool max = snap.Music != null && snap.Music.Title == "AirPods Max"; // one battery, no case
    G<TextBlock>("LL").Visibility = max ? Visibility.Hidden : Visibility.Visible; G<StackPanel>("CellR").Visibility = G<StackPanel>("CellC").Visibility = max ? Visibility.Collapsed : Visibility.Visible;
    Cell("L", max ? Math.Max(b.L, b.R) : b.L, max ? b.LC || b.RC : b.LC); Cell("R", b.R, b.RC); Cell("C", b.C, b.CC);
    if (b.C < 0) G<TextBlock>("CN").Text = caseAt == default(DateTime) ? L.T("openCase") : L.F("at", caseAt.ToString("HH:mm"));
    G<TextBlock>("TxtBatt").Text = L.F("updated", battAt.ToString("HH:mm"));
    if (tray != null && b.L >= 0 && b.R >= 0) tray.Text = "AirPods  " + b.L + "%  " + b.R + "%";
  }

  void ToggleConn() { Connect(!snap.Connected); }
  void Connect(bool on) {
    if (busy) return; auto.ManualOff = !on; // a manual disconnect is respected until you lock or leave the PC
    Run(() => {
      if (!on) try { Bt.PauseMedia(); } catch { } // keeps music from jumping to the PC speakers
      if (Audio.Bluetooth(on) > 0) for (int i = 0; i < 24; i++) { Thread.Sleep(500); if (Audio.Read().Connected == on) return null; }
      return on ? L.T("errConnect") : L.T("errDisconnect");
    });
  }
  void Mode(bool call) { var s = snap; if (busy) { Render(s); return; } MicLink.Set(call); Run(() => Audio.SetMode(s, call)); }

  // Status light next to the output title: red, yellow, green, then it fades away.
  void Switching(string id) { wantId = id; switching = true; switchStart = DateTime.Now; lampNow = 0; lampGoal = 1; LampStep(); lampTimer.Start(); pollKick.Set(); }
  void LampUpdate(Snap s) {
    if (s.Elsewhere.Count > 0 && !hadElse && !switching) Switching(s.OutId);
    hadElse = s.Elsewhere.Count > 0; if (!switching) return;
    double t = (DateTime.Now - switchStart).TotalSeconds;
    if (!busy && s.OutId == wantId) { lampGoal = hadElse && t < 15 ? 2 : 3; if (lampGoal == 3) switching = false; }
    else if (!busy && t > 3) { switching = false; lampTimer.Stop(); G<Ellipse>("Lamp").BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0, TimeSpan.FromSeconds(0.4))); }
  }
  void LampStep() {
    if (lampNow >= lampGoal) return; lampNow++;
    var lamp = G<Ellipse>("Lamp"); var c = (Color)ColorConverter.ConvertFromString(lampNow == 1 ? "#FF453A" : lampNow == 2 ? "#FFD60A" : "#30D158");
    lampBrush.BeginAnimation(SolidColorBrush.ColorProperty, lampNow == 1 ? new ColorAnimation(c, c, TimeSpan.FromSeconds(0.1)) : new ColorAnimation(c, TimeSpan.FromSeconds(0.35)));
    if (lampNow < 3) { lamp.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(1, 0.4, TimeSpan.FromSeconds(0.45)) { AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever }); return; }
    lampTimer.Stop(); var fade = new DoubleAnimationUsingKeyFrames();
    foreach (var k in new[] { new[] { 1.0, 0 }, new[] { 1.0, 1.6 }, new[] { 0.0, 2.3 } }) fade.KeyFrames.Add(new LinearDoubleKeyFrame(k[0], KeyTime.FromTimeSpan(TimeSpan.FromSeconds(k[1]))));
    lamp.BeginAnimation(UIElement.OpacityProperty, fade);
  }
  void RenderOutputs(Snap s) {
    if (s.Outs == null) return;
    string sig = string.Join("|", s.Outs.Concat(s.Past).Select(e => e.Id + e.State)) + s.OutId + busy + s.Connected + DateTime.Today + L.Code;
    if (sig == outSig) return; outSig = sig;
    var list = G<UniformGrid>("OutList"); list.Children.Clear();
    if (!s.Connected && s.Music != null) list.Children.Add(OutRow("🎧  " + L.T("connectAir"), s.Music.Name, false, () => Connect(true)));
    foreach (var x in s.Outs) { var e = x; list.Children.Add(OutRow(e.Icon + "  " + e.Title, e.Name, e.Id == s.OutId, () => Output(e))); }
    var past = G<StackPanel>("PastList"); past.Children.Clear(); G<StackPanel>("PastBox").Visibility = s.Past.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
    foreach (var e in s.Past) {
      var used = Route.LastUsed(e.Id); var g = new Grid { Margin = new Thickness(0, 3, 0, 3) };
      g.Children.Add(new TextBlock { Text = e.Icon + "  " + e.Title, Foreground = Grey, FontSize = 13 });
      g.Children.Add(new TextBlock { Text = used.Ticks == 0 ? L.T("disconnected") : used.ToString("M", new System.Globalization.CultureInfo(L.Code)), Foreground = Grey, FontSize = 12, HorizontalAlignment = HorizontalAlignment.Right });
      past.Children.Add(g);
    }
  }
  RadioButton OutRow(string text, string tip, bool on, Action click) {
    var rb = new RadioButton { GroupName = "o", Margin = new Thickness(4, 0, 4, 8), IsChecked = on, IsEnabled = !busy, ToolTip = tip, Content = new TextBlock { Text = text, TextTrimming = TextTrimming.CharacterEllipsis } };
    rb.Click += (s, e) => { outSig = null; click(); }; return rb;
  }
  void Output(Ep e) {
    if (busy) { Render(snap); return; }
    Switching(e.Id);
    Run(() => {
      Route.Hold(4); Route.Restore(); for (int i = 0; i < 10 && Audio.Endpoints().Any(x => x.Id == e.Id && x.State != 1); i++) Thread.Sleep(200);
      Audio.SetDefault(e.Id); return Audio.Default(0, 1) == e.Id ? null : L.T("errOutput");
    });
  }
  void TestSound() {
    var btn = G<Button>("BtnTest");
    if (playing) { player.Stop(); playing = false; btn.Content = L.T("playSound"); return; }
    var p = player = new SoundPlayer(Environment.ExpandEnvironmentVariables(@"%WINDIR%\Media\Ring05.wav")); p.Play(); playing = true; btn.Content = L.T("stop");
    var t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(7) };
    t.Tick += (s, e) => { t.Stop(); if (playing && p == player) { playing = false; btn.Content = L.T("playSound"); } }; t.Start();
  }

  // Development only: renders the off-screen window, in every language, to PNG files.
  void Shot() {
    var r = G<Grid>("Root"); string name = shot.Replace(".png", "-");
    foreach (var c in L.Codes) { SetLang(c); w.UpdateLayout(); Save(r, name + c + ".png"); }
    SetLang("en"); foreach (var p in new[] { "Pair", "Support", "Donate" }) { var b = G<Border>(p + "Panel"); b.Visibility = Visibility.Visible; w.UpdateLayout(); Save(r, name + p.ToLower() + ".png"); b.Visibility = Visibility.Collapsed; }
    w.Close();
  }
  static void Save(FrameworkElement r, string path) {
    var bmp = new RenderTargetBitmap((int)(r.ActualWidth * 1.5), (int)(r.ActualHeight * 1.5), 144, 144, PixelFormats.Pbgra32); bmp.Render(r);
    var enc = new PngBitmapEncoder(); enc.Frames.Add(BitmapFrame.Create(bmp)); using (var f = File.Create(path)) enc.Save(f);
  }
}
