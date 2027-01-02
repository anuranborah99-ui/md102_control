// MD102 Control - settings model and storage.
// Settings are kept in an XML file next to the .exe (portable). If that folder
// can't be written to, %APPDATA%\MD102Control is used instead.

using System;
using System.Collections.Generic;
using System.IO;
using System.Windows.Forms;
using System.Xml;
using System.Xml.Serialization;

namespace MD102Control
{
    public enum ActionType
    {
        None,
        MiddleClick,
        LeftClick,
        RightClick,
        DoubleClick,
        Back,
        Forward,
        Copy,
        Cut,
        Paste,
        Undo,
        Redo,
        SelectAll,
        NewTab,
        CloseTab,
        ReopenTab,
        NextTab,
        PreviousTab,
        Refresh,
        ZoomIn,
        ZoomOut,
        TaskView,
        ShowDesktop,
        NextDesktop,
        PreviousDesktop,
        SwitchWindow,
        MinimizeWindow,
        MaximizeWindow,
        CloseWindow,
        StartMenu,
        FileExplorer,
        Screenshot,
        LockPC,
        VolumeUp,
        VolumeDown,
        Mute,
        PlayPause,
        NextTrack,
        PreviousTrack,
        ScrollLeft,
        ScrollRight,
        AutoScroll,
        PrecisionHold,
        PrecisionToggle,
        CustomShortcut,
        RunProgram
    }

    internal static class ActionNames
    {
        public static readonly ActionType[] All = (ActionType[])Enum.GetValues(typeof(ActionType));

        public static string Get(ActionType t)
        {
            switch (t)
            {
                case ActionType.None: return "Do nothing";
                case ActionType.MiddleClick: return "Middle click (normal)";
                case ActionType.LeftClick: return "Left click";
                case ActionType.RightClick: return "Right click";
                case ActionType.DoubleClick: return "Double click";
                case ActionType.Back: return "Back";
                case ActionType.Forward: return "Forward";
                case ActionType.Copy: return "Copy (Ctrl+C)";
                case ActionType.Cut: return "Cut (Ctrl+X)";
                case ActionType.Paste: return "Paste (Ctrl+V)";
                case ActionType.Undo: return "Undo (Ctrl+Z)";
                case ActionType.Redo: return "Redo (Ctrl+Y)";
                case ActionType.SelectAll: return "Select all (Ctrl+A)";
                case ActionType.NewTab: return "New tab (Ctrl+T)";
                case ActionType.CloseTab: return "Close tab (Ctrl+W)";
                case ActionType.ReopenTab: return "Reopen closed tab (Ctrl+Shift+T)";
                case ActionType.NextTab: return "Next tab (Ctrl+Tab)";
                case ActionType.PreviousTab: return "Previous tab (Ctrl+Shift+Tab)";
                case ActionType.Refresh: return "Refresh (F5)";
                case ActionType.ZoomIn: return "Zoom in (Ctrl+wheel up)";
                case ActionType.ZoomOut: return "Zoom out (Ctrl+wheel down)";
                case ActionType.TaskView: return "Task View (Win+Tab)";
                case ActionType.ShowDesktop: return "Show desktop (Win+D)";
                case ActionType.NextDesktop: return "Next virtual desktop";
                case ActionType.PreviousDesktop: return "Previous virtual desktop";
                case ActionType.SwitchWindow: return "Switch to last window (Alt+Tab)";
                case ActionType.MinimizeWindow: return "Minimize window";
                case ActionType.MaximizeWindow: return "Maximize / restore window";
                case ActionType.CloseWindow: return "Close window (Alt+F4)";
                case ActionType.StartMenu: return "Open Start menu";
                case ActionType.FileExplorer: return "Open File Explorer (Win+E)";
                case ActionType.Screenshot: return "Screenshot / Snipping Tool (Win+Shift+S)";
                case ActionType.LockPC: return "Lock PC";
                case ActionType.VolumeUp: return "Volume up";
                case ActionType.VolumeDown: return "Volume down";
                case ActionType.Mute: return "Mute / unmute";
                case ActionType.PlayPause: return "Play / pause media";
                case ActionType.NextTrack: return "Next track";
                case ActionType.PreviousTrack: return "Previous track";
                case ActionType.ScrollLeft: return "Scroll left";
                case ActionType.ScrollRight: return "Scroll right";
                case ActionType.AutoScroll: return "Auto-scroll (move mouse to scroll, click to stop)";
                case ActionType.PrecisionHold: return "Precision mode while held (slow pointer)";
                case ActionType.PrecisionToggle: return "Precision mode on / off";
                case ActionType.CustomShortcut: return "Custom keyboard shortcut...";
                case ActionType.RunProgram: return "Open program, file or website...";
            }
            return t.ToString();
        }
    }

