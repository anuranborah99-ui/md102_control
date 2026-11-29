// MD102 Control - the main window: side navigation and page host.
// The pages are in Pages.cs, the Playground in Playground.cs.
// One set of settings applies to every app (no per-app profiles).

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace MD102Control
{
    internal interface ITestPad
    {
        FrameworkElement Area { get; }
        void OnTestAction(string source, string result);
        void OnTestScroll(int physical, int sent, bool horizontal);
    }

    internal sealed partial class MainWindow : Window
    {
        readonly TrayApp app;
        bool allowClose, loading;

        TextBlock sideBattery;
        CheckBox enabledSwitch;
        ContentControl host;
        readonly Dictionary<string, RadioButton> nav = new Dictionary<string, RadioButton>();
        string page = "playground";
        Playground playground;
        ITestPad pad;
        TextBlock sidewaysInfo;
        readonly DispatcherTimer testTimer, refreshTimer;

        public MainWindow(TrayApp app)
        {
            this.app = app;
            Title = "MD102 Control";
            Width = 1320;
            Height = 860;
            MinWidth = 1020;
            MinHeight = 640;
            Background = Ui.Bg;
            Foreground = Ui.Text;
            FontFamily = Ui.Font;
            FontSize = 14;
            UseLayoutRounding = true;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            try
            {
                Icon = Imaging.CreateBitmapSourceFromHIcon(app.AppIcon.Handle, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
            }
            catch
            {
            }

            Grid root = new Grid();
            root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(264) });
            root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            root.Children.Add(BuildSidebar());
            host = new ContentControl();
            host.Focusable = false;
            Grid.SetColumn(host, 1);
            root.Children.Add(host);
            Content = root;

            // WPF lists scroll a full step for every wheel message, however small, so
            // smooth scrolling made them race. Scroll by the real amount instead.
            AddHandler(UIElement.PreviewMouseWheelEvent, new MouseWheelEventHandler(OnAnyWheel));

            SourceInitialized += delegate
            {
                IntPtr hwnd = new WindowInteropHelper(this).Handle;
                int on = 1;
                if (Native.DwmSetWindowAttribute(hwnd, 20, ref on, 4) != 0) Native.DwmSetWindowAttribute(hwnd, 19, ref on, 4);
                HwndSource src = HwndSource.FromHwnd(hwnd);
                if (src != null) src.AddHook(WndProc);
            };

            // Timers only run while the window is on screen.
            testTimer = new DispatcherTimer();
            testTimer.Interval = TimeSpan.FromMilliseconds(150);
            testTimer.Tick += delegate { UpdateTestArea(); };

            refreshTimer = new DispatcherTimer();
            refreshTimer.Interval = TimeSpan.FromSeconds(2);
            refreshTimer.Tick += delegate
            {
                if (WindowState == WindowState.Minimized) return;
                if (playground != null) playground.Refresh();
                if (sidewaysInfo != null) sidewaysInfo.Text = InputSender.LastSideways;
            };

            IsVisibleChanged += delegate
            {
                if (IsVisible)
                {
                    testTimer.Start();
                    refreshTimer.Start();
                    SyncEnabled();
                    app.UpdateActiveProfile();
                    if (playground != null) playground.Refresh();
                }
                else
                {
                    testTimer.Stop();
                    refreshTimer.Stop();
                    if (!allowClose) app.OnSettingsHidden();
                }
            };

            ShowBattery(app.BatteryNow);
            Navigate("playground");
        }

        // ================================================================ API

        /// <summary>The settings being edited: always the single (Default) set.</summary>
        public Profile SelectedProfile
        {
            get { return app.Settings.Default; }
        }

        public void AllowClose()
        {
            allowClose = true;
            testTimer.Stop();
            refreshTimer.Stop();
        }

        public void SyncEnabled()
        {
            loading = true;
            enabledSwitch.IsChecked = app.Settings.Enabled;
            loading = false;
        }

        public void ShowBattery(BatteryStatus b)
        {
            if (sideBattery == null) return;
            if (!b.Checked) sideBattery.Text = "Checking battery...";
            else if (b.Percent >= 0) sideBattery.Text = "ASUS MD102 - battery " + b.Percent + "%";
            else sideBattery.Text = b.DeviceFound ? "Battery level not reported" : "Mouse not found over Bluetooth";
            if (page == "battery" && IsVisible) Navigate("battery");
        }

        public void OnTestAction(string source, string result)
        {
            if (pad != null) pad.OnTestAction(source, result);
        }

        public void OnTestScroll(int physical, int sent, bool horizontal)
        {
            if (pad != null) pad.OnTestScroll(physical, sent, horizontal);
        }

        // ============================================================ sidebar

        FrameworkElement BuildSidebar()
        {
            Border side = new Border();
            side.Background = Ui.Side;
            side.Padding = new Thickness(12, 20, 12, 16);
            DockPanel dp = new DockPanel();
            dp.LastChildFill = true;
            side.Child = dp;

            // bottom: enabled switch + battery
            Grid eg = new Grid();
            eg.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            eg.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            StackPanel et = new StackPanel();
            et.Children.Add(Ui.T("Enabled", 14, Ui.Text, FontWeights.Medium));
            sideBattery = Ui.T("", 12, Ui.Muted);
            et.Children.Add(sideBattery);
            eg.Children.Add(et);
            enabledSwitch = Ui.Switch(app.Settings.Enabled, "Enabled", delegate(bool on)
            {
                if (!loading) app.SetEnabled(on);
            });
            Grid.SetColumn(enabledSwitch, 1);
            eg.Children.Add(enabledSwitch);
            Border en = new Border();
            en.Background = Ui.Surface;
            en.CornerRadius = new CornerRadius(20);
            en.Padding = new Thickness(16, 12, 14, 12);
            en.Child = eg;
            DockPanel.SetDock(en, Dock.Bottom);
            dp.Children.Add(en);

            StackPanel top = new StackPanel();
            Border logo = new Border();
            logo.Width = 36;
            logo.Height = 36;
            logo.CornerRadius = new CornerRadius(12);
            logo.Background = Ui.PrimaryContainer;
            logo.Child = Ui.Icon(Ui.IcoMouse, 18, Ui.OnTonal);
            StackPanel names = new StackPanel();
            names.Margin = new Thickness(12, 0, 0, 0);
            names.VerticalAlignment = VerticalAlignment.Center;
            names.Children.Add(Ui.T("MD102 Control", 15, Ui.Text, FontWeights.SemiBold));
            names.Children.Add(Ui.T("v" + TrayApp.Version + " - open source", 12, Ui.Muted));
            StackPanel brand = Ui.HStack(logo, names);
            brand.Margin = new Thickness(12, 4, 0, 20);
            top.Children.Add(brand);

            AddNav(top, "playground", "Playground", Ui.IcoGrid);
            AddNav(top, "pointer", "Pointer", Ui.IcoPointer);
            AddNav(top, "scrolling", "Scrolling", Ui.IcoScroll);
            AddNav(top, "buttons", "Buttons", Ui.IcoMouse);
            AddNav(top, "gestures", "Gestures", Ui.IcoGesture);
            AddNav(top, "battery", "Battery & DPI", Ui.IcoBattery);
            AddNav(top, "general", "General", Ui.IcoGear);
            AddNav(top, "about", "About", Ui.IcoInfo);

            ScrollViewer sv = new ScrollViewer();
            sv.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
            sv.Content = top;
            dp.Children.Add(sv);
            return side;
        }

        void AddNav(Panel parent, string key, string text, string icon)
        {
            RadioButton r = new RadioButton();
            r.GroupName = "nav";
            Style st = Ui.GetStyle("M3Nav");
            if (st != null) r.Style = st;
            TextBlock label = new TextBlock();
            label.Text = text;
            label.Margin = new Thickness(12, 0, 0, 0);
            label.VerticalAlignment = VerticalAlignment.Center;
            r.Content = Ui.HStack(Ui.Icon(icon, 18, null), label);
            r.Checked += delegate
            {
                if (!loading) Navigate(key);
            };
            nav[key] = r;
            parent.Children.Add(r);
        }

        // ========================================================= navigation

        public void Navigate(string key)
        {
            page = key;
            loading = true;
            RadioButton r;
            if (nav.TryGetValue(key, out r)) r.IsChecked = true;
            loading = false;

            pad = null;
            playground = null;
            sidewaysInfo = null;
            FrameworkElement content;
            switch (key)
            {
                case "pointer": content = PointerPage(); break;
                case "scrolling": content = ScrollingPage(); break;
                case "buttons": content = ButtonsPage(); break;
                case "gestures": content = GesturesPage(); break;
                case "battery": content = BatteryPage(); break;
                case "general": content = GeneralPage(); break;
                case "about": content = AboutPage(); break;
                default:
                    playground = new Playground(app, this);
                    content = playground;
                    break;
            }
            host.Content = content;
            UpdateTestArea();
        }

        /// <summary>Tell the engine where the visible test pad is, so actions there are shown, not run.</summary>
        void UpdateTestArea()
        {
            IntPtr hwnd = new WindowInteropHelper(this).Handle;
            try
            {
                FrameworkElement area = pad == null ? null : pad.Area;
                if (area != null && !allowClose && IsVisible && WindowState != WindowState.Minimized && area.IsVisible &&
                    hwnd != IntPtr.Zero && PresentationSource.FromVisual(area) != null && area.ActualWidth > 0)
                {
                    Point a = area.PointToScreen(new Point(0, 0));
                    Point b = area.PointToScreen(new Point(area.ActualWidth, area.ActualHeight));
                    app.SetTestArea(true, hwnd, (int)Math.Min(a.X, b.X), (int)Math.Min(a.Y, b.Y), (int)Math.Max(a.X, b.X), (int)Math.Max(a.Y, b.Y));
                    return;
                }
            }
            catch
            {
            }
            app.SetTestArea(false, hwnd, 0, 0, 0, 0);
        }

        /// <summary>
        /// Scroll the list under the pointer in proportion to the wheel amount, using the
        /// lines-per-notch setting (so the app matches your settings).
        /// </summary>
        void OnAnyWheel(object sender, MouseWheelEventArgs e)
        {
            if ((Keyboard.Modifiers & (ModifierKeys.Control | ModifierKeys.Shift)) != 0) return; // zoom / sideways: handled by the Playground
            if (e.Delta == 0) return;
            ScrollViewer sv = FindScroller(e.OriginalSource as DependencyObject, e.Delta);
            if (sv == null) return;
            int lines = SystemParameters.WheelScrollLines;
            double perNotch = lines < 0 ? sv.ViewportHeight : Math.Max(1, lines) * 16.0;
            sv.ScrollToVerticalOffset(sv.VerticalOffset - e.Delta / 120.0 * perNotch);
            e.Handled = true;
        }

        static ScrollViewer FindScroller(DependencyObject d, int delta)
        {
            while (d != null)
            {
                ScrollViewer sv = d as ScrollViewer;
                if (sv != null && sv.ScrollableHeight > 0 && sv.VerticalScrollBarVisibility != ScrollBarVisibility.Disabled)
                {
                    bool canMove = delta > 0 ? sv.VerticalOffset > 0 : sv.VerticalOffset < sv.ScrollableHeight;
                    if (canMove) return sv;
                }
                d = d is Visual ? VisualTreeHelper.GetParent(d) : LogicalTreeHelper.GetParent(d);
            }
            return null;
        }

        // WPF has no sideways-wheel event, so pass WM_MOUSEHWHEEL to the scroll test pad.
        IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            if (msg == 0x020E) // WM_MOUSEHWHEEL
            {
                int delta = (short)((wParam.ToInt64() >> 16) & 0xFFFF);
                ScrollPad sp = pad as ScrollPad;
                if (sp != null && sp.ScrollSideways(delta)) handled = true;
                else if (playground != null && playground.ScrollSideways(delta)) handled = true;
            }
            return IntPtr.Zero;
        }

        protected override void OnClosing(CancelEventArgs e)
        {
            if (!allowClose)
            {
                e.Cancel = true;
                Hide();
                return;
            }
            base.OnClosing(e);
        }

        // ============================================================= dialogs

        public bool Confirm(string text)
        {
            return MessageBox.Show(this, text, "MD102 Control", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes;
        }

        public void Info(string text)
        {
            MessageBox.Show(this, text, "MD102 Control", MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }
}
