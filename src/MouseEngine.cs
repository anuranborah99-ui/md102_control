// MD102 Control - the low-level mouse hook.
//
// Runs on its own thread with its own message loop so the hook always answers
// quickly (Windows silently drops slow low-level hooks). The hook only decides
// whether to swallow an event; replacement input is sent from the UI thread in
// the same order the events happened.

using System;
using System.Runtime.InteropServices;
using System.Threading;

namespace MD102Control
{
    internal sealed class MouseEngine : IDisposable
    {
        readonly SynchronizationContext ui;
        readonly Native.LowLevelMouseProc proc;
        Thread thread;
        uint threadId;
        IntPtr hook = IntPtr.Zero;

        volatile Profile profile;
        volatile bool enabled = true;
        volatile int debounceMs;
        volatile bool shiftSideways, reverseSideways;
        volatile bool autoActive;

        // ---- hook-thread state
        bool wheelHeld, wheelUsed, wheelPrecision;
        Native.POINT wheelStart;
        uint wheelDownTime;

        bool rightHeld, rightUsed, rightPassedThrough;
        Native.POINT rightStart;

        readonly bool[] sideHeld = new bool[3];      // index 1 = Back, 2 = Forward
        readonly bool[] sideUsed = new bool[3];
        readonly bool[] sidePrecision = new bool[3];
        readonly uint[] sideDownTime = new uint[3];
        readonly bool[] sideTestSwallow = new bool[3];

        uint lastLeftUp, lastRightUp;
        bool swallowLeftUp, swallowRightUp;
        int swallowUpMsg;

        uint lastWheelTime;
        int wheelStreak, lastWheelSign;
        Native.POINT lastPt;

        // ---- stats + test mode
        StatsCollector stats;
        volatile string currentApp = "";
        volatile bool testOn;
        IntPtr testWnd;
        int testL, testT, testR, testB;

        // ---- UI-thread state
        readonly System.Windows.Forms.Timer smoothTimer;
        int smoothRemaining;
        int smoothMs = 150;

        readonly System.Windows.Forms.Timer autoTimer;
        Native.POINT autoAnchor;
        double autoAccX, autoAccY;

        /// <summary>Raised on the UI thread: 0 = precision off, 1 = on, 2 = toggle.</summary>
        public event Action<int> PrecisionRequest;

        /// <summary>Test mode: (source, what would happen). Raised on the UI thread.</summary>
        public event Action<string, string> TestAction;

        /// <summary>Test mode scroll: (physical direction +1/-1, amount sent, sent sideways). UI thread.</summary>
        public event Action<int, int, bool> TestScroll;

        public StatsCollector Stats
        {
            get { return stats; }
            set { stats = value; }
        }

        public string CurrentApp
        {
            set { currentApp = value ?? ""; }
        }

        /// <summary>
        /// While the pointer is inside this screen rectangle AND over window <paramref name="hwnd"/>,
        /// button actions are reported instead of run (the settings window's test pads).
        /// </summary>
        public void SetTestArea(bool on, IntPtr hwnd, int left, int top, int right, int bottom)
        {
            testWnd = hwnd;
            testL = left;
            testT = top;
            testR = right;
            testB = bottom;
            testOn = on;
        }

        bool InTest()
        {
            if (!testOn) return false;
            Native.POINT pt = lastPt;
            if (pt.X < testL || pt.X >= testR || pt.Y < testT || pt.Y >= testB) return false;
            IntPtr w = Native.WindowFromPoint(pt);
            return w != IntPtr.Zero && Native.GetAncestor(w, Native.GA_ROOT) == testWnd;
        }

        void Report(string source, string result)
        {
            ui.Post(delegate
            {
                Action<string, string> h = TestAction;
                if (h != null) h(source, result);
            }, null);
        }

        static string Describe(ActionBinding a)
        {
            string name = ActionNames.Get(a.Type);
            if ((a.Type == ActionType.CustomShortcut || a.Type == ActionType.RunProgram) && !string.IsNullOrEmpty(a.Param))
                name = (a.Type == ActionType.CustomShortcut ? "Shortcut " : "Open ") + a.Param.Trim();
            return name;
        }

