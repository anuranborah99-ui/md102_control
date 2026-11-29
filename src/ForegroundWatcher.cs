// MD102 Control - tells the app which program is in front, so per-app
// profiles can switch automatically.

using System;
using System.Diagnostics;

namespace MD102Control
{
    internal sealed class ForegroundWatcher : IDisposable
    {
        readonly Native.WinEventDelegate proc;
        IntPtr hook;

        /// <summary>Raised on the UI thread with (process name without .exe, process id).</summary>
        public event Action<string, uint> Changed;

        public ForegroundWatcher()
        {
            proc = OnEvent;
            hook = Native.SetWinEventHook(Native.EVENT_SYSTEM_FOREGROUND, Native.EVENT_SYSTEM_FOREGROUND,
                IntPtr.Zero, proc, 0, 0, Native.WINEVENT_OUTOFCONTEXT);
        }

        void OnEvent(IntPtr hWinEventHook, uint eventType, IntPtr hwnd, int idObject, int idChild, uint thread, uint time)
        {
            Raise(hwnd);
        }

        public void Poll()
        {
            Raise(Native.GetForegroundWindow());
        }

        void Raise(IntPtr hwnd)
        {
            uint pid;
            string name = Identify(hwnd, out pid);
            Action<string, uint> handler = Changed;
            if (handler != null) handler(name, pid);
        }

        static string ProcessName(uint pid)
        {
            if (pid == 0) return "";
            try
            {
                using (Process p = Process.GetProcessById((int)pid))
                {
                    return p.ProcessName;
                }
            }
            catch
            {
                return "";
            }
        }

        static string Identify(IntPtr hwnd, out uint pid)
        {
            pid = 0;
            if (hwnd == IntPtr.Zero) return "";
            Native.GetWindowThreadProcessId(hwnd, out pid);
            string name = ProcessName(pid);

            // Store / modern apps (Settings, Photos, Calculator...) are hosted inside
            // ApplicationFrameHost. Look at the child window to find the real app.
            if (string.Equals(name, "ApplicationFrameHost", StringComparison.OrdinalIgnoreCase))
            {
                uint hostPid = pid;
                uint childPid = 0;
                Native.EnumChildWindows(hwnd, delegate(IntPtr child, IntPtr lParam)
                {
                    uint cp;
                    Native.GetWindowThreadProcessId(child, out cp);
                    if (cp != 0 && cp != hostPid)
                    {
                        childPid = cp;
                        return false;
                    }
                    return true;
                }, IntPtr.Zero);

                if (childPid != 0)
                {
                    string childName = ProcessName(childPid);
                    if (childName.Length > 0)
                    {
                        pid = childPid;
                        return childName;
                    }
                }
            }
            return name;
        }

        public void Dispose()
        {
            if (hook != IntPtr.Zero)
            {
                Native.UnhookWinEvent(hook);
                hook = IntPtr.Zero;
            }
        }
    }
}