    public class ActionBinding
    {
        public ActionType Type;
        public string Param = "";

        public ActionBinding()
        {
        }

        public ActionBinding(ActionType type)
        {
            Type = type;
        }

        public ActionBinding Clone()
        {
            ActionBinding b = new ActionBinding(Type);
            b.Param = Param;
            return b;
        }
    }

    /// <summary>
    /// A full set of mouse settings. Profile 0 is "Default" and is used everywhere.
    /// Other profiles take over while one of their apps is the active window.
    /// </summary>
    public class Profile
    {
        public string Name = "Default";
        public string Apps = "";

        // Leave all buttons and scrolling alone in this profile (games, remote desktop...)
        public bool PassThrough = false;

        // Pointer
        public int PointerSpeed = 10;          // Windows scale 1..20
        public bool EnhancePrecision = true;   // Windows pointer acceleration

        // Scrolling
        public int ScrollLines = 3;            // -1 = one screen at a time
        public bool ReverseScroll = false;
        public bool SmoothScroll = false;
        public int SmoothMs = 150;
        public int ScrollSpeedPercent = 100;   // multiplies every wheel notch (25..1000)
        public bool ScrollAcceleration = false;
        public int AccelerationStrength = 3;   // 1..5
        public bool ShiftHorizontal = false;   // Shift + wheel scrolls sideways in every app
        public bool ReverseHorizontal = false; // flip sideways scrolling (Shift + wheel, touchpads, tilt wheels)

        // Long press (hold, then release without moving/scrolling)
        public int LongPressMs = 500;
        public ActionBinding WheelLong = new ActionBinding(ActionType.None);
        public ActionBinding BackLong = new ActionBinding(ActionType.None);
        public ActionBinding ForwardLong = new ActionBinding(ActionType.None);

        // Wheel button
        public ActionBinding WheelClick = new ActionBinding(ActionType.MiddleClick);

        // Hold wheel button + scroll
        public bool WheelHoldScroll = false;
        public ActionBinding WheelHoldUp = new ActionBinding(ActionType.VolumeUp);
        public ActionBinding WheelHoldDown = new ActionBinding(ActionType.VolumeDown);

        // Hold right button + scroll
        public bool RightHoldScroll = false;
        public ActionBinding RightHoldUp = new ActionBinding(ActionType.PreviousTab);
        public ActionBinding RightHoldDown = new ActionBinding(ActionType.NextTab);

        // Side buttons (Back = XBUTTON1, Forward = XBUTTON2)
        public ActionBinding BackButton = new ActionBinding(ActionType.Back);
        public ActionBinding ForwardButton = new ActionBinding(ActionType.Forward);
        public bool BackHoldScroll = false;
        public ActionBinding BackHoldUp = new ActionBinding(ActionType.ZoomIn);
        public ActionBinding BackHoldDown = new ActionBinding(ActionType.ZoomOut);
        public bool ForwardHoldScroll = false;
        public ActionBinding ForwardHoldUp = new ActionBinding(ActionType.PreviousTrack);
        public ActionBinding ForwardHoldDown = new ActionBinding(ActionType.NextTrack);