        public MouseEngine(SynchronizationContext ui)
        {
            this.ui = ui;
            proc = HookProc;
            smoothTimer = new System.Windows.Forms.Timer();
            smoothTimer.Interval = 10;
            smoothTimer.Tick += SmoothTick;
            autoTimer = new System.Windows.Forms.Timer();
            autoTimer.Interval = 15;
            autoTimer.Tick += AutoTick;
        }

        public Profile Profile
        {
            get { return profile; }
            set { profile = value; }
        }

        public bool Enabled
        {
            get { return enabled; }
            set
            {
                enabled = value;
                if (!value)
                {
                    smoothRemaining = 0;
                    smoothTimer.Stop();
                    StopAutoScroll();
                }
            }
        }

        /// <summary>Shift + wheel scrolls sideways (every profile).</summary>
        public bool ShiftSideways
        {
            get { return shiftSideways; }
            set { shiftSideways = value; }
        }

        /// <summary>Flip the sideways direction (every profile).</summary>
        public bool ReverseSideways
        {
            get { return reverseSideways; }
            set { reverseSideways = value; }
        }

        /// <summary>Ignore a second click that comes within this many ms of the last release (0 = off).</summary>
        public int DebounceMs
        {
            get { return debounceMs; }
            set { debounceMs = value; }
        }

        public bool HookActive
        {
            get { return hook != IntPtr.Zero; }
        }

        public void Start()
        {
            if (thread != null) return;
            ManualResetEvent ready = new ManualResetEvent(false);
            thread = new Thread(delegate()
            {
                threadId = Native.GetCurrentThreadId();
                hook = Native.SetWindowsHookEx(Native.WH_MOUSE_LL, proc, Native.GetModuleHandle(null), 0);
                ready.Set();

                Native.MSG msg;
                while (Native.GetMessage(out msg, IntPtr.Zero, 0, 0) > 0)
                {
                    Native.TranslateMessage(ref msg);
                    Native.DispatchMessage(ref msg);
                }

                if (hook != IntPtr.Zero) Native.UnhookWindowsHookEx(hook);
                hook = IntPtr.Zero;
            });
            thread.IsBackground = true;
            thread.Name = "MD102 mouse hook";
            thread.Priority = ThreadPriority.AboveNormal;
            thread.Start();
            ready.WaitOne(3000);
        }

        public void Stop()
        {
            if (thread == null) return;
            Native.PostThreadMessage(threadId, Native.WM_QUIT, IntPtr.Zero, IntPtr.Zero);
            thread.Join(1500);
            thread = null;
        }

        public void Dispose()
        {
            Stop();
            StopAutoScroll();
            smoothTimer.Dispose();
            autoTimer.Dispose();
        }

        // ================================================================ hook

        // Runs for every mouse event in Windows, so it stays small and allocation-free.
        IntPtr HookProc(int nCode, IntPtr wParam, ref Native.MSLLHOOKSTRUCT info)
        {
            // Ignore synthetic input (ours and other programs') so we never loop.
            if (nCode >= 0 && enabled && (info.flags & Native.LLMHF_INJECTED) == 0)
            {
                Profile p = profile;
                try
                {
                    if (p != null && Handle(wParam.ToInt32(), info, p)) return new IntPtr(1);
                }
                catch
                {
                }
            }
            return Native.CallNextHookEx(hook, nCode, wParam, ref info);
        }

        static bool IsButtonDown(int msg)
        {
            return msg == Native.WM_LBUTTONDOWN || msg == Native.WM_RBUTTONDOWN ||
                   msg == Native.WM_MBUTTONDOWN || msg == Native.WM_XBUTTONDOWN;
        }

        static uint Elapsed(uint now, uint since)
        {
            return unchecked(now - since);
        }

