// MD102 Control - reads and changes Windows' own mouse settings.
// Changes are applied for the current session only (never written to the
// registry), and the original values are put back when the app exits.

using System;
using System.Windows.Forms;
using Microsoft.Win32;

namespace MD102Control
{
    internal sealed class MouseSnapshot
    {
        public int Speed;
        public int[] Accel;
        public int ScrollLines;
        public bool Swap;
        public int DoubleClick;
        public bool ClickLock;
        public bool Sonar;
    }

    internal static class WindowsMouse
    {
        const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        const string RunValue = "MD102Control";

        static int Clamp(int v, int min, int max)
        {
            return v < min ? min : (v > max ? max : v);
        }

        // ------------------------------------------------------ pointer speed
        public static int GetSpeed()
        {
            int v = 10;
            Native.SystemParametersInfoInt(Native.SPI_GETMOUSESPEED, 0, ref v, 0);
            return v;
        }

        public static void SetSpeed(int v)
        {
            Native.SystemParametersInfo(Native.SPI_SETMOUSESPEED, 0, new IntPtr(Clamp(v, 1, 20)), Native.SPIF_SENDCHANGE);
        }

        // ------------------------------------------- enhance pointer precision
        public static int[] GetAccel()
        {
            int[] a = new int[3];
            Native.SystemParametersInfoArray(Native.SPI_GETMOUSE, 0, a, 0);
            return a;
        }

        static void SetAccel(int[] a)
        {
            Native.SystemParametersInfoArray(Native.SPI_SETMOUSE, 0, a, Native.SPIF_SENDCHANGE);
        }

        public static bool GetEnhancePrecision()
        {
            return GetAccel()[2] != 0;
        }

        public static void SetEnhancePrecision(bool on)
        {
            int[] a = GetAccel();
            if (on)
            {
                if (a[0] == 0 && a[1] == 0)
                {
                    a[0] = 6;   // Windows defaults
                    a[1] = 10;
                }
                a[2] = 1;
            }
            else
            {
                a[2] = 0;
            }
            SetAccel(a);
        }

        // ------------------------------------------------------------- scroll
        public static int GetScrollLines()
        {
            int v = 3;
            Native.SystemParametersInfoInt(Native.SPI_GETWHEELSCROLLLINES, 0, ref v, 0);
            return v; // -1 (WHEEL_PAGESCROLL) means one screen at a time
        }

        public static void SetScrollLines(int lines)
        {
            // Saved the same way the Windows Settings app saves it. Chrome, Edge and
            // newer Windows 11 apps read the saved value, so a session-only change
            // is ignored by them. The original value is put back on exit.
            Native.SystemParametersInfo(Native.SPI_SETWHEELSCROLLLINES, unchecked((uint)lines), IntPtr.Zero,
                Native.SPIF_UPDATEINIFILE | Native.SPIF_SENDCHANGE);
        }

        // ------------------------------------------------------------ buttons
        public static bool GetSwap()
        {
            return Native.GetSystemMetrics(Native.SM_SWAPBUTTON) != 0;
        }

        public static void SetSwap(bool swap)
        {
            Native.SystemParametersInfo(Native.SPI_SETMOUSEBUTTONSWAP, swap ? 1u : 0u, IntPtr.Zero, Native.SPIF_SENDCHANGE);
        }

        public static int GetDoubleClick()
        {
            return (int)Native.GetDoubleClickTime();
        }

        public static void SetDoubleClick(int ms)
        {
            Native.SystemParametersInfo(Native.SPI_SETDOUBLECLICKTIME, (uint)Clamp(ms, 100, 1500), IntPtr.Zero, Native.SPIF_SENDCHANGE);
        }

        public static bool GetClickLock()
        {
            int v = 0;
            Native.SystemParametersInfoInt(Native.SPI_GETMOUSECLICKLOCK, 0, ref v, 0);
            return v != 0;
        }

        public static void SetClickLock(bool on)
        {
            Native.SystemParametersInfo(Native.SPI_SETMOUSECLICKLOCK, 0, new IntPtr(on ? 1 : 0), Native.SPIF_SENDCHANGE);
        }

