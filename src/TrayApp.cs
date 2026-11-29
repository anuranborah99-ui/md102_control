// MD102 Control - the tray app that ties everything together.
// The window is WPF; the tray icon is the classic Windows Forms NotifyIcon
// (both run on the same WPF message loop).

using System;
using System.Reflection;
using System.Threading;
using System.Windows.Threading;
using Drawing = System.Drawing;
using WinForms = System.Windows.Forms;

namespace MD102Control
{
    internal sealed class TrayApp
    {
        public const string Version = "2.2.0";

        public readonly AppSettings Settings;
        public readonly MouseSnapshot Original;
        public readonly Drawing.Icon AppIcon;
        public readonly StatsCollector Stats;

        readonly SynchronizationContext ui;
        readonly MouseEngine engine;
        readonly ForegroundWatcher foreground;
        readonly WinForms.NotifyIcon tray;
        readonly WinForms.ToolStripMenuItem batteryItem, enabledItem;
        readonly DispatcherTimer batteryTimer, saveTimer, statsTimer, releaseTimer;
        MainWindow window;

        Profile active;
        string activeExe = "";
        BatteryStatus battery = new BatteryStatus();
        bool batteryBusy, lowWarned, exiting, precisionOn;

        public TrayApp(bool startHidden, EventWaitHandle showSignal, EventWaitHandle exitSignal)
        {
            ui = SynchronizationContext.Current;

            AppIcon = LoadIcon();
            Original = WindowsMouse.Capture();
            Settings = SettingsStore.Load();
            if (!Settings.Initialized)
            {
                FillFromWindows(Settings.Default);
                Settings.SwapButtons = Original.Swap;
                Settings.DoubleClickTime = Original.DoubleClick;
                Settings.ClickLock = Original.ClickLock;
                Settings.FindPointerWithCtrl = Original.Sonar;
                Settings.Initialized = true;
                SettingsStore.Save(Settings);
            }
            WindowsMouse.FixStartupPath();
            if (!Settings.SidewaysMigrated)
            {
                // 2.0.3: sideways scrolling became one switch for every profile.
                foreach (Profile pr in Settings.Profiles)
                {
                    if (pr.ShiftHorizontal) Settings.SidewaysWithShift = true;
                    if (pr.ReverseHorizontal) Settings.ReverseSideways = true;
                }
                Settings.SidewaysMigrated = true;
                SettingsStore.Save(Settings);
            }

            InputSender.ClassicSidewaysApps = Settings.ClassicSidewaysApps;
            Stats = new StatsCollector(StatsStore.Load());
            Stats.Enabled = Settings.StatsEnabled;

            saveTimer = new DispatcherTimer();
            saveTimer.Interval = TimeSpan.FromMilliseconds(600);
            saveTimer.Tick += delegate { saveTimer.Stop(); SettingsStore.Save(Settings); };

            statsTimer = new DispatcherTimer();
            statsTimer.Interval = TimeSpan.FromMinutes(1);
            statsTimer.Tick += delegate { if (Stats.TakeDirty()) StatsStore.Save(Stats); };
            statsTimer.Start();

            // A hidden window still holds memory: let it go after 2 minutes in the tray.
            releaseTimer = new DispatcherTimer();
            releaseTimer.Interval = TimeSpan.FromMinutes(2);
            releaseTimer.Tick += delegate
            {
                releaseTimer.Stop();
                if (window == null || window.IsVisible) return;
                window.AllowClose();
                window.Close();
                window = null;
                GC.Collect();
            };

            // Tray icon and menu
            WinForms.ContextMenuStrip menu = new WinForms.ContextMenuStrip();
            WinForms.ToolStripMenuItem open = new WinForms.ToolStripMenuItem("Open MD102 Control");
            open.Font = new Drawing.Font(open.Font, Drawing.FontStyle.Bold);
            open.Click += delegate { ShowSettings(); };
            batteryItem = new WinForms.ToolStripMenuItem("Battery: checking...");
            batteryItem.Enabled = false;
            enabledItem = new WinForms.ToolStripMenuItem("Enabled");
            enabledItem.CheckOnClick = true;
            enabledItem.Checked = Settings.Enabled;
            enabledItem.Click += delegate { SetEnabled(enabledItem.Checked); };
            WinForms.ToolStripMenuItem refresh = new WinForms.ToolStripMenuItem("Check battery now");
            refresh.Click += delegate { RefreshBattery(); };
            WinForms.ToolStripMenuItem exit = new WinForms.ToolStripMenuItem("Exit");
            exit.Click += delegate { ExitApp(); };
            menu.Items.Add(open);
            menu.Items.Add(new WinForms.ToolStripSeparator());
            menu.Items.Add(batteryItem);
            menu.Items.Add(new WinForms.ToolStripSeparator());
            menu.Items.Add(enabledItem);
            menu.Items.Add(refresh);
            menu.Items.Add(new WinForms.ToolStripSeparator());
            menu.Items.Add(exit);

            tray = new WinForms.NotifyIcon();
            tray.Icon = new Drawing.Icon(AppIcon, WinForms.SystemInformation.SmallIconSize);
            tray.Text = "MD102 Control";
            tray.ContextMenuStrip = menu;
            tray.MouseClick += delegate(object s, WinForms.MouseEventArgs e) { if (e.Button == WinForms.MouseButtons.Left) ShowSettings(); };
            tray.Visible = true;

            // Engine
            engine = new MouseEngine(ui);
            engine.Enabled = Settings.Enabled;
            engine.DebounceMs = Settings.DebounceEnabled ? Settings.DebounceMs : 0;
            engine.ShiftSideways = Settings.SidewaysWithShift;
            engine.ReverseSideways = Settings.ReverseSideways;
            engine.Stats = Stats;
            engine.PrecisionRequest += OnPrecision;
            engine.TestAction += delegate(string source, string result) { if (window != null) window.OnTestAction(source, result); };
            engine.TestScroll += delegate(int physical, int sent, bool horizontal) { if (window != null) window.OnTestScroll(physical, sent, horizontal); };
            engine.Start();

            foreground = new ForegroundWatcher();
            foreground.Changed += OnForeground;

            if (Settings.Enabled) WindowsMouse.ApplyGlobals(Settings);
            foreground.Poll();
            UpdateActiveProfile();

            batteryTimer = new DispatcherTimer();
            batteryTimer.Interval = TimeSpan.FromMinutes(5);
            batteryTimer.Tick += delegate { RefreshBattery(); };
            batteryTimer.Start();
            RefreshBattery();

            // A second launch of the exe opens this window; "--exit" closes the app cleanly.
            Thread listener = new Thread(delegate()
            {
                try
                {
                    WaitHandle[] signals = new WaitHandle[] { showSignal, exitSignal };
                    while (true)
                    {
                        int which = WaitHandle.WaitAny(signals);
                        if (which == 1)
                        {
                            ui.Post(delegate { ExitApp(); }, null);
                            return;
                        }
                        ui.Post(delegate { ShowSettings(); }, null);
                    }
                }
                catch
                {
                }
            });
            listener.IsBackground = true;
            listener.Start();

            if (SettingsStore.CarriedOver)
            {
                tray.ShowBalloonTip(6000, "MD102 Control " + Version,
                    "Your settings from the previous version were carried over.", WinForms.ToolTipIcon.Info);
            }

            if (!engine.HookActive)
            {
                tray.ShowBalloonTip(8000, "MD102 Control",
                    "Couldn't start the mouse hook, so buttons, gestures and scrolling tricks won't work. Pointer settings still apply.",
                    WinForms.ToolTipIcon.Warning);
            }

            if (!startHidden) ShowSettings();
        }

