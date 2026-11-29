// MD102 Control - small helpers that build Material-3-style WPF pieces in code,
// so the app compiles with the csc.exe that ships with Windows (no XAML compiler).

using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Shapes;

namespace MD102Control
{
    internal static class Ui
    {
        // ---------------------------------------------------------- palette
        public static SolidColorBrush C(string hex)
        {
            SolidColorBrush b = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
            b.Freeze();
            return b;
        }

        public static readonly Brush Bg = C("#0F0E13");
        public static readonly Brush Side = C("#15131B");
        public static readonly Brush Surface = C("#1C1A23");
        public static readonly Brush Surface2 = C("#221F2B");
        public static readonly Brush Well = C("#121117");
        public static readonly Brush Stroke = C("#2A2733");
        public static readonly Brush Stroke2 = C("#34303F");
        public static readonly Brush Outline = C("#4A4458");
        public static readonly Brush Text = C("#ECE9F3");
        public static readonly Brush Soft = C("#C9C5D3");
        public static readonly Brush Muted = C("#A39FB0");
        public static readonly Brush Faint = C("#6F6A7E");
        public static readonly Brush Primary = C("#B6A4FF");
        public static readonly Brush OnPrimary = C("#23104F");
        public static readonly Brush PrimaryContainer = C("#3B2C6B");
        public static readonly Brush Tonal = C("#2B2240");
        public static readonly Brush OnTonal = C("#CBBEFF");
        public static readonly Brush Highlight = C("#E4DCFF");
        public static readonly Brush Dim = C("#4A3F73");
        public static readonly Brush Teal = C("#9FE3D5");
        public static readonly Brush TealBg = C("#1E2E2B");
        public static readonly Brush Warn = C("#FFB86B");
        public static readonly Brush Danger = C("#FF8A80");

        public static readonly FontFamily Font = new FontFamily("Segoe UI Variable Text, Segoe UI");
        public static readonly FontFamily Mono = new FontFamily("Cascadia Mono, Consolas");

        // ----------------------------------------------------------- icons (24x24 stroke paths)
        public const string IcoGrid = "M4,3 H9 A1,1 0 0 1 10,4 V9 A1,1 0 0 1 9,10 H4 A1,1 0 0 1 3,9 V4 A1,1 0 0 1 4,3 Z M15,3 H20 A1,1 0 0 1 21,4 V9 A1,1 0 0 1 20,10 H15 A1,1 0 0 1 14,9 V4 A1,1 0 0 1 15,3 Z M4,14 H9 A1,1 0 0 1 10,15 V20 A1,1 0 0 1 9,21 H4 A1,1 0 0 1 3,20 V15 A1,1 0 0 1 4,14 Z M15,14 H20 A1,1 0 0 1 21,15 V20 A1,1 0 0 1 20,21 H15 A1,1 0 0 1 14,20 V15 A1,1 0 0 1 15,14 Z";
        public const string IcoPointer = "M4,4 L11,21 L13,14 L20,12 Z";
        public const string IcoScroll = "M12,3 V21 M7,8 L12,3 L17,8 M7,16 L12,21 L17,16";
        public const string IcoMouse = "M12,2 C15.3,2 18,4.7 18,8 V16 C18,19.3 15.3,22 12,22 C8.7,22 6,19.3 6,16 V8 C6,4.7 8.7,2 12,2 Z M12,2 V10";
        public const string IcoGesture = "M5,12 H19 M13,6 L19,12 L13,18";
        public const string IcoApps = "M5,4 H19 A2,2 0 0 1 21,6 V16 A2,2 0 0 1 19,18 H5 A2,2 0 0 1 3,16 V6 A2,2 0 0 1 5,4 Z M8,21 H16";
        public const string IcoBattery = "M4,7 H18 A2,2 0 0 1 20,9 V15 A2,2 0 0 1 18,17 H4 A2,2 0 0 1 2,15 V9 A2,2 0 0 1 4,7 Z M22,11 V13";
        public const string IcoGear = "M9,12 A3,3 0 1 0 15,12 A3,3 0 1 0 9,12 Z M12,2 V5 M12,19 V22 M2,12 H5 M19,12 H22 M4.9,4.9 L7,7 M17,17 L19.1,19.1 M4.9,19.1 L7,17 M17,7 L19.1,4.9";
        public const string IcoInfo = "M3,12 A9,9 0 1 0 21,12 A9,9 0 1 0 3,12 Z M12,11 V16 M12,8 V8.5";

