// MD102 Control - the Playground: a big canvas of stat cards you can pan around,
// zoom, and rearrange. Card positions and zoom are saved in the settings file.

using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

namespace MD102Control
{
    internal sealed class Playground : Grid
    {
        sealed class Widget
        {
            public string Id;
            public string Title;
            public double X, Y, W;
            public bool Tonal;
            public Func<StatsSnapshot, UIElement> Build;
            public Border Card;
            public Border Body;
        }

        const double CanvasW = 2100, CanvasH = 1150;

        readonly TrayApp app;
        readonly MainWindow win;
        readonly ScrollViewer sv;
        readonly Canvas canvas;
        readonly ScaleTransform zoom;
        readonly TextBlock zoomText;
        readonly List<Widget> widgets = new List<Widget>();
        int topZ = 10;

        Widget dragging;
        Point dragStart;
        double dragX, dragY;
        bool panning;
        Point panStart;
        double panH, panV;

        static readonly string[] ButtonNames = new string[] { "Left", "Right", "Wheel", "Back", "Forward" };

        public Playground(TrayApp app, MainWindow win)
        {
            this.app = app;
            this.win = win;
            RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            // ---------------- header
            Grid head = new Grid();
            head.Margin = new Thickness(28, 24, 28, 14);
            head.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            head.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            StackPanel titles = new StackPanel();
            titles.Children.Add(Ui.T("Playground", 28, Ui.Text, FontWeights.SemiBold));
            TextBlock hint = Ui.T("Drag empty space to move around  -  drag cards to rearrange  -  Ctrl + wheel to zoom", 14, Ui.Muted);
            hint.Margin = new Thickness(0, 4, 0, 0);
            titles.Children.Add(hint);
            head.Children.Add(titles);

            zoomText = Ui.Num("100%", 13, Ui.Text);
            zoomText.VerticalAlignment = VerticalAlignment.Center;
            zoomText.MinWidth = 48;
            zoomText.TextAlignment = TextAlignment.Center;
            Border zoomPill = new Border();
            zoomPill.Background = Ui.Surface;
            zoomPill.BorderBrush = Ui.Stroke;
            zoomPill.BorderThickness = new Thickness(1);
            zoomPill.CornerRadius = new CornerRadius(20);
            zoomPill.Child = Ui.HStack(Ui.IconBtn("\u2212", "Zoom out", delegate { ZoomBy(-0.1); }), zoomText, Ui.IconBtn("+", "Zoom in", delegate { ZoomBy(0.1); }));
            zoomPill.Margin = new Thickness(8, 0, 8, 0);

            Button reset = Ui.Btn("Reset layout", Ui.Kind.Outlined, delegate { ResetLayout(); });
            Button cards = Ui.Btn("Cards", Ui.Kind.Filled, null);
            cards.Margin = new Thickness(8, 0, 0, 0);
            cards.Click += delegate { ShowCardsMenu(cards); };
            StackPanel tools = Ui.HStack(Ui.Chip("Counting since " + app.Stats.Snapshot().Since, Ui.Surface2, Ui.Muted), zoomPill, reset, cards);
            tools.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetColumn(tools, 1);
            head.Children.Add(tools);
            Children.Add(head);

            // ---------------- canvas
            canvas = new Canvas();
            canvas.Width = CanvasW;
            canvas.Height = CanvasH;
            canvas.Background = Dots();
            Grid holder = new Grid();
            holder.Children.Add(canvas);
            double z = app.Settings.PlaygroundZoom;
            zoom = new ScaleTransform(z, z);
            holder.LayoutTransform = zoom;
            zoomText.Text = (int)Math.Round(z * 100) + "%";

            sv = new ScrollViewer();
            sv.HorizontalScrollBarVisibility = ScrollBarVisibility.Auto;
            sv.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
            sv.CanContentScroll = false;
            sv.Content = holder;
            sv.PreviewMouseWheel += delegate(object o, MouseWheelEventArgs e)
            {
                if ((Keyboard.Modifiers & ModifierKeys.Control) != 0)
                {
                    ZoomBy(e.Delta > 0 ? 0.1 : -0.1);
                    e.Handled = true;
                }
                else if ((Keyboard.Modifiers & ModifierKeys.Shift) != 0)
                {
                    sv.ScrollToHorizontalOffset(sv.HorizontalOffset - e.Delta);
                    e.Handled = true;
                }
            };

            Border frame = new Border();
            frame.CornerRadius = new CornerRadius(28);
            frame.BorderBrush = Ui.Surface2;
            frame.BorderThickness = new Thickness(1);
            frame.Margin = new Thickness(16, 0, 16, 16);
            frame.Background = Ui.Bg;
            frame.ClipToBounds = true;
            frame.Child = sv;
            Grid.SetRow(frame, 1);
            Children.Add(frame);

            canvas.MouseLeftButtonDown += delegate(object o, MouseButtonEventArgs e)
            {
                if (e.OriginalSource != canvas) return;
                panning = true;
                panStart = e.GetPosition(sv);
                panH = sv.HorizontalOffset;
                panV = sv.VerticalOffset;
                canvas.CaptureMouse();
                canvas.Cursor = Cursors.SizeAll;
                e.Handled = true;
            };
            canvas.MouseMove += delegate(object o, MouseEventArgs e)
            {
                if (!panning) return;
                Point p = e.GetPosition(sv);
                sv.ScrollToHorizontalOffset(panH - (p.X - panStart.X));
                sv.ScrollToVerticalOffset(panV - (p.Y - panStart.Y));
            };
            canvas.MouseLeftButtonUp += delegate
            {
                if (!panning) return;
                panning = false;
                canvas.ReleaseMouseCapture();
                canvas.Cursor = null;
            };

            DefineWidgets();
            foreach (Widget w in widgets) AddCard(w);
            Refresh();
        }