        /// <returns>true to swallow the event</returns>
        bool Handle(int msg, Native.MSLLHOOKSTRUCT info, Profile p)
        {
            lastPt = info.pt;
            StatsCollector st = stats;
            string app = currentApp;

            // ---- 1. Any click ends auto-scroll (and that click is swallowed).
            if (swallowUpMsg != 0 && msg == swallowUpMsg)
            {
                swallowUpMsg = 0;
                return true;
            }
            if (autoActive && IsButtonDown(msg))
            {
                autoActive = false;
                swallowUpMsg = msg + 1; // every *BUTTONDOWN is followed by its *BUTTONUP (= down + 1)
                ui.Post(delegate { StopAutoScroll(); }, null);
                return true;
            }

            // ---- 2. Double-click fix: a second press right after a release is switch chatter.
            int db = debounceMs;
            if (msg == Native.WM_LBUTTONDOWN)
            {
                if (db > 0 && lastLeftUp != 0 && Elapsed(info.time, lastLeftUp) < (uint)db)
                {
                    swallowLeftUp = true;
                    if (st != null) st.Blocked();
                    if (InTest()) Report("Left button", "Blocked by the double-click fix");
                    return true;
                }
                if (st != null) st.Click(0, app);
                if (InTest()) Report("Left button", "Left click (normal)");
                return false;
            }
            if (msg == Native.WM_LBUTTONUP)
            {
                if (swallowLeftUp)
                {
                    swallowLeftUp = false;
                    return true;
                }
                lastLeftUp = info.time;
                return false;
            }
            if (msg == Native.WM_RBUTTONDOWN && db > 0 && lastRightUp != 0 && Elapsed(info.time, lastRightUp) < (uint)db)
            {
                swallowRightUp = true;
                if (st != null) st.Blocked();
                if (InTest()) Report("Right button", "Blocked by the double-click fix");
                return true;
            }
            if (msg == Native.WM_RBUTTONDOWN && st != null) st.Click(1, app);
            if (msg == Native.WM_MBUTTONDOWN && st != null) st.Click(2, app);
            if (msg == Native.WM_RBUTTONUP)
            {
                if (swallowRightUp)
                {
                    swallowRightUp = false;
                    return true;
                }
                lastRightUp = info.time;
                // continue: the right button may be in hold-and-scroll mode
            }

            // ---- 3. Profile can switch everything else off (games etc.).
            // Releases are still handled so a press we already took over is finished properly.
            bool off = p.PassThrough;

            if (msg == Native.WM_MOUSEMOVE)
            {
                if (st != null) st.Move(info.pt.X, info.pt.Y);
                if (rightHeld && !rightUsed && !rightPassedThrough)
                {
                    int rdx = info.pt.X - rightStart.X;
                    int rdy = info.pt.Y - rightStart.Y;
                    if (rdx * rdx + rdy * rdy > 100)
                    {
                        // User is right-dragging, not scrolling: hand the button back.
                        rightPassedThrough = true;
                        PostMouse(Native.MOUSEEVENTF_RIGHTDOWN);
                    }
                }
                return false;
            }

            // ---- wheel button
            if (msg == Native.WM_MBUTTONDOWN)
            {
                if (off || !p.NeedsWheelButton())
                {
                    if (InTest()) Report("Wheel click", "Middle click (normal)");
                    return false;
                }
                wheelHeld = true;
                wheelUsed = false;
                wheelStart = info.pt;
                wheelDownTime = info.time;
                wheelPrecision = p.WheelClick.Type == ActionType.PrecisionHold;
                if (wheelPrecision) PostPrecision(1, "Wheel click");
                return true;
            }

            if (msg == Native.WM_MBUTTONUP)
            {
                if (!wheelHeld) return false;
                wheelHeld = false;
                if (wheelPrecision)
                {
                    wheelPrecision = false;
                    PostPrecision(0, "Wheel click");
                    return true;
                }
                if (wheelUsed) return true;

                ActionBinding action = p.WheelClick;
                string source = "Wheel click";
                bool gestured = false;
                if (p.GesturesEnabled)
                {
                    int dx = info.pt.X - wheelStart.X;
                    int dy = info.pt.Y - wheelStart.Y;
                    int dist = Math.Max(20, p.GestureDistance);
                    if (dx * dx + dy * dy >= dist * dist)
                    {
                        gestured = true;
                        int dir;
                        if (Math.Abs(dx) > Math.Abs(dy)) dir = dx > 0 ? 3 : 2;
                        else dir = dy > 0 ? 1 : 0;
                        action = dir == 0 ? p.GestureUp : dir == 1 ? p.GestureDown : dir == 2 ? p.GestureLeft : p.GestureRight;
                        source = "Gesture " + (dir == 0 ? "up" : dir == 1 ? "down" : dir == 2 ? "left" : "right");
                        if (st != null && !InTest()) st.Gesture(dir);
                    }
                }
                if (!gestured && p.WheelLong.Type != ActionType.None &&
                    Elapsed(info.time, wheelDownTime) >= (uint)Math.Max(200, p.LongPressMs))
                {
                    action = p.WheelLong;
                    source = "Wheel (long press)";
                }
                PostAction(action, source);
                return true;
            }

            // ---- side buttons
            if (msg == Native.WM_XBUTTONDOWN || msg == Native.WM_XBUTTONUP)
            {
                int which = (int)((info.mouseData >> 16) & 0xFFFF);
                if (which != 1 && which != 2) return false;
                ActionBinding click = which == 1 ? p.BackButton : p.ForwardButton;
                string sideName = which == 1 ? "Back" : "Forward";

                if (msg == Native.WM_XBUTTONDOWN)
                {
                    if (st != null) st.Click(2 + which, app);
                    // Untouched buttons pass straight through, so Back/Forward behave exactly as normal.
                    if (off || !p.NeedsSideButton(which))
                    {
                        if (InTest())
                        {
                            Report(sideName + " button", sideName + " (normal)");
                            sideTestSwallow[which] = true;
                            return true; // never navigate while testing
                        }
                        if (st != null) st.Action(sideName);
                        return false;
                    }
                    sideHeld[which] = true;
                    sideUsed[which] = false;
                    sideDownTime[which] = info.time;
                    sidePrecision[which] = click.Type == ActionType.PrecisionHold;
                    if (sidePrecision[which]) PostPrecision(1, sideName + " button");
                    return true;
                }

                if (sideTestSwallow[which])
                {
                    sideTestSwallow[which] = false; // the press was kept from the test pad, so keep its release too
                    return true;
                }
                if (!sideHeld[which]) return false;
                sideHeld[which] = false;
                if (sidePrecision[which])
                {
                    sidePrecision[which] = false;
                    PostPrecision(0, sideName + " button");
                    return true;
                }
                if (sideUsed[which]) return true;

                ActionBinding longAction = which == 1 ? p.BackLong : p.ForwardLong;
                string sideSource = sideName + " button";
                if (longAction.Type != ActionType.None &&
                    Elapsed(info.time, sideDownTime[which]) >= (uint)Math.Max(200, p.LongPressMs))
                {
                    click = longAction;
                    sideSource = sideName + " (long press)";
                }
                PostAction(click, sideSource);
                return true;
            }

            // ---- right button (hold + scroll)
            if (msg == Native.WM_RBUTTONDOWN)
            {
                if (off || !p.RightHoldScroll)
                {
                    if (InTest()) Report("Right button", "Right click (normal)");
                    return false;
                }
                rightHeld = true;
                rightUsed = false;
                rightPassedThrough = false;
                rightStart = info.pt;
                return true;
            }

            if (msg == Native.WM_RBUTTONUP)
            {
                if (!rightHeld) return false;
                rightHeld = false;
                if (rightPassedThrough) PostMouse(Native.MOUSEEVENTF_RIGHTUP);
                else if (!rightUsed) PostAction(new ActionBinding(ActionType.RightClick), "Right button");
                return true;
            }

            // ---- wheel
            if (msg == Native.WM_MOUSEWHEEL)
            {
                int delta = (short)((info.mouseData >> 16) & 0xFFFF);
                if (delta == 0) return false;
                if (st != null) st.Scroll(delta > 0);
                string dirWord = delta > 0 ? "up" : "down";

                if (wheelHeld)
                {
                    wheelUsed = true; // scrolling while holding the wheel never counts as a click
                    if (p.WheelHoldScroll)
                    {
                        PostAction(delta > 0 ? p.WheelHoldUp : p.WheelHoldDown, "Wheel + scroll " + dirWord);
                        return true;
                    }
                }
                else if (rightHeld && !rightPassedThrough)
                {
                    rightUsed = true;
                    PostAction(delta > 0 ? p.RightHoldUp : p.RightHoldDown, "Right + scroll " + dirWord);
                    return true;
                }
                else if (sideHeld[1] && p.BackHoldScroll)
                {
                    sideUsed[1] = true;
                    PostAction(delta > 0 ? p.BackHoldUp : p.BackHoldDown, "Back + scroll " + dirWord);
                    return true;
                }
                else if (sideHeld[2] && p.ForwardHoldScroll)
                {
                    sideUsed[2] = true;
                    PostAction(delta > 0 ? p.ForwardHoldUp : p.ForwardHoldDown, "Forward + scroll " + dirWord);
                    return true;
                }

                bool testing = InTest();
                if (off)
                {
                    lastWheelTime = info.time;
                    if (testing) ReportScroll(delta, delta, false);
                    return false;
                }

                bool horizontal = shiftSideways && (Native.GetAsyncKeyState(0x10) & 0x8000) != 0; // VK_SHIFT
                if (!(p.ReverseScroll || p.SmoothScroll || p.ScrollSpeedPercent != 100 || p.ScrollAcceleration || horizontal))
                {
                    lastWheelTime = info.time;
                    if (testing) ReportScroll(delta, delta, false);
                    return false;
                }

                // Sideways: wheel up = left (like browsers), unless "reverse sideways" is on.
                // Vertical reverse doesn't affect the sideways direction.
                int d = horizontal ? delta : (p.ReverseScroll ? -delta : delta);
                double mult = Math.Max(25, Math.Min(1000, p.ScrollSpeedPercent)) / 100.0;
                if (p.ScrollAcceleration) mult *= Acceleration(info.time, Math.Sign(d), p.AccelerationStrength);
                else lastWheelTime = info.time;

                int total = (int)Math.Round(d * mult);
                if (total == 0) total = Math.Sign(d);
                bool smooth = p.SmoothScroll && !horizontal;
                int ms = p.SmoothMs;
                if (horizontal && reverseSideways) total = -total;
                if (testing) ReportScroll(delta, horizontal ? -total : total, horizontal);
                ui.Post(delegate { Scroll(total, smooth, ms, horizontal); }, null);
                return true;
            }

            // ---- real sideways scrolling (touchpad, tilt wheel): only touched to reverse it
            if (msg == Native.WM_MOUSEHWHEEL)
            {
                int hdelta = (short)((info.mouseData >> 16) & 0xFFFF);
                if (hdelta == 0 || off || !reverseSideways) return false;
                int flipped = -hdelta;
                ui.Post(delegate { InputSender.Sideways(flipped); }, null);
                return true;
            }

            return false;
        }

