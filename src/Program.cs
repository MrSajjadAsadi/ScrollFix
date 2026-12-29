using System;
using System.Threading;
using System.Windows.Forms;

namespace ScrollFix
{
    internal static class Program
    {
        private const string MutexName = @"Local\ScrollFix_SingleInstance_Mutex";
        private const string ShowEventName = @"Local\ScrollFix_ShowWindow_Event";

        [STAThread]
        private static void Main(string[] args)
        {
            bool createdNew;
            using (Mutex mutex = new Mutex(true, MutexName, out createdNew))
            {
                bool showEventCreated;
                using (EventWaitHandle showEvent = new EventWaitHandle(false, EventResetMode.AutoReset, ShowEventName, out showEventCreated))
                {
                    if (!createdNew)
                    {
                        // Already running: bring the existing instance's settings window to the front
                        showEvent.Set();
                        return;
                    }

                    NativeMethods.TryEnableDpiAwareness();
                    Application.EnableVisualStyles();
                    Application.SetCompatibleTextRenderingDefault(false);

                    bool startMinimized = false;
                    if (args != null)
                    {
                        foreach (string arg in args)
                        {
                            if (string.Equals(arg, "--minimized", StringComparison.OrdinalIgnoreCase) ||
                                string.Equals(arg, "-m", StringComparison.OrdinalIgnoreCase))
                            {
                                startMinimized = true;
                            }
                        }
                    }

                    using (TrayApp app = new TrayApp(showEvent, startMinimized))
                    {
                        Application.Run(app);
                    }
                }
            }
        }
    }
}