        public static bool GetSonar()
        {
            int v = 0;
            Native.SystemParametersInfoInt(Native.SPI_GETMOUSESONAR, 0, ref v, 0);
            return v != 0;
        }

        public static void SetSonar(bool on)
        {
            Native.SystemParametersInfo(Native.SPI_SETMOUSESONAR, 0, new IntPtr(on ? 1 : 0), Native.SPIF_SENDCHANGE);
        }

        // ------------------------------------------------- snapshot / restore
        public static MouseSnapshot Capture()
        {
            MouseSnapshot s = new MouseSnapshot();
            s.Speed = GetSpeed();
            s.Accel = GetAccel();
            s.ScrollLines = GetScrollLines();
            s.Swap = GetSwap();
            s.DoubleClick = GetDoubleClick();
            s.ClickLock = GetClickLock();
            s.Sonar = GetSonar();
            return s;
        }

        public static void Restore(MouseSnapshot s)
        {
            if (s == null) return;
            if (GetSpeed() != s.Speed) SetSpeed(s.Speed);
            int[] now = GetAccel();
            if (now[0] != s.Accel[0] || now[1] != s.Accel[1] || now[2] != s.Accel[2]) SetAccel((int[])s.Accel.Clone());
            if (GetScrollLines() != s.ScrollLines) SetScrollLines(s.ScrollLines);
            if (GetSwap() != s.Swap) SetSwap(s.Swap);
            if (GetDoubleClick() != s.DoubleClick) SetDoubleClick(s.DoubleClick);
            if (GetClickLock() != s.ClickLock) SetClickLock(s.ClickLock);
            if (GetSonar() != s.Sonar) SetSonar(s.Sonar);
        }

        /// <summary>Apply a profile's pointer/scroll values, touching only what differs.</summary>
        public static void ApplyProfile(Profile p)
        {
            ApplyProfile(p, 0);
        }

        /// <param name="speedOverride">pointer speed to use instead of the profile's (precision mode), or 0</param>
        public static void ApplyProfile(Profile p, int speedOverride)
        {
            int speed = speedOverride > 0 ? speedOverride : p.PointerSpeed;
            if (GetSpeed() != speed) SetSpeed(speed);
            if (GetEnhancePrecision() != p.EnhancePrecision) SetEnhancePrecision(p.EnhancePrecision);
            if (GetScrollLines() != p.ScrollLines) SetScrollLines(p.ScrollLines);
        }

        public static void ApplyGlobals(AppSettings s)
        {
            if (GetSwap() != s.SwapButtons) SetSwap(s.SwapButtons);
            if (GetDoubleClick() != s.DoubleClickTime) SetDoubleClick(s.DoubleClickTime);
            if (GetClickLock() != s.ClickLock) SetClickLock(s.ClickLock);
            if (GetSonar() != s.FindPointerWithCtrl) SetSonar(s.FindPointerWithCtrl);
        }

        // ------------------------------------------------- start with Windows
        static string StartCommand()
        {
            return "\"" + Application.ExecutablePath + "\" --tray";
        }

        public static bool GetStartWithWindows()
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(RunKey, false))
                {
                    return k != null && k.GetValue(RunValue) != null;
                }
            }
            catch
            {
                return false;
            }
        }

        public static void SetStartWithWindows(bool on)
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.CreateSubKey(RunKey))
                {
                    if (k == null) return;
                    if (on) k.SetValue(RunValue, StartCommand());
                    else k.DeleteValue(RunValue, false);
                }
            }
            catch
            {
            }
        }

        /// <summary>Portable app may have been moved: keep the startup entry pointing at this exe.</summary>
        public static void FixStartupPath()
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(RunKey, true))
                {
                    if (k == null) return;
                    object v = k.GetValue(RunValue);
                    if (v != null && !string.Equals(v.ToString(), StartCommand(), StringComparison.OrdinalIgnoreCase))
                        k.SetValue(RunValue, StartCommand());
                }
            }
            catch
            {
            }
        }
    }
}