        /// <summary>Fast consecutive notches in the same direction scroll further.</summary>
        double Acceleration(uint time, int sign, int strength)
        {
            uint dt = Elapsed(time, lastWheelTime);
            lastWheelTime = time;
            if (sign != lastWheelSign || dt > 150) wheelStreak = 0;
            else if (dt < 60) wheelStreak++;
            lastWheelSign = sign;
            int s = Math.Max(1, Math.Min(5, strength));
            double max = 1 + s * 1.5;
            return Math.Min(max, 1 + wheelStreak * 0.15 * s);
        }

        void ReportScroll(int physical, int sent, bool horizontal)
        {
            int ph = physical > 0 ? 1 : -1;
            ui.Post(delegate
            {
                Action<int, int, bool> h = TestScroll;
                if (h != null) h(ph, sent, horizontal);
            }, null);
        }

        void PostAction(ActionBinding action, string source)
        {
            if (action == null) return;
            ActionBinding copy = action.Clone();
            if (InTest())
            {
                Report(source, Describe(copy));
                return;
            }
            StatsCollector st = stats;
            if (st != null && copy.Type != ActionType.None) st.Action(ActionNames.Get(copy.Type));
            switch (copy.Type)
            {
                case ActionType.PrecisionHold:   // used where "hold" makes no sense (gesture, scroll): toggle
                case ActionType.PrecisionToggle:
                    PostPrecision(2, source);
                    return;
                case ActionType.AutoScroll:
                    ui.Post(delegate { StartAutoScroll(); }, null);
                    return;
            }
            ui.Post(delegate { InputSender.Run(copy); }, null);
        }