        public static FrameworkElement Icon(string data, double size, Brush stroke)
        {
            Path p = new Path();
            p.Data = Geometry.Parse(data);
            if (stroke != null)
            {
                p.Stroke = stroke;
            }
            else
            {
                // Follow the text colour of the button the icon sits in (nav highlight).
                Binding bind = new Binding("Foreground");
                bind.RelativeSource = new RelativeSource(RelativeSourceMode.FindAncestor, typeof(Control), 1);
                p.SetBinding(Shape.StrokeProperty, bind);
            }
            p.StrokeThickness = 2;
            p.StrokeLineJoin = PenLineJoin.Round;
            p.StrokeStartLineCap = PenLineCap.Round;
            p.StrokeEndLineCap = PenLineCap.Round;
            Canvas c = new Canvas();
            c.Width = 24;
            c.Height = 24;
            c.Children.Add(p);
            Viewbox v = new Viewbox();
            v.Width = size;
            v.Height = size;
            v.Child = c;
            return v;
        }

        // ------------------------------------------------------------ theme
        public static void LoadTheme(Application app)
        {
            try
            {
                using (System.IO.Stream s = typeof(Ui).Assembly.GetManifestResourceStream("MD102Control.Theme.xaml"))
                {
                    if (s == null) return; // runs unstyled rather than not at all
                    ResourceDictionary rd = (ResourceDictionary)XamlReader.Load(s);
                    app.Resources.MergedDictionaries.Add(rd);
                }
            }
            catch (Exception ex)
            {
                try
                {
                    System.IO.File.AppendAllText(System.IO.Path.Combine(System.IO.Path.GetTempPath(), "MD102Control-error.log"),
                        DateTime.Now.ToString("u") + " theme: " + ex + Environment.NewLine);
                }
                catch
                {
                }
            }
        }

        public static Style GetStyle(string key)
        {
            return Application.Current.TryFindResource(key) as Style;
        }

        static ControlTemplate Template(string key)
        {
            return Application.Current.TryFindResource(key) as ControlTemplate;
        }

        // ------------------------------------------------------------- text
        public static TextBlock T(string text, double size, Brush fg)
        {
            TextBlock t = new TextBlock();
            t.Text = text;
            t.FontSize = size;
            t.Foreground = fg;
            t.TextWrapping = TextWrapping.Wrap;
            return t;
        }

        public static TextBlock T(string text, double size, Brush fg, FontWeight weight)
        {
            TextBlock t = T(text, size, fg);
            t.FontWeight = weight;
            return t;
        }

        public static TextBlock Num(string text, double size, Brush fg)
        {
            TextBlock t = T(text, size, fg);
            t.FontFamily = Mono;
            t.TextWrapping = TextWrapping.NoWrap;
            return t;
        }

        public static TextBlock Section(string text)
        {
            TextBlock t = T(text, 14, Soft, FontWeights.SemiBold);
            t.Margin = new Thickness(4, 14, 0, 8);
            return t;
        }

        public static Border Chip(string text, Brush bg, Brush fg)
        {
            Border b = new Border();
            b.Background = bg;
            b.CornerRadius = new CornerRadius(8);
            b.Padding = new Thickness(10, 4, 10, 4);
            b.Margin = new Thickness(0, 0, 6, 0);
            b.VerticalAlignment = VerticalAlignment.Center;
            b.Child = T(text, 12, fg);
            return b;
        }

        // ------------------------------------------------------------ layout
        public static StackPanel HStack(params UIElement[] items)
        {
            StackPanel s = new StackPanel();
            s.Orientation = Orientation.Horizontal;
            foreach (UIElement e in items) s.Children.Add(e);
            return s;
        }

