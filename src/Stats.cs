// MD102 Control - usage stats for the Playground.
//
// Only COUNTS are kept: how many clicks per button, wheel notches, how far the
// pointer travelled, which actions ran, which apps got clicks, battery level per
// day. Never where you clicked, what you typed, or screenshots. Everything stays
// in MD102Control.stats.xml next to the settings file.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Xml.Serialization;

namespace MD102Control
{
    public class DayStats
    {
        public string Date = "";
        public long[] Clicks = new long[5];   // 0 left, 1 right, 2 wheel, 3 back, 4 forward
        public long ScrollUp;
        public long ScrollDown;
        public double TravelPx;
        public int ActiveMinutes;
        public long[] Hourly = new long[24];
        public long Blocked;
    }

    public class NamedCount
    {
        public string Name = "";
        public long Count;
    }

    public class BatteryPoint
    {
        public string Date = "";
        public int Percent;
    }

    [XmlRoot("MD102Stats")]
    public class StatsData
    {
        public int Version = 1;
        public string Since = "";
        public long[] TotalClicks = new long[5];
        public long TotalScroll;
        public double TotalTravelPx;
        public long TotalBlocked;
        public long[] Gestures = new long[4];   // 0 up, 1 down, 2 left, 3 right
        public List<DayStats> Days = new List<DayStats>();
        public List<NamedCount> Actions = new List<NamedCount>();
        public List<NamedCount> Apps = new List<NamedCount>();
        public List<BatteryPoint> Battery = new List<BatteryPoint>();
        public string BatteryChanged = "";

        internal void Repair()
        {
            if (string.IsNullOrEmpty(Since)) Since = DateTime.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            if (TotalClicks == null || TotalClicks.Length != 5) TotalClicks = new long[5];
            if (Gestures == null || Gestures.Length != 4) Gestures = new long[4];
            if (Days == null) Days = new List<DayStats>();
            if (Actions == null) Actions = new List<NamedCount>();
            if (Apps == null) Apps = new List<NamedCount>();
            if (Battery == null) Battery = new List<BatteryPoint>();
            if (BatteryChanged == null) BatteryChanged = "";
            Days.RemoveAll(delegate(DayStats d) { return d == null || string.IsNullOrEmpty(d.Date); });
            foreach (DayStats d in Days)
            {
                if (d.Clicks == null || d.Clicks.Length != 5) d.Clicks = new long[5];
                if (d.Hourly == null || d.Hourly.Length != 24) d.Hourly = new long[24];
            }
        }
    }

    /// <summary>A copy of the numbers the Playground shows, taken under the lock.</summary>
    internal sealed class StatsSnapshot
    {
        public string Since = "";
        public long[] TodayClicks = new long[5];
        public long[] TotalClicks = new long[5];
        public long TodayUp, TodayDown, TotalScroll;
        public double TodayTravelM, TotalTravelM;
        public int ActiveMinutes;
        public long[] Hourly = new long[24];
        public long BlockedToday, BlockedTotal;
        public long[] Gestures = new long[4];
        public List<NamedCount> TopActions = new List<NamedCount>();
        public List<NamedCount> TopApps = new List<NamedCount>();
        public List<long> ScrollDays = new List<long>();   // last 14 days, oldest first
        public List<int> BatteryDays = new List<int>();    // last 30 readings, oldest first
        public string BatteryChanged = "";
        public double DaysLeft = -1;

        public long TodayClickTotal
        {
            get
            {
                long t = 0;
                foreach (long c in TodayClicks) t += c;
                return t;
            }
        }
    }

    internal sealed class StatsCollector
    {
        readonly object gate = new object();
        StatsData data;
        DayStats today;
        int lastDayCheck = int.MinValue;
        int lastMinute = -1;
        int lastX, lastY;
        bool havePos;

        public volatile bool Enabled = true;
        volatile bool dirty;

        /// <summary>True (once) if anything changed since the last call: skip pointless saves.</summary>
        public bool TakeDirty()
        {
            bool d = dirty;
            dirty = false;
            return d;
        }

        /// <summary>Millimetres per screen pixel on the main display (for "metres on screen").</summary>
        public static readonly double MmPerPixel = ReadMmPerPixel();

        public StatsCollector(StatsData d)
        {
            data = d ?? new StatsData();
            data.Repair();
        }

        static double ReadMmPerPixel()
        {
            try
            {
                IntPtr dc = Native.GetDC(IntPtr.Zero);
                int mm = Native.GetDeviceCaps(dc, 4);   // HORZSIZE
                int px = Native.GetDeviceCaps(dc, 8);   // HORZRES
                Native.ReleaseDC(IntPtr.Zero, dc);
                if (mm > 50 && px > 200) return (double)mm / px;
            }
            catch
            {
            }
            return 0.25;
        }

        static string DateKey(DateTime d)
        {
            return d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        }

        int hour; // local hour, refreshed with the day check (no DateTime.Now per click)

