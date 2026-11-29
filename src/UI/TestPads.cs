// MD102 Control - test pads. While the pointer is over a pad's box, the mouse
// engine REPORTS what each button, gesture or scroll would do instead of doing it,
// so nothing (Back, Home, closing tabs, volume, macros...) actually runs.

using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace MD102Control
{
    internal abstract class TestPadBase : Border, ITestPad
    {
        readonly DockPanel dock;

        protected TestPadBase(string hint)
        {
            Background = Ui.Surface;
            BorderBrush = Ui.PrimaryContainer;
            BorderThickness = new Thickness(1);
            CornerRadius = new CornerRadius(28);
            Padding = new Thickness(20);

            dock = new DockPanel();
            dock.LastChildFill = true;

            Grid head = new Grid();
            head.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            head.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            Ellipse dot = new Ellipse();
            dot.Width = 10;
            dot.Height = 10;
            dot.Fill = Ui.Teal;
            dot.VerticalAlignment = VerticalAlignment.Center;
            TextBlock title = Ui.T("Test pad", 15, Ui.Text, FontWeights.SemiBold);
            title.Margin = new Thickness(10, 0, 10, 0);
            title.VerticalAlignment = VerticalAlignment.Center;
            head.Children.Add(Ui.HStack(dot, title, Ui.Chip("Test mode", Ui.TealBg, Ui.Teal)));
            Button reset = Ui.Btn("Reset", Ui.Kind.Outlined, delegate { OnReset(); });
            reset.Padding = new Thickness(14, 6, 14, 6);
            reset.FontSize = 13;
            Grid.SetColumn(reset, 1);
            head.Children.Add(reset);
            DockPanel.SetDock(head, Dock.Top);
            dock.Children.Add(head);

            TextBlock h = Ui.T(hint, 13, Ui.Muted);
            h.Margin = new Thickness(0, 8, 0, 14);
            DockPanel.SetDock(h, Dock.Top);
            dock.Children.Add(h);

            Child = dock;
        }

        /// <summary>Subclasses call this last: the box (fills the pad) and what goes under it.</summary>
        protected void SetContent(FrameworkElement area, FrameworkElement footer)
        {
            if (footer != null)
            {
                footer.Margin = new Thickness(0, 14, 0, 0);
                DockPanel.SetDock(footer, Dock.Bottom);
                dock.Children.Add(footer);
            }
            dock.Children.Add(area);
        }

        protected static Border Box(UIElement child)
        {
            Border b = new Border();
            b.Background = Ui.Well;
            b.CornerRadius = new CornerRadius(20);
            b.ClipToBounds = true;
            b.Child = child;
            return b;
        }

        protected static Border Tile(string label, TextBlock value)
        {
            StackPanel s = new StackPanel();
            s.Children.Add(Ui.T(label, 12, Ui.Muted));
            value.Margin = new Thickness(0, 3, 0, 0);
            s.Children.Add(value);
            Border b = new Border();
            b.Background = Ui.Surface2;
            b.CornerRadius = new CornerRadius(16);
            b.Padding = new Thickness(12, 10, 12, 10);
            b.Child = s;
            return b;
        }

        protected static Grid Columns(params UIElement[] items)
        {
            Grid g = new Grid();
            for (int i = 0; i < items.Length; i++)
            {
                if (i > 0) g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                Grid.SetColumn(items[i], i * 2);
                g.Children.Add(items[i]);
            }
            return g;
        }

        public abstract FrameworkElement Area { get; }
        protected virtual void OnReset() { }
        public virtual void OnTestAction(string source, string result) { }
        public virtual void OnTestScroll(int physical, int sent, bool horizontal) { }

        /// <summary>A short log of what the pad saw (newest first).</summary>
        protected static void Log(StackPanel log, string source, string result)
        {
            Grid row = new Grid();
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            row.Children.Add(Ui.T(source, 13, Ui.Text));
            TextBlock r = Ui.T("would do: " + result, 13, Ui.OnTonal);
            r.TextAlignment = TextAlignment.Right;
            r.Margin = new Thickness(12, 0, 0, 0);
            Grid.SetColumn(r, 1);
            row.Children.Add(r);
            Border b = new Border();
            b.Background = Ui.Surface2;
            b.CornerRadius = new CornerRadius(12);
            b.Padding = new Thickness(12, 8, 12, 8);
            b.Margin = new Thickness(0, 0, 0, 6);
            b.Child = row;
            log.Children.Insert(0, b);
            while (log.Children.Count > 5) log.Children.RemoveAt(log.Children.Count - 1);
        }
    }

    // ================================================================ scrolling

    internal sealed class ScrollPad : TestPadBase
    {
        readonly ScrollViewer sv;
        readonly Border box;
        readonly TextBlock notches, you, got;
        int count;

        public ScrollPad()
            : base("Scroll inside the box with your MD102. This profile's scrolling settings apply live; button actions don't run here.")
        {
            StackPanel lines = new StackPanel();
            lines.Margin = new Thickness(16, 12, 16, 12);
            string[] texts = new string[]
            {
                "Reverse scrolling flips which way the page moves.",
                "Smooth scrolling spreads each notch over a short glide.",
                "Scroll speed multiplies every notch, for this profile only.",
                "Acceleration adds distance when you spin the wheel fast.",
                "Hold Shift (with sideways on) and this box scrolls left and right; reverse sideways flips it.",
                "Lines per notch is the Windows-wide base amount."
            };
            for (int i = 0; i < 60; i++)
            {
                TextBlock t = new TextBlock();
                t.FontSize = 14;
                t.Margin = new Thickness(0, 0, 0, 10);
                t.Foreground = Ui.Soft;
                Run n = new Run((i + 1).ToString("00") + "   ");
                n.FontFamily = Ui.Mono;
                n.Foreground = Ui.Faint;
                t.Inlines.Add(n);
                t.Inlines.Add(new Run(texts[i % texts.Length] + "   " + new string('-', 40) + "   wide line for sideways scrolling"));
                lines.Children.Add(t);
            }
            sv = new ScrollViewer();
            sv.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
            sv.HorizontalScrollBarVisibility = ScrollBarVisibility.Auto;
            sv.CanContentScroll = false;
            sv.Content = lines;
            box = Box(sv);

            notches = Ui.Num("0", 22, Ui.Text);
            you = Ui.T("-", 17, Ui.Text);
            got = Ui.T("-", 17, Ui.OnTonal);
            SetContent(box, Columns(Tile("Notches", notches), Tile("You scrolled", you), Tile("App receives", got)));
        }

        public override FrameworkElement Area
        {
            get { return box; }
        }

        protected override void OnReset()
        {
            count = 0;
            notches.Text = "0";
            you.Text = "-";
            got.Text = "-";
            sv.ScrollToHome();
            sv.ScrollToLeftEnd();
        }

        public override void OnTestScroll(int physical, int sent, bool horizontal)
        {
            count++;
            notches.Text = count.ToString();
            you.Text = physical > 0 ? "Up" : "Down";
            string dir;
            if (horizontal) dir = sent > 0 ? "Right" : "Left";
            else dir = sent > 0 ? "Up" : "Down";
            double times = Math.Abs(sent) / 120.0;
            if (Math.Abs(times - 1) > 0.01) dir += "  x" + times.ToString("0.##");
            got.Text = dir;
        }

        public bool ScrollSideways(int delta)
        {
            if (!box.IsMouseOver) return false;
            sv.ScrollToHorizontalOffset(sv.HorizontalOffset + delta);
            return true;
        }
    }

    // ================================================================ buttons

    internal sealed class ButtonPad : TestPadBase
    {
        readonly Border box;
        readonly Shape partL, partR, partM, partB, partF;
        readonly Brush halfFill = Ui.C("#2A2733");
        readonly Brush smallFill = Ui.C("#34303F");
        readonly StackPanel log;
        readonly DispatcherTimer fade;
        readonly TextBlock big;

        public ButtonPad(bool gestures)
            : base(gestures
                ? "Hold the wheel button inside the box, move, and let go. You'll see which gesture fires; nothing actually runs."
                : "Press any button inside the box, including both side buttons. Nothing runs here; you'll see what each would do.")
        {
            // ASUS MD102 seen from above: right-handed ergonomic body, thumb curve on the
            // left with the two side buttons, scroll wheel inside a reflective ring.
            Canvas c = new Canvas();
            c.Width = 176;
            c.Height = 262;
            Path body = new Path();
            body.Data = Geometry.Parse("M90,6 C122,6 148,26 154,62 C160,100 162,142 158,180 C154,224 128,254 92,256 " +
                "C56,258 32,238 26,208 C22,188 28,172 24,152 C20,130 12,112 14,82 C16,40 48,6 90,6 Z");
            body.Fill = Ui.Surface2;
            body.Stroke = Ui.Outline;
            body.StrokeThickness = 2;
            c.Children.Add(body);
            // palm highlight
            Path sheen = new Path();
            sheen.Data = Geometry.Parse("M60,130 C80,122 118,122 138,132 C140,170 128,214 96,226 C70,222 54,196 52,164 C52,150 55,138 60,130 Z");
            sheen.Fill = Ui.C("#26232F");
            c.Children.Add(sheen);
            partL = Part("M88,8 C52,9 20,36 15,84 C15,92 16,98 17,106 C42,110 66,110 88,108 Z", halfFill);
            partR = Part("M92,8 C126,10 150,30 155,66 C157,80 158,92 158,102 C136,108 114,110 92,108 Z", halfFill);
            c.Children.Add(partL);
            c.Children.Add(partR);
            // reflective ring around the wheel
            Path ring = new Path();
            ring.Data = Geometry.Parse("M90,24 C98,24 103,29 103,37 V71 C103,79 98,84 90,84 C82,84 77,79 77,71 V37 C77,29 82,24 90,24 Z");
            ring.Fill = Ui.C("#3A3546");
            ring.Stroke = Ui.C("#8E8A9A");
            ring.StrokeThickness = 1.2;
            c.Children.Add(ring);
            partM = Part("M90,31 C94.4,31 97,33.6 97,38 V70 C97,74.4 94.4,77 90,77 C85.6,77 83,74.4 83,70 V38 C83,33.6 85.6,31 90,31 Z", smallFill);
            c.Children.Add(partM);
            // wheel grip lines
            for (int i = 0; i < 6; i++)
            {
                Line grip = new Line();
                grip.X1 = 85;
                grip.X2 = 95;
                grip.Y1 = grip.Y2 = 40 + i * 6;
                grip.Stroke = Ui.C("#4A4458");
                grip.StrokeThickness = 1;
                grip.IsHitTestVisible = false;
                c.Children.Add(grip);
            }
            // side buttons on the thumb side: Forward (front) and Back (rear)
            partF = Part("M14,112 C17.3,112 19,114 19,117 V137 C19,140 17.3,142 14,142 C10.7,142 9,140 9,137 V117 C9,114 10.7,112 14,112 Z", smallFill);
            partB = Part("M17,148 C20.3,148 22,150 22,153 V173 C22,176 20.3,178 17,178 C13.7,178 12,176 12,173 V153 C12,150 13.7,148 17,148 Z", smallFill);
            c.Children.Add(partF);
            c.Children.Add(partB);
            TextBlock fl = Ui.T("Forward", 10, Ui.Muted);
            Canvas.SetLeft(fl, 24);
            Canvas.SetTop(fl, 120);
            TextBlock bl = Ui.T("Back", 10, Ui.Muted);
            Canvas.SetLeft(bl, 27);
            Canvas.SetTop(bl, 156);
            c.Children.Add(fl);
            c.Children.Add(bl);

            Viewbox vb = new Viewbox();
            vb.Height = 210;
            vb.Child = c;
            vb.Margin = new Thickness(0, 16, 0, 8);

            big = Ui.T(gestures ? "Try a gesture" : "Press a button", 16, Ui.Soft, FontWeights.SemiBold);
            big.HorizontalAlignment = HorizontalAlignment.Center;
            big.Margin = new Thickness(0, 0, 0, 16);

            StackPanel inner = new StackPanel();
            inner.VerticalAlignment = VerticalAlignment.Center;
            inner.Children.Add(vb);
            inner.Children.Add(big);
            box = Box(inner);
            box.Cursor = Cursors.Cross;
            box.MinHeight = 280;

            log = new StackPanel();
            SetContent(box, log);

            fade = new DispatcherTimer();
            fade.Interval = TimeSpan.FromMilliseconds(450);
            fade.Tick += delegate
            {
                fade.Stop();
                partL.Fill = halfFill;
                partR.Fill = halfFill;
                partM.Fill = smallFill;
                partB.Fill = smallFill;
                partF.Fill = smallFill;
            };
        }

        static Shape Part(string data, Brush fill)
        {
            Path p = new Path();
            p.Data = Geometry.Parse(data);
            p.Fill = fill;
            p.Stroke = Ui.Outline;
            p.StrokeThickness = 1.5;
            return p;
        }

        public override FrameworkElement Area
        {
            get { return box; }
        }

        protected override void OnReset()
        {
            log.Children.Clear();
        }

        public override void OnTestAction(string source, string result)
        {
            Shape part = null;
            if (source.StartsWith("Left")) part = partL;
            else if (source.StartsWith("Right")) part = partR;
            else if (source.StartsWith("Wheel") || source.StartsWith("Gesture")) part = partM;
            else if (source.StartsWith("Back")) part = partB;
            else if (source.StartsWith("Forward")) part = partF;
            if (part != null)
            {
                part.Fill = Ui.Primary;
                fade.Stop();
                fade.Start();
            }
            big.Text = source + "  >  " + result;
            Log(log, source, result);
        }
    }

    // ================================================================ pointer

    internal sealed class PointerPad : TestPadBase
    {
        readonly TrayApp app;
        readonly Canvas canvas;
        readonly Border box;
        readonly Polyline trail;
        readonly TextBlock speed, setting, last;
        Point lastPoint;
        DateTime lastTime = DateTime.MinValue;
        double smoothed;

        public PointerPad(TrayApp app)
            : base("Move the pointer around the box to feel the speed. Button actions (including precision mode) only show here, they don't run.")
        {
            this.app = app;
            canvas = new Canvas();
            canvas.Background = Brushes.Transparent;
            canvas.ClipToBounds = true;
            trail = new Polyline();
            trail.Points = new PointCollection();
            trail.Stroke = Ui.Primary;
            trail.StrokeThickness = 3;
            trail.StrokeLineJoin = PenLineJoin.Round;
            trail.Opacity = 0.85;
            canvas.Children.Add(trail);
            canvas.MouseMove += delegate(object o, MouseEventArgs e) { Moved(e.GetPosition(canvas)); };
            canvas.MouseLeave += delegate { trail.Points.Clear(); speed.Text = "0 px/s"; };
            box = Box(canvas);
            box.MinHeight = 300;
            box.Cursor = Cursors.Cross;

            speed = Ui.Num("0 px/s", 18, Ui.Text);
            setting = Ui.T("", 15, Ui.OnTonal);
            last = Ui.T("Press a button in the box to see what it would do.", 13, Ui.Muted);
            last.Margin = new Thickness(0, 10, 0, 0);
            StackPanel foot = new StackPanel();
            foot.Children.Add(Columns(Tile("Moving at", speed), Tile("Pointer setting", setting)));
            foot.Children.Add(last);
            SetContent(box, foot);
            UpdateSetting();
        }

        public override FrameworkElement Area
        {
            get { return box; }
        }

        void UpdateSetting()
        {
            if (app.PrecisionOn) setting.Text = "Precision " + app.Settings.PrecisionSpeed + " / 20";
            else setting.Text = "Speed " + app.ActiveProfile.PointerSpeed + " / 20" + (app.ActiveProfile.EnhancePrecision ? " + accel" : "");
        }

        void Moved(Point p)
        {
            DateTime now = DateTime.Now;
            if (lastTime != DateTime.MinValue)
            {
                double dt = (now - lastTime).TotalSeconds;
                if (dt > 0.001)
                {
                    double v = (p - lastPoint).Length / dt;
                    smoothed = smoothed * 0.8 + v * 0.2;
                    speed.Text = Math.Round(smoothed) + " px/s";
                }
            }
            lastPoint = p;
            lastTime = now;
            trail.Points.Add(p);
            if (trail.Points.Count > 120) trail.Points.RemoveAt(0);
            UpdateSetting();
        }

        protected override void OnReset()
        {
            trail.Points.Clear();
            smoothed = 0;
            speed.Text = "0 px/s";
            last.Text = "Press a button in the box to see what it would do.";
        }

        public override void OnTestAction(string source, string result)
        {
            last.Text = source + "  would do: " + result;
            last.Foreground = Ui.OnTonal;
        }
    }
}