        static Drawing.Icon LoadIcon()
        {
            try
            {
                Drawing.Icon icon = Drawing.Icon.ExtractAssociatedIcon(WinForms.Application.ExecutablePath);
                if (icon != null) return icon;
            }
            catch
            {
            }
            return Drawing.SystemIcons.Application;
        }

        // ------------------------------------------------------------ helpers

        public string SettingsPath
        {
            get { return SettingsStore.FilePath; }
        }

        public BatteryStatus BatteryNow
        {
            get { return battery; }
        }

        public bool HookActive
        {
            get { return engine.HookActive; }
        }

        public bool PrecisionOn
        {
            get { return precisionOn; }
        }

        public Profile ActiveProfile
        {
            get { return active ?? Settings.Default; }
        }

        public string ActiveExe
        {
            get { return activeExe; }
        }

        public void SetTestArea(bool on, IntPtr hwnd, int left, int top, int right, int bottom)
        {
            engine.SetTestArea(on, hwnd, left, top, right, bottom);
        }

        public void FillFromWindows(Profile p)
        {
            p.PointerSpeed = Original.Speed;
            p.EnhancePrecision = Original.Accel[2] != 0;
            p.ScrollLines = (Original.ScrollLines == -1 || (Original.ScrollLines >= 1 && Original.ScrollLines <= 100)) ? Original.ScrollLines : 3;
        }