        public static Border Card(UIElement child)
        {
            Border b = new Border();
            b.Background = Surface;
            b.BorderBrush = Stroke;
            b.BorderThickness = new Thickness(1);
            b.CornerRadius = new CornerRadius(20);
            b.Padding = new Thickness(20, 16, 20, 16);
            b.Child = child;
            return b;
        }

        /// <summary>A settings row: title and description on the left, control on the right.</summary>
        public static Border Row(string title, string sub, UIElement right)
        {
            Border b = Card(RowContent(title, sub, right));
            b.Margin = new Thickness(0, 0, 0, 10);
            return b;
        }

        public static Grid RowContent(string title, string sub, UIElement right)
        {
            Grid g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            StackPanel s = new StackPanel();
            s.VerticalAlignment = VerticalAlignment.Center;
            s.Children.Add(T(title, 15, Text, FontWeights.Medium));
            if (!string.IsNullOrEmpty(sub))
            {
                TextBlock st = T(sub, 13, Muted);
                st.Margin = new Thickness(0, 2, 0, 0);
                s.Children.Add(st);
            }
            g.Children.Add(s);
            if (right != null)
            {
                FrameworkElement fe = right as FrameworkElement;
                if (fe != null)
                {
                    fe.Margin = new Thickness(16, 0, 0, 0);
                    fe.VerticalAlignment = VerticalAlignment.Center;
                }
                Grid.SetColumn(right, 1);
                g.Children.Add(right);
            }
            return g;
        }

        /// <summary>A settings row with the control underneath (sliders, pickers).</summary>
        public static Border RowBelow(string title, string sub, UIElement below)
        {
            StackPanel s = new StackPanel();
            s.Children.Add(T(title, 15, Text, FontWeights.Medium));
            if (!string.IsNullOrEmpty(sub))
            {
                TextBlock st = T(sub, 13, Muted);
                st.Margin = new Thickness(0, 2, 0, 0);
                s.Children.Add(st);
            }
            FrameworkElement fe = below as FrameworkElement;
            if (fe != null) fe.Margin = new Thickness(0, 12, 0, 0);
            s.Children.Add(below);
            Border b = Card(s);
            b.Margin = new Thickness(0, 0, 0, 10);
            return b;
        }

        public static TextBlock Note(string text)
        {
            TextBlock t = T(text, 13, Muted);
            t.Margin = new Thickness(4, 0, 0, 12);
            return t;
        }

        // ----------------------------------------------------------- buttons
        public enum Kind { Filled, Tonal, Outlined, Text }

        public static Button Btn(string text, Kind kind, RoutedEventHandler click)
        {
            Button b = new Button();
            b.Content = text;
            b.Template = Template("M3ButtonTemplate");
            b.Padding = new Thickness(18, 9, 18, 9);
            b.FontSize = 14;
            b.FontWeight = FontWeights.SemiBold;
            b.Cursor = Cursors.Hand;
            b.FocusVisualStyle = null;
            b.HorizontalContentAlignment = HorizontalAlignment.Center;
            b.VerticalContentAlignment = VerticalAlignment.Center;
            switch (kind)
            {
                case Kind.Filled:
                    b.Background = Primary;
                    b.Foreground = OnPrimary;
                    b.BorderThickness = new Thickness(0);
                    break;
                case Kind.Tonal:
                    b.Background = Tonal;
                    b.Foreground = OnTonal;
                    b.BorderThickness = new Thickness(0);
                    break;
                case Kind.Outlined:
                    b.Background = Brushes.Transparent;
                    b.Foreground = OnTonal;
                    b.BorderBrush = Outline;
                    b.BorderThickness = new Thickness(1);
                    break;
                default:
                    b.Background = Brushes.Transparent;
                    b.Foreground = OnTonal;
                    b.BorderThickness = new Thickness(0);
                    break;
            }
            if (click != null) b.Click += click;
            return b;
        }

        public static Button IconBtn(string text, string tooltip, RoutedEventHandler click)
        {
            Button b = Btn(text, Kind.Text, click);
            b.Foreground = Text;
            b.FontSize = 18;
            b.Padding = new Thickness(0);
            b.Width = 44;
            b.Height = 40;
            b.ToolTip = tooltip;
            AutomationLabel(b, tooltip);
            return b;
        }