        // Gestures: hold wheel button, move, release
        public bool GesturesEnabled = false;
        public int GestureDistance = 60;
        public ActionBinding GestureUp = new ActionBinding(ActionType.TaskView);
        public ActionBinding GestureDown = new ActionBinding(ActionType.ShowDesktop);
        public ActionBinding GestureLeft = new ActionBinding(ActionType.Back);
        public ActionBinding GestureRight = new ActionBinding(ActionType.Forward);

        public Profile Clone()
        {
            Profile p = (Profile)MemberwiseClone();
            p.WheelClick = WheelClick.Clone();
            p.WheelLong = WheelLong.Clone();
            p.BackLong = BackLong.Clone();
            p.ForwardLong = ForwardLong.Clone();
            p.WheelHoldUp = WheelHoldUp.Clone();
            p.WheelHoldDown = WheelHoldDown.Clone();
            p.RightHoldUp = RightHoldUp.Clone();
            p.RightHoldDown = RightHoldDown.Clone();
            p.BackButton = BackButton.Clone();
            p.ForwardButton = ForwardButton.Clone();
            p.BackHoldUp = BackHoldUp.Clone();
            p.BackHoldDown = BackHoldDown.Clone();
            p.ForwardHoldUp = ForwardHoldUp.Clone();
            p.ForwardHoldDown = ForwardHoldDown.Clone();
            p.GestureUp = GestureUp.Clone();
            p.GestureDown = GestureDown.Clone();
            p.GestureLeft = GestureLeft.Clone();
            p.GestureRight = GestureRight.Clone();
            return p;
        }

        public bool NeedsWheelButton()
        {
            return GesturesEnabled || WheelHoldScroll || WheelClick.Type != ActionType.MiddleClick || WheelLong.Type != ActionType.None;
        }

        /// <summary>which: 1 = Back, 2 = Forward. True if the app must take over that button.</summary>
        public bool NeedsSideButton(int which)
        {
            if (which == 1) return BackHoldScroll || BackButton.Type != ActionType.Back || BackLong.Type != ActionType.None;
            return ForwardHoldScroll || ForwardButton.Type != ActionType.Forward || ForwardLong.Type != ActionType.None;
        }

        public static string NormalizeExe(string name)
        {
            if (name == null) return "";
            string s = name.Trim().Trim('"');
            if (s.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) s = s.Substring(0, s.Length - 4);
            return s;
        }

        internal void Repair()
        {
            if (WheelClick == null) WheelClick = new ActionBinding(ActionType.MiddleClick);
            if (WheelLong == null) WheelLong = new ActionBinding(ActionType.None);
            if (BackLong == null) BackLong = new ActionBinding(ActionType.None);
            if (ForwardLong == null) ForwardLong = new ActionBinding(ActionType.None);
            if (ScrollSpeedPercent < 25) ScrollSpeedPercent = 25;
            if (ScrollSpeedPercent > 1000) ScrollSpeedPercent = 1000;
            if (AccelerationStrength < 1) AccelerationStrength = 1;
            if (AccelerationStrength > 5) AccelerationStrength = 5;
            if (LongPressMs < 200) LongPressMs = 200;
            if (LongPressMs > 3000) LongPressMs = 3000;
            if (WheelHoldUp == null) WheelHoldUp = new ActionBinding(ActionType.VolumeUp);
            if (WheelHoldDown == null) WheelHoldDown = new ActionBinding(ActionType.VolumeDown);
            if (RightHoldUp == null) RightHoldUp = new ActionBinding(ActionType.PreviousTab);
            if (RightHoldDown == null) RightHoldDown = new ActionBinding(ActionType.NextTab);
            if (BackButton == null) BackButton = new ActionBinding(ActionType.Back);
            if (ForwardButton == null) ForwardButton = new ActionBinding(ActionType.Forward);
            if (BackHoldUp == null) BackHoldUp = new ActionBinding(ActionType.ZoomIn);
            if (BackHoldDown == null) BackHoldDown = new ActionBinding(ActionType.ZoomOut);
            if (ForwardHoldUp == null) ForwardHoldUp = new ActionBinding(ActionType.PreviousTrack);
            if (ForwardHoldDown == null) ForwardHoldDown = new ActionBinding(ActionType.NextTrack);
            if (GestureUp == null) GestureUp = new ActionBinding(ActionType.TaskView);
            if (GestureDown == null) GestureDown = new ActionBinding(ActionType.ShowDesktop);
            if (GestureLeft == null) GestureLeft = new ActionBinding(ActionType.Back);
            if (GestureRight == null) GestureRight = new ActionBinding(ActionType.Forward);
            if (Name == null) Name = "Profile";
            if (Apps == null) Apps = "";
            if (PointerSpeed < 1) PointerSpeed = 1;
            if (PointerSpeed > 20) PointerSpeed = 20;
            if (ScrollLines == 0 || ScrollLines > 100) ScrollLines = 3;
            if (ScrollLines < -1) ScrollLines = -1;
            if (SmoothMs < 60) SmoothMs = 60;
            if (SmoothMs > 400) SmoothMs = 400;
            if (GestureDistance < 20) GestureDistance = 20;
            if (GestureDistance > 400) GestureDistance = 400;
        }
    }