        static Brush Dots()
        {
            DrawingGroup dg = new DrawingGroup();
            dg.Children.Add(new GeometryDrawing(Ui.Bg, null, new RectangleGeometry(new Rect(0, 0, 24, 24))));
            dg.Children.Add(new GeometryDrawing(Ui.C("#2B2836"), null, new EllipseGeometry(new Point(12, 12), 1.3, 1.3)));
            DrawingBrush b = new DrawingBrush(dg);
            b.TileMode = TileMode.Tile;
            b.Viewport = new Rect(0, 0, 24, 24);
            b.ViewportUnits = BrushMappingMode.Absolute;
            b.Viewbox = new Rect(0, 0, 24, 24);
            b.ViewboxUnits = BrushMappingMode.Absolute;
            b.Freeze();
            return b;
        }

        // ============================================================ widgets

        void Def(string id, string title, double x, double y, double w, Func<StatsSnapshot, UIElement> build)
        {
            Widget wd = new Widget();
            wd.Id = id;
            wd.Title = title;
            wd.X = x;
            wd.Y = y;
            wd.W = w;
            wd.Build = build;
            widgets.Add(wd);
        }

        void DefineWidgets()
        {
            Def("device", "Your mouse", 32, 32, 380, DeviceCard);
            Def("clicks", "Clicks today", 440, 32, 400, ClicksCard);
            Def("life", "Switch life used", 868, 32, 360, LifeCard);
            Def("scroll", "Scrolled today", 1256, 32, 380, ScrollCard);
            Def("quick", "Quick switches", 1664, 32, 380, QuickCard);
            Def("travel", "Pointer travel", 32, 360, 380, TravelCard);
            Def("hourly", "Clicks by hour today", 440, 380, 788, HourlyCard);
            Def("active", "Right now", 1256, 330, 380, ActiveCard);
            Def("battery", "Battery over time", 1664, 500, 380, BatteryCard);
            Def("actions", "Most-used actions", 32, 600, 380, ActionsCard);
            Def("apps", "Where you click most", 440, 660, 400, AppsCard);
            Def("blocked", "Double-click fix", 868, 660, 360, BlockedCard);
            Def("gestures", "Gestures", 1256, 600, 380, GesturesCard);
            Def("tip", "Tip", 1664, 790, 380, TipCard);
            widgets[widgets.Count - 1].Tonal = true;
        }

        CardPos Saved(string id)
        {
            foreach (CardPos c in app.Settings.Cards) if (c.Id == id) return c;
            return null;
        }