        // Must be called under the lock.
        DayStats Today()
        {
            int now = Environment.TickCount;
            if (today == null || unchecked(now - lastDayCheck) > 10000 || unchecked(now - lastDayCheck) < 0)
            {
                lastDayCheck = now;
                DateTime local = DateTime.Now;
                hour = local.Hour;
                string key = DateKey(local);
                if (today == null || today.Date != key)
                {
                    today = null;
                    foreach (DayStats d in data.Days) if (d.Date == key) today = d;
                    if (today == null)
                    {
                        today = new DayStats();
                        today.Date = key;
                        data.Days.Add(today);
                        while (data.Days.Count > 31) data.Days.RemoveAt(0);
                    }
                }
            }
            return today;
        }

        void Touch(DayStats t)
        {
            dirty = true;
            int m = Environment.TickCount / 60000;
            if (m != lastMinute)
            {
                lastMinute = m;
                t.ActiveMinutes++;
            }
        }

        static void Inc(List<NamedCount> list, string name, long by)
        {
            foreach (NamedCount n in list)
            {
                if (n.Name == name)
                {
                    n.Count += by;
                    return;
                }
            }
            if (list.Count >= 200) return; // keep the file small
            NamedCount c = new NamedCount();
            c.Name = name;
            c.Count = by;
            list.Add(c);
        }

        // ------------------------------------------------ recording (hook thread)

        public void Click(int button, string app)
        {
            if (!Enabled || button < 0 || button > 4) return;
            lock (gate)
            {
                DayStats t = Today();
                t.Clicks[button]++;
                data.TotalClicks[button]++;
                t.Hourly[hour]++;
                Touch(t);
                if (!string.IsNullOrEmpty(app)) Inc(data.Apps, app, 1);
            }
        }

        public void Scroll(bool up)
        {
            if (!Enabled) return;
            lock (gate)
            {
                DayStats t = Today();
                if (up) t.ScrollUp++;
                else t.ScrollDown++;
                data.TotalScroll++;
                Touch(t);
            }
        }

        public void Move(int x, int y)
        {
            if (!Enabled) return;
            lock (gate)
            {
                if (havePos)
                {
                    double dx = x - lastX, dy = y - lastY;
                    double d = Math.Sqrt(dx * dx + dy * dy);
                    if (d < 3000)
                    {
                        DayStats t = Today();
                        t.TravelPx += d;
                        data.TotalTravelPx += d;
                        Touch(t);
                    }
                }
                lastX = x;
                lastY = y;
                havePos = true;
            }
        }

        public void Blocked()
        {
            if (!Enabled) return;
            dirty = true;
            lock (gate)
            {
                Today().Blocked++;
                data.TotalBlocked++;
            }
        }

        public void Gesture(int dir)
        {
            if (!Enabled || dir < 0 || dir > 3) return;
            dirty = true;
            lock (gate) data.Gestures[dir]++;
        }

        public void Action(string name)
        {
            if (!Enabled || string.IsNullOrEmpty(name)) return;
            dirty = true;
            lock (gate) Inc(data.Actions, name, 1);
        }

        // ------------------------------------------------------ battery (UI)

        public void Battery(int percent)
        {
            if (percent < 0 || percent > 100) return;
            dirty = true;
            lock (gate)
            {
                string key = DateKey(DateTime.Now);
                BatteryPoint last = data.Battery.Count > 0 ? data.Battery[data.Battery.Count - 1] : null;
                // A big jump up means a fresh battery went in.
                if (last != null && percent >= last.Percent + 15) data.BatteryChanged = key;
                if (last != null && last.Date == key)
                {
                    last.Percent = percent;
                }
                else
                {
                    BatteryPoint p = new BatteryPoint();
                    p.Date = key;
                    p.Percent = percent;
                    data.Battery.Add(p);
                    while (data.Battery.Count > 400) data.Battery.RemoveAt(0);
                }
            }
        }

        // --------------------------------------------------------- reading

        public StatsSnapshot Snapshot()
        {
            StatsSnapshot s = new StatsSnapshot();
            lock (gate)
            {
                DayStats t = Today();
                Array.Copy(t.Clicks, s.TodayClicks, 5);
                Array.Copy(data.TotalClicks, s.TotalClicks, 5);
                Array.Copy(t.Hourly, s.Hourly, 24);
                Array.Copy(data.Gestures, s.Gestures, 4);
                s.Since = data.Since;
                s.TodayUp = t.ScrollUp;
                s.TodayDown = t.ScrollDown;
                s.TotalScroll = data.TotalScroll;
                s.TodayTravelM = t.TravelPx * MmPerPixel / 1000.0;
                s.TotalTravelM = data.TotalTravelPx * MmPerPixel / 1000.0;
                s.ActiveMinutes = t.ActiveMinutes;
                s.BlockedToday = t.Blocked;
                s.BlockedTotal = data.TotalBlocked;
                s.TopActions = Top(data.Actions, 5);
                s.TopApps = Top(data.Apps, 5);
                s.BatteryChanged = data.BatteryChanged;

                // Scroll for the last 14 calendar days (0 for days with no use)
                DateTime day = DateTime.Now.Date.AddDays(-13);
                for (int i = 0; i < 14; i++)
                {
                    string key = DateKey(day.AddDays(i));
                    long v = 0;
                    foreach (DayStats d in data.Days) if (d.Date == key) v = d.ScrollUp + d.ScrollDown;
                    s.ScrollDays.Add(v);
                }

                int start = Math.Max(0, data.Battery.Count - 30);
                for (int i = start; i < data.Battery.Count; i++) s.BatteryDays.Add(data.Battery[i].Percent);
                s.DaysLeft = EstimateDaysLeft();
            }
            return s;
        }