    /// <summary>Where a Playground card sits (saved when you drag it).</summary>
    public class CardPos
    {
        public string Id = "";
        public double X;
        public double Y;
        public bool Hidden;
    }

    [XmlRoot("MD102Control")]
    public class AppSettings
    {
        public int Version = 1;
        public bool Initialized = false;
        public bool Enabled = true;
        /// <summary>Files an old version left next to the exe were taken over once (2.3.2+). They are not read again.</summary>
        public bool OldFolderRead = false;

        // Global (all profiles)
        public bool SwapButtons = false;
        public int DoubleClickTime = 500;
        public bool ClickLock = false;
        public bool FindPointerWithCtrl = false;
        // Sideways scrolling: one switch for every profile (2.0.3+)
        public bool SidewaysWithShift = false;
        public bool ReverseSideways = false;
        public bool SidewaysMigrated = false;
        public int PrecisionSpeed = 4;          // pointer speed (1..20) while precision mode is on
        public bool DebounceEnabled = false;    // fix accidental double-clicks from a worn switch
        public int DebounceMs = 60;
        // Apps that ignore the normal sideways-wheel message; they get scroll-bar messages instead.
        public string ClassicSidewaysApps = "EXCEL, WINWORD, POWERPNT, OUTLOOK, ONENOTE, MSACCESS, VISIO";

        public bool LowBatteryAlert = true;
        public int LowBatteryPercent = 20;
        public string DeviceName = "MD102";
        public bool RestoreOnExit = true;
        public bool TrayHintShown = false;

        public List<Profile> Profiles = new List<Profile>();

        // Playground
        public List<CardPos> Cards = new List<CardPos>();
        public double PlaygroundZoom = 1.0;
        public bool StatsEnabled = true;

        [XmlIgnore]
        public Profile Default
        {
            get { return Profiles[0]; }
        }

        /// <summary>Every program, file or website the buttons and gestures in these settings open.</summary>
        internal List<string> Programs()
        {
            List<string> found = new List<string>();
            foreach (Profile p in Profiles)
                foreach (System.Reflection.FieldInfo f in typeof(Profile).GetFields())
                {
                    ActionBinding b = f.GetValue(p) as ActionBinding;
                    if (b != null && b.Type == ActionType.RunProgram && !string.IsNullOrEmpty(b.Param) && !found.Contains(b.Param)) found.Add(b.Param);
                }
            return found;
        }