        /// <summary>Replace all settings with imported ones (keeps the same object the UI and engine use).</summary>
        public void ReplaceSettings(AppSettings imported)
        {
            foreach (FieldInfo f in typeof(AppSettings).GetFields(BindingFlags.Public | BindingFlags.Instance))
            {
                f.SetValue(Settings, f.GetValue(imported));
            }
            Settings.Initialized = true;
            Settings.Repair();
            SettingsStore.Save(Settings);
            if (Settings.Enabled) WindowsMouse.ApplyGlobals(Settings);
            engine.Enabled = Settings.Enabled;
            engine.DebounceMs = Settings.DebounceEnabled ? Settings.DebounceMs : 0;
            Stats.Enabled = Settings.StatsEnabled;
            InputSender.ClassicSidewaysApps = Settings.ClassicSidewaysApps;
            engine.ShiftSideways = Settings.SidewaysWithShift;
            engine.ReverseSideways = Settings.ReverseSideways;
            enabledItem.Checked = Settings.Enabled;
            UpdateActiveProfile();
            RefreshBattery();
        }

        public void RequestSave()
        {
            saveTimer.Stop();
            saveTimer.Start();
        }

        public void ResetStats()
        {
            Stats.Reset();
            StatsStore.Save(Stats);
        }

        // --------------------------------------------------- active profile

        // Only needed for the "where you click most" stat now: no settings change per app.
        void OnForeground(string exe, uint pid)
        {
            activeExe = exe;
            engine.CurrentApp = exe;
        }

        /// <summary>Apply the (single) settings set to Windows and the engine.</summary>
        public void UpdateActiveProfile()
        {
            if (exiting) return;
            active = Settings.Default;
            active.PassThrough = false; // per-app idea; never on with one set of settings
            engine.Profile = active;
            if (Settings.Enabled) WindowsMouse.ApplyProfile(active, PointerOverride());
            UpdateTrayText();
        }

        public void ProfileEdited()
        {
            RequestSave();
            UpdateActiveProfile();
        }

        public void GlobalsEdited()
        {
            RequestSave();
            engine.DebounceMs = Settings.DebounceEnabled ? Settings.DebounceMs : 0;
            Stats.Enabled = Settings.StatsEnabled;
            InputSender.ClassicSidewaysApps = Settings.ClassicSidewaysApps;
            engine.ShiftSideways = Settings.SidewaysWithShift;
            engine.ReverseSideways = Settings.ReverseSideways;
            if (Settings.Enabled)
            {
                WindowsMouse.ApplyGlobals(Settings);
                if (precisionOn && active != null) WindowsMouse.ApplyProfile(active, PointerOverride());
            }
        }

        // ---------------------------------------------------- precision mode

        int PointerOverride()
        {
            return precisionOn ? Settings.PrecisionSpeed : 0;
        }

        void OnPrecision(int mode)
        {
            bool on = mode == 2 ? !precisionOn : mode == 1;
            if (on == precisionOn) return;
            precisionOn = on;
            if (Settings.Enabled && active != null) WindowsMouse.ApplyProfile(active, PointerOverride());
            UpdateTrayText();
        }

