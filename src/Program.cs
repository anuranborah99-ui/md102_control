// MD102 Control - entry point.
//   MD102Control.exe          opens the settings window
//   MD102Control.exe --tray   starts quietly in the tray (used by "Start with Windows")
//   MD102Control.exe --exit   closes the running copy cleanly (used by build.bat)

using System;
using System.IO;
using System.Threading;
using System.Windows.Threading;

namespace MD102Control
{
    internal static class Program
    {
        const string MutexName = "MD102Control_SingleInstance_v1";
        const string ShowEventName = "MD102Control_ShowWindow_v1";
        const string ExitEventName = @"Local\MD102Control.Exit"; // Shelf, the updater, sets this one too
        static TrayApp current;

        [STAThread]
        static void Main(string[] args)
        {
            Guard.Start();
            bool startHidden = false;
            bool exitRequest = false;
            foreach (string a in args)
            {
                if (string.Equals(a, "--tray", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(a, "/tray", StringComparison.OrdinalIgnoreCase)) startHidden = true;
                if (string.Equals(a, "--exit", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(a, "/exit", StringComparison.OrdinalIgnoreCase)) exitRequest = true;
            }

            bool createdNew;
            using (Mutex mutex = new Mutex(true, MutexName, out createdNew))
            {
                if (!createdNew || exitRequest)
                {
                    // Already running: ask the running copy to show its window (or to exit).
                    if (!createdNew) Signal(exitRequest ? ExitEventName : ShowEventName);
                    return;
                }

                // Tray menu (Windows Forms) look + error handling
                System.Windows.Forms.Application.EnableVisualStyles();
                System.Windows.Forms.Application.SetUnhandledExceptionMode(System.Windows.Forms.UnhandledExceptionMode.CatchException);
                System.Windows.Forms.Application.ThreadException += delegate(object sender, ThreadExceptionEventArgs e) { Report(e.Exception, false); };
                AppDomain.CurrentDomain.UnhandledException += delegate(object sender, UnhandledExceptionEventArgs e)
                {
                    Report(e.ExceptionObject as Exception, true);
                };

                System.Windows.Application wpf = new System.Windows.Application();
                wpf.ShutdownMode = System.Windows.ShutdownMode.OnExplicitShutdown;
                wpf.DispatcherUnhandledException += delegate(object sender, DispatcherUnhandledExceptionEventArgs e)
                {
                    Report(e.Exception, false);
                    e.Handled = true;
                };
                SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(Dispatcher.CurrentDispatcher));
                Ui.LoadTheme(wpf);

                using (EventWaitHandle showSignal = new EventWaitHandle(false, EventResetMode.AutoReset, ShowEventName))
                using (EventWaitHandle exitSignal = new EventWaitHandle(false, EventResetMode.AutoReset, ExitEventName))
                {
                    current = new TrayApp(startHidden, showSignal, exitSignal);
                    ThreadPool.QueueUserWorkItem(delegate { RemoveReplacedExe(); });
                    wpf.Run();
                }
                GC.KeepAlive(mutex);
            }
        }

        /// <summary>
        /// Shelf renames the old exe to "MD102Control.exe.shelf-old" while updating. It stays behind when
        /// the old version was slow to close, so delete it once that version is gone.
        /// </summary>
        static void RemoveReplacedExe()
        {
            string exe = System.Windows.Forms.Application.ExecutablePath;
            for (int attempt = 0; attempt < 5; attempt++)
            {
                try
                {
                    foreach (string old in Directory.GetFiles(Path.GetDirectoryName(exe), Path.GetFileName(exe) + ".shelf-old*"))
                        File.Delete(old);
                    return;
                }
                catch
                {
                    Thread.Sleep(2000); // still closing
                }
            }
        }

        static void Signal(string name)
        {
            try
            {
                EventWaitHandle h = EventWaitHandle.OpenExisting(name);
                h.Set();
                h.Close();
            }
            catch
            {
            }
        }

        static void Report(Exception ex, bool fatal)
        {
            string text = ex == null ? "Unknown error" : ex.ToString();
            try
            {
                string log = Path.Combine(Path.GetTempPath(), "MD102Control-error.log");
                File.AppendAllText(log, DateTime.Now.ToString("u") + Environment.NewLine + text + Environment.NewLine + Environment.NewLine);
            }
            catch
            {
            }

            if (fatal)
            {
                if (current != null) current.EmergencyRestore();
                return;
            }

            System.Windows.MessageBox.Show("Something went wrong, but MD102 Control is still running.\n\n" +
                (ex == null ? "" : ex.Message) + "\n\nDetails were saved to %TEMP%\\MD102Control-error.log",
                "MD102 Control", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Warning);
        }
    }
}