        public static void AutomationLabel(DependencyObject d, string name)
        {
            System.Windows.Automation.AutomationProperties.SetName(d, name);
        }

        public static CheckBox Switch(bool on, string label, Action<bool> changed)
        {
            CheckBox c = new CheckBox();
            Style st = GetStyle("M3Switch");
            if (st != null) c.Style = st;
            c.IsChecked = on;
            c.VerticalAlignment = VerticalAlignment.Center;
            AutomationLabel(c, label);
            c.Checked += delegate { changed(true); };
            c.Unchecked += delegate { changed(false); };
            return c;
        }

        /// <summary>Slider with its value shown at the right.</summary>
        public static FrameworkElement SliderWithValue(int min, int max, int step, int value, Func<int, string> format, Action<int> changed, out Slider slider)
        {
            Grid g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(110) });
            Slider s = new Slider();
            s.Minimum = min;
            s.Maximum = max;
            s.SmallChange = step;
            s.LargeChange = step;
            s.TickFrequency = step;
            s.IsSnapToTickEnabled = true;
            s.Value = Math.Max(min, Math.Min(max, value));
            s.VerticalAlignment = VerticalAlignment.Center;
            TextBlock v = Num(format((int)s.Value), 15, OnTonal);
            v.HorizontalAlignment = HorizontalAlignment.Right;
            v.VerticalAlignment = VerticalAlignment.Center;
            s.ValueChanged += delegate
            {
                int n = (int)Math.Round(s.Value);
                v.Text = format(n);
                changed(n);
            };
            g.Children.Add(s);
            Grid.SetColumn(v, 1);
            g.Children.Add(v);
            slider = s;
            return g;
        }

        /// <summary>A "-  value  +" stepper.</summary>
        public static FrameworkElement Stepper(int min, int max, int step, int value, Func<int, string> format, Action<int> changed)
        {
            int[] cur = new int[] { Math.Max(min, Math.Min(max, value)) };
            Border b = new Border();
            b.BorderBrush = Outline;
            b.BorderThickness = new Thickness(1);
            b.CornerRadius = new CornerRadius(12);
            TextBlock t = Num(format(cur[0]), 14, Text);
            t.MinWidth = 64;
            t.TextAlignment = TextAlignment.Center;
            t.VerticalAlignment = VerticalAlignment.Center;
            Button minus = IconBtn("\u2212", "Less", null);
            Button plus = IconBtn("+", "More", null);
            minus.Click += delegate
            {
                int n = Math.Max(min, cur[0] - step);
                if (n == cur[0]) return;
                cur[0] = n;
                t.Text = format(n);
                changed(n);
            };
            plus.Click += delegate
            {
                int n = Math.Min(max, cur[0] + step);
                if (n == cur[0]) return;
                cur[0] = n;
                t.Text = format(n);
                changed(n);
            };
            b.Child = HStack(minus, t, plus);
            return b;
        }

        public static TextBox Box(string text, double width, Action<string> changed)
        {
            TextBox tb = new TextBox();
            tb.Text = text ?? "";
            tb.Width = width;
            tb.TextChanged += delegate { changed(tb.Text); };
            return tb;
        }

        // ------------------------------------------------------------ menus
        /// <summary>A dark pop-up menu under a button.</summary>
        public static Popup Menu(UIElement target, IList<KeyValuePair<string, Action>> items)
        {
            Popup pop = new Popup();
            pop.PlacementTarget = target;
            pop.Placement = PlacementMode.Bottom;
            pop.StaysOpen = false;
            pop.AllowsTransparency = true;
            pop.PopupAnimation = PopupAnimation.Fade;
            StackPanel s = new StackPanel();
            foreach (KeyValuePair<string, Action> it in items)
            {
                if (it.Value == null)
                {
                    TextBlock h = T(it.Key, 12, Muted);
                    h.Margin = new Thickness(12, 8, 12, 4);
                    s.Children.Add(h);
                    continue;
                }
                Action act = it.Value;
                Button b = Btn(it.Key, Kind.Text, null);
                b.Template = Template("M3TileTemplate");
                b.Foreground = Text;
                b.FontWeight = FontWeights.Normal;
                b.HorizontalContentAlignment = HorizontalAlignment.Left;
                b.Padding = new Thickness(12, 8, 12, 8);
                b.Click += delegate
                {
                    pop.IsOpen = false;
                    act();
                };
                s.Children.Add(b);
            }
            ScrollViewer sv = new ScrollViewer();
            sv.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
            sv.MaxHeight = 420;
            sv.Content = s;
            Border bd = new Border();
            bd.Background = C("#24212D");
            bd.BorderBrush = C("#3A3546");
            bd.BorderThickness = new Thickness(1);
            bd.CornerRadius = new CornerRadius(14);
            bd.Padding = new Thickness(4);
            bd.Margin = new Thickness(0, 6, 0, 0);
            bd.MinWidth = 220;
            bd.MaxWidth = 460;
            bd.Child = sv;
            pop.Child = bd;
            return pop;
        }

        // ------------------------------------------------------------ charts
        public static FrameworkElement Bar(double fraction, Brush fill, double height)
        {
            Grid g = new Grid();
            g.Height = height;
            Border track = new Border();
            track.Background = Stroke;
            track.CornerRadius = new CornerRadius(height / 2);
            g.Children.Add(track);
            Grid inner = new Grid();
            inner.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(Math.Max(0, Math.Min(1, fraction)), GridUnitType.Star) });
            inner.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(Math.Max(0, 1 - Math.Min(1, fraction)), GridUnitType.Star) });
            Border f = new Border();
            f.Background = fill;
            f.CornerRadius = new CornerRadius(height / 2);
            inner.Children.Add(f);
            g.Children.Add(inner);
            return g;
        }

        /// <summary>Line chart with a soft fill under it.</summary>
        public static FrameworkElement Spark(IList<double> values, double width, double height, Brush line, Brush fill)
        {
            Canvas c = new Canvas();
            c.Width = width;
            c.Height = height;
            if (values == null || values.Count < 2) return c;
            double max = 0;
            foreach (double v in values) max = Math.Max(max, v);
            if (max <= 0) max = 1;
            PointCollection pts = new PointCollection();
            for (int i = 0; i < values.Count; i++)
            {
                double x = width * i / (values.Count - 1);
                double y = height - 4 - (height - 8) * values[i] / max;
                pts.Add(new Point(x, y));
            }
            if (fill != null)
            {
                Polygon area = new Polygon();
                PointCollection ap = new PointCollection(pts);
                ap.Add(new Point(width, height));
                ap.Add(new Point(0, height));
                area.Points = ap;
                area.Fill = fill;
                c.Children.Add(area);
            }
            Polyline pl = new Polyline();
            pl.Points = pts;
            pl.Stroke = line;
            pl.StrokeThickness = 2.5;
            pl.StrokeLineJoin = PenLineJoin.Round;
            c.Children.Add(pl);
            return c;
        }

        /// <summary>Circular progress ring with a label in the middle.</summary>
        public static FrameworkElement Ring(double fraction, double size, string big, string small)
        {
            Grid g = new Grid();
            g.Width = size;
            g.Height = size;
            double r = size / 2 - 6;
            Ellipse bgRing = new Ellipse();
            bgRing.Stroke = Stroke;
            bgRing.StrokeThickness = 10;
            bgRing.Margin = new Thickness(1);
            g.Children.Add(bgRing);
            fraction = Math.Max(0, Math.Min(0.9999, fraction));
            if (fraction > 0.001)
            {
                double a = fraction * 2 * Math.PI;
                Point start = new Point(size / 2, size / 2 - r);
                Point end = new Point(size / 2 + r * Math.Sin(a), size / 2 - r * Math.Cos(a));
                PathFigure fig = new PathFigure();
                fig.StartPoint = start;
                fig.Segments.Add(new ArcSegment(end, new Size(r, r), 0, fraction > 0.5, SweepDirection.Clockwise, true));
                PathGeometry geo = new PathGeometry();
                geo.Figures.Add(fig);
                Path arc = new Path();
                arc.Data = geo;
                arc.Stroke = Primary;
                arc.StrokeThickness = 10;
                arc.StrokeStartLineCap = PenLineCap.Round;
                arc.StrokeEndLineCap = PenLineCap.Round;
                g.Children.Add(arc);
            }
            StackPanel s = new StackPanel();
            s.HorizontalAlignment = HorizontalAlignment.Center;
            s.VerticalAlignment = VerticalAlignment.Center;
            TextBlock b = T(big, 22, Text, FontWeights.Bold);
            b.HorizontalAlignment = HorizontalAlignment.Center;
            TextBlock sm = T(small, 11, Muted);
            sm.HorizontalAlignment = HorizontalAlignment.Center;
            s.Children.Add(b);
            s.Children.Add(sm);
            g.Children.Add(s);
            return g;
        }

        public static string Thousands(long n)
        {
            return n.ToString("#,0", System.Globalization.CultureInfo.InvariantCulture);
        }
    }

    /// <summary>A drop-down of actions, plus a box for custom shortcuts / programs.</summary>
    internal sealed class ActionPicker : StackPanel
    {
        readonly ActionBinding binding;
        readonly Action changed;
        readonly ComboBox combo;
        readonly TextBox param;
        readonly Button browse;
        bool loading;

        public ActionPicker(ActionBinding b, Action changed)
        {
            binding = b;
            this.changed = changed;
            Orientation = Orientation.Horizontal;

            combo = new ComboBox();
            combo.Width = 290;
            foreach (ActionType t in ActionNames.All) combo.Items.Add(ActionNames.Get(t));
            loading = true;
            int idx = Array.IndexOf(ActionNames.All, b.Type);
            combo.SelectedIndex = idx < 0 ? 0 : idx;
            loading = false;
            Ui.AutomationLabel(combo, "Action");

            param = new TextBox();
            param.Width = 190;
            param.Margin = new Thickness(8, 0, 0, 0);
            param.Text = b.Param ?? "";

            browse = Ui.Btn("...", Ui.Kind.Tonal, null);
            browse.Margin = new Thickness(8, 0, 0, 0);
            browse.Padding = new Thickness(14, 9, 14, 9);
            browse.ToolTip = "Choose a program or file";

            Children.Add(combo);
            Children.Add(param);
            Children.Add(browse);

            combo.SelectionChanged += delegate
            {
                if (loading || combo.SelectedIndex < 0) return;
                binding.Type = ActionNames.All[combo.SelectedIndex];
                UpdateParam();
                changed();
            };
            param.TextChanged += delegate
            {
                if (loading) return;
                binding.Param = param.Text;
                CheckParam();
                changed();
            };
            browse.Click += delegate
            {
                Microsoft.Win32.OpenFileDialog dlg = new Microsoft.Win32.OpenFileDialog();
                dlg.Title = "Choose a program or file";
                dlg.Filter = "Programs (*.exe)|*.exe|All files (*.*)|*.*";
                if (dlg.ShowDialog() == true)
                {
                    string path = dlg.FileName;
                    param.Text = path.IndexOf(' ') >= 0 ? "\"" + path + "\"" : path;
                }
            };
            UpdateParam();
        }

        void UpdateParam()
        {
            bool shortcut = binding.Type == ActionType.CustomShortcut;
            bool program = binding.Type == ActionType.RunProgram;
            param.Visibility = shortcut || program ? Visibility.Visible : Visibility.Collapsed;
            browse.Visibility = program ? Visibility.Visible : Visibility.Collapsed;
            param.ToolTip = shortcut ? "Keys joined with +, e.g. Ctrl+Shift+Esc" : "e.g. notepad, a file or folder, or https://...";
            CheckParam();
        }

        void CheckParam()
        {
            if (binding.Type == ActionType.CustomShortcut)
            {
                string error;
                Shortcut.Parse(param.Text, out error);
                param.BorderBrush = error == null ? Ui.Stroke2 : Ui.Danger;
            }
            else
            {
                param.BorderBrush = Ui.Stroke2;
            }
        }
    }
}