        void PostMouse(uint flags)
        {
            ui.Post(delegate { InputSender.MouseButton(flags); }, null);
        }

        void PostPrecision(int mode, string source)
        {
            if (mode != 0 && InTest())
            {
                Report(source, mode == 1 ? "Precision mode while held" : "Precision mode on / off");
                return;
            }
            ui.Post(delegate
            {
                Action<int> h = PrecisionRequest;
                if (h != null) h(mode);
            }, null);
        }

        // ============================================================ scrolling (UI thread)

        void Scroll(int total, bool smooth, int ms, bool horizontal)
        {
            if (horizontal)
            {
                // Wheel up (away from you) scrolls left, like Shift+wheel in browsers.
                InputSender.Sideways(-total);
                return;
            }
            if (!smooth)
            {
                InputSender.WheelBurst(total, false);
                return;
            }
            if (smoothRemaining != 0 && Math.Sign(smoothRemaining) != Math.Sign(total)) smoothRemaining = 0;
            smoothRemaining += total;
            smoothMs = ms;
            if (!smoothTimer.Enabled)
            {
                SmoothTick(null, EventArgs.Empty);
                smoothTimer.Start();
            }
        }

        void SmoothTick(object sender, EventArgs e)
        {
            if (smoothRemaining == 0)
            {
                smoothTimer.Stop();
                return;
            }
            // Ease out: send a fraction of what's left each tick. The total sent
            // always equals what the wheel produced, so no scroll is lost.
            double factor = Math.Min(0.9, Math.Max(0.08, 45.0 / Math.Max(30, smoothMs)));
            int step = (int)Math.Round(smoothRemaining * factor);
            int minStep = Math.Min(8, Math.Abs(smoothRemaining));
            if (Math.Abs(step) < minStep) step = Math.Sign(smoothRemaining) * minStep;
            smoothRemaining -= step;
            InputSender.Wheel(step);
        }

