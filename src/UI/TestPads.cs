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
            // ASUS MD102 seen from above, traced from the product line drawing: body outline,
            // the two grip lines, the split top strip, the dotted wheel and the two thumb
            // buttons (Forward in front, Back behind). Units are the drawing's pixels; the
            // Viewbox scales the whole canvas, so stroke widths are in the same units.
            Canvas c = new Canvas();
            c.Width = 1000;
            c.Height = 1082;
            Brush line = Ui.Outline;
            Path body = Art(BodyPath, Ui.Surface2, line, 9);
            c.Children.Add(body);
            partL = Part(LeftPath, halfFill, null, 0);
            partR = Part(RightPath, halfFill, null, 0);
            c.Children.Add(partL);
            c.Children.Add(partR);
            c.Children.Add(Art(BodyPath, null, line, 9));
            c.Children.Add(Art(GripLeftPath, null, line, 6));
            c.Children.Add(Art(GripRightPath, null, line, 6));
            c.Children.Add(Art(StripPath, null, line, 6));
            c.Children.Add(Art(WheelOuterPath, Ui.C("#1C1A22"), line, 6));
            partM = Part(WheelInnerPath, smallFill, line, 4);
            c.Children.Add(partM);
            // the wheel's rubber texture: a tiled dot pattern over the wheel
            DrawingBrush dots = new DrawingBrush(new GeometryDrawing(Ui.C("#8E8A9A"), null,
                new EllipseGeometry(new Point(6, 6), 2.6, 2.6)));
            dots.TileMode = TileMode.Tile;
            dots.Viewport = new Rect(0, 0, 12, 12);
            dots.ViewportUnits = BrushMappingMode.Absolute;
            dots.Viewbox = new Rect(0, 0, 12, 12);
            dots.ViewboxUnits = BrushMappingMode.Absolute;
            dots.Freeze();
            c.Children.Add(Art(WheelInnerPath, dots, null, 0));
            partF = Part(ForwardPath, smallFill, line, 5);
            partB = Part(BackPath, smallFill, line, 5);
            c.Children.Add(partF);
            c.Children.Add(partB);
            c.Children.Add(Label("Forward", 412));
            c.Children.Add(Label("Back", 577));

            Viewbox vb = new Viewbox();
            vb.Height = 230;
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

        const string BodyPath = "M487,5 C501.7,5 514.3,4.3 531,6 C547.7,7.7 570.2,11.7 587,15 C603.8,18.3 613,19.2 632,26 C651,32.8 682.2,44.3 701,56 C719.8,67.7 734.2,82.7 745,96 C755.8,109.3 760.2,122 766,136 C771.8,150 776.8,159.3 780,180 C783.2,200.7 784.2,233.3 785,260 C785.8,286.7 784.5,313.3 785,340 C785.5,366.7 786.3,393.3 788,420 C789.7,446.7 791.7,473.3 795,500 C798.3,526.7 804.5,553.3 808,580 C811.5,606.7 814.5,638.3 816,660 C817.5,681.7 817.8,690 817,710 C816.2,730 813.8,761.7 811,780 C808.2,798.3 804.2,806.7 800,820 C795.8,833.3 791.5,846.7 786,860 C780.5,873.3 774.3,886.7 767,900 C759.7,913.3 751.7,926.7 742,940 C732.3,953.3 722.3,966.7 709,980 C695.7,993.3 683.7,1006.7 662,1020 C640.3,1033.3 608.2,1050.7 579,1060 C549.8,1069.3 518,1076 487,1076 C456,1076 422.5,1069.3 393,1060 C363.5,1050.7 331,1033.3 310,1020 C289,1006.7 279.7,993.3 267,980 C254.3,966.7 243.3,953.3 234,940 C224.7,926.7 217.3,913.3 211,900 C204.7,886.7 199.8,873.3 196,860 C192.2,846.7 189.7,833.3 188,820 C186.3,806.7 186,793.3 186,780 C186,766.7 186.8,753.3 188,740 C189.2,726.7 192,716.7 193,700 C194,683.3 194,666.7 194,640 C194,613.3 193.5,573.3 193,540 C192.5,506.7 191.3,470 191,440 C190.7,410 191.2,383.3 191,360 C190.8,336.7 190.8,316.7 190,300 C189.2,283.3 187,273.3 186,260 C185,246.7 183.8,233.3 184,220 C184.2,206.7 184.5,193.3 187,180 C189.5,166.7 192.8,154 199,140 C205.2,126 214.3,108.3 224,96 C233.7,83.7 242.3,76 257,66 C271.7,56 291.2,44.3 312,36 C332.8,27.7 360.2,21 382,16 C403.8,11 425.5,7.8 443,6 C460.5,4.2 472.3,5 487,5 Z";
        const string GripLeftPath = "M200,140 C199.3,146.7 196.3,166.7 196,180 C195.7,193.3 196.8,206.7 198,220 C199.2,233.3 201,246.7 203,260 C205,273.3 207.5,286.7 210,300 C212.5,313.3 215.3,326.7 218,340 C220.7,353.3 223.5,366.7 226,380 C228.5,393.3 230.7,406.7 233,420 C235.3,433.3 237.7,446.7 240,460 C242.3,473.3 244.8,486.7 247,500 C249.2,513.3 251.2,526.7 253,540 C254.8,553.3 256.3,566.7 258,580 C259.7,593.3 261.3,606.7 263,620 C264.7,633.3 266.3,646.7 268,660 C269.7,673.3 271.7,686.7 273,700 C274.3,713.3 275.2,726.7 276,740 C276.8,753.3 277.5,766.7 278,780 C278.5,793.3 279,806.7 279,820 C279,833.3 278.5,846.7 278,860 C277.5,873.3 276.8,886.7 276,900 C275.2,913.3 274.5,926.7 273,940 C271.5,953.3 268,973.3 267,980";
        const string GripRightPath = "M765,136 C766,143.3 769.8,166 771,180 C772.2,194 772.5,206.7 772,220 C771.5,233.3 769.5,246.7 768,260 C766.5,273.3 764.8,286.7 763,300 C761.2,313.3 759.2,326.7 757,340 C754.8,353.3 752.2,366.7 750,380 C747.8,393.3 746,406.7 744,420 C742,433.3 740.2,446.7 738,460 C735.8,473.3 733.2,486.7 731,500 C728.8,513.3 727,526.7 725,540 C723,553.3 721,566.7 719,580 C717,593.3 714.8,606.7 713,620 C711.2,633.3 709.5,646.7 708,660 C706.5,673.3 705.3,686.7 704,700 C702.7,713.3 701,726.7 700,740 C699,753.3 698.3,766.7 698,780 C697.7,793.3 697.8,806.7 698,820 C698.2,833.3 698.5,846.7 699,860 C699.5,873.3 700,886.7 701,900 C702,913.3 703.7,926.7 705,940 C706.3,953.3 708.3,973.3 709,980";
        const string LeftPath = "M454,16 L443,6 C425.5,7.8 403.8,11 382,16 C360.2,21 332.8,27.7 312,36 C291.2,44.3 271.7,56 257,66 C242.3,76 233.7,83.7 224,96 C214.3,108.3 205.2,126 199,140 C199.3,146.7 196.3,166.7 196,180 C195.7,193.3 196.8,206.7 198,220 C199.2,233.3 201,246.7 203,260 C205,273.3 207.5,286.7 210,300 C212.5,313.3 215.3,326.7 218,340 C220.7,353.3 223.5,366.7 226,380 C228.5,393.3 230.7,406.7 233,420 C235.3,433.3 237.7,446.7 240,460 C242.3,473.3 244.8,486.7 247,500 C249.2,513.3 251.2,526.7 253,540 C254.8,553.3 256.3,566.7 258,580 C259.7,593.3 261.3,606.7 263,620 L450,620 L450,122 L454,122 L454,16 Z";
        const string RightPath = "M520,16 L531,6 C547.7,7.7 570.2,11.7 587,15 C603.8,18.3 613,19.2 632,26 C651,32.8 682.2,44.3 701,56 C719.8,67.7 734.2,82.7 745,96 C755.8,109.3 760.2,122 766,136 C766,143.3 769.8,166 771,180 C772.2,194 772.5,206.7 772,220 C771.5,233.3 769.5,246.7 768,260 C766.5,273.3 764.8,286.7 763,300 C761.2,313.3 759.2,326.7 757,340 C754.8,353.3 752.2,366.7 750,380 C747.8,393.3 746,406.7 744,420 C742,433.3 740.2,446.7 738,460 C735.8,473.3 733.2,486.7 731,500 C728.8,513.3 727,526.7 725,540 C723,553.3 721,566.7 719,580 C717,593.3 714.8,606.7 713,620 L524,620 L524,122 L520,122 L520,16 Z";
        const string StripPath = "M454,17 V122 H520 V17";
        const string WheelOuterPath = "M460,122 H514 A10,10 0 0 1 524,132 V610 A10,10 0 0 1 514,620 H460 A10,10 0 0 1 450,610 V132 A10,10 0 0 1 460,122 Z";
        const string WheelInnerPath = "M466,134 H508 A6,6 0 0 1 514,140 V602 A6,6 0 0 1 508,608 H466 A6,6 0 0 1 460,602 V140 A6,6 0 0 1 466,134 Z";
        const string ForwardPath = "M183.1,378.2 L194.1,494.2 A13,13 0 0 0 219.9,491.8 L208.9,375.8 A13,13 0 0 0 183.1,378.2 Z";
        const string BackPath = "M200,540.7 L206,662.7 A14,14 0 0 0 234,661.3 L228,539.3 A14,14 0 0 0 200,540.7 Z";

        static Path Art(string data, Brush fill, Brush stroke, double thickness)
        {
            Path p = new Path();
            Geometry g = Geometry.Parse(data);
            g.Freeze();
            p.Data = g;
            p.Fill = fill;
            p.Stroke = stroke;
            p.StrokeThickness = thickness;
            p.StrokeLineJoin = PenLineJoin.Round;
            p.IsHitTestVisible = false;
            return p;
        }

        static Shape Part(string data, Brush fill, Brush stroke, double thickness)
        {
            return Art(data, fill, stroke, thickness);
        }

        static TextBlock Label(string text, double centerY)
        {
            TextBlock t = Ui.T(text, 46, Ui.Muted);
            t.Width = 160;
            t.TextAlignment = TextAlignment.Right;
            Canvas.SetLeft(t, 0);
            Canvas.SetTop(t, centerY - 30);
            return t;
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
