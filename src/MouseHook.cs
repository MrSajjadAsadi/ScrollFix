using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace ScrollFix
{
    /// <summary>
    /// Installs and manages a low-level Windows mouse hook (WH_MOUSE_LL) that delegates
    /// wheel events to ScrollFilter. Automatically reinstalls after system sleep/resume.
    /// </summary>
    public sealed class MouseHook : IDisposable
    {
        private readonly ScrollFilter _filter;
        private readonly NativeMethods.LowLevelMouseProc _hookProc;
        private IntPtr _hookId = IntPtr.Zero;
        private bool _disposed;

        public MouseHook(ScrollFilter filter)
        {
            if (filter == null) throw new ArgumentNullException("filter");
            _filter = filter;
            _hookProc = HookCallback;
            SystemEvents.PowerModeChanged += OnPowerModeChanged;
        }

        public bool IsInstalled
        {
            get { return _hookId != IntPtr.Zero; }
        }

        public int LastInstallError { get; private set; }

        public bool Install()
        {
            if (_disposed) return false;
            if (_hookId != IntPtr.Zero) return true;

            IntPtr moduleHandle = IntPtr.Zero;
            using (Process currentProcess = Process.GetCurrentProcess())
            using (ProcessModule currentModule = currentProcess.MainModule)
            {
                if (currentModule != null)
                {
                    moduleHandle = NativeMethods.GetModuleHandle(currentModule.ModuleName);
                }
            }

            _hookId = NativeMethods.SetWindowsHookEx(NativeMethods.WH_MOUSE_LL, _hookProc, moduleHandle, 0);
            if (_hookId == IntPtr.Zero)
            {
                LastInstallError = Marshal.GetLastWin32Error();
                return false;
            }

            LastInstallError = 0;
            _filter.RequestStateReset();
            return true;
        }

        public void Uninstall()
        {
            if (_hookId != IntPtr.Zero)
            {
                NativeMethods.UnhookWindowsHookEx(_hookId);
                _hookId = IntPtr.Zero;
            }
        }

        public void Reinstall()
        {
            Uninstall();
            Install();
        }

        private void OnPowerModeChanged(object sender, PowerModeChangedEventArgs e)
        {
            if (_disposed) return;
            if (e.Mode == PowerModes.Resume)
            {
                Reinstall();
            }
        }

        private IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0)
            {
                int msg = wParam.ToInt32();
                if (msg == NativeMethods.WM_MOUSEWHEEL || msg == NativeMethods.WM_MOUSEHWHEEL)
                {
                    NativeMethods.MSLLHOOKSTRUCT hookStruct =
                        (NativeMethods.MSLLHOOKSTRUCT)Marshal.PtrToStructure(lParam, typeof(NativeMethods.MSLLHOOKSTRUCT));

                    int delta = (short)(hookStruct.mouseData >> 16);
                    bool isHorizontal = (msg == NativeMethods.WM_MOUSEHWHEEL);
                    bool isInjected = (hookStruct.flags & (NativeMethods.LLMHF_INJECTED | NativeMethods.LLMHF_LOWER_IL_INJECTED)) != 0;

                    if (_filter.ProcessEvent(delta, isHorizontal, isInjected))
                    {
                        return new IntPtr(1);
                    }
                }
            }

            return NativeMethods.CallNextHookEx(_hookId, nCode, wParam, lParam);
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            SystemEvents.PowerModeChanged -= OnPowerModeChanged;
            Uninstall();
        }
    }
}