        internal void Repair()
        {
            if (Profiles == null) Profiles = new List<Profile>();
            Profiles.RemoveAll(delegate(Profile x) { return x == null; });
            if (Profiles.Count == 0) Profiles.Add(new Profile());
            foreach (Profile p in Profiles) p.Repair();
            Profiles[0].Name = "Default";
            Profiles[0].Apps = "";
            if (DoubleClickTime < 100) DoubleClickTime = 100;
            if (DoubleClickTime > 1500) DoubleClickTime = 1500;
            if (LowBatteryPercent < 5) LowBatteryPercent = 5;
            if (LowBatteryPercent > 50) LowBatteryPercent = 50;
            if (string.IsNullOrEmpty(DeviceName)) DeviceName = "MD102";
            if (Cards == null) Cards = new List<CardPos>();
            if (ClassicSidewaysApps == null) ClassicSidewaysApps = "";
            if (PlaygroundZoom < 0.5 || PlaygroundZoom > 1.6) PlaygroundZoom = 1.0;
            if (PrecisionSpeed < 1) PrecisionSpeed = 1;
            if (PrecisionSpeed > 20) PrecisionSpeed = 20;
            if (DebounceMs < 10) DebounceMs = 10;
            if (DebounceMs > 250) DebounceMs = 250;
        }
    }

    internal static class SettingsStore
    {
        public const string FileName = "MD102Control.settings.xml";
        public static string FilePath = "";
        static readonly XmlSerializer Serializer = new XmlSerializer(typeof(AppSettings));

        /// <summary>Everything the app saves goes here, never next to the exe (that is often the desktop).</summary>
        public static string Folder
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MD102Control"); }
        }

        /// <summary>
        /// Versions up to 2.3.0 saved next to the exe and kept a copy in Folder. Returns both places,
        /// newest first, so nothing is lost if only one of them was written. The old file is only read, and only
        /// until it was taken over once: after that, a settings file that turns up next to the exe is not ours.
        /// </summary>
        public static string[] Candidates(string fileName)
        {
            string current = Path.Combine(Folder, fileName);
            if (oldFolderRead == null) oldFolderRead = TakenOver();
            if (oldFolderRead.Value) return new string[] { current };
            string old = Path.Combine(Path.GetDirectoryName(Application.ExecutablePath), fileName);
            // A missing file counts as the year 1601.
            return File.GetLastWriteTimeUtc(old) > File.GetLastWriteTimeUtc(current)
                ? new string[] { old, current }
                : new string[] { current, old };
        }

        static bool? oldFolderRead;    // as it was when the app started

        static bool TakenOver()
        {
            try { string f = Path.Combine(Folder, FileName); return File.Exists(f) && ReadFile(f).OldFolderRead; }
            catch { return false; }
        }

        /// <summary>A reader that never follows references out of the file.</summary>
        public static XmlReader Reader(Stream s)
        {
            XmlReaderSettings o = new XmlReaderSettings(); o.DtdProcessing = DtdProcessing.Prohibit; o.XmlResolver = null;
            return XmlReader.Create(s, o);
        }

        public static AppSettings ReadFile(string path)
        {
            using (FileStream fs = File.OpenRead(path))
            using (XmlReader r = Reader(fs))
            {
                AppSettings s = (AppSettings)Serializer.Deserialize(r);
                if (s == null) throw new InvalidDataException("Empty settings file.");
                s.Repair();
                return s;
            }
        }

        public static void WriteFile(AppSettings settings, string path)
        {
            string dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            string tmp = path + ".tmp";
            using (FileStream fs = File.Create(tmp))
            {
                Serializer.Serialize(fs, settings);
            }
            if (File.Exists(path)) File.Delete(path);
            File.Move(tmp, path);
        }

        public static AppSettings Load()
        {
            FilePath = Path.Combine(Folder, FileName);
            AppSettings settings = null;

            foreach (string path in Candidates(FileName))
            {
                if (!File.Exists(path)) continue;
                try
                {
                    settings = ReadFile(path);
                    break;
                }
                catch
                {
                    // Corrupt file: keep a copy for the user, then try the other place.
                    try { File.Copy(path, FilePath + ".broken", true); } catch { }
                }
            }

            if (settings == null) settings = new AppSettings();
            settings.Repair();
            settings.OldFolderRead = true;

            // From here on the file in Folder is the newest one.
            if (settings.Initialized) Save(settings);
            return settings;
        }

        public static void Save(AppSettings settings)
        {
            try
            {
                WriteFile(settings, FilePath);
            }
            catch
            {
                // Read-only media etc. The app keeps working with in-memory settings.
            }
        }
    }
}