        void AddCard(Widget w)
        {
            Border card = new Border();
            card.Width = w.W;
            card.Background = w.Tonal ? Ui.Tonal : Ui.Surface;
            card.BorderBrush = w.Tonal ? Ui.PrimaryContainer : Ui.Stroke;
            card.BorderThickness = new Thickness(1);
            card.CornerRadius = new CornerRadius(24);
            card.Padding = new Thickness(20, 16, 20, 18);
            card.Cursor = Cursors.SizeAll;
            StackPanel s = new StackPanel();
            s.Children.Add(Ui.T(w.Title, 13, w.Tonal ? Ui.OnTonal : Ui.Muted));
            Border body = new Border();
            body.Margin = new Thickness(0, 6, 0, 0);
            body.Cursor = Cursors.Arrow;
            s.Children.Add(body);
            card.Child = s;
            w.Card = card;
            w.Body = body;

            CardPos pos = Saved(w.Id);
            Canvas.SetLeft(card, pos != null ? pos.X : w.X);
            Canvas.SetTop(card, pos != null ? pos.Y : w.Y);
            card.Visibility = pos != null && pos.Hidden ? Visibility.Collapsed : Visibility.Visible;

            card.MouseLeftButtonDown += delegate(object o, MouseButtonEventArgs e)
            {
                dragging = w;
                dragStart = e.GetPosition(canvas);
                dragX = Canvas.GetLeft(card);
                dragY = Canvas.GetTop(card);
                card.CaptureMouse();
                Panel.SetZIndex(card, ++topZ);
                e.Handled = true;
            };
            card.MouseMove += delegate(object o, MouseEventArgs e)
            {
                if (dragging != w || !card.IsMouseCaptured) return;
                Point p = e.GetPosition(canvas);
                double nx = Snap(dragX + p.X - dragStart.X);
                double ny = Snap(dragY + p.Y - dragStart.Y);
                nx = Math.Max(0, Math.Min(CanvasW - card.ActualWidth, nx));
                ny = Math.Max(0, Math.Min(CanvasH - Math.Min(card.ActualHeight, 200), ny));
                Canvas.SetLeft(card, nx);
                Canvas.SetTop(card, ny);
            };
            card.MouseLeftButtonUp += delegate
            {
                if (dragging != w) return;
                dragging = null;
                card.ReleaseMouseCapture();
                SavePos(w, false);
            };
            canvas.Children.Add(card);
        }

        static double Snap(double v)
        {
            return Math.Round(v / 8) * 8;
        }

        void SavePos(Widget w, bool hidden)
        {
            CardPos c = Saved(w.Id);
            if (c == null)
            {
                c = new CardPos();
                c.Id = w.Id;
                app.Settings.Cards.Add(c);
            }
            c.X = Canvas.GetLeft(w.Card);
            c.Y = Canvas.GetTop(w.Card);
            c.Hidden = hidden;
            app.RequestSave();
        }

        void ResetLayout()
        {
            app.Settings.Cards.Clear();
            foreach (Widget w in widgets)
            {
                Canvas.SetLeft(w.Card, w.X);
                Canvas.SetTop(w.Card, w.Y);
                w.Card.Visibility = Visibility.Visible;
            }
            zoom.ScaleX = 1;
            zoom.ScaleY = 1;
            zoomText.Text = "100%";
            app.Settings.PlaygroundZoom = 1;
            sv.ScrollToHome();
            sv.ScrollToLeftEnd();
            app.RequestSave();
            lastSig = "";
            Refresh();
        }

        void ShowCardsMenu(UIElement anchor)
        {
            List<KeyValuePair<string, Action>> items = new List<KeyValuePair<string, Action>>();
            items.Add(new KeyValuePair<string, Action>("Show or hide cards", null));
            foreach (Widget w in widgets)
            {
                Widget wd = w;
                bool shown = wd.Card.Visibility == Visibility.Visible;
                items.Add(new KeyValuePair<string, Action>((shown ? "[x]  " : "[  ]  ") + wd.Title, delegate
                {
                    bool show = wd.Card.Visibility != Visibility.Visible;
                    wd.Card.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
                    SavePos(wd, !show);
                    lastSig = "";
                    Refresh();
                }));
            }
            Popup pop = Ui.Menu(anchor, items);
            pop.IsOpen = true;
        }

        void ZoomBy(double d)
        {
            double nz = Math.Round(Math.Max(0.5, Math.Min(1.6, zoom.ScaleX + d)), 2);
            zoom.ScaleX = nz;
            zoom.ScaleY = nz;
            zoomText.Text = (int)Math.Round(nz * 100) + "%";
            app.Settings.PlaygroundZoom = nz;
            app.RequestSave();
        }

