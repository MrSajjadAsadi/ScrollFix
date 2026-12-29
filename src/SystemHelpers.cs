using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;

namespace ScrollFix
{
    public sealed class HotkeyManager : System.Windows.Forms.NativeWindow, IDisposable
    {
        private const int HotkeyId = 0x5346;
        private bool _registered;
        private bool _disposed;

        public event EventHandler HotkeyPressed;

        public bool IsRegistered
        {
            get { return _registered; }
        }

        public HotkeyManager()
        {
            System.Windows.Forms.CreateParams cp = new System.Windows.Forms.CreateParams();
            cp.Caption = "ScrollFix_HotkeyHost";
            CreateHandle(cp);
        }

        public bool Register(bool enabled, uint modifiers, System.Windows.Forms.Keys key)
        {
            Unregister();
            if (!enabled || key == System.Windows.Forms.Keys.None)
                return true;

            uint mods = modifiers | NativeMethods.MOD_NOREPEAT;
            _registered = NativeMethods.RegisterHotKey(Handle, HotkeyId, mods, (uint)key);
            return _registered;
        }

        public void Unregister()
        {
            if (_registered && Handle != IntPtr.Zero)
            {
                NativeMethods.UnregisterHotKey(Handle, HotkeyId);
                _registered = false;
            }
        }

        protected override void WndProc(ref System.Windows.Forms.Message m)
        {
            if (m.Msg == NativeMethods.WM_HOTKEY && m.WParam.ToInt32() == HotkeyId)
            {
                EventHandler handler = HotkeyPressed;
                if (handler != null) handler(this, EventArgs.Empty);
                return;
            }
            base.WndProc(ref m);
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            Unregister();
            if (Handle != IntPtr.Zero)
            {
                DestroyHandle();
            }
        }
    }

    public static class ForegroundMonitor
    {
        public static string GetForegroundProcessName()
        {
            try
            {
                IntPtr hwnd = NativeMethods.GetForegroundWindow();
                if (hwnd == IntPtr.Zero) return string.Empty;

                uint pid;
                NativeMethods.GetWindowThreadProcessId(hwnd, out pid);
                if (pid == 0) return string.Empty;

                IntPtr hProc = NativeMethods.OpenProcess(NativeMethods.PROCESS_QUERY_LIMITED_INFORMATION, false, pid);
                if (hProc == IntPtr.Zero) return string.Empty;
                try
                {
                    StringBuilder sb = new StringBuilder(512);
                    int size = sb.Capacity;
                    if (NativeMethods.QueryFullProcessImageName(hProc, 0, sb, ref size) && size > 0)
                    {
                        string path = sb.ToString(0, size);
                        return AppSettings.NormalizeProcessName(Path.GetFileName(path));
                    }
                }
                finally
                {
                    NativeMethods.CloseHandle(hProc);
                }
            }
            catch
            {
                // Ignore restricted/transient processes
            }
            return string.Empty;
        }

        public static List<string> GetRunningWindowProcessNames()
        {
            HashSet<string> set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                Process[] procs = Process.GetProcesses();
                foreach (Process p in procs)
                {
                    try
                    {
                        if (p.MainWindowHandle != IntPtr.Zero)
                        {
                            string norm = AppSettings.NormalizeProcessName(p.ProcessName);
                            if (!string.IsNullOrEmpty(norm) && norm != "scrollfix")
                            {
                                set.Add(norm);
                            }
                        }
                    }
                    catch
                    {
                    }
                    finally
                    {
                        p.Dispose();
                    }
                }
            }
            catch
            {
            }

            List<string> list = new List<string>(set);
            list.Sort(StringComparer.OrdinalIgnoreCase);
            return list;
        }
    }
}
