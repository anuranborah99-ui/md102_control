// MD102 Control - turns an action (Back, Copy, Volume up, custom shortcut...)
// into synthetic mouse/keyboard input with SendInput.

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace MD102Control
{
    internal static class InputSender
    {
        const ushort CTRL = 0xA2;   // VK_LCONTROL
        const ushort SHIFT = 0xA0;  // VK_LSHIFT
        const ushort ALT = 0xA4;    // VK_LMENU
        const ushort WIN = 0x5B;    // VK_LWIN
        const ushort TAB = 0x09;
        const ushort LEFT = 0x25;
        const ushort RIGHT = 0x27;
        const ushort F4 = 0x73;
        const ushort F5 = 0x74;

        static readonly int InputSize = Marshal.SizeOf(typeof(Native.INPUT));
        static readonly IntPtr Marker = new IntPtr(0x4D443130); // "MD10"

        // ------------------------------------------------------------ building

        static Native.INPUT Key(ushort vk, bool up)
        {
            Native.INPUT input = new Native.INPUT();
            input.type = Native.INPUT_KEYBOARD;
            input.U.ki.wVk = vk;
            input.U.ki.wScan = (ushort)Native.MapVirtualKey(vk, 0);
            uint flags = up ? Native.KEYEVENTF_KEYUP : 0;
            if (IsExtended(vk)) flags |= Native.KEYEVENTF_EXTENDEDKEY;
            input.U.ki.dwFlags = flags;
            input.U.ki.dwExtraInfo = Marker;
            return input;
        }

        static Native.INPUT Mouse(uint flags, uint data)
        {
            Native.INPUT input = new Native.INPUT();
            input.type = Native.INPUT_MOUSE;
            input.U.mi.dwFlags = flags;
            input.U.mi.mouseData = data;
            input.U.mi.dwExtraInfo = Marker;
            return input;
        }

        static bool IsExtended(ushort vk)
        {
            if (vk >= 0x21 && vk <= 0x28) return true;   // PgUp PgDn End Home arrows
            if (vk == 0x2C || vk == 0x2D || vk == 0x2E) return true; // PrtSc Ins Del
            if (vk == 0x5B || vk == 0x5C || vk == 0x5D) return true; // Win keys, Apps
            if (vk == 0x6F || vk == 0x90) return true;   // Num /, NumLock
            if (vk == 0xA3 || vk == 0xA5) return true;   // right Ctrl / Alt
            if (vk >= 0xA6 && vk <= 0xB7) return true;   // browser / media / volume keys
            return false;
        }

        static void Send(List<Native.INPUT> inputs)
        {
            if (inputs.Count == 0) return;
            Native.SendInput((uint)inputs.Count, inputs.ToArray(), InputSize);
        }

        // ------------------------------------------------------------- public

        public static void MouseButton(uint flags)
        {
            List<Native.INPUT> list = new List<Native.INPUT>();
            list.Add(Mouse(flags, 0));
            Send(list);
        }

        public static void Wheel(int delta)
        {
            List<Native.INPUT> list = new List<Native.INPUT>();
            list.Add(Mouse(Native.MOUSEEVENTF_WHEEL, unchecked((uint)delta)));
            Send(list);
        }

        /// <summary>Sends a wheel amount as whole notches (plus any remainder), so apps that
        /// treat every wheel message as one notch still scroll the right distance.</summary>
        public static void WheelBurst(int total, bool horizontal)
        {
            uint flag = horizontal ? Native.MOUSEEVENTF_HWHEEL : Native.MOUSEEVENTF_WHEEL;
            List<Native.INPUT> list = new List<Native.INPUT>();
            int sign = total < 0 ? -1 : 1;
            int left = Math.Abs(total);
            while (left >= 120 && list.Count < 60)
            {
                list.Add(Mouse(flag, unchecked((uint)(120 * sign))));
                left -= 120;
            }
            if (left > 0) list.Add(Mouse(flag, unchecked((uint)(left * sign))));
            Send(list);
        }

        // ------------------------------------------------ sideways scrolling

        /// <summary>Comma-separated program names that need scroll-bar messages for sideways scrolling.</summary>
        public static volatile string ClassicSidewaysApps = "";

        static int sideAcc;
        static uint cachedPid;
        static string cachedName = "";

        /// <summary>
        /// Scroll sideways at the pointer. amount follows the sideways-wheel convention
        /// (positive = right, 120 = one notch). Excel, Word and friends ignore the
        /// sideways-wheel message, so they get "scroll left/right" scroll-bar messages.
        /// </summary>
        public static void Sideways(int amount)
        {
            if (amount == 0) return;
            IntPtr target = IntPtr.Zero;
            int perNotch;
            Native.POINT pt;
            if (Native.GetCursorPos(out pt)) target = Native.WindowFromPoint(pt);
            if (target == IntPtr.Zero || !IsClassic(target, out perNotch))
            {
                SidewaysWheel(amount);
                LastSideways = (cachedName.Length > 0 ? cachedName : "app") + (target != IntPtr.Zero ? " (" + ClassOf(target) + ")" : "") +
                    ": sideways wheel " + (amount > 0 ? "right" : "left") +
                    ". Nothing moves if there's nothing to the side (most web pages).";
                return;
            }
            sideAcc += amount;
            int notches = sideAcc / 120;
            if (notches == 0) return;
            sideAcc -= notches * 120;
            string dir = notches > 0 ? "right" : "left";

            // 1. Office's own scroll command: the only thing Excel reliably obeys.
            if (OfficeScroll(cachedName, notches * perNotch))
            {
                LastSideways = cachedName + ": " + Math.Abs(notches * perNotch) + " step(s) " + dir + " using Office's scroll command";
                return;
            }

            // 2. Scroll-bar messages to the window under the pointer.
            IntPtr code = new IntPtr(notches > 0 ? 1 : 0); // SB_LINERIGHT : SB_LINELEFT
            int lines = Math.Min(200, Math.Abs(notches) * perNotch);
            for (int i = 0; i < lines; i++) Native.PostMessage(target, Native.WM_HSCROLL, code, IntPtr.Zero);
            LastSideways = cachedName + " (" + ClassOf(target) + "): " + lines + " scroll-bar step(s) " + dir;
        }

        /// <summary>What the last sideways scroll did (shown on the Scrolling page).</summary>
        public static volatile string LastSideways = "No sideways scroll yet. Scroll sideways in an app, then come back here.";

        static object officeApp;
        static string officeProg = "";

        /// <summary>Excel / Word / PowerPoint: ActiveWindow.SmallScroll(Down, Up, ToRight, ToLeft).</summary>
        static bool OfficeScroll(string process, int steps)
        {
            string prog;
            if (string.Equals(process, "EXCEL", StringComparison.OrdinalIgnoreCase)) prog = "Excel.Application";
            else if (string.Equals(process, "WINWORD", StringComparison.OrdinalIgnoreCase)) prog = "Word.Application";
            else if (string.Equals(process, "POWERPNT", StringComparison.OrdinalIgnoreCase)) prog = "PowerPoint.Application";
            else return false;
            if (steps == 0) return true;
            object win = null;
            try
            {
                if (officeApp == null || officeProg != prog)
                {
                    ReleaseOffice();
                    officeApp = Marshal.GetActiveObject(prog);
                    officeProg = prog;
                }
                win = officeApp.GetType().InvokeMember("ActiveWindow", BindingFlags.GetProperty, null, officeApp, null);
                if (win == null) return false;
                object n = Math.Abs(steps);
                object[] args = steps > 0
                    ? new object[] { Missing.Value, Missing.Value, n, Missing.Value }
                    : new object[] { Missing.Value, Missing.Value, Missing.Value, n };
                win.GetType().InvokeMember("SmallScroll", BindingFlags.InvokeMethod, null, win, args);
                return true;
            }
            catch
            {
                // Office busy (editing a cell), closed, or running as administrator: fall back.
                ReleaseOffice();
                return false;
            }
            finally
            {
                if (win != null && Marshal.IsComObject(win)) Marshal.ReleaseComObject(win);
            }
        }

        static void ReleaseOffice()
        {
            try
            {
                if (officeApp != null && Marshal.IsComObject(officeApp)) Marshal.ReleaseComObject(officeApp);
            }
            catch
            {
            }
            officeApp = null;
            officeProg = "";
        }

        static string ClassOf(IntPtr hwnd)
        {
            StringBuilder sb = new StringBuilder(128);
            Native.GetClassName(hwnd, sb, sb.Capacity);
            return sb.ToString();
        }

        /// <summary>
        /// Sends a sideways-wheel scroll. If Shift is physically held (Shift + wheel), it is
        /// lifted for that instant: many apps read Shift + sideways as something else.
        /// </summary>
        static void SidewaysWheel(int amount)
        {
            bool left = (Native.GetAsyncKeyState(SHIFT) & 0x8000) != 0;
            bool right = (Native.GetAsyncKeyState(0xA1) & 0x8000) != 0; // VK_RSHIFT
            if (!left && !right)
            {
                WheelBurst(amount, true);
                return;
            }
            List<Native.INPUT> list = new List<Native.INPUT>();
            if (left) list.Add(Key(SHIFT, true));
            if (right) list.Add(Key(0xA1, true));
            int sign = amount < 0 ? -1 : 1;
            int rest = Math.Abs(amount);
            while (rest >= 120 && list.Count < 60)
            {
                list.Add(Mouse(Native.MOUSEEVENTF_HWHEEL, unchecked((uint)(120 * sign))));
                rest -= 120;
            }
            if (rest > 0) list.Add(Mouse(Native.MOUSEEVENTF_HWHEEL, unchecked((uint)(rest * sign))));
            if (left) list.Add(Key(SHIFT, false));
            if (right) list.Add(Key(0xA1, false));
            Send(list);
        }

        static bool IsClassic(IntPtr hwnd, out int perNotch)
        {
            perNotch = 3;
            uint pid;
            Native.GetWindowThreadProcessId(hwnd, out pid);
            if (pid == 0) return false;
            if (pid != cachedPid)
            {
                cachedPid = pid;
                cachedName = "";
                try
                {
                    using (Process p = Process.GetProcessById((int)pid)) cachedName = p.ProcessName;
                }
                catch
                {
                }
            }
            if (cachedName.Length == 0) return false;
            // Excel, Word and PowerPoint always get Office's own scroll command.
            if (string.Equals(cachedName, "EXCEL", StringComparison.OrdinalIgnoreCase))
            {
                perNotch = 2; // columns are wide
                return true;
            }
            if (string.Equals(cachedName, "WINWORD", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(cachedName, "POWERPNT", StringComparison.OrdinalIgnoreCase)) return true;
            string list = ClassicSidewaysApps;
            if (string.IsNullOrEmpty(list)) return false;
            foreach (string part in list.Split(new char[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries))
            {
                if (string.Equals(Profile.NormalizeExe(part), cachedName, StringComparison.OrdinalIgnoreCase)) return true;
            }
            return false;
        }

        static void Click(uint down, uint up, uint data, int times)
        {
            List<Native.INPUT> list = new List<Native.INPUT>();
            for (int i = 0; i < times; i++)
            {
                list.Add(Mouse(down, data));
                list.Add(Mouse(up, data));
            }
            Send(list);
        }

        public static void Combo(params ushort[] keys)
        {
            List<Native.INPUT> list = new List<Native.INPUT>();
            for (int i = 0; i < keys.Length; i++) list.Add(Key(keys[i], false));
            for (int i = keys.Length - 1; i >= 0; i--) list.Add(Key(keys[i], true));
            Send(list);
        }

        static void CtrlWheel(int delta)
        {
            List<Native.INPUT> list = new List<Native.INPUT>();
            list.Add(Key(CTRL, false));
            list.Add(Mouse(Native.MOUSEEVENTF_WHEEL, unchecked((uint)delta)));
            list.Add(Key(CTRL, true));
            Send(list);
        }

        public static void Run(ActionBinding action)
        {
            if (action == null) return;
            try
            {
                RunCore(action);
            }
            catch
            {
                // Never let a failed action take the app down.
            }
        }

        static void RunCore(ActionBinding a)
        {
            switch (a.Type)
            {
                case ActionType.None: break;
                case ActionType.MiddleClick: Click(Native.MOUSEEVENTF_MIDDLEDOWN, Native.MOUSEEVENTF_MIDDLEUP, 0, 1); break;
                case ActionType.LeftClick: Click(Native.MOUSEEVENTF_LEFTDOWN, Native.MOUSEEVENTF_LEFTUP, 0, 1); break;
                case ActionType.RightClick: Click(Native.MOUSEEVENTF_RIGHTDOWN, Native.MOUSEEVENTF_RIGHTUP, 0, 1); break;
                case ActionType.DoubleClick: Click(Native.MOUSEEVENTF_LEFTDOWN, Native.MOUSEEVENTF_LEFTUP, 0, 2); break;
                case ActionType.Back: Click(Native.MOUSEEVENTF_XDOWN, Native.MOUSEEVENTF_XUP, Native.XBUTTON1, 1); break;
                case ActionType.Forward: Click(Native.MOUSEEVENTF_XDOWN, Native.MOUSEEVENTF_XUP, Native.XBUTTON2, 1); break;
                case ActionType.Copy: Combo(CTRL, 'C'); break;
                case ActionType.Cut: Combo(CTRL, 'X'); break;
                case ActionType.Paste: Combo(CTRL, 'V'); break;
                case ActionType.Undo: Combo(CTRL, 'Z'); break;
                case ActionType.Redo: Combo(CTRL, 'Y'); break;
                case ActionType.SelectAll: Combo(CTRL, 'A'); break;
                case ActionType.NewTab: Combo(CTRL, 'T'); break;
                case ActionType.CloseTab: Combo(CTRL, 'W'); break;
                case ActionType.ReopenTab: Combo(CTRL, SHIFT, 'T'); break;
                case ActionType.NextTab: Combo(CTRL, TAB); break;
                case ActionType.PreviousTab: Combo(CTRL, SHIFT, TAB); break;
                case ActionType.Refresh: Combo(F5); break;
                case ActionType.ZoomIn: CtrlWheel(120); break;
                case ActionType.ZoomOut: CtrlWheel(-120); break;
                case ActionType.TaskView: Combo(WIN, TAB); break;
                case ActionType.ShowDesktop: Combo(WIN, 'D'); break;
                case ActionType.NextDesktop: Combo(CTRL, WIN, RIGHT); break;
                case ActionType.PreviousDesktop: Combo(CTRL, WIN, LEFT); break;
                case ActionType.SwitchWindow: Combo(ALT, TAB); break;
                case ActionType.MinimizeWindow: Native.ShowWindow(Native.GetForegroundWindow(), Native.SW_MINIMIZE); break;
                case ActionType.MaximizeWindow: ToggleMaximize(); break;
                case ActionType.CloseWindow: Combo(ALT, F4); break;
                case ActionType.StartMenu: Combo(WIN); break;
                case ActionType.FileExplorer: Combo(WIN, 'E'); break;
                case ActionType.Screenshot: Combo(WIN, SHIFT, 'S'); break;
                case ActionType.LockPC: Native.LockWorkStation(); break;
                case ActionType.VolumeUp: Combo(0xAF); break;
                case ActionType.VolumeDown: Combo(0xAE); break;
                case ActionType.Mute: Combo(0xAD); break;
                case ActionType.PlayPause: Combo(0xB3); break;
                case ActionType.NextTrack: Combo(0xB0); break;
                case ActionType.PreviousTrack: Combo(0xB1); break;
                case ActionType.ScrollLeft: Sideways(-120); break;
                case ActionType.ScrollRight: Sideways(120); break;
                case ActionType.AutoScroll:
                case ActionType.PrecisionHold:
                case ActionType.PrecisionToggle:
                    break; // handled by MouseEngine
                case ActionType.CustomShortcut:
                    {
                        string error;
                        ushort[] keys = Shortcut.Parse(a.Param, out error);
                        if (keys != null) Combo(keys);
                        break;
                    }
                case ActionType.RunProgram: Launch(a.Param); break;
            }
        }

        static void ToggleMaximize()
        {
            IntPtr hwnd = Native.GetForegroundWindow();
            if (hwnd == IntPtr.Zero) return;
            Native.ShowWindow(hwnd, Native.IsZoomed(hwnd) ? Native.SW_RESTORE : Native.SW_MAXIMIZE);
        }

        static void Launch(string command)
        {
            if (command == null) return;
            string cmd = command.Trim();
            if (cmd.Length == 0) return;

            string file = cmd;
            string args = "";
            if (cmd.StartsWith("\""))
            {
                int end = cmd.IndexOf('"', 1);
                if (end > 0)
                {
                    file = cmd.Substring(1, end - 1);
                    args = cmd.Substring(end + 1).Trim();
                }
            }
            else if (!File.Exists(cmd) && !Directory.Exists(cmd) && cmd.IndexOf("://", StringComparison.Ordinal) < 0)
            {
                int space = cmd.IndexOf(' ');
                if (space > 0)
                {
                    file = cmd.Substring(0, space);
                    args = cmd.Substring(space + 1).Trim();
                }
            }

            ProcessStartInfo psi = new ProcessStartInfo(file, args);
            psi.UseShellExecute = true;
            Process.Start(psi);
        }
    }

    /// <summary>Parses text like "Ctrl+Shift+Esc" or "Win+Alt+R" into virtual-key codes.</summary>
    internal static class Shortcut
    {
        public static ushort[] Parse(string text, out string error)
        {
            error = null;
            if (text == null || text.Trim().Length == 0)
            {
                error = "Type a shortcut, for example Ctrl+Shift+Esc";
                return null;
            }

            List<ushort> modifiers = new List<ushort>();
            List<ushort> keys = new List<ushort>();
            string[] tokens = text.Split('+');
            foreach (string raw in tokens)
            {
                string token = raw.Trim();
                if (token.Length == 0) continue;
                ushort vk = ToVirtualKey(token);
                if (vk == 0)
                {
                    error = "Unknown key: " + token;
                    return null;
                }
                if (IsModifier(vk))
                {
                    if (!modifiers.Contains(vk)) modifiers.Add(vk);
                }
                else
                {
                    keys.Add(vk);
                }
            }

            if (keys.Count == 0 && !(modifiers.Count == 1 && modifiers[0] == 0x5B))
            {
                error = "Add a normal key after the modifiers, for example Ctrl+Shift+Esc";
                return null;
            }

            List<ushort> all = new List<ushort>(modifiers);
            all.AddRange(keys);
            return all.ToArray();
        }

        static bool IsModifier(ushort vk)
        {
            return vk == 0xA2 || vk == 0xA0 || vk == 0xA4 || vk == 0x5B;
        }

        static ushort ToVirtualKey(string token)
        {
            string s = token.ToLowerInvariant();
            switch (s)
            {
                case "ctrl": case "control": return 0xA2;
                case "shift": return 0xA0;
                case "alt": return 0xA4;
                case "win": case "windows": case "super": case "meta": return 0x5B;
                case "esc": case "escape": return 0x1B;
                case "enter": case "return": return 0x0D;
                case "space": case "spacebar": return 0x20;
                case "tab": return 0x09;
                case "backspace": case "bksp": return 0x08;
                case "del": case "delete": return 0x2E;
                case "ins": case "insert": return 0x2D;
                case "home": return 0x24;
                case "end": return 0x23;
                case "pgup": case "pageup": return 0x21;
                case "pgdn": case "pagedown": return 0x22;
                case "left": return 0x25;
                case "up": return 0x26;
                case "right": return 0x27;
                case "down": return 0x28;
                case "prtsc": case "printscreen": case "print": return 0x2C;
                case "menu": case "apps": return 0x5D;
                case "plus": case "=": return 0xBB;
                case "minus": case "-": return 0xBD;
                case "comma": case ",": return 0xBC;
                case "period": case "dot": case ".": return 0xBE;
                case "/": case "slash": return 0xBF;
                case "`": case "backtick": return 0xC0;
                case ";": return 0xBA;
                case "[": return 0xDB;
                case "]": return 0xDD;
                case "\\": return 0xDC;
                case "'": return 0xDE;
                case "volumeup": return 0xAF;
                case "volumedown": return 0xAE;
                case "mute": return 0xAD;
                case "playpause": return 0xB3;
                case "nexttrack": return 0xB0;
                case "prevtrack": case "previoustrack": return 0xB1;
            }

            if (s.Length == 1)
            {
                char c = char.ToUpperInvariant(s[0]);
                if ((c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9')) return c;
            }

            if (s.Length >= 2 && s[0] == 'f')
            {
                int n;
                if (int.TryParse(s.Substring(1), out n) && n >= 1 && n <= 24) return (ushort)(0x70 + n - 1);
            }

            // Fall back to .NET key names (e.g. "NumPad5", "OemQuestion").
            Keys k;
            if (Enum.TryParse(token, true, out k) && Enum.IsDefined(typeof(Keys), k))
            {
                int v = (int)k;
                if (v > 0x07 && v <= 0xFE) return (ushort)v;
            }
            return 0;
        }
    }
}