        public bool ScrollSideways(int delta)
        {
            if (!IsMouseOver) return false;
            sv.ScrollToHorizontalOffset(sv.HorizontalOffset + delta);
            return true;
        }

        string lastSig = "";

        /// <summary>Re-draw the cards from fresh numbers (every 2 seconds while visible), only if something changed.</summary>
        public void Refresh()
        {
            StatsSnapshot s = app.Stats.Snapshot();
            BatteryStatus b = app.BatteryNow;
            Profile p = app.Settings.Default;
            string sig = s.TodayClickTotal + "|" + (s.TodayUp + s.TodayDown) + "|" + (long)(s.TodayTravelM * 10) + "|" + s.ActiveMinutes + "|" +
                s.BlockedToday + "|" + s.Gestures[0] + s.Gestures[1] + s.Gestures[2] + s.Gestures[3] + "|" + b.Percent + b.DeviceFound + "|" +
                app.Settings.Enabled + app.PrecisionOn + p.SmoothScroll + p.ReverseScroll + p.ScrollAcceleration + p.GesturesEnabled +
                app.Settings.SidewaysWithShift + app.Settings.ReverseSideways + "|" + app.ActiveExe + "|" + DateTime.Now.Hour;
            if (sig == lastSig) return;
            lastSig = sig;
            foreach (Widget w in widgets)
            {
                if (w.Card.Visibility != Visibility.Visible) continue;
                try
                {
                    w.Body.Child = w.Build(s);
                }
                catch
                {
                }
            }
        }

        // ============================================================ helpers

        static TextBlock Big(string text)
        {
            TextBlock t = Ui.Num(text, 40, Ui.Text);
            t.FontWeight = FontWeights.Medium;
            return t;
        }

        static FrameworkElement BigWithUnit(string number, string unit)
        {
            TextBlock u = Ui.T(unit, 14, Ui.Muted);
            u.VerticalAlignment = VerticalAlignment.Bottom;
            u.Margin = new Thickness(8, 0, 0, 9);
            return Ui.HStack(Big(number), u);
        }