        public void SetEnabled(bool on)
        {
            Settings.Enabled = on;
            if (!on) precisionOn = false;
            engine.Enabled = on;
            if (on)
            {
                WindowsMouse.ApplyGlobals(Settings);
                if (active != null) WindowsMouse.ApplyProfile(active, PointerOverride());
            }
            else
            {
                WindowsMouse.Restore(Original);
            }
            enabledItem.Checked = on;
            RequestSave();
            UpdateTrayText();
            if (window != null) window.SyncEnabled();
        }

        // ------------------------------------------------------------ battery

        public void RefreshBattery()
        {
            if (batteryBusy) return;
            batteryBusy = true;
            string match = Settings.DeviceName;
            ThreadPool.QueueUserWorkItem(delegate
            {
                BatteryStatus b = Battery.Read(match);
                ui.Post(delegate { OnBattery(b); }, null);
            });
        }

        void OnBattery(BatteryStatus b)
        {
            batteryBusy = false;
            battery = b;
            if (b.Percent >= 0)
            {
                Stats.Battery(b.Percent);
                batteryItem.Text = "Battery: " + b.Percent + "%";
                if (Settings.LowBatteryAlert && b.Percent <= Settings.LowBatteryPercent && !lowWarned)
                {
                    lowWarned = true;
                    tray.ShowBalloonTip(10000, "MD102 battery low",
                        "Your mouse battery is at " + b.Percent + "%. Swap in a fresh AA battery soon.", WinForms.ToolTipIcon.Warning);
                }
                if (b.Percent > Settings.LowBatteryPercent + 5) lowWarned = false;
            }
            else
            {
                batteryItem.Text = b.DeviceFound ? "Battery: not reported" : "Battery: mouse not found";
            }
            UpdateTrayText();
            if (window != null) window.ShowBattery(b);
        }

        // --------------------------------------------------------------- tray

        void UpdateTrayText()
        {
            string text = "MD102 Control";
            if (!Settings.Enabled) text += " (paused)";
            if (precisionOn) text += " (precision)";
            if (battery.Percent >= 0) text += " - battery " + battery.Percent + "%";
            if (text.Length > 63) text = text.Substring(0, 63);
            tray.Text = text;
        }

        public void ShowSettings()
        {
            if (exiting) return;
            releaseTimer.Stop();
            if (window == null) window = new MainWindow(this);
            if (!window.IsVisible) window.Show();
            if (window.WindowState == System.Windows.WindowState.Minimized) window.WindowState = System.Windows.WindowState.Normal;
            window.Activate();
        }

        public void OnSettingsHidden()
        {
            engine.SetTestArea(false, IntPtr.Zero, 0, 0, 0, 0);
            if (Stats.TakeDirty()) StatsStore.Save(Stats);
            releaseTimer.Stop();
            releaseTimer.Start();
            if (!Settings.TrayHintShown)
            {
                Settings.TrayHintShown = true;
                RequestSave();
                tray.ShowBalloonTip(6000, "MD102 Control is still running",
                    "It keeps working from the tray (near the clock). Right-click the icon to exit.", WinForms.ToolTipIcon.Info);
            }
        }

        public void ExitApp()
        {
            if (exiting) return;
            exiting = true;
            try { engine.Dispose(); } catch { }
            try { foreground.Dispose(); } catch { }
            batteryTimer.Stop();
            saveTimer.Stop();
            statsTimer.Stop();
            releaseTimer.Stop();
            SettingsStore.Save(Settings);
            StatsStore.Save(Stats);
            if (Settings.RestoreOnExit) WindowsMouse.Restore(Original);
            tray.Visible = false;
            tray.Dispose();
            if (window != null)
            {
                window.AllowClose();
                window.Close();
            }
            System.Windows.Application.Current.Shutdown();
        }

        /// <summary>Last-chance cleanup if something crashes.</summary>
        public void EmergencyRestore()
        {
            try { engine.Stop(); } catch { }
            try { WindowsMouse.Restore(Original); } catch { }
            try { StatsStore.Save(Stats); } catch { }
            try { tray.Visible = false; } catch { }
        }
    }
}