        static List<NamedCount> Top(List<NamedCount> list, int n)
        {
            List<NamedCount> copy = new List<NamedCount>();
            foreach (NamedCount c in list)
            {
                NamedCount k = new NamedCount();
                k.Name = c.Name;
                k.Count = c.Count;
                copy.Add(k);
            }
            copy.Sort(delegate(NamedCount a, NamedCount b) { return b.Count.CompareTo(a.Count); });
            if (copy.Count > n) copy.RemoveRange(n, copy.Count - n);
            return copy;
        }

        /// <summary>Straight-line fit of battery % per day since the last battery change.</summary>
        double EstimateDaysLeft()
        {
            List<double> xs = new List<double>();
            List<double> ys = new List<double>();
            DateTime first = DateTime.MinValue;
            foreach (BatteryPoint p in data.Battery)
            {
                if (!string.IsNullOrEmpty(data.BatteryChanged) && string.CompareOrdinal(p.Date, data.BatteryChanged) < 0) continue;
                DateTime d;
                if (!DateTime.TryParseExact(p.Date, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out d)) continue;
                if (first == DateTime.MinValue) first = d;
                xs.Add((d - first).TotalDays);
                ys.Add(p.Percent);
            }
            if (xs.Count < 3 || xs[xs.Count - 1] < 3) return -1;

            double mx = 0, my = 0;
            for (int i = 0; i < xs.Count; i++)
            {
                mx += xs[i];
                my += ys[i];
            }
            mx /= xs.Count;
            my /= ys.Count;
            double num = 0, den = 0;
            for (int i = 0; i < xs.Count; i++)
            {
                num += (xs[i] - mx) * (ys[i] - my);
                den += (xs[i] - mx) * (xs[i] - mx);
            }
            if (den <= 0) return -1;
            double slope = num / den;            // % per day (negative while draining)
            if (slope > -0.02) return -1;        // too slow to estimate yet
            return ys[ys.Count - 1] / -slope;
        }

        // ------------------------------------------------------ admin

        public void Reset()
        {
            lock (gate)
            {
                List<BatteryPoint> keepBattery = data.Battery;
                string changed = data.BatteryChanged;
                data = new StatsData();
                data.Repair();
                data.Battery = keepBattery;      // battery history isn't "usage", keep it
                data.BatteryChanged = changed;
                today = null;
                havePos = false;
                dirty = true;
            }
        }

        public void Save(Stream stream)
        {
            lock (gate)
            {
                StatsStore.Serializer.Serialize(stream, data);
            }
        }
    }

    internal static class StatsStore
    {
        public const string FileName = "MD102Control.stats.xml";
        public static readonly XmlSerializer Serializer = new XmlSerializer(typeof(StatsData));

        static string LocalPath
        {
            get { return Path.Combine(Path.GetDirectoryName(SettingsStore.FilePath), FileName); }
        }

        static string CarryPath
        {
            get { return Path.Combine(Path.GetDirectoryName(SettingsStore.CarryOverPath), FileName); }
        }

        public static StatsData Load()
        {
            foreach (string path in new string[] { LocalPath, CarryPath })
            {
                try
                {
                    if (!File.Exists(path)) continue;
                    using (FileStream fs = File.OpenRead(path))
                    {
                        StatsData d = (StatsData)Serializer.Deserialize(fs);
                        if (d != null)
                        {
                            d.Repair();
                            return d;
                        }
                    }
                }
                catch
                {
                }
            }
            StatsData fresh = new StatsData();
            fresh.Repair();
            return fresh;
        }

        public static void Save(StatsCollector stats)
        {
            Write(stats, LocalPath);
            if (!string.Equals(Path.GetFullPath(LocalPath), Path.GetFullPath(CarryPath), StringComparison.OrdinalIgnoreCase))
                Write(stats, CarryPath);
        }

        static void Write(StatsCollector stats, string path)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                string tmp = path + ".tmp";
                using (FileStream fs = File.Create(tmp)) stats.Save(fs);
                if (File.Exists(path)) File.Delete(path);
                File.Move(tmp, path);
            }
            catch
            {
            }
        }
    }
}