        static FrameworkElement BarRow(string label, double frac, string value, Brush fill)
        {
            Grid g = new Grid();
            g.Margin = new Thickness(0, 5, 0, 5);
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(72) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(70) });
            TextBlock l = Ui.T(label, 13, Ui.Soft);
            l.TextTrimming = TextTrimming.CharacterEllipsis;
            l.TextWrapping = TextWrapping.NoWrap;
            g.Children.Add(l);
            FrameworkElement bar = Ui.Bar(frac, fill, 8);
            bar.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetColumn(bar, 1);
            g.Children.Add(bar);
            TextBlock v = Ui.Num(value, 13, Ui.Soft);
            v.TextAlignment = TextAlignment.Right;
            Grid.SetColumn(v, 2);
            g.Children.Add(v);
            return g;
        }

        static TextBlock Line(string text, double top)
        {
            TextBlock t = Ui.T(text, 13, Ui.Soft);
            t.Margin = new Thickness(0, top, 0, 0);
            t.LineHeight = 20;
            return t;
        }

        static string Minutes(int m)
        {
            if (m < 60) return m + " min";
            return (m / 60) + " h " + (m % 60) + " min";
        }

        static string Metres(double m)
        {
            if (m >= 1000) return (m / 1000).ToString("0.0") + " km";
            return m.ToString(m < 10 ? "0.0" : "0") + " m";
        }

        // ============================================================ cards

        UIElement DeviceCard(StatsSnapshot s)
        {
            BatteryStatus b = app.BatteryNow;
            Grid g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            StackPanel left = new StackPanel();
            left.Children.Add(Ui.T(b.DeviceFound ? b.DeviceName : "ASUS MD102", 20, Ui.Text, FontWeights.SemiBold));
            StackPanel chips = Ui.HStack(
                b.DeviceFound ? Ui.Chip("Bluetooth", Ui.Tonal, Ui.OnTonal) : Ui.Chip("Not found", Ui.Surface2, Ui.Warn),
                Ui.Chip(app.Settings.Enabled ? "Active" : "Paused", Ui.TealBg, Ui.Teal));
            chips.Margin = new Thickness(0, 10, 0, 0);
            left.Children.Add(chips);
            string days = s.DaysLeft > 0 ? "About " + Math.Round(s.DaysLeft) + " days left on this AA" : "Days left: still learning";
            left.Children.Add(Line(days, 16));
            if (b.Checked && b.Percent >= 0) left.Children.Add(Line("Checked " + b.When.ToShortTimeString(), 2));
            g.Children.Add(left);
            FrameworkElement ring = Ui.Ring(b.Percent >= 0 ? b.Percent / 100.0 : 0, 104, b.Percent >= 0 ? b.Percent + "%" : "--", "battery");
            Grid.SetColumn(ring, 1);
            g.Children.Add(ring);
            return g;
        }

        UIElement ClicksCard(StatsSnapshot s)
        {
            StackPanel p = new StackPanel();
            p.Children.Add(Big(Ui.Thousands(s.TodayClickTotal)));
            long max = 1;
            foreach (long c in s.TodayClicks) max = Math.Max(max, c);
            StackPanel rows = new StackPanel();
            rows.Margin = new Thickness(0, 10, 0, 0);
            for (int i = 0; i < 5; i++) rows.Children.Add(BarRow(ButtonNames[i], (double)s.TodayClicks[i] / max, Ui.Thousands(s.TodayClicks[i]), Ui.Primary));
            p.Children.Add(rows);
            return p;
        }

        UIElement LifeCard(StatsSnapshot s)
        {
            StackPanel p = new StackPanel();
            p.Children.Add(Ui.T("ASUS rates the MD102's switches for 10 million clicks. Counted since " + s.Since + ".", 13, Ui.Muted));
            StackPanel rows = new StackPanel();
            rows.Margin = new Thickness(0, 10, 0, 0);
            for (int i = 0; i < 5; i++)
            {
                double pct = s.TotalClicks[i] / 100000.0; // of 10,000,000
                string text = pct < 0.01 ? (pct <= 0 ? "0%" : "<0.01%") : pct.ToString("0.00") + "%";
                rows.Children.Add(BarRow(ButtonNames[i], pct / 100.0, text, pct > 80 ? Ui.Warn : Ui.Teal));
            }
            p.Children.Add(rows);
            return p;
        }

        UIElement ScrollCard(StatsSnapshot s)
        {
            StackPanel p = new StackPanel();
            p.Children.Add(BigWithUnit(Ui.Thousands(s.TodayUp + s.TodayDown), "notches"));
            p.Children.Add(Line("Up " + Ui.Thousands(s.TodayUp) + "   -   Down " + Ui.Thousands(s.TodayDown), 2));
            List<double> days = new List<double>();
            foreach (long v in s.ScrollDays) days.Add(v);
            FrameworkElement spark = Ui.Spark(days, 336, 70, Ui.Primary, Ui.Tonal);
            spark.Margin = new Thickness(0, 12, 0, 2);
            p.Children.Add(spark);
            p.Children.Add(Ui.T("Last 14 days", 12, Ui.Muted));
            return p;
        }

        UIElement TravelCard(StatsSnapshot s)
        {
            StackPanel p = new StackPanel();
            p.Children.Add(BigWithUnit(Metres(s.TodayTravelM).Split(' ')[0], Metres(s.TodayTravelM).Split(' ')[1] + " on screen today"));
            p.Children.Add(Line("All time: " + Metres(s.TotalTravelM) + " of pointer movement, measured on your screen.", 8));
            return p;
        }

        UIElement HourlyCard(StatsSnapshot s)
        {
            StackPanel p = new StackPanel();
            long max = 1;
            foreach (long v in s.Hourly) max = Math.Max(max, v);
            int now = DateTime.Now.Hour;
            Grid bars = new Grid();
            bars.Height = 120;
            bars.Margin = new Thickness(0, 8, 0, 6);
            for (int h = 0; h < 24; h++)
            {
                bars.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                Border b = new Border();
                b.VerticalAlignment = VerticalAlignment.Bottom;
                b.Margin = new Thickness(3, 0, 3, 0);
                b.CornerRadius = new CornerRadius(4, 4, 2, 2);
                b.Height = Math.Max(3, 120.0 * s.Hourly[h] / max);
                b.Background = h == now ? Ui.Teal : (s.Hourly[h] >= max * 0.6 ? Ui.Primary : Ui.Dim);
                b.ToolTip = h.ToString("00") + ":00  -  " + Ui.Thousands(s.Hourly[h]) + " clicks";
                Grid.SetColumn(b, h);
                bars.Children.Add(b);
            }
            p.Children.Add(bars);
            Grid axis = new Grid();
            TextBlock a0 = Ui.T("00:00", 12, Ui.Muted);
            TextBlock a1 = Ui.T("12:00", 12, Ui.Muted);
            a1.HorizontalAlignment = HorizontalAlignment.Center;
            TextBlock a2 = Ui.T("23:00", 12, Ui.Muted);
            a2.HorizontalAlignment = HorizontalAlignment.Right;
            axis.Children.Add(a0);
            axis.Children.Add(a1);
            axis.Children.Add(a2);
            p.Children.Add(axis);
            return p;
        }

        UIElement ActiveCard(StatsSnapshot s)
        {
            StackPanel p = new StackPanel();
            p.Children.Add(BigWithUnit(Minutes(s.ActiveMinutes).Split(' ')[0], Minutes(s.ActiveMinutes).Substring(Minutes(s.ActiveMinutes).IndexOf(' ') + 1) + " active today"));
            string exe = app.ActiveExe;
            if (!string.IsNullOrEmpty(exe)) p.Children.Add(Line("In front: " + exe, 10));
            p.Children.Add(Line("Precision mode: " + (app.PrecisionOn ? "on" : "off") + "   -   " + (app.Settings.Enabled ? "Enabled" : "Paused"), 2));
            return p;
        }

        UIElement BatteryCard(StatsSnapshot s)
        {
            StackPanel p = new StackPanel();
            List<double> pts = new List<double>();
            foreach (int v in s.BatteryDays) pts.Add(v);
            if (pts.Count < 2)
            {
                p.Children.Add(Line("A line appears here after a couple of days of readings.", 4));
                return p;
            }
            p.Children.Add(Ui.Spark(pts, 336, 100, Ui.Teal, Ui.TealBg));
            p.Children.Add(Line("Last " + pts.Count + " daily readings" + (string.IsNullOrEmpty(s.BatteryChanged) ? "" : "  -  new battery " + s.BatteryChanged), 8));
            return p;
        }

        UIElement ActionsCard(StatsSnapshot s)
        {
            StackPanel p = new StackPanel();
            if (s.TopActions.Count == 0)
            {
                p.Children.Add(Line("Back/Forward presses, remapped buttons and gestures show up here.", 4));
                return p;
            }
            long max = Math.Max(1, s.TopActions[0].Count);
            foreach (NamedCount c in s.TopActions) p.Children.Add(BarRow(c.Name, (double)c.Count / max, Ui.Thousands(c.Count), Ui.Primary));
            p.Children.Add(Ui.T("All time", 12, Ui.Muted));
            return p;
        }

        UIElement AppsCard(StatsSnapshot s)
        {
            StackPanel p = new StackPanel();
            if (s.TopApps.Count == 0)
            {
                p.Children.Add(Line("Apps you click in will show up here.", 4));
                return p;
            }
            long max = Math.Max(1, s.TopApps[0].Count);
            foreach (NamedCount c in s.TopApps) p.Children.Add(BarRow(c.Name, (double)c.Count / max, Ui.Thousands(c.Count), Ui.Teal));
            p.Children.Add(Ui.T("Clicks, all time", 12, Ui.Muted));
            return p;
        }

        UIElement BlockedCard(StatsSnapshot s)
        {
            StackPanel p = new StackPanel();
            p.Children.Add(BigWithUnit(Ui.Thousands(s.BlockedToday), "blocked today"));
            if (!app.Settings.DebounceEnabled)
                p.Children.Add(Line("The fix is off. Turn it on in General if a button sometimes clicks twice.", 8));
            else
                p.Children.Add(Line(Ui.Thousands(s.BlockedTotal) + " phantom clicks blocked in total (within " + app.Settings.DebounceMs + " ms). " +
                    "If this keeps climbing, that switch is wearing out.", 8));
            return p;
        }

        UIElement GesturesCard(StatsSnapshot s)
        {
            Grid g = new Grid();
            for (int i = 0; i < 3; i++)
            {
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            }
            Profile pr = app.ActiveProfile;
            AddGesture(g, 0, 1, s.Gestures[0], ActionNames.Get(pr.GestureUp.Type));
            AddGesture(g, 2, 1, s.Gestures[1], ActionNames.Get(pr.GestureDown.Type));
            AddGesture(g, 1, 0, s.Gestures[2], ActionNames.Get(pr.GestureLeft.Type));
            AddGesture(g, 1, 2, s.Gestures[3], ActionNames.Get(pr.GestureRight.Type));
            FrameworkElement icon = Ui.Icon(Ui.IcoMouse, 28, Ui.Primary);
            icon.HorizontalAlignment = HorizontalAlignment.Center;
            icon.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetRow(icon, 1);
            Grid.SetColumn(icon, 1);
            g.Children.Add(icon);
            if (!pr.GesturesEnabled)
            {
                StackPanel p = new StackPanel();
                p.Children.Add(g);
                p.Children.Add(Line("Gestures are off (Gestures page).", 8));
                return p;
            }
            return g;
        }

        static void AddGesture(Grid g, int row, int col, long count, string name)
        {
            StackPanel s = new StackPanel();
            TextBlock n = Ui.Num(Ui.Thousands(count), 18, Ui.Text);
            n.HorizontalAlignment = HorizontalAlignment.Center;
            TextBlock l = Ui.T(name, 11, Ui.Muted);
            l.TextAlignment = TextAlignment.Center;
            s.Children.Add(n);
            s.Children.Add(l);
            Border b = new Border();
            b.Background = Ui.Surface2;
            b.CornerRadius = new CornerRadius(12);
            b.Padding = new Thickness(6, 8, 6, 8);
            b.Margin = new Thickness(3);
            b.Child = s;
            Grid.SetRow(b, row);
            Grid.SetColumn(b, col);
            g.Children.Add(b);
        }

        UIElement QuickCard(StatsSnapshot s)
        {
            Profile p = win.SelectedProfile;
            StackPanel panel = new StackPanel();
            panel.Children.Add(Ui.T("Every app", 18, Ui.Text, FontWeights.SemiBold));
            panel.Children.Add(QuickRow("Smooth scrolling", p.SmoothScroll, v => p.SmoothScroll = v));
            panel.Children.Add(QuickRow("Reverse scrolling", p.ReverseScroll, v => p.ReverseScroll = v));
            panel.Children.Add(QuickRow("Scroll acceleration", p.ScrollAcceleration, v => p.ScrollAcceleration = v));
            panel.Children.Add(GlobalQuickRow("Shift + wheel sideways (all)", app.Settings.SidewaysWithShift, v => app.Settings.SidewaysWithShift = v));
            panel.Children.Add(GlobalQuickRow("Reverse sideways (all)", app.Settings.ReverseSideways, v => app.Settings.ReverseSideways = v));
            panel.Children.Add(QuickRow("Gestures", p.GesturesEnabled, v => p.GesturesEnabled = v));
            return panel;
        }

        FrameworkElement QuickRow(string name, bool on, Action<bool> set)
        {
            Grid g = Ui.RowContent(name, null, Ui.Switch(on, name, delegate(bool v)
            {
                set(v);
                app.ProfileEdited();
            }));
            Border b = new Border();
            b.BorderBrush = Ui.Stroke;
            b.BorderThickness = new Thickness(0, 0, 0, 1);
            b.Padding = new Thickness(0, 10, 0, 10);
            b.Child = g;
            return b;
        }

        FrameworkElement GlobalQuickRow(string name, bool on, Action<bool> set)
        {
            Grid g = Ui.RowContent(name, null, Ui.Switch(on, name, delegate(bool v)
            {
                set(v);
                app.GlobalsEdited();
            }));
            Border b = new Border();
            b.BorderBrush = Ui.Stroke;
            b.BorderThickness = new Thickness(0, 0, 0, 1);
            b.Padding = new Thickness(0, 10, 0, 10);
            b.Child = g;
            return b;
        }

        UIElement TipCard(StatsSnapshot s)
        {
            StackPanel p = new StackPanel();
            p.Children.Add(Ui.T("Change DPI on the mouse itself", 18, Ui.Highlight, FontWeights.SemiBold));
            TextBlock t = Ui.T("Hold the left button and the wheel together for 3 seconds. The light blinks white once, twice or three times for 800, 1000 or 1600.", 14, Ui.Highlight);
            t.Margin = new Thickness(0, 8, 0, 0);
            p.Children.Add(t);
            return p;
        }
    }
}