        // ============================================================ auto-scroll (UI thread)

        void StartAutoScroll()
        {
            if (!enabled) return;
            Native.GetCursorPos(out autoAnchor);
            autoAccX = 0;
            autoAccY = 0;
            autoActive = true;
            autoTimer.Start();
        }

        void StopAutoScroll()
        {
            autoActive = false;
            autoTimer.Stop();
        }

        void AutoTick(object sender, EventArgs e)
        {
            if (!autoActive)
            {
                autoTimer.Stop();
                return;
            }
            Native.POINT pt;
            if (!Native.GetCursorPos(out pt)) return;

            const int dead = 12;     // pixels around the start point that don't scroll
            const double rate = 0.4; // wheel units per pixel per tick
            int dy = pt.Y - autoAnchor.Y;
            int dx = pt.X - autoAnchor.X;
            double vy = Math.Abs(dy) > dead ? (Math.Abs(dy) - dead) * Math.Sign(dy) : 0;
            double vx = Math.Abs(dx) > dead ? (Math.Abs(dx) - dead) * Math.Sign(dx) : 0;

            autoAccY += -vy * rate; // pointer below the start point = scroll down
            autoAccX += vx * rate;

            int sy = (int)autoAccY;
            int sx = (int)autoAccX;
            if (sy != 0)
            {
                autoAccY -= sy;
                InputSender.Wheel(sy);
            }
            if (sx != 0)
            {
                autoAccX -= sx;
                InputSender.Sideways(sx);
            }
        }
    }
}
