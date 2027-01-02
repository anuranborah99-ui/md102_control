// MD102 Control - the settings pages. Each page is rebuilt from the selected
// settings whenever you open a page, and every change applies at once, in every app.

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace MD102Control
{
    internal sealed partial class MainWindow
    {
        static readonly string[] AccelNames = new string[] { "", "Gentle", "Light", "Medium", "Strong", "Very strong" };

        // ============================================================ frame

        static string ProfileLine(bool hasPad)
        {
            return "Applies to every app" + (hasPad ? "  -  try every change on the test pad" : "");
        }

        FrameworkElement PageFrame(string icon, string title, string subtitle, FrameworkElement settings, ITestPad testPad)
        {
            Grid g = new Grid();
            g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            g.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            Border tile = new Border();
            tile.Width = 64;
            tile.Height = 64;
            tile.CornerRadius = new CornerRadius(20);
            tile.Background = Ui.Tonal;
            tile.Child = Ui.Icon(icon, 30, Ui.OnTonal);
            StackPanel tt = new StackPanel();
            tt.Margin = new Thickness(20, 0, 0, 0);
            tt.VerticalAlignment = VerticalAlignment.Center;
            tt.Children.Add(Ui.T(title, 30, Ui.Text, FontWeights.SemiBold));
            TextBlock sub = Ui.T(subtitle, 14, Ui.Muted);
            sub.Margin = new Thickness(0, 4, 0, 0);
            tt.Children.Add(sub);
            StackPanel head = Ui.HStack(tile, tt);
            head.Margin = new Thickness(32, 28, 32, 18);
            g.Children.Add(head);

            Grid body = new Grid();
            body.Margin = new Thickness(32, 0, 32, 24);
            Grid.SetRow(body, 1);
            ScrollViewer sv = new ScrollViewer();
            sv.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
            sv.HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled;
            sv.Padding = new Thickness(0, 0, 14, 0);
            sv.Content = settings;
            body.Children.Add(sv);
            if (testPad != null)
            {
                body.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star), MinWidth = 420 });
                body.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(24) });
                body.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(400) });
                FrameworkElement padEl = (FrameworkElement)testPad;
                Grid.SetColumn(padEl, 2);
                body.Children.Add(padEl);
                pad = testPad;
            }
            g.Children.Add(body);
            return g;
        }

        ActionPicker Picker(ActionBinding b)
        {
            return new ActionPicker(b, delegate { app.ProfileEdited(); });
        }

        FrameworkElement LabeledPicker(string label, ActionBinding b)
        {
            Grid g = new Grid();
            g.Margin = new Thickness(0, 6, 0, 0);
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(120) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            TextBlock t = Ui.T(label, 14, Ui.Soft);
            t.VerticalAlignment = VerticalAlignment.Center;
            g.Children.Add(t);
            ActionPicker p = Picker(b);
            Grid.SetColumn(p, 1);
            g.Children.Add(p);
            return g;
        }

        /// <summary>A card with a switch, and pickers underneath that only work while it's on.</summary>
        Border SwitchWithPickers(string title, string sub, bool on, Action<bool> set, string[] labels, ActionBinding[] bindings)
        {
            StackPanel inner = new StackPanel();
            inner.Margin = new Thickness(0, 10, 0, 0);
            for (int i = 0; i < labels.Length; i++) inner.Children.Add(LabeledPicker(labels[i], bindings[i]));
            inner.IsEnabled = on;
            CheckBox sw = Ui.Switch(on, title, delegate(bool v)
            {
                inner.IsEnabled = v;
                set(v);
                app.ProfileEdited();
            });
            StackPanel all = new StackPanel();
            all.Children.Add(Ui.RowContent(title, sub, sw));
            all.Children.Add(inner);
            Border b = Ui.Card(all);
            b.Margin = new Thickness(0, 0, 0, 10);
            return b;
        }

        Border SwitchRow(string title, string sub, bool on, Action<bool> set)
        {
            return Ui.Row(title, sub, Ui.Switch(on, title, delegate(bool v)
            {
                set(v);
                app.ProfileEdited();
            }));
        }

        // ============================================================ pointer

        FrameworkElement PointerPage()
        {
            Profile p = SelectedProfile;
            StackPanel s = new StackPanel();
            Slider sl;

            s.Children.Add(Ui.Section("Pointer"));
            s.Children.Add(Ui.RowBelow("Pointer speed", "Windows' speed, applied on top of the mouse's own DPI (800 / 1000 / 1600)",
                Ui.SliderWithValue(1, 20, 1, p.PointerSpeed, v => v + " / 20" + (v == 10 ? "  (default)" : ""),
                    v => { p.PointerSpeed = v; app.ProfileEdited(); }, out sl)));
            s.Children.Add(SwitchRow("Enhance pointer precision", "Acceleration: fast moves travel further. Many gamers and designers turn this off.",
                p.EnhancePrecision, v => p.EnhancePrecision = v));

            s.Children.Add(Ui.Section("Precision mode"));
            s.Children.Add(Ui.RowBelow("Pointer speed in precision mode",
                "For fine work. Set a button to \"Precision mode while held\" or \"Precision mode on / off\" on the Buttons page.",
                Ui.SliderWithValue(1, 20, 1, app.Settings.PrecisionSpeed, v => v + " / 20",
                    v => { app.Settings.PrecisionSpeed = v; app.GlobalsEdited(); }, out sl)));

            s.Children.Add(Ui.Note("The DPI itself is changed on the mouse: hold the left button and the wheel together for 3 seconds."));
            return PageFrame(Ui.IcoPointer, "Pointer", ProfileLine(true), s, new PointerPad(app));
        }

        // ========================================================== scrolling

        FrameworkElement ScrollingPage()
        {
            Profile p = SelectedProfile;
            StackPanel s = new StackPanel();
            Slider sl;

            s.Children.Add(Ui.Section("Direction & feel"));
            s.Children.Add(SwitchRow("Reverse scrolling", "Natural direction, like a phone", p.ReverseScroll, v => p.ReverseScroll = v));

            FrameworkElement glide = Ui.SliderWithValue(60, 400, 10, p.SmoothMs, v => v + " ms glide",
                v => { p.SmoothMs = v; app.ProfileEdited(); }, out sl);
            glide.IsEnabled = p.SmoothScroll;
            StackPanel smooth = new StackPanel();
            smooth.Children.Add(Ui.RowContent("Smooth scrolling", "Glides instead of jumping", Ui.Switch(p.SmoothScroll, "Smooth scrolling", delegate(bool v)
            {
                p.SmoothScroll = v;
                glide.IsEnabled = v;
                app.ProfileEdited();
            })));
            glide.Margin = new Thickness(0, 12, 0, 0);
            smooth.Children.Add(glide);
            Border smoothCard = Ui.Card(smooth);
            smoothCard.Margin = new Thickness(0, 0, 0, 10);
            s.Children.Add(smoothCard);

            FrameworkElement strength = Ui.SliderWithValue(1, 5, 1, p.AccelerationStrength, v => AccelNames[Math.Max(1, Math.Min(5, v))],
                v => { p.AccelerationStrength = v; app.ProfileEdited(); }, out sl);
            strength.IsEnabled = p.ScrollAcceleration;
            StackPanel accel = new StackPanel();
            accel.Children.Add(Ui.RowContent("Scroll acceleration", "Spin the wheel fast to scroll much further", Ui.Switch(p.ScrollAcceleration, "Scroll acceleration", delegate(bool v)
            {
                p.ScrollAcceleration = v;
                strength.IsEnabled = v;
                app.ProfileEdited();
            })));
            strength.Margin = new Thickness(0, 12, 0, 0);
            accel.Children.Add(strength);
            Border accelCard = Ui.Card(accel);
            accelCard.Margin = new Thickness(0, 0, 0, 10);
            s.Children.Add(accelCard);

            s.Children.Add(Ui.Section("Sideways"));
            s.Children.Add(Ui.Row("Shift + wheel scrolls sideways", "Works in every app. Wheel up goes left, like in browsers.",
                Ui.Switch(app.Settings.SidewaysWithShift, "Shift + wheel scrolls sideways", delegate(bool v)
                {
                    app.Settings.SidewaysWithShift = v;
                    app.GlobalsEdited();
                })));
            s.Children.Add(Ui.Row("Reverse sideways direction", "Wheel up goes right instead. Also flips sideways scrolling from other mice and touchpads.",
                Ui.Switch(app.Settings.ReverseSideways, "Reverse sideways direction", delegate(bool v)
                {
                    app.Settings.ReverseSideways = v;
                    app.GlobalsEdited();
                })));
            sidewaysInfo = Ui.T(InputSender.LastSideways, 13, Ui.Soft);
            s.Children.Add(Ui.RowBelow("Last sideways scroll", "What happened the last time you scrolled sideways in another app. Updates every 2 seconds.", sidewaysInfo));
            s.Children.Add(Ui.Note("No keyboard? On the Buttons page, turn on \"Hold Forward and scroll\" and set Scroll left / Scroll right."));

            s.Children.Add(Ui.RowBelow("Apps that need classic sideways scrolling",
                "Excel, Word and some other programs ignore the normal sideways-scroll message, so these get scroll-bar messages instead. " +
                "Program names, comma separated. Excel, Word and PowerPoint always use Office's own scroll command.",
                Ui.Box(app.Settings.ClassicSidewaysApps, 460, delegate(string text)
                {
                    app.Settings.ClassicSidewaysApps = text;
                    app.GlobalsEdited();
                })));

            s.Children.Add(Ui.Section("Speed"));
            s.Children.Add(Ui.RowBelow("Scroll speed", "Multiplies every notch.",
                Ui.SliderWithValue(25, 1000, 25, p.ScrollSpeedPercent, v => v + "%" + (v == 100 ? "  (normal)" : ""),
                    v => { p.ScrollSpeedPercent = v; app.ProfileEdited(); }, out sl)));

            FrameworkElement lines = Ui.Stepper(1, 100, 1, p.ScrollLines > 0 ? p.ScrollLines : 3, v => v + (v == 1 ? " line" : " lines"),
                v => { p.ScrollLines = v; app.ProfileEdited(); });
            lines.IsEnabled = p.ScrollLines > 0;
            s.Children.Add(Ui.Row("Lines per wheel notch", "The base amount, saved the same way as Windows Settings", lines));
            s.Children.Add(Ui.Row("One screen at a time", "Each notch jumps a whole page", Ui.Switch(p.ScrollLines < 0, "One screen at a time", delegate(bool v)
            {
                p.ScrollLines = v ? -1 : 3;
                lines.IsEnabled = !v;
                app.ProfileEdited();
            })));

            s.Children.Add(Ui.Note("A few older programs treat every small step as a full notch, so smooth scrolling feels too fast there. " +
                "Windows doesn't say which mouse moved, so these also affect a touchpad's scrolling."));
            return PageFrame(Ui.IcoScroll, "Scrolling", ProfileLine(true), s, new ScrollPad());
        }

        // ============================================================ buttons

        FrameworkElement ButtonsPage()
        {
            Profile p = SelectedProfile;
            StackPanel s = new StackPanel();

            s.Children.Add(Ui.Section("Side buttons"));
            s.Children.Add(Ui.RowBelow("Back button", "The side button nearer your wrist", Picker(p.BackButton)));
            s.Children.Add(Ui.RowBelow("Back - long press", "Hold, then let go", Picker(p.BackLong)));
            s.Children.Add(Ui.RowBelow("Forward button", "The side button nearer the front", Picker(p.ForwardButton)));
            s.Children.Add(Ui.RowBelow("Forward - long press", "Hold, then let go", Picker(p.ForwardLong)));
            s.Children.Add(SwitchWithPickers("Hold Back and scroll", "A quick press still does the button's normal action", p.BackHoldScroll,
                v => p.BackHoldScroll = v, new string[] { "Scroll up", "Scroll down" }, new ActionBinding[] { p.BackHoldUp, p.BackHoldDown }));
            s.Children.Add(SwitchWithPickers("Hold Forward and scroll", "A quick press still does the button's normal action", p.ForwardHoldScroll,
                v => p.ForwardHoldScroll = v, new string[] { "Scroll up", "Scroll down" }, new ActionBinding[] { p.ForwardHoldUp, p.ForwardHoldDown }));

            s.Children.Add(Ui.Section("Wheel button"));
            s.Children.Add(Ui.RowBelow("Wheel click", null, Picker(p.WheelClick)));
            s.Children.Add(Ui.RowBelow("Wheel - long press", "Hold, then let go", Picker(p.WheelLong)));
            s.Children.Add(SwitchWithPickers("Hold the wheel and scroll", null, p.WheelHoldScroll,
                v => p.WheelHoldScroll = v, new string[] { "Scroll up", "Scroll down" }, new ActionBinding[] { p.WheelHoldUp, p.WheelHoldDown }));

            s.Children.Add(Ui.Section("Right button"));
            s.Children.Add(SwitchWithPickers("Hold right and scroll", "Normal right-click and right-drag still work", p.RightHoldScroll,
                v => p.RightHoldScroll = v, new string[] { "Scroll up", "Scroll down" }, new ActionBinding[] { p.RightHoldUp, p.RightHoldDown }));

            s.Children.Add(Ui.Section("Timing"));
            s.Children.Add(Ui.Row("Long press after", "How long to hold for the long-press action", Ui.Stepper(200, 3000, 50, p.LongPressMs, v => v + " ms",
                v => { p.LongPressMs = v; app.ProfileEdited(); })));
            s.Children.Add(Ui.Note("Custom shortcut: keys joined with +, e.g. Ctrl+Shift+Esc. Open program: notepad, a file or folder, or https://..."));
            return PageFrame(Ui.IcoMouse, "Buttons", ProfileLine(true), s, new ButtonPad(false));
        }

        // =========================================================== gestures

        FrameworkElement GesturesPage()
        {
            Profile p = SelectedProfile;
            StackPanel s = new StackPanel();
            s.Children.Add(SwitchWithPickers("Mouse gestures", "Hold the wheel button, move the mouse, then let go", p.GesturesEnabled,
                v => p.GesturesEnabled = v,
                new string[] { "Move up", "Move down", "Move left", "Move right" },
                new ActionBinding[] { p.GestureUp, p.GestureDown, p.GestureLeft, p.GestureRight }));
            s.Children.Add(Ui.Row("Minimum move", "How far to move before it counts as a gesture", Ui.Stepper(20, 400, 10, p.GestureDistance, v => v + " px",
                v => { p.GestureDistance = v; app.ProfileEdited(); })));
            s.Children.Add(Ui.Note("A short press without moving still does the Wheel click action. In browsers, gestures replace hold-and-drag auto-scroll " +
                "(turn gestures off if you prefer that)."));
            return PageFrame(Ui.IcoGesture, "Gestures", ProfileLine(true), s, new ButtonPad(true));
        }

        // ============================================================ battery

        FrameworkElement BatteryPage()
        {
            BatteryStatus b = app.BatteryNow;
            StatsSnapshot snap = app.Stats.Snapshot();
            StackPanel s = new StackPanel();

            // Battery card
            Grid bg = new Grid();
            bg.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            bg.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            bg.Children.Add(Ui.Ring(b.Percent >= 0 ? b.Percent / 100.0 : 0, 120, b.Percent >= 0 ? b.Percent + "%" : "--", "battery"));
            StackPanel info = new StackPanel();
            info.Margin = new Thickness(24, 0, 0, 0);
            info.VerticalAlignment = VerticalAlignment.Center;
            string name = b.DeviceFound ? b.DeviceName : "ASUS MD102";
            info.Children.Add(Ui.T(name, 20, Ui.Text, FontWeights.SemiBold));
            string status;
            if (!b.Checked) status = "Checking...";
            else if (b.Percent >= 0) status = "Checked at " + b.When.ToShortTimeString() + ", and every 5 minutes.";
            else if (b.DeviceFound) status = "Found, but Windows isn't reporting its battery yet. Battery level only comes through Bluetooth, not the USB dongle.";
            else status = "Not found. Pair it in Windows Settings > Bluetooth & devices: slide the switch underneath to Bluetooth, then hold the pairing button for 3 seconds.";
            TextBlock st = Ui.T(status, 13, Ui.Muted);
            st.Margin = new Thickness(0, 4, 0, 0);
            info.Children.Add(st);
            string left = snap.DaysLeft > 0 ? "About " + Math.Round(snap.DaysLeft) + " days left on this battery" : "Days left: still learning how fast this battery drains";
            TextBlock lt = Ui.T(left, 14, Ui.OnTonal);
            lt.Margin = new Thickness(0, 10, 0, 0);
            info.Children.Add(lt);
            Button check = Ui.Btn("Check now", Ui.Kind.Tonal, delegate { app.RefreshBattery(); });
            check.HorizontalAlignment = HorizontalAlignment.Left;
            check.Margin = new Thickness(0, 12, 0, 0);
            info.Children.Add(check);
            Grid.SetColumn(info, 1);
            bg.Children.Add(info);
            Border bc = Ui.Card(bg);
            bc.Margin = new Thickness(0, 0, 0, 10);
            s.Children.Add(bc);

            // History
            List<double> hist = new List<double>();
            foreach (int pv in snap.BatteryDays) hist.Add(pv);
            StackPanel hp = new StackPanel();
            hp.Children.Add(Ui.T("Battery over time", 15, Ui.Text, FontWeights.Medium));
            TextBlock hs = Ui.T(hist.Count < 2 ? "A line appears here after a couple of days." :
                "One reading per day, last " + hist.Count + " days" + (string.IsNullOrEmpty(snap.BatteryChanged) ? "" : "  -  new battery fitted " + snap.BatteryChanged), 13, Ui.Muted);
            hs.Margin = new Thickness(0, 2, 0, 12);
            hp.Children.Add(hs);
            hp.Children.Add(Ui.Spark(hist, 640, 110, Ui.Teal, Ui.TealBg));
            Border hc = Ui.Card(hp);
            hc.Margin = new Thickness(0, 0, 0, 10);
            s.Children.Add(hc);

            s.Children.Add(Ui.Section("Alerts"));
            FrameworkElement pct = Ui.Stepper(5, 50, 5, app.Settings.LowBatteryPercent, v => v + "%", v => { app.Settings.LowBatteryPercent = v; app.RequestSave(); });
            pct.IsEnabled = app.Settings.LowBatteryAlert;
            s.Children.Add(Ui.Row("Warn me when the battery is low", "A notification near the clock", Ui.Switch(app.Settings.LowBatteryAlert, "Low battery warning", delegate(bool v)
            {
                app.Settings.LowBatteryAlert = v;
                pct.IsEnabled = v;
                app.RequestSave();
            })));
            s.Children.Add(Ui.Row("Warn at", null, pct));
            s.Children.Add(Ui.Row("Bluetooth name to look for", "The mouse shows up in Windows as \"ASUS MD102\"",
                Ui.Box(app.Settings.DeviceName, 180, delegate(string text)
                {
                    app.Settings.DeviceName = text.Trim().Length == 0 ? "MD102" : text.Trim();
                    app.RequestSave();
                })));

            s.Children.Add(Ui.Section("DPI (sensor sensitivity)"));
            StackPanel dpi = new StackPanel();
            dpi.Children.Add(Ui.T("The MD102 keeps its DPI inside the mouse, and ASUS offers no way for apps to change it, so it's set on the mouse:", 14, Ui.Soft));
            TextBlock how = Ui.T("Hold the LEFT button and the WHEEL together for 3 seconds. Each time moves to the next step: 800 > 1000 > 1600. " +
                "The light blinks white once, twice or three times.", 14, Ui.Text, FontWeights.Medium);
            how.Margin = new Thickness(0, 10, 0, 0);
            dpi.Children.Add(how);
            Border dc = Ui.Card(dpi);
            dc.Margin = new Thickness(0, 0, 0, 10);
            s.Children.Add(dc);

            s.Children.Add(Ui.Section("What the light means"));
            StackPanel lights = new StackPanel();
            string[,] rows = new string[,]
            {
                { "Blue, flashing fast", "Bluetooth pairing mode" },
                { "Blue, steady", "Bluetooth connected" },
                { "Red, flashing", "Battery below 20%" },
                { "White, 1 / 2 / 3 blinks", "DPI set to 800 / 1000 / 1600" }
            };
            for (int i = 0; i < rows.GetLength(0); i++)
            {
                Grid r = new Grid();
                r.Margin = new Thickness(0, 4, 0, 4);
                r.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(220) });
                r.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                r.Children.Add(Ui.T(rows[i, 0], 14, Ui.Text));
                TextBlock m = Ui.T(rows[i, 1], 14, Ui.Muted);
                Grid.SetColumn(m, 1);
                r.Children.Add(m);
                lights.Children.Add(r);
            }
            Border lc = Ui.Card(lights);
            lc.Margin = new Thickness(0, 0, 0, 10);
            s.Children.Add(lc);
            return PageFrame(Ui.IcoBattery, "Battery & DPI", "Battery level comes from Windows over Bluetooth", s, null);
        }

        // ============================================================ general

        FrameworkElement GeneralPage()
        {
            AppSettings g = app.Settings;
            StackPanel s = new StackPanel();
            Slider sl;

            if (!app.HookActive)
            {
                Border warn = Ui.Card(Ui.T("The mouse hook couldn't start, so button actions, gestures and scrolling changes are off. Pointer settings still work. " +
                    "Try restarting the app, or running it as administrator.", 14, Ui.Warn));
                warn.Margin = new Thickness(0, 0, 0, 10);
                s.Children.Add(warn);
            }

            s.Children.Add(Ui.Section("Buttons"));
            s.Children.Add(Ui.Row("Swap left and right buttons", "For left-handed use", Ui.Switch(g.SwapButtons, "Swap buttons", delegate(bool v)
            {
                g.SwapButtons = v;
                app.GlobalsEdited();
            })));

            Border test = new Border();
            test.Background = Ui.Surface2;
            test.CornerRadius = new CornerRadius(12);
            test.Padding = new Thickness(14, 8, 14, 8);
            test.Cursor = Cursors.Hand;
            TextBlock testText = Ui.T("Double-click here to test", 13, Ui.Soft);
            test.Child = testText;
            test.MouseLeftButtonDown += delegate(object o, MouseButtonEventArgs e)
            {
                if (e.ClickCount != 2) return;
                bool ok = testText.Text != "It worked!";
                testText.Text = ok ? "It worked!" : "Double-click here to test";
                test.Background = ok ? Ui.TealBg : Ui.Surface2;
            };
            StackPanel dbl = new StackPanel();
            dbl.Children.Add(Ui.SliderWithValue(200, 900, 10, g.DoubleClickTime, v => v + " ms",
                v => { g.DoubleClickTime = v; app.GlobalsEdited(); }, out sl));
            test.Margin = new Thickness(0, 10, 0, 0);
            test.HorizontalAlignment = HorizontalAlignment.Left;
            dbl.Children.Add(test);
            s.Children.Add(Ui.RowBelow("Double-click speed", "Lower means you must click faster", dbl));

            s.Children.Add(Ui.Row("ClickLock", "Hold the left button briefly to lock it, so you can drag without holding", Ui.Switch(g.ClickLock, "ClickLock", delegate(bool v)
            {
                g.ClickLock = v;
                app.GlobalsEdited();
            })));
            s.Children.Add(Ui.Row("Show where the pointer is when I press Ctrl", null, Ui.Switch(g.FindPointerWithCtrl, "Find pointer with Ctrl", delegate(bool v)
            {
                g.FindPointerWithCtrl = v;
                app.GlobalsEdited();
            })));

            s.Children.Add(Ui.Section("Double-click fix"));
            FrameworkElement ms = Ui.Stepper(10, 250, 5, g.DebounceMs, v => v + " ms", v => { g.DebounceMs = v; app.GlobalsEdited(); });
            ms.IsEnabled = g.DebounceEnabled;
            s.Children.Add(Ui.Row("Ignore accidental double-clicks", "For a worn button that sometimes clicks twice", Ui.Switch(g.DebounceEnabled, "Double-click fix", delegate(bool v)
            {
                g.DebounceEnabled = v;
                ms.IsEnabled = v;
                app.GlobalsEdited();
            })));
            s.Children.Add(Ui.Row("Ignore second clicks within", "Try 40-80 ms. Too high blocks real fast double-clicks.", ms));

            s.Children.Add(Ui.Section("Playground stats"));
            s.Children.Add(Ui.Row("Count usage for the Playground", "Only counts: clicks, scrolling, distance, battery. Never what you click or type. Stored only on this PC.",
                Ui.Switch(g.StatsEnabled, "Count usage", delegate(bool v)
                {
                    g.StatsEnabled = v;
                    app.GlobalsEdited();
                })));
            Button reset = Ui.Btn("Reset stats", Ui.Kind.Outlined, null);
            reset.Click += delegate
            {
                if (!Confirm("Reset all Playground stats? Battery history is kept.")) return;
                app.ResetStats();
                Info("Stats reset.");
            };
            s.Children.Add(Ui.Row("Start counting again", null, reset));

            s.Children.Add(Ui.Section("App"));
            s.Children.Add(Ui.Row("Start with Windows", "Runs quietly in the tray", Ui.Switch(WindowsMouse.GetStartWithWindows(), "Start with Windows", delegate(bool v)
            {
                WindowsMouse.SetStartWithWindows(v);
            })));
            s.Children.Add(Ui.Row("Put Windows' mouse settings back when I exit", null, Ui.Switch(g.RestoreOnExit, "Restore on exit", delegate(bool v)
            {
                g.RestoreOnExit = v;
                app.RequestSave();
            })));

            s.Children.Add(Ui.Section("Settings file"));
            Button export = Ui.Btn("Export...", Ui.Kind.Tonal, delegate { ExportSettings(); });
            Button import = Ui.Btn("Import...", Ui.Kind.Tonal, delegate { ImportSettings(); });
            import.Margin = new Thickness(8, 0, 0, 0);
            Button folder = Ui.Btn("Open folder", Ui.Kind.Text, delegate
            {
                try { Process.Start(System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe"), "/select,\"" + app.SettingsPath + "\""); } catch { }
            });
            folder.Margin = new Thickness(8, 0, 0, 0);
            s.Children.Add(Ui.Row("Back up or move your settings", app.SettingsPath, Ui.HStack(export, import, folder)));
            return PageFrame(Ui.IcoGear, "General", "Applies to every app", s, null);
        }

        void ExportSettings()
        {
            Microsoft.Win32.SaveFileDialog dlg = new Microsoft.Win32.SaveFileDialog();
            dlg.Title = "Export MD102 Control settings";
            dlg.Filter = "MD102 Control settings (*.xml)|*.xml";
            dlg.FileName = "MD102Control-settings-" + DateTime.Now.ToString("yyyy-MM-dd") + ".xml";
            if (dlg.ShowDialog(this) != true) return;
            try
            {
                SettingsStore.WriteFile(app.Settings, dlg.FileName);
                Info("Settings exported.");
            }
            catch (Exception ex)
            {
                Info("Couldn't export: " + ex.Message);
            }
        }

        void ImportSettings()
        {
            Microsoft.Win32.OpenFileDialog dlg = new Microsoft.Win32.OpenFileDialog();
            dlg.Title = "Import MD102 Control settings";
            dlg.Filter = "MD102 Control settings (*.xml)|*.xml|All files (*.*)|*.*";
            if (dlg.ShowDialog(this) != true) return;
            AppSettings imported;
            try
            {
                imported = SettingsStore.ReadFile(dlg.FileName);
            }
            catch (Exception ex)
            {
                Info("That file isn't a valid MD102 Control settings file.\n\n" + ex.Message);
                return;
            }
            System.Collections.Generic.List<string> programs = imported.Programs();
            string opens = "";
            for (int i = 0; i < programs.Count && i < 10; i++) opens += "\n\u2022 " + (programs[i].Length > 150 ? programs[i].Substring(0, 150) + "..." : programs[i]);
            if (programs.Count > 10) opens += "\n\u2022 and " + (programs.Count - 10) + " more";
            if (!Confirm("Replace all your current settings with the ones in this file?" + (opens == "" ? "" :
                "\n\nButtons and gestures in it open these. Only continue if you know them:\n" + opens))) return;
            imported.OldFolderRead = true;
            app.ReplaceSettings(imported);
            SyncEnabled();
            Navigate(page);
            Info("Settings imported.");
        }

        // ============================================================== about

        FrameworkElement AboutPage()
        {
            StackPanel s = new StackPanel();
            StackPanel a = new StackPanel();
            a.Children.Add(Ui.T("MD102 Control " + TrayApp.Version, 22, Ui.Text, FontWeights.SemiBold));
            TextBlock d = Ui.T("A free, open-source companion app for the ASUS Wireless Mouse MD102. MIT License. " +
                "Not made by, endorsed by or affiliated with ASUS.", 14, Ui.Soft);
            d.Margin = new Thickness(0, 6, 0, 0);
            a.Children.Add(d);
            Border ac = Ui.Card(a);
            ac.Margin = new Thickness(0, 0, 0, 10);
            s.Children.Add(ac);

            s.Children.Add(Ui.Section("Portable"));
            s.Children.Add(Ui.Note("Nothing is installed. Settings and stats are saved in %APPDATA%\\MD102Control, never next to the exe. " +
                "Windows mouse settings are changed only while the app runs, and put back when you exit."));
            s.Children.Add(Ui.Section("Good to know"));
            s.Children.Add(Ui.Note("- Test pads never run actions: they show what each button or gesture would do.\n" +
                "- Windows doesn't let normal apps send input to windows running as administrator. Run MD102 Control as administrator to use button actions there too.\n" +
                "- Windows doesn't say which mouse moved, so settings affect every mouse and touchpad on this PC."));
            Button exit = Ui.Btn("Exit MD102 Control", Ui.Kind.Outlined, delegate { app.ExitApp(); });
            exit.HorizontalAlignment = HorizontalAlignment.Left;
            exit.Margin = new Thickness(0, 8, 0, 0);
            s.Children.Add(exit);
            return PageFrame(Ui.IcoInfo, "About", "Open source - MIT License", s, null);
        }
    }
}
