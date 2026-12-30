using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace WinRustTaskView
{
    #region Win32 & COM Interop

    static class Native
    {
        public const int WH_KEYBOARD_LL = 13;
        public const int WM_KEYDOWN = 0x0100;
        public const int WM_KEYUP = 0x0101;
        public const int WM_SYSKEYDOWN = 0x0104;
        public const int WM_SYSKEYUP = 0x0105;
        public const int WM_QUIT = 0x0012;
        public const int WM_CLOSE = 0x0010;
        public const int WM_TIMER = 0x0113;
        public const int WM_DISPLAYCHANGE = 0x007E;
        public const int WM_GETICON = 0x007F;
        public const int WM_APP = 0x8000;
        public const int WM_TOGGLE_VIEW = WM_APP + 1;
        public const int WM_SHOW_VIEW = WM_APP + 2;
        public const int WM_EXIT_APP = WM_APP + 3;
        public const int WM_REHOOK = WM_APP + 4;

        public const int VK_TAB = 0x09;
        public const int VK_CONTROL = 0x11;
        public const int VK_MENU = 0x12;
        public const int VK_LWIN = 0x5B;
        public const int VK_RWIN = 0x5C;
        public const uint LLKHF_INJECTED = 0x10;
        public const uint KEYEVENTF_KEYUP = 0x0002;
        public const uint INPUT_KEYBOARD = 1;

        public const int GWL_EXSTYLE = -20;
        public const int WS_POPUP = unchecked((int)0x80000000);
        public const int WS_EX_TOOLWINDOW = 0x00000080;
        public const int WS_EX_APPWINDOW = 0x00040000;
        public const int WS_EX_NOACTIVATE = 0x08000000;
        public const int WS_EX_TRANSPARENT = 0x00000020;
        public const uint GW_OWNER = 4;

        public const int DWMWA_EXTENDED_FRAME_BOUNDS = 9;
        public const int DWMWA_CLOAKED = 14;
        public const int DWM_CLOAKED_APP = 1;
        public const int DWM_CLOAKED_SHELL = 2;
        public const int DWM_CLOAKED_INHERITED = 4;

        public const int DWM_TNP_RECTDESTINATION = 0x00000001;
        public const int DWM_TNP_OPACITY = 0x00000004;
        public const int DWM_TNP_VISIBLE = 0x00000008;
        public const int DWM_TNP_SOURCECLIENTAREAONLY = 0x00000010;

        public const int GCLP_HICON = -14;
        public const int GCLP_HICONSM = -34;
        public const int ICON_BIG = 1;
        public const int ICON_SMALL2 = 2;
        public const uint SMTO_ABORTIFHUNG = 0x0002;
        public const uint PROCESS_QUERY_LIMITED_INFORMATION = 0x1000;

        public const int SW_RESTORE = 9;
        public const uint SWP_NOSIZE = 0x0001;
        public const uint SWP_NOZORDER = 0x0004;
        public const uint SWP_NOACTIVATE = 0x0010;
        public const uint SWP_SHOWWINDOW = 0x0040;
        public static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);
        public static readonly IntPtr MASK_TAG = new IntPtr(0x57525456); // "WRTV"

        [StructLayout(LayoutKind.Sequential)]
        public struct INPUT
        {
            public uint type;
            public InputUnion U;
        }

        [StructLayout(LayoutKind.Explicit)]
        public struct InputUnion
        {
            [FieldOffset(0)] public KEYBDINPUT ki;
            [FieldOffset(0)] public MOUSEINPUT mi;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct KEYBDINPUT
        {
            public ushort wVk;
            public ushort wScan;
            public uint dwFlags;
            public uint time;
            public IntPtr dwExtraInfo;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct MOUSEINPUT
        {
            public int dx;
            public int dy;
            public uint mouseData;
            public uint dwFlags;
            public uint time;
            public IntPtr dwExtraInfo;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct RECT
        {
            public int Left, Top, Right, Bottom;
            public int Width { get { return Right - Left; } }
            public int Height { get { return Bottom - Top; } }
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct POINT { public int X, Y; }

        [StructLayout(LayoutKind.Sequential)]
        public struct MONITORINFO
        {
            public int cbSize;
            public RECT rcMonitor;
            public RECT rcWork;
            public uint dwFlags;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct MSG
        {
            public IntPtr hwnd;
            public uint message;
            public IntPtr wParam;
            public IntPtr lParam;
            public uint time;
            public POINT pt;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct PSIZE { public int x, y; }

        [StructLayout(LayoutKind.Sequential)]
        public struct DWM_THUMBNAIL_PROPERTIES
        {
            public int dwFlags;
            public RECT rcDestination;
            public RECT rcSource;
            public byte opacity;
            [MarshalAs(UnmanagedType.Bool)] public bool fVisible;
            [MarshalAs(UnmanagedType.Bool)] public bool fSourceClientAreaOnly;
        }

        public delegate IntPtr LowLevelKeyboardProc(int nCode, IntPtr wParam, IntPtr lParam);
        public delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

        [DllImport("user32.dll")]
        public static extern int GetMessageW(out MSG lpMsg, IntPtr hWnd, uint wMsgFilterMin, uint wMsgFilterMax);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool TranslateMessage(ref MSG lpMsg);

        [DllImport("user32.dll")]
        public static extern IntPtr DispatchMessageW(ref MSG lpMsg);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool PostThreadMessageW(uint idThread, int Msg, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern UIntPtr SetTimer(IntPtr hWnd, UIntPtr nIDEvent, uint uElapse, IntPtr lpTimerFunc);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool KillTimer(IntPtr hWnd, UIntPtr uIDEvent);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern IntPtr SetWindowsHookExW(int idHook, LowLevelKeyboardProc lpfn, IntPtr hMod, uint dwThreadId);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool UnhookWindowsHookEx(IntPtr hhk);

        [DllImport("user32.dll")]
        public static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll")]
        public static extern short GetAsyncKeyState(int vKey);

        [DllImport("user32.dll")]
        public static extern uint SendInput(uint nInputs, INPUT[] pInputs, int cbSize);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern IntPtr FindWindowW(string lpClassName, string lpWindowName);

        public const uint MSGFLT_ALLOW = 1;

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool ChangeWindowMessageFilterEx(IntPtr hWnd, int msg, uint action, IntPtr changeFilterStruct);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool PostMessageW(IntPtr hWnd, int Msg, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll")]
        public static extern IntPtr SendMessageTimeoutW(IntPtr hWnd, int Msg, IntPtr wParam, IntPtr lParam, uint fuFlags, uint uTimeout, out IntPtr lpdwResult);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool IsWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool IsWindowVisible(IntPtr hWnd);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool IsIconic(IntPtr hWnd);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern int GetWindowTextW(IntPtr hWnd, StringBuilder lpString, int nMaxCount);

        [DllImport("user32.dll")]
        public static extern int GetWindowTextLengthW(IntPtr hWnd);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern int GetClassNameW(IntPtr hWnd, StringBuilder lpClassName, int nMaxCount);

        [DllImport("user32.dll")]
        public static extern IntPtr GetWindow(IntPtr hWnd, uint uCmd);

        [DllImport("user32.dll")]
        public static extern int GetWindowLongW(IntPtr hWnd, int nIndex);

        [DllImport("user32.dll")]
        public static extern IntPtr GetClassLongPtrW(IntPtr hWnd, int nIndex);

        [DllImport("user32.dll")]
        public static extern IntPtr GetClassLongW(IntPtr hWnd, int nIndex);

        [DllImport("user32.dll")]
        public static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool SetForegroundWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool AttachThreadInput(uint idAttach, uint idAttachTo, bool fAttach);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool DestroyIcon(IntPtr hIcon);

        [DllImport("user32.dll")]
        public static extern IntPtr GetDC(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern int ReleaseDC(IntPtr hWnd, IntPtr hDC);

        [DllImport("gdi32.dll")]
        public static extern int SetStretchBltMode(IntPtr hdc, int mode);

        [DllImport("gdi32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool StretchBlt(IntPtr hdcDest, int xDest, int yDest, int wDest, int hDest,
            IntPtr hdcSrc, int xSrc, int ySrc, int wSrc, int hSrc, uint rop);

        public const int HALFTONE = 4;
        public const uint SRCCOPY = 0x00CC0020;

        [DllImport("user32.dll")]
        public static extern IntPtr MonitorFromPoint(POINT pt, uint dwFlags);

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool GetMonitorInfo(IntPtr hMonitor, ref MONITORINFO lpmi);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool GetCursorPos(out POINT lpPoint);

        [DllImport("user32.dll")]
        public static extern IntPtr SetProcessDpiAwarenessContext(IntPtr dpiContext);

        [DllImport("user32.dll")]
        public static extern bool SetProcessDPIAware();

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        public static extern uint ExtractIconExW(string lpszFile, int nIconIndex, IntPtr[] phiconLarge, IntPtr[] phiconSmall, uint nIcons);

        [DllImport("kernel32.dll")]
        public static extern uint GetCurrentThreadId();

        [DllImport("kernel32.dll")]
        public static extern uint GetCurrentProcessId();

        [DllImport("kernel32.dll")]
        public static extern IntPtr GetCurrentProcess();

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
        public static extern IntPtr GetModuleHandleW(string lpModuleName);

        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern IntPtr OpenProcess(uint dwDesiredAccess, [MarshalAs(UnmanagedType.Bool)] bool bInheritHandle, uint dwProcessId);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool QueryFullProcessImageNameW(IntPtr hProcess, uint dwFlags, StringBuilder lpExeName, ref uint lpdwSize);

        [DllImport("kernel32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool CloseHandle(IntPtr hObject);

        [DllImport("kernel32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool SetProcessWorkingSetSize(IntPtr hProcess, IntPtr dwMinimumWorkingSetSize, IntPtr dwMaximumWorkingSetSize);

        [DllImport("dwmapi.dll")]
        public static extern int DwmGetWindowAttribute(IntPtr hwnd, int dwAttribute, out int pvAttribute, int cbAttribute);

        [DllImport("dwmapi.dll")]
        public static extern int DwmGetWindowAttribute(IntPtr hwnd, int dwAttribute, out RECT pvAttribute, int cbAttribute);

        [DllImport("dwmapi.dll")]
        public static extern int DwmRegisterThumbnail(IntPtr hwndDestination, IntPtr hwndSource, out IntPtr phThumbnailId);

        [DllImport("dwmapi.dll")]
        public static extern int DwmUnregisterThumbnail(IntPtr hThumbnailId);

        [DllImport("dwmapi.dll")]
        public static extern int DwmUpdateThumbnailProperties(IntPtr hThumbnailId, ref DWM_THUMBNAIL_PROPERTIES ptnProperties);

        [DllImport("dwmapi.dll")]
        public static extern int DwmQueryThumbnailSourceSize(IntPtr hThumbnail, out PSIZE pSize);

        [DllImport("combase.dll", CharSet = CharSet.Unicode, PreserveSig = true)]
        public static extern int WindowsCreateString([MarshalAs(UnmanagedType.LPWStr)] string sourceString, int length, out IntPtr hstring);

        [DllImport("combase.dll", PreserveSig = true)]
        public static extern int WindowsDeleteString(IntPtr hstring);

        [DllImport("combase.dll", PreserveSig = true)]
        public static extern IntPtr WindowsGetStringRawBuffer(IntPtr hstring, out uint length);

        static readonly INPUT[] s_maskInputs = new INPUT[2]
        {
            new INPUT { type = INPUT_KEYBOARD, U = new InputUnion { ki = new KEYBDINPUT { wVk = 0xE8, dwFlags = 0, dwExtraInfo = MASK_TAG } } },
            new INPUT { type = INPUT_KEYBOARD, U = new InputUnion { ki = new KEYBDINPUT { wVk = 0xE8, dwFlags = KEYEVENTF_KEYUP, dwExtraInfo = MASK_TAG } } }
        };
        static readonly int s_inputSize = Marshal.SizeOf(typeof(INPUT));

        public static void MaskWinKey()
        {
            SendInput(2, s_maskInputs, s_inputSize);
        }

        public static string HStringToString(IntPtr hstr)
        {
            if (hstr == IntPtr.Zero) return string.Empty;
            uint len;
            IntPtr buf = WindowsGetStringRawBuffer(hstr, out len);
            string s = (buf != IntPtr.Zero && len > 0) ? Marshal.PtrToStringUni(buf, (int)len) : string.Empty;
            WindowsDeleteString(hstr);
            return s;
        }

        public static IntPtr StringToHString(string s)
        {
            if (s == null) s = string.Empty;
            IntPtr hstr;
            return WindowsCreateString(s, s.Length, out hstr) == 0 ? hstr : IntPtr.Zero;
        }

        public static IntPtr GetClassLongPtrSafe(IntPtr hWnd, int nIndex)
        {
            return IntPtr.Size > 4 ? GetClassLongPtrW(hWnd, nIndex) : GetClassLongW(hWnd, nIndex);
        }

        public static string QueryProcessPath(uint pid, StringBuilder buf)
        {
            IntPtr hProc = OpenProcess(PROCESS_QUERY_LIMITED_INFORMATION, false, pid);
            if (hProc == IntPtr.Zero) return string.Empty;
            try
            {
                buf.Clear();
                uint len = (uint)buf.Capacity;
                return QueryFullProcessImageNameW(hProc, 0, buf, ref len) ? buf.ToString(0, (int)len) : string.Empty;
            }
            finally
            {
                CloseHandle(hProc);
            }
        }

        public static void TrimWorkingSet()
        {
            try
            {
                BufferedGraphicsManager.Current.Invalidate();
                GC.Collect(2, GCCollectionMode.Forced, true);
                GC.WaitForPendingFinalizers();
                GC.Collect(2, GCCollectionMode.Forced, true);
                SetProcessWorkingSetSize(GetCurrentProcess(), new IntPtr(-1), new IntPtr(-1));
            }
            catch { }
        }

        public static Rectangle GetCursorMonitorWorkBounds()
        {
            POINT pt;
            GetCursorPos(out pt);
            IntPtr hMon = MonitorFromPoint(pt, 2); // MONITOR_DEFAULTTONEAREST
            var mi = new MONITORINFO { cbSize = Marshal.SizeOf(typeof(MONITORINFO)) };
            if (hMon != IntPtr.Zero && GetMonitorInfo(hMon, ref mi))
                return Rectangle.FromLTRB(mi.rcWork.Left, mi.rcWork.Top, mi.rcWork.Right, mi.rcWork.Bottom);
            return Screen.FromPoint(Cursor.Position).WorkingArea;
        }

        public static Rectangle GetCursorMonitorBounds()
        {
            POINT pt;
            GetCursorPos(out pt);
            IntPtr hMon = MonitorFromPoint(pt, 2); // MONITOR_DEFAULTTONEAREST
            var mi = new MONITORINFO { cbSize = Marshal.SizeOf(typeof(MONITORINFO)) };
            if (hMon != IntPtr.Zero && GetMonitorInfo(hMon, ref mi))
                return Rectangle.FromLTRB(mi.rcMonitor.Left, mi.rcMonitor.Top, mi.rcMonitor.Right, mi.rcMonitor.Bottom);
            return Screen.FromPoint(Cursor.Position).Bounds;
        }

        public static void EnableDpiAwareness()
        {
            try { SetProcessDpiAwarenessContext(new IntPtr(-4)); }
            catch { try { SetProcessDPIAware(); } catch { } }
        }

        public static void ForceForeground(IntPtr hWnd)
        {
            if (IsIconic(hWnd)) ShowWindow(hWnd, SW_RESTORE);
            if (SetForegroundWindow(hWnd)) return;
            uint myTid = GetCurrentThreadId();
            uint pid;
            uint fgTid = GetWindowThreadProcessId(GetForegroundWindow(), out pid);
            bool attached = fgTid != 0 && fgTid != myTid && AttachThreadInput(myTid, fgTid, true);
            SetForegroundWindow(hWnd);
            if (attached) AttachThreadInput(myTid, fgTid, false);
        }
    }

    [ComImport, InterfaceType(ComInterfaceType.InterfaceIsIUnknown), Guid("A5CD92FF-29BE-454C-8D04-D82879FB3F1B")]
    interface IVirtualDesktopManager
    {
        [PreserveSig] int IsWindowOnCurrentVirtualDesktop(IntPtr topLevelWindow, [MarshalAs(UnmanagedType.Bool)] out bool onCurrentDesktop);
        [PreserveSig] int GetWindowDesktopId(IntPtr topLevelWindow, out Guid desktopId);
        [PreserveSig] int MoveWindowToDesktop(IntPtr topLevelWindow, [MarshalAs(UnmanagedType.LPStruct)] Guid desktopId);
    }

    [ComImport, InterfaceType(ComInterfaceType.InterfaceIsIUnknown), Guid("92CA9DCD-5622-4BBA-A805-5E9F541BD8C9")]
    interface IObjectArray
    {
        void GetCount(out int count);
        void GetAt(int index, ref Guid iid, [MarshalAs(UnmanagedType.Interface)] out object obj);
    }

    [ComImport, InterfaceType(ComInterfaceType.InterfaceIsIUnknown), Guid("6D5140C1-7436-11CE-8034-00AA006009FA")]
    interface IServiceProvider10
    {
        [PreserveSig] int QueryService(ref Guid service, ref Guid riid, [MarshalAs(UnmanagedType.IUnknown)] out object obj);
    }

    [ComImport, InterfaceType(ComInterfaceType.InterfaceIsIInspectable), Guid("372E1D3B-38D3-42E4-A15B-8AB2B178F513")]
    interface IApplicationView { }

    [ComImport, InterfaceType(ComInterfaceType.InterfaceIsIUnknown), Guid("1841C6D7-4F9D-42C0-AF41-8747538F10E5")]
    interface IApplicationViewCollection
    {
        [PreserveSig] int GetViews(out IObjectArray array);
        [PreserveSig] int GetViewsByZOrder(out IObjectArray array);
        [PreserveSig] int GetViewsByAppUserModelId([MarshalAs(UnmanagedType.LPWStr)] string id, out IObjectArray array);
        [PreserveSig] int GetViewForHwnd(IntPtr hwnd, out IApplicationView view);
        [PreserveSig] int GetViewForApplication(object application, out IApplicationView view);
        [PreserveSig] int GetViewForAppUserModelId([MarshalAs(UnmanagedType.LPWStr)] string id, out IApplicationView view);
        [PreserveSig] int GetViewInFocus(out IntPtr view);
        [PreserveSig] int Unknown1(out IntPtr view);
        void RefreshCollection();
        [PreserveSig] int RegisterForApplicationViewChanges(object listener, out int cookie);
        [PreserveSig] int UnregisterForApplicationViewChanges(int cookie);
    }

    // Windows 11 24H2 / 25H2 / 26H2 (build 26100+)
    [ComImport, InterfaceType(ComInterfaceType.InterfaceIsIUnknown), Guid("3F07F4BE-B107-441A-AF0F-39D82529072C")]
    interface IVirtualDesktop24H2
    {
        [PreserveSig] int IsViewVisible(IApplicationView view, [MarshalAs(UnmanagedType.Bool)] out bool visible);
        [PreserveSig] int GetId(out Guid id);
        [PreserveSig] int GetName(out IntPtr hstringName);
        [PreserveSig] int GetWallpaperPath(out IntPtr hstringPath);
        [PreserveSig] int IsRemote([MarshalAs(UnmanagedType.Bool)] out bool isRemote);
    }

    [ComImport, InterfaceType(ComInterfaceType.InterfaceIsIUnknown), Guid("53F5CA0B-158F-4124-900C-057158060B27")]
    interface IVirtualDesktopManagerInternal24H2
    {
        [PreserveSig] int GetCount(out int count);
        [PreserveSig] int MoveViewToDesktop(IApplicationView view, IVirtualDesktop24H2 desktop);
        [PreserveSig] int CanViewMoveDesktops(IApplicationView view, [MarshalAs(UnmanagedType.Bool)] out bool canMove);
        [PreserveSig] int GetCurrentDesktop(out IVirtualDesktop24H2 desktop);
        [PreserveSig] int GetDesktops(out IObjectArray desktops);
        [PreserveSig] int GetAdjacentDesktop(IVirtualDesktop24H2 from, int direction, out IVirtualDesktop24H2 desktop);
        [PreserveSig] int SwitchDesktop(IVirtualDesktop24H2 desktop);
        [PreserveSig] int SwitchDesktopAndMoveForegroundView(IVirtualDesktop24H2 desktop);
        [PreserveSig] int CreateDesktop(out IVirtualDesktop24H2 desktop);
        [PreserveSig] int MoveDesktop(IVirtualDesktop24H2 desktop, int nIndex);
        [PreserveSig] int RemoveDesktop(IVirtualDesktop24H2 desktop, IVirtualDesktop24H2 fallback);
        [PreserveSig] int FindDesktop(ref Guid desktopId, out IVirtualDesktop24H2 desktop);
        [PreserveSig] int GetDesktopSwitchIncludeExcludeViews(IVirtualDesktop24H2 desktop, out IObjectArray u1, out IObjectArray u2);
        [PreserveSig] int SetDesktopName(IVirtualDesktop24H2 desktop, IntPtr hstringName);
    }

    [ComImport, InterfaceType(ComInterfaceType.InterfaceIsIUnknown), Guid("4CE81583-1E4C-4632-A621-07A53543148F")]
    interface IVirtualDesktopPinnedApps
    {
        [PreserveSig] int IsAppIdPinned([MarshalAs(UnmanagedType.LPWStr)] string appId, [MarshalAs(UnmanagedType.Bool)] out bool pinned);
        [PreserveSig] int PinAppID([MarshalAs(UnmanagedType.LPWStr)] string appId);
        [PreserveSig] int UnpinAppID([MarshalAs(UnmanagedType.LPWStr)] string appId);
        [PreserveSig] int IsViewPinned(IApplicationView view, [MarshalAs(UnmanagedType.Bool)] out bool pinned);
        [PreserveSig] int PinView(IApplicationView view);
        [PreserveSig] int UnpinView(IApplicationView view);
    }

    #endregion

    #region Models & Virtual Desktop Controller

    sealed class DesktopInfo
    {
        public Guid Id;
        public int Index;
        public string Name;
        public string WallpaperPath;
        public bool IsCurrent;
        public IVirtualDesktop24H2 ComObj;
        public Rectangle Bounds;
        public Rectangle CloseRect;
        public Rectangle LabelRect;
        public readonly List<WindowInfo> Windows = new List<WindowInfo>(8);

        public string DisplayName
        {
            get { return string.IsNullOrWhiteSpace(Name) ? ("Área de trabalho " + (Index + 1)) : Name; }
        }
    }

    sealed class WindowInfo
    {
        public IntPtr Hwnd;
        public string Title;
        public string ProcessName;
        public uint Pid;
        public Guid DesktopId;
        public bool IsPinned;
        public bool IsMinimized;
        public bool IsCloakedShell;
        public Bitmap IconBitmap;
        public IntPtr ThumbHandle;
        public Rectangle CardBounds;
        public Rectangle PreviewBounds;
        public Rectangle CloseRect;
    }

    sealed class VdController : IDisposable
    {
        IVirtualDesktopManager _vdm;
        IVirtualDesktopManagerInternal24H2 _internal;
        IApplicationViewCollection _views;
        IVirtualDesktopPinnedApps _pinned;
        bool _ready;
        public string LastError = string.Empty;

        static void SafeRelease(object comObj)
        {
            if (comObj != null && Marshal.IsComObject(comObj))
            {
                try { Marshal.ReleaseComObject(comObj); } catch { }
            }
        }

        public static void ReleaseDesktops(List<DesktopInfo> desktops)
        {
            if (desktops == null) return;
            for (int i = 0; i < desktops.Count; i++)
            {
                SafeRelease(desktops[i].ComObj);
                desktops[i].ComObj = null;
            }
            desktops.Clear();
        }

        public bool EnsureInit()
        {
            if (_ready) return true;
            IServiceProvider10 sp = null;
            try
            {
                _vdm = (IVirtualDesktopManager)Activator.CreateInstance(
                    Type.GetTypeFromCLSID(new Guid("AA509086-5CA9-4C25-8F95-589D3C07B48A")));
                sp = (IServiceProvider10)Activator.CreateInstance(
                    Type.GetTypeFromCLSID(new Guid("C2F03A33-21F5-47FA-B4BB-156362A2F239")));

                object obj;
                Guid svcMgr = new Guid("C5E0CDCA-7B6E-41B2-9FC4-D93975CC467B");
                Guid iidMgr = typeof(IVirtualDesktopManagerInternal24H2).GUID;
                int hr = sp.QueryService(ref svcMgr, ref iidMgr, out obj);
                if (hr == 0 && obj != null) _internal = (IVirtualDesktopManagerInternal24H2)obj;
                else LastError = "IVirtualDesktopManagerInternal unavailable: 0x" + hr.ToString("X8");

                Guid svcAvc = new Guid("1841C6D7-4F9D-42C0-AF41-8747538F10E5");
                Guid iidAvc = typeof(IApplicationViewCollection).GUID;
                if (sp.QueryService(ref svcAvc, ref iidAvc, out obj) == 0 && obj != null)
                    _views = (IApplicationViewCollection)obj;

                Guid svcPin = new Guid("B5A399E7-1C87-46B8-88E9-FC5747B171BD");
                Guid iidPin = typeof(IVirtualDesktopPinnedApps).GUID;
                if (sp.QueryService(ref svcPin, ref iidPin, out obj) == 0 && obj != null)
                    _pinned = (IVirtualDesktopPinnedApps)obj;

                _ready = _vdm != null && _internal != null;
                return _ready;
            }
            catch (Exception ex)
            {
                LastError = ex.Message;
                Logger.Log("COM init failed: " + ex.Message);
                return false;
            }
            finally
            {
                SafeRelease(sp);
            }
        }

        public List<DesktopInfo> GetDesktops()
        {
            var list = new List<DesktopInfo>(4);
            if (!EnsureInit()) return list;
            IObjectArray arr = null;
            IVirtualDesktop24H2 cur = null;
            try
            {
                Guid curId = Guid.Empty;
                if (_internal.GetCurrentDesktop(out cur) == 0 && cur != null)
                    cur.GetId(out curId);

                if (_internal.GetDesktops(out arr) != 0 || arr == null) return list;
                int count;
                arr.GetCount(out count);
                Guid dIid = typeof(IVirtualDesktop24H2).GUID;
                for (int i = 0; i < count; i++)
                {
                    object item;
                    arr.GetAt(i, ref dIid, out item);
                    var vd = item as IVirtualDesktop24H2;
                    if (vd == null) { SafeRelease(item); continue; }
                    Guid id;
                    vd.GetId(out id);
                    IntPtr hName, hWall;
                    string name = vd.GetName(out hName) == 0 ? Native.HStringToString(hName) : string.Empty;
                    string wall = vd.GetWallpaperPath(out hWall) == 0 ? Native.HStringToString(hWall) : string.Empty;
                    list.Add(new DesktopInfo
                    {
                        Id = id,
                        Index = i,
                        Name = name,
                        WallpaperPath = wall,
                        IsCurrent = id == curId,
                        ComObj = vd
                    });
                }
            }
            catch (Exception ex)
            {
                LastError = ex.Message;
                Logger.Log("GetDesktops failed: " + ex.Message);
                Dispose();
            }
            finally
            {
                SafeRelease(cur);
                SafeRelease(arr);
            }
            return list;
        }

        public Guid GetWindowDesktopId(IntPtr hwnd)
        {
            if (!EnsureInit()) return Guid.Empty;
            Guid id;
            return _vdm.GetWindowDesktopId(hwnd, out id) == 0 ? id : Guid.Empty;
        }

        public bool IsWindowPinned(IntPtr hwnd)
        {
            if (_pinned == null || _views == null) return false;
            IApplicationView view = null;
            try
            {
                if (_views.GetViewForHwnd(hwnd, out view) != 0 || view == null) return false;
                bool pinned;
                return _pinned.IsViewPinned(view, out pinned) == 0 && pinned;
            }
            catch { return false; }
            finally { SafeRelease(view); }
        }

        public bool SetWindowPinned(IntPtr hwnd, bool pin)
        {
            if (_pinned == null || _views == null) return false;
            IApplicationView view = null;
            try
            {
                if (_views.GetViewForHwnd(hwnd, out view) != 0 || view == null) return false;
                return (pin ? _pinned.PinView(view) : _pinned.UnpinView(view)) == 0;
            }
            catch (Exception ex)
            {
                Logger.Log("SetWindowPinned failed: " + ex.Message);
                return false;
            }
            finally { SafeRelease(view); }
        }

        public bool MoveWindowToDesktop(IntPtr hwnd, DesktopInfo target)
        {
            if (!EnsureInit() || target == null) return false;
            IApplicationView view = null;
            try
            {
                if (IsWindowPinned(hwnd)) SetWindowPinned(hwnd, false);

                if (_views != null && target.ComObj != null)
                {
                    if (_views.GetViewForHwnd(hwnd, out view) == 0 && view != null)
                    {
                        bool canMove;
                        if (_internal.CanViewMoveDesktops(view, out canMove) != 0 || canMove)
                        {
                            if (_internal.MoveViewToDesktop(view, target.ComObj) == 0) return true;
                        }
                    }
                }
                return _vdm.MoveWindowToDesktop(hwnd, target.Id) == 0;
            }
            catch (Exception ex)
            {
                LastError = ex.Message;
                Logger.Log("MoveWindowToDesktop failed: " + ex.Message);
                return false;
            }
            finally { SafeRelease(view); }
        }

        public DesktopInfo CreateDesktop()
        {
            if (!EnsureInit()) return null;
            IVirtualDesktop24H2 vd = null;
            try
            {
                int hr = _internal.CreateDesktop(out vd);
                if (hr != 0 || vd == null)
                {
                    LastError = "CreateDesktop hr=0x" + hr.ToString("X8");
                    return null;
                }
                Guid id;
                vd.GetId(out id);
                int count = 0;
                _internal.GetCount(out count);
                IntPtr hName, hWall;
                string name = vd.GetName(out hName) == 0 ? Native.HStringToString(hName) : string.Empty;
                string wall = vd.GetWallpaperPath(out hWall) == 0 ? Native.HStringToString(hWall) : string.Empty;
                var info = new DesktopInfo
                {
                    Id = id,
                    Index = Math.Max(0, count - 1),
                    Name = name,
                    WallpaperPath = wall,
                    IsCurrent = false,
                    ComObj = vd
                };
                vd = null; // ownership transferred to info
                return info;
            }
            catch (Exception ex)
            {
                LastError = ex.Message;
                Logger.Log("CreateDesktop failed: " + ex.Message);
                return null;
            }
            finally { SafeRelease(vd); }
        }

        public bool SwitchDesktop(DesktopInfo target)
        {
            if (!EnsureInit() || target == null || target.ComObj == null) return false;
            try { return _internal.SwitchDesktop(target.ComObj) == 0; }
            catch (Exception ex) { LastError = ex.Message; Logger.Log("SwitchDesktop failed: " + ex.Message); return false; }
        }

        public bool RemoveDesktop(DesktopInfo target, DesktopInfo fallback)
        {
            if (!EnsureInit() || target == null || fallback == null || target.Id == fallback.Id) return false;
            try { return _internal.RemoveDesktop(target.ComObj, fallback.ComObj) == 0; }
            catch (Exception ex) { LastError = ex.Message; Logger.Log("RemoveDesktop failed: " + ex.Message); return false; }
        }

        public bool RenameDesktop(DesktopInfo target, string newName)
        {
            if (!EnsureInit() || target == null || target.ComObj == null) return false;
            IntPtr hStr = IntPtr.Zero;
            try
            {
                hStr = Native.StringToHString(newName ?? string.Empty);
                if (hStr == IntPtr.Zero && !string.IsNullOrEmpty(newName)) return false;
                return _internal.SetDesktopName(target.ComObj, hStr) == 0;
            }
            catch (Exception ex) { LastError = ex.Message; Logger.Log("RenameDesktop failed: " + ex.Message); return false; }
            finally { if (hStr != IntPtr.Zero) Native.WindowsDeleteString(hStr); }
        }

        public void Dispose()
        {
            SafeRelease(_pinned); _pinned = null;
            SafeRelease(_views); _views = null;
            SafeRelease(_internal); _internal = null;
            SafeRelease(_vdm); _vdm = null;
            _ready = false;
        }
    }

    static class Logger
    {
        static readonly string LogDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "WinRust", "winrust-taskview");
        static readonly string LogPath = Path.Combine(LogDir, "error.log");

        public static void Log(string msg)
        {
            try
            {
                Directory.CreateDirectory(LogDir);
                File.AppendAllText(LogPath, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss ") + msg + Environment.NewLine);
            }
            catch { }
        }
    }

    #endregion

    #region Lightweight Asset Cache (Shared across opens, tiny footprint)

    sealed class AssetCache : IDisposable
    {
        const int ThumbW = 224;
        const int ThumbH = 126;

        readonly Dictionary<string, Bitmap> _iconsByExe = new Dictionary<string, Bitmap>(StringComparer.OrdinalIgnoreCase);
        readonly Dictionary<string, Bitmap> _wallpapers = new Dictionary<string, Bitmap>(StringComparer.OrdinalIgnoreCase);
        readonly Dictionary<string, Bitmap> _blurredWallpapers = new Dictionary<string, Bitmap>(StringComparer.OrdinalIgnoreCase);
        readonly Dictionary<Guid, Bitmap> _desktopSnaps = new Dictionary<Guid, Bitmap>();
        string _fallbackWallPath;
        DateTime _fallbackWallChecked;

        public void CaptureDesktopSnap(Guid desktopId, Rectangle workRect)
        {
            if (desktopId == Guid.Empty || workRect.Width <= 0 || workRect.Height <= 0) return;
            var snap = new Bitmap(ThumbW, ThumbH, PixelFormat.Format32bppPArgb);
            IntPtr screenDc = Native.GetDC(IntPtr.Zero);
            if (screenDc == IntPtr.Zero) { snap.Dispose(); return; }
            try
            {
                using (var g = Graphics.FromImage(snap))
                {
                    IntPtr dstDc = g.GetHdc();
                    try
                    {
                        Native.SetStretchBltMode(dstDc, Native.HALFTONE);
                        Native.StretchBlt(dstDc, 0, 0, ThumbW, ThumbH,
                            screenDc, workRect.X, workRect.Y, workRect.Width, workRect.Height, Native.SRCCOPY);
                    }
                    finally { g.ReleaseHdc(dstDc); }
                }
            }
            finally { Native.ReleaseDC(IntPtr.Zero, screenDc); }

            Bitmap old;
            if (_desktopSnaps.TryGetValue(desktopId, out old) && old != null) old.Dispose();
            _desktopSnaps[desktopId] = snap;
        }

        string ResolveWallpaperPath(string path)
        {
            if (!string.IsNullOrEmpty(path) && File.Exists(path)) return path;
            if ((DateTime.UtcNow - _fallbackWallChecked).TotalSeconds > 30)
            {
                _fallbackWallChecked = DateTime.UtcNow;
                _fallbackWallPath = null;
                try
                {
                    using (var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Control Panel\Desktop"))
                    {
                        if (key != null) _fallbackWallPath = key.GetValue("WallPaper") as string;
                    }
                }
                catch { }
            }
            return (!string.IsNullOrEmpty(_fallbackWallPath) && File.Exists(_fallbackWallPath)) ? _fallbackWallPath : null;
        }

        public Bitmap GetBlurredWallpaper(string path)
        {
            path = ResolveWallpaperPath(path);
            if (path == null) return null;
            Bitmap cached;
            if (_blurredWallpapers.TryGetValue(path, out cached)) return cached;
            Bitmap thumb = GetWallpaper(path);
            if (thumb == null) return null;

            // Smooth Windows 11-style Gaussian-like blur via cascaded bilinear downscale (cached once per wallpaper)
            using (var s1 = new Bitmap(96, 54, PixelFormat.Format32bppPArgb))
            {
                using (var g1 = Graphics.FromImage(s1))
                {
                    g1.InterpolationMode = InterpolationMode.HighQualityBilinear;
                    g1.DrawImage(thumb, 0, 0, 96, 54);
                }
                var tiny = new Bitmap(48, 27, PixelFormat.Format32bppPArgb);
                using (var g2 = Graphics.FromImage(tiny))
                {
                    g2.InterpolationMode = InterpolationMode.HighQualityBilinear;
                    g2.DrawImage(s1, 0, 0, 48, 27);
                    // Subtle Win11 dark-mode dim so white titles stay crisp on bright wallpapers
                    using (var tint = new SolidBrush(Color.FromArgb(48, 8, 12, 20)))
                        g2.FillRectangle(tint, 0, 0, 48, 27);
                }
                if (_blurredWallpapers.Count >= 8)
                {
                    foreach (var b in _blurredWallpapers.Values) b.Dispose();
                    _blurredWallpapers.Clear();
                }
                _blurredWallpapers[path] = tiny;
                return tiny;
            }
        }

        public Bitmap GetDesktopSnap(Guid desktopId)
        {
            Bitmap bmp;
            return _desktopSnaps.TryGetValue(desktopId, out bmp) ? bmp : null;
        }

        public void PruneDesktopSnaps(List<DesktopInfo> aliveDesktops)
        {
            if (_desktopSnaps.Count == 0) return;
            List<Guid> dead = null;
            foreach (var k in _desktopSnaps.Keys)
            {
                bool found = false;
                for (int i = 0; i < aliveDesktops.Count; i++)
                {
                    if (aliveDesktops[i].Id == k) { found = true; break; }
                }
                if (!found)
                {
                    if (dead == null) dead = new List<Guid>(2);
                    dead.Add(k);
                }
            }
            if (dead != null)
            {
                for (int i = 0; i < dead.Count; i++)
                {
                    _desktopSnaps[dead[i]].Dispose();
                    _desktopSnaps.Remove(dead[i]);
                }
            }
        }

        public Bitmap GetWallpaper(string path)
        {
            path = ResolveWallpaperPath(path);
            if (path == null) return null;

            Bitmap cached;
            if (_wallpapers.TryGetValue(path, out cached)) return cached;
            try
            {
                using (var src = Image.FromFile(path))
                {
                    var thumb = new Bitmap(ThumbW, ThumbH, PixelFormat.Format32bppPArgb);
                    using (var g = Graphics.FromImage(thumb))
                    {
                        g.InterpolationMode = InterpolationMode.Bilinear;
                        double scale = Math.Max((double)ThumbW / src.Width, (double)ThumbH / src.Height);
                        int dw = (int)(src.Width * scale);
                        int dh = (int)(src.Height * scale);
                        g.DrawImage(src, (ThumbW - dw) / 2, (ThumbH - dh) / 2, dw, dh);
                    }
                    if (_wallpapers.Count >= 8)
                    {
                        foreach (var b in _wallpapers.Values) b.Dispose();
                        _wallpapers.Clear();
                    }
                    _wallpapers[path] = thumb;
                    return thumb;
                }
            }
            catch { return null; }
        }

        public Bitmap GetWindowIcon(IntPtr hwnd, string exePath)
        {
            if (!string.IsNullOrEmpty(exePath))
            {
                Bitmap cached;
                if (_iconsByExe.TryGetValue(exePath, out cached)) return cached;
            }

            IntPtr hIcon = IntPtr.Zero;
            bool ownIcon = false;
            IntPtr res;
            Native.SendMessageTimeoutW(hwnd, Native.WM_GETICON, new IntPtr(Native.ICON_BIG), IntPtr.Zero, Native.SMTO_ABORTIFHUNG, 40, out res);
            hIcon = res;
            if (hIcon == IntPtr.Zero)
            {
                Native.SendMessageTimeoutW(hwnd, Native.WM_GETICON, new IntPtr(Native.ICON_SMALL2), IntPtr.Zero, Native.SMTO_ABORTIFHUNG, 40, out res);
                hIcon = res;
            }
            if (hIcon == IntPtr.Zero) hIcon = Native.GetClassLongPtrSafe(hwnd, Native.GCLP_HICON);
            if (hIcon == IntPtr.Zero) hIcon = Native.GetClassLongPtrSafe(hwnd, Native.GCLP_HICONSM);

            if (hIcon == IntPtr.Zero && !string.IsNullOrEmpty(exePath))
            {
                var large = new IntPtr[1];
                if (Native.ExtractIconExW(exePath, 0, large, null, 1) > 0 && large[0] != IntPtr.Zero)
                {
                    hIcon = large[0];
                    ownIcon = true;
                }
            }

            Bitmap bmp = null;
            if (hIcon != IntPtr.Zero)
            {
                try
                {
                    using (var ico = Icon.FromHandle(hIcon))
                    using (var raw = ico.ToBitmap())
                    {
                        bmp = new Bitmap(24, 24, PixelFormat.Format32bppPArgb);
                        using (var g = Graphics.FromImage(bmp))
                        {
                            g.InterpolationMode = InterpolationMode.HighQualityBilinear;
                            g.DrawImage(raw, 0, 0, 24, 24);
                        }
                    }
                }
                catch { }
                finally
                {
                    if (ownIcon) Native.DestroyIcon(hIcon);
                }
            }

            if (bmp != null && !string.IsNullOrEmpty(exePath))
            {
                if (_iconsByExe.Count >= 64)
                {
                    foreach (var b in _iconsByExe.Values) b.Dispose();
                    _iconsByExe.Clear();
                }
                _iconsByExe[exePath] = bmp;
            }
            return bmp;
        }

        public void Dispose()
        {
            foreach (var b in _iconsByExe.Values) b.Dispose();
            _iconsByExe.Clear();
            foreach (var b in _wallpapers.Values) b.Dispose();
            _wallpapers.Clear();
            foreach (var b in _blurredWallpapers.Values) b.Dispose();
            _blurredWallpapers.Clear();
            foreach (var b in _desktopSnaps.Values) b.Dispose();
            _desktopSnaps.Clear();
        }
    }

    #endregion

    #region Resident Daemon Host (Zero WinForms UI when Idle)

    sealed class DaemonHost : NativeWindow, IDisposable
    {
        public const string WindowTitle = "WinRustTaskViewHost";

        readonly AssetCache _cache = new AssetCache();
        VdController _vd;
        TaskViewForm _overlay;

        // Dedicated thread for WH_KEYBOARD_LL so UI/GC/COM work can never trigger LowLevelHooksTimeout (300ms)
        Native.LowLevelKeyboardProc _hookProc;
        Thread _hookThread;
        uint _hookThreadId;
        IntPtr _hostHwnd;
        int _lastRehookTick;
        bool _tabSwallowed;

        public DaemonHost(bool showImmediately)
        {
            CreateHandle(new CreateParams
            {
                Caption = WindowTitle,
                Style = Native.WS_POPUP,
                ExStyle = Native.WS_EX_TOOLWINDOW | Native.WS_EX_NOACTIVATE,
                X = -32000,
                Y = -32000,
                Width = 0,
                Height = 0
            });
            _hostHwnd = Handle;

            // Allow non-elevated rs-launcher commands (--show / --exit) to message an elevated daemon
            Native.ChangeWindowMessageFilterEx(_hostHwnd, Native.WM_TOGGLE_VIEW, Native.MSGFLT_ALLOW, IntPtr.Zero);
            Native.ChangeWindowMessageFilterEx(_hostHwnd, Native.WM_SHOW_VIEW, Native.MSGFLT_ALLOW, IntPtr.Zero);
            Native.ChangeWindowMessageFilterEx(_hostHwnd, Native.WM_EXIT_APP, Native.MSGFLT_ALLOW, IntPtr.Zero);
            Native.ChangeWindowMessageFilterEx(_hostHwnd, Native.WM_REHOOK, Native.MSGFLT_ALLOW, IntPtr.Zero);

            StartHookThread();

            if (showImmediately)
                Native.PostMessageW(_hostHwnd, Native.WM_SHOW_VIEW, IntPtr.Zero, IntPtr.Zero);
            else
                Native.TrimWorkingSet();
        }

        void StartHookThread()
        {
            var ready = new ManualResetEventSlim(false);
            _hookThread = new Thread(() =>
            {
                _hookThreadId = Native.GetCurrentThreadId();
                _hookProc = KeyboardHookCallback;
                IntPtr hMod = Native.GetModuleHandleW(null);
                IntPtr hHook = Native.SetWindowsHookExW(Native.WH_KEYBOARD_LL, _hookProc, hMod, 0);
                if (hHook == IntPtr.Zero)
                    Logger.Log("SetWindowsHookExW failed: " + Marshal.GetLastWin32Error());

                // topbar.exe re-installs its WH_KEYBOARD_LL every 30s (startup.rs:283), climbing back on top.
                // Re-hook on Win key down (instant, before Tab arrives) + 15s backup timer so we stay #1 in LIFO order.
                UIntPtr timerId = Native.SetTimer(IntPtr.Zero, UIntPtr.Zero, 15000, IntPtr.Zero);
                ready.Set();

                Native.MSG msg;
                while (Native.GetMessageW(out msg, IntPtr.Zero, 0, 0) > 0)
                {
                    if ((msg.message == Native.WM_REHOOK || msg.message == Native.WM_TIMER) && !_tabSwallowed)
                    {
                        IntPtr fresh = Native.SetWindowsHookExW(Native.WH_KEYBOARD_LL, _hookProc, hMod, 0);
                        if (fresh != IntPtr.Zero)
                        {
                            if (hHook != IntPtr.Zero) Native.UnhookWindowsHookEx(hHook);
                            hHook = fresh;
                        }
                        continue;
                    }
                    Native.TranslateMessage(ref msg);
                    Native.DispatchMessageW(ref msg);
                }

                if (timerId != UIntPtr.Zero) Native.KillTimer(IntPtr.Zero, timerId);
                if (hHook != IntPtr.Zero) Native.UnhookWindowsHookEx(hHook);
            })
            {
                IsBackground = true,
                Priority = ThreadPriority.Highest,
                Name = "WinTabHook"
            };
            _hookThread.Start();
            ready.Wait(1000);
            ready.Dispose();
        }

        protected override void WndProc(ref Message m)
        {
            switch (m.Msg)
            {
                case Native.WM_TOGGLE_VIEW:
                    if (m.WParam != IntPtr.Zero) Native.MaskWinKey();
                    if (_overlay != null) CloseOverlay();
                    else OpenOverlay();
                    return;
                case Native.WM_SHOW_VIEW:
                    if (_overlay == null) OpenOverlay();
                    return;
                case Native.WM_REHOOK:
                    if (_hookThreadId != 0)
                        Native.PostThreadMessageW(_hookThreadId, Native.WM_REHOOK, IntPtr.Zero, IntPtr.Zero);
                    return;
                case Native.WM_EXIT_APP:
                    CloseOverlay();
                    Application.ExitThread();
                    return;
            }
            base.WndProc(ref m);
        }

        // Zero-allocation hot path on dedicated hook thread: direct memory reads, zero SendInput/disk I/O
        IntPtr KeyboardHookCallback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0 && lParam != IntPtr.Zero)
            {
                int msg = wParam.ToInt32();
                bool down = msg == Native.WM_KEYDOWN || msg == Native.WM_SYSKEYDOWN;
                bool up = msg == Native.WM_KEYUP || msg == Native.WM_SYSKEYUP;
                uint flags = (uint)Marshal.ReadInt32(lParam, 8);

                if ((flags & Native.LLKHF_INJECTED) == 0)
                {
                    uint vk = (uint)Marshal.ReadInt32(lParam, 0);
                    if (vk == Native.VK_LWIN || vk == Native.VK_RWIN)
                    {
                        if (down && _hookThreadId != 0)
                        {
                            // topbar passes Win-down through even when above us; bump our hook to #1 before Tab is pressed.
                            // Tick throttle avoids repeat spam and can never stick if topbar swallows real Win-up.
                            int now = Environment.TickCount;
                            if (unchecked((uint)(now - _lastRehookTick)) > 250)
                            {
                                _lastRehookTick = now;
                                Native.PostThreadMessageW(_hookThreadId, Native.WM_REHOOK, IntPtr.Zero, IntPtr.Zero);
                            }
                        }
                    }
                    else if (vk == Native.VK_TAB)
                    {
                        if (up && _tabSwallowed)
                        {
                            _tabSwallowed = false;
                            return new IntPtr(1);
                        }

                        // Always read live OS key state (never cached bools that stick when topbar swallows real Win-up)
                        bool winHeld = (Native.GetAsyncKeyState(Native.VK_LWIN) & 0x8000) != 0
                                    || (Native.GetAsyncKeyState(Native.VK_RWIN) & 0x8000) != 0;
                        if (down && winHeld)
                        {
                            bool ctrl = (Native.GetAsyncKeyState(Native.VK_CONTROL) & 0x8000) != 0;
                            bool alt = (Native.GetAsyncKeyState(Native.VK_MENU) & 0x8000) != 0;
                            if (!ctrl && !alt)
                            {
                                if (!_tabSwallowed)
                                {
                                    _tabSwallowed = true;
                                    // wParam=1 tells UI thread to MaskWinKey() off-hook (avoids SendInput deadlock in WH_KEYBOARD_LL)
                                    Native.PostMessageW(_hostHwnd, Native.WM_TOGGLE_VIEW, new IntPtr(1), IntPtr.Zero);
                                }
                                return new IntPtr(1);
                            }
                        }
                        else if (down)
                        {
                            _tabSwallowed = false;
                        }
                    }
                }
            }
            return Native.CallNextHookEx(IntPtr.Zero, nCode, wParam, lParam);
        }

        void OpenOverlay()
        {
            if (_overlay != null) return;
            if (_vd == null) _vd = new VdController();
            _overlay = new TaskViewForm(_vd, _cache, CloseOverlay);
            _overlay.OpenOnCursorMonitor();
        }

        void CloseOverlay()
        {
            if (_overlay == null) return;
            var f = _overlay;
            _overlay = null;
            f.CloseAndRelease();
            f.Dispose();
            Native.TrimWorkingSet();
        }

        public void Dispose()
        {
            CloseOverlay();
            if (_hookThreadId != 0)
            {
                Native.PostThreadMessageW(_hookThreadId, Native.WM_QUIT, IntPtr.Zero, IntPtr.Zero);
                if (_hookThread != null && _hookThread.IsAlive) _hookThread.Join(400);
                _hookThreadId = 0;
            }
            if (_vd != null) { _vd.Dispose(); _vd = null; }
            _cache.Dispose();
            DestroyHandle();
        }
    }

    #endregion

    #region On-Demand Overlay Form (Created on Open, Disposed on Close)

    sealed class TaskViewForm : Form
    {
        static readonly HashSet<string> s_ignoredClasses = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "Progman", "WorkerW", "Shell_TrayWnd", "Shell_SecondaryTrayWnd",
            "Windows.UI.Core.CoreWindow", "TopBarWnd", DaemonHost.WindowTitle
        };
        static readonly HashSet<string> s_ignoredProcs = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "topbar", "reshell", "rs-shell", "rs-launcher"
        };

        // Palette
        static readonly Color ColAccent = Color.FromArgb(255, 96, 205, 255);
        static readonly Color ColText = Color.FromArgb(255, 244, 247, 252);
        static readonly Color ColMuted = Color.FromArgb(180, 178, 190, 210);

        // Shared GDI+ resources (created once per open, disposed on close — zero per-paint allocs)
        readonly Font _fontTitle = new Font("Segoe UI Semibold", 15f, FontStyle.Regular, GraphicsUnit.Point);
        readonly Font _fontCard = new Font("Segoe UI Semibold", 9.5f, FontStyle.Regular, GraphicsUnit.Point);
        readonly Font _fontSmall = new Font("Segoe UI", 8.5f, FontStyle.Regular, GraphicsUnit.Point);
        readonly Font _fontPlus = new Font("Segoe UI", 26f, FontStyle.Regular, GraphicsUnit.Point);

        readonly SolidBrush _brText = new SolidBrush(ColText);
        readonly SolidBrush _brMuted = new SolidBrush(ColMuted);
        readonly SolidBrush _brAccent = new SolidBrush(ColAccent);
        readonly SolidBrush _brAccentSoft = new SolidBrush(Color.FromArgb(80, 96, 205, 255));
        readonly SolidBrush _brCard = new SolidBrush(Color.FromArgb(228, 32, 34, 38));
        readonly SolidBrush _brCardHover = new SolidBrush(Color.FromArgb(242, 42, 46, 54));
        readonly SolidBrush _brCardDrag = new SolidBrush(Color.FromArgb(100, 32, 34, 38));
        readonly SolidBrush _brPreviewBg = new SolidBrush(Color.FromArgb(220, 20, 22, 26));
        readonly SolidBrush _brStripBg = new SolidBrush(Color.FromArgb(204, 24, 28, 36));
        readonly SolidBrush _brDeskPadCur = new SolidBrush(Color.FromArgb(46, 255, 255, 255));
        readonly SolidBrush _brDeskPadHover = new SolidBrush(Color.FromArgb(26, 255, 255, 255));
        readonly SolidBrush _brDeskPadDrop = new SolidBrush(Color.FromArgb(95, 38, 112, 168));
        readonly SolidBrush _brDeskFallback = new SolidBrush(Color.FromArgb(210, 20, 26, 38));
        readonly SolidBrush _brDropOverlay = new SolidBrush(Color.FromArgb(165, 18, 76, 122));
        readonly SolidBrush _brNewCard = new SolidBrush(Color.FromArgb(62, 255, 255, 255));
        readonly SolidBrush _brNewHover = new SolidBrush(Color.FromArgb(90, 255, 255, 255));
        readonly SolidBrush _brNewDrop = new SolidBrush(Color.FromArgb(200, 32, 92, 128));
        readonly SolidBrush _brCloseBtn = new SolidBrush(Color.FromArgb(50, 255, 255, 255));
        readonly SolidBrush _brDanger = new SolidBrush(Color.FromArgb(230, 232, 80, 91));
        readonly SolidBrush _brToastBg = new SolidBrush(Color.FromArgb(235, 22, 30, 46));

        readonly Pen _penCardBorder = new Pen(Color.FromArgb(42, 255, 255, 255), 1f);
        readonly Pen _penAccent2 = new Pen(ColAccent, 2.2f);
        readonly Pen _penStripLine = new Pen(Color.FromArgb(48, 255, 255, 255), 1f);
        readonly Pen _penDeskHover = new Pen(Color.FromArgb(180, 255, 255, 255), 1f);
        readonly Pen _penDeskDrop = new Pen(Color.FromArgb(255, 130, 225, 255), 2f);
        readonly Pen _penToast = new Pen(Color.FromArgb(80, 96, 205, 255), 1.2f);
        readonly Pen _penClose = new Pen(Color.White, 1.8f);

        readonly StringFormat _sfCenter = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
        readonly StringFormat _sfCenterH = new StringFormat { Alignment = StringAlignment.Center };
        readonly StringFormat _sfEllipsis = new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap, LineAlignment = StringAlignment.Center };

        readonly VdController _vd;
        readonly AssetCache _cache;
        readonly Action _requestClose;
        readonly StringBuilder _sbClass = new StringBuilder(128);
        readonly StringBuilder _sbPath = new StringBuilder(512);
        readonly StringBuilder _sbTitle = new StringBuilder(256);
        readonly Dictionary<uint, string> _pidPathCache = new Dictionary<uint, string>(32);

        List<DesktopInfo> _desktops = new List<DesktopInfo>(4);
        List<WindowInfo> _allWindows = new List<WindowInfo>(16);
        List<WindowInfo> _visibleWindows = new List<WindowInfo>(16);
        Guid _selectedDesktopId = Guid.Empty;

        Bitmap _backdrop; // 1:1 Format32bppPArgb pre-baked blurred wallpaper for <0.1ms dirty-rect blits
        string _backdropWallPath;
        readonly Dictionary<Guid, Bitmap> _scaledDeskThumbs = new Dictionary<Guid, Bitmap>(4);
        Rectangle _newDesktopRect;
        Rectangle _stripPanelRect;
        DragGhostForm _ghostForm;

        int _selectedWinIdx = -1;
        int _hoverWinIdx = -1;
        int _hoverWinCloseIdx = -1;
        int _hoverDesktopIdx = -1;
        int _hoverDesktopCloseIdx = -1;
        bool _hoverNewDesktop;

        bool _mouseDownOnWin;
        bool _isDragging;
        int _dragStartWinIdx = -1;
        Point _dragStartPt;
        WindowInfo _dragWin;

        TextBox _renameBox;
        DesktopInfo _renamingDesktop;
        string _toastText;
        System.Windows.Forms.Timer _toastTimer;
        System.Windows.Forms.Timer _refreshTimer;
        ContextMenuStrip _winMenu;
        ContextMenuStrip _desktopMenu;
        bool _closed;

        public TaskViewForm(VdController vd, AssetCache cache, Action requestClose)
        {
            _vd = vd;
            _cache = cache;
            _requestClose = requestClose;

            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            TopMost = true;
            DoubleBuffered = true;
            KeyPreview = true;
            BackColor = Color.FromArgb(14, 18, 28);
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);

            _toastTimer = new System.Windows.Forms.Timer { Interval = 2200 };
            _toastTimer.Tick += (s, e) => { _toastTimer.Stop(); _toastText = null; Invalidate(); };

            _refreshTimer = new System.Windows.Forms.Timer { Interval = 1500 };
            _refreshTimer.Tick += (s, e) =>
            {
                if (_closed || _isDragging || _renamingDesktop != null) return;
                for (int i = 0; i < _allWindows.Count; i++)
                {
                    if (!Native.IsWindow(_allWindows[i].Hwnd)) { RefreshState(false); return; }
                }
            };
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= Native.WS_EX_TOOLWINDOW;
                cp.ExStyle &= ~Native.WS_EX_APPWINDOW;
                return cp;
            }
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == Native.WM_DISPLAYCHANGE && !_closed)
            {
                Rectangle work = Native.GetCursorMonitorWorkBounds();
                if (Bounds != work)
                {
                    Bounds = work;
                    Native.SetWindowPos(Handle, Native.HWND_TOPMOST, work.X, work.Y, work.Width, work.Height, Native.SWP_SHOWWINDOW);
                    BakeWallpaperBackdrop(work.Size, true);
                    ComputeLayout();
                    RegisterLiveThumbnails();
                    Invalidate();
                }
            }
            base.WndProc(ref m);
        }

        public void OpenOnCursorMonitor()
        {
            Rectangle work = Native.GetCursorMonitorWorkBounds();

            // Enumerate desktops & windows first
            RefreshState(true);

            // Capture tiny 224x126 desktop snap via StretchBlt (zero 1080p CopyFromScreen allocation!)
            _cache.CaptureDesktopSnap(_selectedDesktopId, work);

            // Bake blurred desktop wallpaper (Windows 11 style — no blurry open windows behind)
            BakeWallpaperBackdrop(work.Size, true);

            Bounds = work;
            ComputeLayout();
            Show();
            Native.SetWindowPos(Handle, Native.HWND_TOPMOST, work.X, work.Y, work.Width, work.Height, Native.SWP_SHOWWINDOW);
            Native.ForceForeground(Handle);
            Focus();

            _vd.SetWindowPinned(Handle, true);
            RegisterLiveThumbnails();
            _refreshTimer.Start();
            Invalidate();
        }

        public void CloseAndRelease()
        {
            if (_closed) return;
            _closed = true;
            CommitRename(false);
            _refreshTimer.Stop();
            _toastTimer.Stop();
            HideDragGhost();
            if (_winMenu != null) _winMenu.Close();
            if (_desktopMenu != null) _desktopMenu.Close();
            UnregisterAllThumbnails();
            Hide();
            VdController.ReleaseDesktops(_desktops);
            _allWindows.Clear();
            _visibleWindows.Clear();
        }

        void BakeWallpaperBackdrop(Size size, bool force)
        {
            if (size.Width <= 0 || size.Height <= 0) return;
            var sel = FindDesktop(_selectedDesktopId);
            string wallPath = sel != null ? (sel.WallpaperPath ?? string.Empty) : string.Empty;
            if (!force && _backdrop != null && _backdrop.Size == size && string.Equals(_backdropWallPath, wallPath, StringComparison.OrdinalIgnoreCase))
                return;

            _backdropWallPath = wallPath;
            if (_backdrop != null) { _backdrop.Dispose(); _backdrop = null; }
            Bitmap blurred = _cache.GetBlurredWallpaper(wallPath);
            if (blurred == null) return;

            _backdrop = new Bitmap(size.Width, size.Height, PixelFormat.Format32bppPArgb);
            using (var g = Graphics.FromImage(_backdrop))
            {
                g.CompositingMode = CompositingMode.SourceCopy;
                g.InterpolationMode = InterpolationMode.HighQualityBilinear;
                g.DrawImage(blurred, 0, 0, size.Width, size.Height);
            }
        }

        void ClearScaledDeskThumbs()
        {
            foreach (var b in _scaledDeskThumbs.Values) if (b != null) b.Dispose();
            _scaledDeskThumbs.Clear();
        }

        Bitmap GetScaledDesktopThumb(DesktopInfo d)
        {
            Bitmap cached;
            if (_scaledDeskThumbs.TryGetValue(d.Id, out cached)) return cached;
            Bitmap src = _cache.GetDesktopSnap(d.Id) ?? _cache.GetWallpaper(d.WallpaperPath);
            if (src == null || d.Bounds.Width <= 0 || d.Bounds.Height <= 0) return null;

            // Pre-clip and pre-scale once per layout to exact card size in Format32bppPArgb (0ms draw on hover)
            var bmp = new Bitmap(d.Bounds.Width, d.Bounds.Height, PixelFormat.Format32bppPArgb);
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.InterpolationMode = InterpolationMode.Bilinear;
                using (var path = RoundRect(new Rectangle(0, 0, d.Bounds.Width, d.Bounds.Height), 8))
                {
                    g.SetClip(path);
                    g.DrawImage(src, 0, 0, d.Bounds.Width, d.Bounds.Height);
                }
            }
            _scaledDeskThumbs[d.Id] = bmp;
            return bmp;
        }

        void RefreshState(bool resetSelectedToCurrent)
        {
            UnregisterAllThumbnails();
            VdController.ReleaseDesktops(_desktops);

            _desktops = _vd.GetDesktops();
            if (_desktops.Count == 0)
                _desktops.Add(new DesktopInfo { Id = Guid.Empty, Index = 0, Name = "Área de trabalho 1", IsCurrent = true });

            _cache.PruneDesktopSnaps(_desktops);

            DesktopInfo current = _desktops[0];
            bool selectedExists = false;
            for (int i = 0; i < _desktops.Count; i++)
            {
                if (_desktops[i].IsCurrent) current = _desktops[i];
                if (_desktops[i].Id == _selectedDesktopId) selectedExists = true;
            }
            if (resetSelectedToCurrent || !selectedExists)
                _selectedDesktopId = current.Id;

            _allWindows = EnumerateTaskWindows();

            for (int i = 0; i < _allWindows.Count; i++)
            {
                var w = _allWindows[i];
                if (w.IsPinned)
                {
                    for (int j = 0; j < _desktops.Count; j++) _desktops[j].Windows.Add(w);
                }
                else
                {
                    DesktopInfo match = current;
                    for (int j = 0; j < _desktops.Count; j++)
                    {
                        if (_desktops[j].Id == w.DesktopId) { match = _desktops[j]; break; }
                    }
                    match.Windows.Add(w);
                }
            }

            DesktopInfo selDesk = current;
            for (int i = 0; i < _desktops.Count; i++)
            {
                if (_desktops[i].Id == _selectedDesktopId) { selDesk = _desktops[i]; break; }
            }
            _visibleWindows.Clear();
            _visibleWindows.AddRange(selDesk.Windows);
            if (_selectedWinIdx >= _visibleWindows.Count) _selectedWinIdx = _visibleWindows.Count - 1;

            if (Visible)
            {
                BakeWallpaperBackdrop(ClientSize, false);
                ComputeLayout();
                RegisterLiveThumbnails();
                Invalidate();
            }
        }

        List<WindowInfo> EnumerateTaskWindows()
        {
            var result = new List<WindowInfo>(16);
            uint myPid = Native.GetCurrentProcessId();
            _pidPathCache.Clear();

            Native.EnumWindows((hwnd, lParam) =>
            {
                if (hwnd == Handle || !Native.IsWindowVisible(hwnd)) return true;

                int titleLen = Native.GetWindowTextLengthW(hwnd);
                if (titleLen <= 0) return true;

                int exStyle = Native.GetWindowLongW(hwnd, Native.GWL_EXSTYLE);
                bool isApp = (exStyle & Native.WS_EX_APPWINDOW) != 0;
                if (((exStyle & Native.WS_EX_TOOLWINDOW) != 0) && !isApp) return true;
                if (Native.GetWindow(hwnd, Native.GW_OWNER) != IntPtr.Zero && !isApp) return true;

                _sbClass.Clear();
                Native.GetClassNameW(hwnd, _sbClass, _sbClass.Capacity);
                if (s_ignoredClasses.Contains(_sbClass.ToString())) return true;

                int cloaked = 0;
                Native.DwmGetWindowAttribute(hwnd, Native.DWMWA_CLOAKED, out cloaked, 4);
                if ((cloaked & (Native.DWM_CLOAKED_APP | Native.DWM_CLOAKED_INHERITED)) != 0) return true;
                bool cloakedShell = (cloaked & Native.DWM_CLOAKED_SHELL) != 0;

                bool minimized = Native.IsIconic(hwnd);
                if (!minimized)
                {
                    Native.RECT rect;
                    if (Native.DwmGetWindowAttribute(hwnd, Native.DWMWA_EXTENDED_FRAME_BOUNDS, out rect, 16) != 0)
                    {
                        if (!Native.GetWindowRect(hwnd, out rect)) return true;
                    }
                    if (rect.Width < 50 || rect.Height < 40) return true;
                }

                uint pid;
                Native.GetWindowThreadProcessId(hwnd, out pid);
                if (pid == myPid) return true;

                string exePath;
                if (!_pidPathCache.TryGetValue(pid, out exePath))
                {
                    exePath = Native.QueryProcessPath(pid, _sbPath);
                    _pidPathCache[pid] = exePath;
                }
                string procName = string.IsNullOrEmpty(exePath) ? string.Empty : Path.GetFileNameWithoutExtension(exePath);
                if (procName.Length > 0 && s_ignoredProcs.Contains(procName)) return true;

                if (_sbTitle.Capacity < titleLen + 2) _sbTitle.Capacity = titleLen + 16;
                _sbTitle.Clear();
                Native.GetWindowTextW(hwnd, _sbTitle, _sbTitle.Capacity);
                string title = _sbTitle.ToString().Trim();
                if (title.Length == 0) return true;

                result.Add(new WindowInfo
                {
                    Hwnd = hwnd,
                    Title = title,
                    ProcessName = procName,
                    Pid = pid,
                    DesktopId = _vd.GetWindowDesktopId(hwnd),
                    IsPinned = _vd.IsWindowPinned(hwnd),
                    IsMinimized = minimized,
                    IsCloakedShell = cloakedShell,
                    IconBitmap = _cache.GetWindowIcon(hwnd, exePath)
                });
                return true;
            }, IntPtr.Zero);

            return result;
        }

        void ComputeLayout()
        {
            Rectangle fallback = Native.GetCursorMonitorWorkBounds();
            int W = ClientSize.Width > 10 ? ClientSize.Width : fallback.Width;
            int H = ClientSize.Height > 10 ? ClientSize.Height : fallback.Height;

            int padX = Math.Max(40, W / 24);
            int stripMargin = 10;
            int stripH = Math.Max(148, Math.Min(164, H / 6));
            _stripPanelRect = new Rectangle(stripMargin, H - stripH - stripMargin, W - stripMargin * 2, stripH);
            ClearScaledDeskThumbs();

            int areaTop = 28;
            int areaBottom = _stripPanelRect.Top - 24;
            int areaW = W - padX * 2;
            int areaH = Math.Max(140, areaBottom - areaTop);

            int n = _visibleWindows.Count;
            if (n > 0)
            {
                int gap = 18;
                int cols = n == 1 ? 1 : (n <= 4 ? 2 : (n <= 6 ? 3 : (n <= 12 ? 4 : 5)));
                int rows = (n + cols - 1) / cols;
                int maxCardW = n == 1 ? Math.Min(760, areaW * 2 / 3) : Math.Min(460, (areaW - gap * (cols - 1)) / cols);
                int maxCardH = Math.Min(360, (areaH - gap * (rows - 1)) / rows);

                int cardW = maxCardW;
                int cardH = (int)(cardW * 0.64);
                if (cardH > maxCardH)
                {
                    cardH = maxCardH;
                    cardW = Math.Min(maxCardW, (int)(cardH / 0.64));
                }
                cardW = Math.Max(180, cardW);
                cardH = Math.Max(120, cardH);

                int totalGridH = rows * cardH + (rows - 1) * gap;
                int startY = areaTop + Math.Max(0, (areaH - totalGridH) / 2);

                for (int i = 0; i < n; i++)
                {
                    int r = i / cols;
                    int c = i % cols;
                    int itemsInRow = (r == rows - 1) ? (n - r * cols) : cols;
                    int rowW = itemsInRow * cardW + (itemsInRow - 1) * gap;
                    int startX = padX + Math.Max(0, (areaW - rowW) / 2);

                    int x = startX + c * (cardW + gap);
                    int y = startY + r * (cardH + gap);

                    var w = _visibleWindows[i];
                    w.CardBounds = new Rectangle(x, y, cardW, cardH);
                    w.PreviewBounds = new Rectangle(x + 2, y + 30, cardW - 4, Math.Max(40, cardH - 32));
                    w.CloseRect = new Rectangle(x + cardW - 26, y + 4, 22, 22);
                }
            }

            int dCount = _desktops.Count;
            int totalSlots = dCount + 1;
            int dGap = 18;
            int availW = _stripPanelRect.Width - 48;
            int dCardW = Math.Min(184, Math.Max(120, (availW - dGap * (totalSlots - 1)) / Math.Max(1, totalSlots)));
            int dCardH = Math.Min(stripH - 46, Math.Max(74, (int)(dCardW * 0.56)));
            int stripTotalW = totalSlots * dCardW + (totalSlots - 1) * dGap;
            int dx0 = _stripPanelRect.X + (_stripPanelRect.Width - stripTotalW) / 2;
            int dy = _stripPanelRect.Top + (_stripPanelRect.Height - dCardH - 22) / 2 + 16;

            for (int i = 0; i < dCount; i++)
            {
                var d = _desktops[i];
                int dx = dx0 + i * (dCardW + dGap);
                d.Bounds = new Rectangle(dx, dy, dCardW, dCardH);
                d.LabelRect = new Rectangle(dx, dy - 22, dCardW - 22, 18);
                d.CloseRect = new Rectangle(dx + dCardW - 20, dy - 22, 18, 18);
            }
            _newDesktopRect = new Rectangle(dx0 + dCount * (dCardW + dGap), dy, dCardW, dCardH);
        }

        void RegisterLiveThumbnails()
        {
            if (_closed || !IsHandleCreated) return;
            for (int i = 0; i < _visibleWindows.Count; i++)
            {
                var w = _visibleWindows[i];
                if (w.ThumbHandle != IntPtr.Zero)
                {
                    Native.DwmUnregisterThumbnail(w.ThumbHandle);
                    w.ThumbHandle = IntPtr.Zero;
                }
                if (w.IsMinimized || w.IsCloakedShell || w.PreviewBounds.Width < 20 || w.PreviewBounds.Height < 20) continue;

                IntPtr thumb;
                if (Native.DwmRegisterThumbnail(Handle, w.Hwnd, out thumb) == 0 && thumb != IntPtr.Zero)
                {
                    w.ThumbHandle = thumb;
                    UpdateThumbnailRect(w);
                }
            }
        }

        void UpdateThumbnailRect(WindowInfo w)
        {
            if (w.ThumbHandle == IntPtr.Zero) return;
            Native.PSIZE src;
            if (Native.DwmQueryThumbnailSourceSize(w.ThumbHandle, out src) != 0 || src.x <= 0 || src.y <= 0) return;

            Rectangle slot = w.PreviewBounds;
            double scale = Math.Min((double)slot.Width / src.x, (double)slot.Height / src.y);
            int dw = Math.Max(1, (int)(src.x * scale));
            int dh = Math.Max(1, (int)(src.y * scale));
            int dx = slot.X + (slot.Width - dw) / 2;
            int dy = slot.Y + (slot.Height - dh) / 2;

            var props = new Native.DWM_THUMBNAIL_PROPERTIES
            {
                dwFlags = Native.DWM_TNP_RECTDESTINATION | Native.DWM_TNP_VISIBLE | Native.DWM_TNP_OPACITY | Native.DWM_TNP_SOURCECLIENTAREAONLY,
                rcDestination = new Native.RECT { Left = dx, Top = dy, Right = dx + dw, Bottom = dy + dh },
                opacity = (byte)(_isDragging && _dragWin == w ? 90 : 255),
                fVisible = true,
                fSourceClientAreaOnly = false
            };
            Native.DwmUpdateThumbnailProperties(w.ThumbHandle, ref props);
        }

        void UnregisterAllThumbnails()
        {
            for (int i = 0; i < _allWindows.Count; i++)
            {
                if (_allWindows[i].ThumbHandle != IntPtr.Zero)
                {
                    Native.DwmUnregisterThumbnail(_allWindows[i].ThumbHandle);
                    _allWindows[i].ThumbHandle = IntPtr.Zero;
                }
            }
        }

        void ShowToast(string msg)
        {
            _toastText = msg;
            _toastTimer.Stop();
            _toastTimer.Start();
            Invalidate();
        }

        DesktopInfo FindDesktop(Guid id)
        {
            for (int i = 0; i < _desktops.Count; i++)
                if (_desktops[i].Id == id) return _desktops[i];
            return null;
        }

        void DeferAction(int ms, Action action)
        {
            var t = new System.Windows.Forms.Timer { Interval = ms };
            t.Tick += (s, e) => { t.Stop(); t.Dispose(); if (!_closed) action(); };
            t.Start();
        }

        #region Actions

        void ActivateWindow(WindowInfo w)
        {
            if (w == null) return;
            IntPtr hwnd = w.Hwnd;
            bool needSwitch = false;
            DesktopInfo targetDesk = null;
            if (!w.IsPinned)
            {
                targetDesk = FindDesktop(w.DesktopId);
                needSwitch = targetDesk != null && !targetDesk.IsCurrent;
            }
            if (needSwitch)
            {
                _vd.SwitchDesktop(targetDesk);
                _requestClose();
                Thread.Sleep(50);
                Native.ForceForeground(hwnd);
            }
            else
            {
                _requestClose();
                Native.ForceForeground(hwnd);
            }
        }

        void CloseWindow(WindowInfo w)
        {
            if (w == null) return;
            if (w.ThumbHandle != IntPtr.Zero)
            {
                Native.DwmUnregisterThumbnail(w.ThumbHandle);
                w.ThumbHandle = IntPtr.Zero;
            }
            Native.PostMessageW(w.Hwnd, Native.WM_CLOSE, IntPtr.Zero, IntPtr.Zero);
            ShowToast("Fechando " + ShortText(w.Title, 36));
            DeferAction(220, () => RefreshState(false));
        }

        void SwitchToDesktop(DesktopInfo d, bool closeIfAlreadyCurrent)
        {
            if (d == null) return;
            if (d.IsCurrent && closeIfAlreadyCurrent)
            {
                _requestClose();
                return;
            }
            if (!d.IsCurrent)
            {
                if (_vd.SwitchDesktop(d))
                {
                    _selectedDesktopId = d.Id;
                    DeferAction(100, () =>
                    {
                        Native.SetWindowPos(Handle, Native.HWND_TOPMOST, Bounds.X, Bounds.Y, Bounds.Width, Bounds.Height, Native.SWP_SHOWWINDOW);
                        RefreshState(true);
                    });
                }
                else ShowToast("Falha ao trocar área: " + _vd.LastError);
            }
        }

        void CreateNewDesktop()
        {
            var created = _vd.CreateDesktop();
            if (created == null)
            {
                ShowToast("Não foi possível criar área: " + _vd.LastError);
                return;
            }
            string name = created.DisplayName;
            if (created.ComObj != null && Marshal.IsComObject(created.ComObj))
                try { Marshal.ReleaseComObject(created.ComObj); } catch { }
            ShowToast("Criada: " + name);
            RefreshState(false);
        }

        void RemoveDesktop(DesktopInfo d)
        {
            if (d == null || _desktops.Count <= 1) return;
            DesktopInfo fallback = null;
            int prefIdx = Math.Max(0, d.Index - 1);
            for (int i = 0; i < _desktops.Count; i++)
            {
                if (_desktops[i].Id == d.Id) continue;
                if (fallback == null || _desktops[i].Index == prefIdx) fallback = _desktops[i];
            }
            if (fallback == null) return;
            if (_vd.RemoveDesktop(d, fallback))
            {
                ShowToast("Área removida");
                DeferAction(90, () => RefreshState(true));
            }
            else ShowToast("Falha ao remover área: " + _vd.LastError);
        }

        void MoveWindowToDesktop(WindowInfo w, DesktopInfo target)
        {
            if (w == null || target == null) return;
            if (_vd.MoveWindowToDesktop(w.Hwnd, target))
            {
                ShowToast(ShortText(w.Title, 26) + " → " + target.DisplayName);
                RefreshState(false);
            }
            else ShowToast("Não foi possível mover: " + _vd.LastError);
        }

        void MoveWindowToNewDesktop(WindowInfo w)
        {
            if (w == null) return;
            var created = _vd.CreateDesktop();
            if (created == null)
            {
                ShowToast("Não foi possível criar área: " + _vd.LastError);
                return;
            }
            try
            {
                if (_vd.MoveWindowToDesktop(w.Hwnd, created))
                    ShowToast(ShortText(w.Title, 24) + " → " + created.DisplayName);
            }
            finally
            {
                if (created.ComObj != null && Marshal.IsComObject(created.ComObj))
                    try { Marshal.ReleaseComObject(created.ComObj); } catch { }
            }
            RefreshState(false);
        }

        void StartRename(DesktopInfo d)
        {
            if (d == null) return;
            CommitRename(false);
            _renamingDesktop = d;
            _renameBox = new TextBox
            {
                Text = d.DisplayName,
                Bounds = new Rectangle(d.Bounds.X, d.Bounds.Y - 26, d.Bounds.Width, 22),
                BackColor = Color.FromArgb(24, 30, 44),
                ForeColor = ColText,
                BorderStyle = BorderStyle.FixedSingle,
                Font = _fontSmall
            };
            _renameBox.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; CommitRename(true); }
                else if (e.KeyCode == Keys.Escape) { e.SuppressKeyPress = true; CommitRename(false); }
            };
            _renameBox.LostFocus += (s, e) => CommitRename(true);
            Controls.Add(_renameBox);
            _renameBox.Focus();
            _renameBox.SelectAll();
        }

        void CommitRename(bool save)
        {
            if (_renameBox == null) return;
            var box = _renameBox;
            var desk = _renamingDesktop;
            _renameBox = null;
            _renamingDesktop = null;
            string txt = box.Text.Trim();
            Controls.Remove(box);
            box.Dispose();
            if (save && desk != null && _vd.RenameDesktop(desk, txt))
            {
                desk.Name = txt;
                ShowToast("Renomeada para " + desk.DisplayName);
            }
            if (!_closed) { Focus(); Invalidate(); }
        }

        #endregion

        #region Rendering

        protected override void OnPaintBackground(PaintEventArgs e) { }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            Rectangle clip = e.ClipRectangle;
            if (clip.Width <= 0 || clip.Height <= 0) clip = ClientRectangle;

            g.CompositingQuality = CompositingQuality.HighSpeed;

            // Fast 1:1 native-format blit of ONLY the dirty rectangle (<0.1ms)
            if (_backdrop != null)
            {
                g.CompositingMode = CompositingMode.SourceCopy;
                g.InterpolationMode = InterpolationMode.NearestNeighbor;
                g.DrawImage(_backdrop, clip, clip, GraphicsUnit.Pixel);
                g.CompositingMode = CompositingMode.SourceOver;
            }
            else
            {
                using (var br = new SolidBrush(BackColor)) g.FillRectangle(br, clip);
            }

            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            if (_visibleWindows.Count == 0)
            {
                var r = new Rectangle(0, 40, ClientSize.Width, _stripPanelRect.Top - 50);
                if (clip.IntersectsWith(r))
                    g.DrawString("Nenhuma janela aberta nesta área de trabalho", _fontTitle, _brMuted, r, _sfCenter);
            }
            else
            {
                for (int i = 0; i < _visibleWindows.Count; i++)
                {
                    if (clip.IntersectsWith(Rectangle.Inflate(_visibleWindows[i].CardBounds, 4, 4)))
                        DrawWindowCard(g, _visibleWindows[i], i);
                }
            }

            if (clip.IntersectsWith(Rectangle.Inflate(_stripPanelRect, 2, 2)))
                DrawDesktopStrip(g, clip);

            if (!string.IsNullOrEmpty(_toastText))
                DrawToast(g, _toastText);
        }

        void DrawWindowCard(Graphics g, WindowInfo w, int idx)
        {
            bool hovered = idx == _hoverWinIdx;
            bool selected = idx == _selectedWinIdx;
            bool dragged = _isDragging && _dragWin == w;

            Rectangle card = w.CardBounds;
            using (var path = RoundRect(card, 8))
            {
                g.FillPath(dragged ? _brCardDrag : (hovered ? _brCardHover : _brCard), path);
                g.DrawPath((hovered || selected) ? _penAccent2 : _penCardBorder, path);
            }

            int iconX = card.X + 9;
            int iconY = card.Y + 6;
            if (w.IconBitmap != null) g.DrawImage(w.IconBitmap, iconX, iconY, 16, 16);
            else g.FillEllipse(_brAccentSoft, iconX, iconY, 16, 16);

            string label = w.IsPinned ? ("📌 " + w.Title) : w.Title;
            var titleRect = new Rectangle(iconX + 22, card.Y + 4, card.Width - 60, 22);
            g.DrawString(label, _fontSmall, dragged ? _brMuted : _brText, titleRect, _sfEllipsis);

            if (hovered || selected)
            {
                using (var path = RoundRect(w.CloseRect, 5))
                    g.FillPath(idx == _hoverWinCloseIdx ? _brDanger : _brCloseBtn, path);
                DrawCloseGlyph(g, w.CloseRect, 5);
            }

            Rectangle prev = w.PreviewBounds;
            using (var path = RoundRect(prev, 6))
                g.FillPath(_brPreviewBg, path);

            if (w.ThumbHandle == IntPtr.Zero)
            {
                int sz = Math.Min(42, Math.Min(prev.Width, prev.Height) / 3);
                int cx = prev.X + (prev.Width - sz) / 2;
                int cy = prev.Y + (prev.Height - sz) / 2 - 8;
                if (w.IconBitmap != null) g.DrawImage(w.IconBitmap, cx, cy, sz, sz);
                string status = w.IsMinimized ? "Minimizada" : w.ProcessName;
                g.DrawString(status, _fontSmall, _brMuted, new RectangleF(prev.X + 4, cy + sz + 6, prev.Width - 8, 20), _sfCenterH);
            }
        }

        void DrawDesktopStrip(Graphics g, Rectangle clip)
        {
            // Floating Win11-style rounded dark-glass strip bar
            using (var stripPath = RoundRect(_stripPanelRect, 8))
            {
                var prevClip = g.Clip;
                g.SetClip(clip, CombineMode.Intersect);
                g.FillPath(_brStripBg, stripPath);
                g.DrawPath(_penStripLine, stripPath);
                g.Clip = prevClip;
            }

            for (int i = 0; i < _desktops.Count; i++)
            {
                var d = _desktops[i];
                var pad = new Rectangle(d.Bounds.X - 6, d.Bounds.Y - 28, d.Bounds.Width + 12, d.Bounds.Height + 38);
                if (!clip.IntersectsWith(Rectangle.Inflate(pad, 3, 3))) continue;

                bool hover = i == _hoverDesktopIdx;
                bool dropTarget = _isDragging && hover;

                if (d.IsCurrent || hover || dropTarget)
                {
                    using (var padPath = RoundRect(pad, 10))
                        g.FillPath(dropTarget ? _brDeskPadDrop : (d.IsCurrent ? _brDeskPadCur : _brDeskPadHover), padPath);
                }

                if (_renamingDesktop != d)
                    g.DrawString(d.DisplayName, _fontSmall, (d.IsCurrent || hover || dropTarget) ? _brText : _brMuted, d.LabelRect, _sfEllipsis);

                if (_desktops.Count > 1 && (hover || d.IsCurrent))
                {
                    using (var path = RoundRect(d.CloseRect, 5))
                        g.FillPath(i == _hoverDesktopCloseIdx ? _brDanger : _brCloseBtn, path);
                    DrawCloseGlyph(g, d.CloseRect, 4);
                }

                Bitmap thumb = GetScaledDesktopThumb(d);
                if (thumb != null)
                {
                    g.DrawImageUnscaled(thumb, d.Bounds.X, d.Bounds.Y);
                }
                else
                {
                    using (var path = RoundRect(d.Bounds, 8)) g.FillPath(_brDeskFallback, path);
                }

                using (var path = RoundRect(d.Bounds, 8))
                {
                    if (dropTarget)
                    {
                        g.FillPath(_brDropOverlay, path);
                        g.DrawString("Soltar para mover", _fontSmall, _brText, d.Bounds, _sfCenter);
                    }
                    g.DrawPath(dropTarget ? _penDeskDrop : (d.IsCurrent ? _penAccent2 : (hover ? _penDeskHover : _penCardBorder)), path);
                }

                if (d.IsCurrent)
                {
                    int pw = Math.Min(36, d.Bounds.Width / 4);
                    var pill = new Rectangle(d.Bounds.X + (d.Bounds.Width - pw) / 2, d.Bounds.Bottom + 5, pw, 3);
                    using (var pPath = RoundRect(pill, 1))
                        g.FillPath(_brAccent, pPath);
                }
            }

            var newSlotBounds = new Rectangle(_newDesktopRect.X - 4, _newDesktopRect.Y - 26, _newDesktopRect.Width + 8, _newDesktopRect.Height + 30);
            if (clip.IntersectsWith(newSlotBounds))
            {
                bool dropNew = _isDragging && _hoverNewDesktop;
                g.DrawString("Nova área de trabalho", _fontSmall, (_hoverNewDesktop || dropNew) ? _brText : _brMuted,
                    new Rectangle(_newDesktopRect.X, _newDesktopRect.Y - 24, _newDesktopRect.Width, 20), _sfEllipsis);

                using (var path = RoundRect(_newDesktopRect, 8))
                {
                    g.FillPath(dropNew ? _brNewDrop : (_hoverNewDesktop ? _brNewHover : _brNewCard), path);
                    g.DrawPath(dropNew ? _penDeskDrop : (_hoverNewDesktop ? _penAccent2 : _penCardBorder), path);
                }

                if (dropNew) g.DrawString("+ Criar e mover aqui", _fontSmall, _brAccent, _newDesktopRect, _sfCenter);
                else g.DrawString("+", _fontPlus, _hoverNewDesktop ? _brAccent : _brText, _newDesktopRect, _sfCenter);
            }
        }

        void DrawToast(Graphics g, string text)
        {
            SizeF sz = g.MeasureString(text, _fontCard);
            int tw = (int)sz.Width + 32;
            int th = 36;
            var r = new Rectangle((ClientSize.Width - tw) / 2, _stripPanelRect.Top - th - 16, tw, th);
            using (var path = RoundRect(r, 10))
            {
                g.FillPath(_brToastBg, path);
                g.DrawPath(_penToast, path);
            }
            g.DrawString(text, _fontCard, _brText, r, _sfCenter);
        }

        void DrawCloseGlyph(Graphics g, Rectangle r, int pad)
        {
            g.DrawLine(_penClose, r.Left + pad, r.Top + pad, r.Right - pad, r.Bottom - pad);
            g.DrawLine(_penClose, r.Right - pad, r.Top + pad, r.Left + pad, r.Bottom - pad);
        }

        static GraphicsPath RoundRect(Rectangle r, int radius)
        {
            int d = radius * 2;
            var p = new GraphicsPath();
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        static string ShortText(string s, int max)
        {
            return (string.IsNullOrEmpty(s) || s.Length <= max) ? (s ?? string.Empty) : (s.Substring(0, max - 1) + "…");
        }

        void ShowDragGhost(WindowInfo w, Point clientPt)
        {
            HideDragGhost();
            _ghostForm = new DragGhostForm(w);
            _ghostForm.MoveTo(PointToScreen(clientPt));
            _ghostForm.Show();
            _ghostForm.AttachLiveThumbnail();
        }

        void HideDragGhost()
        {
            if (_ghostForm != null)
            {
                _ghostForm.Dispose();
                _ghostForm = null;
            }
        }

        #endregion

        #region Mouse & Keyboard Input

        void InvalidateWindowCard(int idx)
        {
            if (idx >= 0 && idx < _visibleWindows.Count)
                Invalidate(Rectangle.Inflate(_visibleWindows[idx].CardBounds, 4, 4));
        }

        void InvalidateDesktopCard(int idx)
        {
            if (idx >= 0 && idx < _desktops.Count)
            {
                var b = _desktops[idx].Bounds;
                Invalidate(new Rectangle(b.X - 8, b.Y - 30, b.Width + 16, b.Height + 42));
            }
        }

        void InvalidateNewDesktopCard()
        {
            Invalidate(new Rectangle(_newDesktopRect.X - 4, _newDesktopRect.Y - 26, _newDesktopRect.Width + 8, _newDesktopRect.Height + 30));
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            Point pt = e.Location;

            if (_mouseDownOnWin && !_isDragging && (Math.Abs(pt.X - _dragStartPt.X) > 7 || Math.Abs(pt.Y - _dragStartPt.Y) > 7))
            {
                _isDragging = true;
                _dragWin = (_dragStartWinIdx >= 0 && _dragStartWinIdx < _visibleWindows.Count) ? _visibleWindows[_dragStartWinIdx] : null;
                if (_dragWin != null)
                {
                    UpdateThumbnailRect(_dragWin);
                    ShowDragGhost(_dragWin, pt);
                    InvalidateWindowCard(_dragStartWinIdx);
                }
            }

            if (_isDragging && _ghostForm != null)
                _ghostForm.MoveTo(PointToScreen(pt));

            int prevHw = _hoverWinIdx, prevHwc = _hoverWinCloseIdx;
            int prevHd = _hoverDesktopIdx, prevHdc = _hoverDesktopCloseIdx;
            bool prevNew = _hoverNewDesktop;

            _hoverWinIdx = -1;
            _hoverWinCloseIdx = -1;
            _hoverDesktopIdx = -1;
            _hoverDesktopCloseIdx = -1;
            _hoverNewDesktop = _newDesktopRect.Contains(pt);

            for (int i = 0; i < _desktops.Count; i++)
            {
                if (_desktops.Count > 1 && _desktops[i].CloseRect.Contains(pt))
                {
                    _hoverDesktopIdx = i;
                    _hoverDesktopCloseIdx = i;
                    break;
                }
                if (_desktops[i].Bounds.Contains(pt) || _desktops[i].LabelRect.Contains(pt))
                {
                    _hoverDesktopIdx = i;
                    break;
                }
            }

            if (!_isDragging && _hoverDesktopIdx < 0 && !_hoverNewDesktop)
            {
                for (int i = 0; i < _visibleWindows.Count; i++)
                {
                    if (_visibleWindows[i].CloseRect.Contains(pt))
                    {
                        _hoverWinIdx = i;
                        _hoverWinCloseIdx = i;
                        break;
                    }
                    if (_visibleWindows[i].CardBounds.Contains(pt))
                    {
                        _hoverWinIdx = i;
                        break;
                    }
                }
            }

            Cursor want = (_hoverWinIdx >= 0 || _hoverDesktopIdx >= 0 || _hoverNewDesktop || _isDragging) ? Cursors.Hand : Cursors.Default;
            if (Cursor != want) Cursor = want;

            // Partial dirty-rect invalidation: repaint ONLY cards that actually changed state
            if (prevHw != _hoverWinIdx || prevHwc != _hoverWinCloseIdx)
            {
                InvalidateWindowCard(prevHw);
                if (_hoverWinIdx != prevHw) InvalidateWindowCard(_hoverWinIdx);
            }
            if (prevHd != _hoverDesktopIdx || prevHdc != _hoverDesktopCloseIdx)
            {
                InvalidateDesktopCard(prevHd);
                if (_hoverDesktopIdx != prevHd) InvalidateDesktopCard(_hoverDesktopIdx);
            }
            if (prevNew != _hoverNewDesktop)
                InvalidateNewDesktopCard();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            Point pt = e.Location;

            if (e.Button == MouseButtons.Middle)
            {
                for (int i = 0; i < _visibleWindows.Count; i++)
                    if (_visibleWindows[i].CardBounds.Contains(pt)) { CloseWindow(_visibleWindows[i]); return; }
                return;
            }

            if (e.Button == MouseButtons.Right)
            {
                for (int i = 0; i < _visibleWindows.Count; i++)
                    if (_visibleWindows[i].CardBounds.Contains(pt)) { ShowWindowContextMenu(_visibleWindows[i], pt); return; }
                for (int i = 0; i < _desktops.Count; i++)
                    if (_desktops[i].Bounds.Contains(pt) || _desktops[i].LabelRect.Contains(pt)) { ShowDesktopContextMenu(_desktops[i], pt); return; }
                return;
            }

            if (e.Button == MouseButtons.Left)
            {
                if (_hoverWinCloseIdx >= 0 && _hoverWinCloseIdx < _visibleWindows.Count) { CloseWindow(_visibleWindows[_hoverWinCloseIdx]); return; }
                if (_hoverDesktopCloseIdx >= 0 && _hoverDesktopCloseIdx < _desktops.Count) { RemoveDesktop(_desktops[_hoverDesktopCloseIdx]); return; }
                if (_hoverWinIdx >= 0 && _hoverWinIdx < _visibleWindows.Count)
                {
                    _mouseDownOnWin = true;
                    _dragStartWinIdx = _hoverWinIdx;
                    _dragStartPt = pt;
                    return;
                }
                if (_hoverNewDesktop) { CreateNewDesktop(); return; }
                if (_hoverDesktopIdx >= 0 && _hoverDesktopIdx < _desktops.Count) { SwitchToDesktop(_desktops[_hoverDesktopIdx], true); return; }
                if (!_stripPanelRect.Contains(pt)) _requestClose();
            }
        }

        protected override void OnMouseDoubleClick(MouseEventArgs e)
        {
            base.OnMouseDoubleClick(e);
            if (e.Button != MouseButtons.Left) return;
            for (int i = 0; i < _desktops.Count; i++)
                if (_desktops[i].LabelRect.Contains(e.Location)) { StartRename(_desktops[i]); return; }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button != MouseButtons.Left) return;

            if (_isDragging && _dragWin != null)
            {
                var win = _dragWin;
                _isDragging = false;
                _mouseDownOnWin = false;
                _dragWin = null;
                HideDragGhost();
                UpdateThumbnailRect(win);

                if (_hoverNewDesktop) { MoveWindowToNewDesktop(win); return; }
                if (_hoverDesktopIdx >= 0 && _hoverDesktopIdx < _desktops.Count) { MoveWindowToDesktop(win, _desktops[_hoverDesktopIdx]); return; }
                Invalidate();
                return;
            }

            if (_mouseDownOnWin)
            {
                _mouseDownOnWin = false;
                if (_dragStartWinIdx >= 0 && _dragStartWinIdx < _visibleWindows.Count)
                    ActivateWindow(_visibleWindows[_dragStartWinIdx]);
            }
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (_renamingDesktop != null) return;

            if (e.KeyCode == Keys.Escape)
            {
                if (_isDragging)
                {
                    var w = _dragWin;
                    _isDragging = false;
                    _mouseDownOnWin = false;
                    _dragWin = null;
                    HideDragGhost();
                    if (w != null) UpdateThumbnailRect(w);
                    Invalidate();
                }
                else _requestClose();
                e.Handled = true;
                return;
            }

            if (e.Control && (e.KeyCode == Keys.D || e.KeyCode == Keys.N))
            {
                CreateNewDesktop();
                e.Handled = true;
                return;
            }

            if (e.Control && (e.KeyCode == Keys.Left || e.KeyCode == Keys.Right))
            {
                int curIdx = -1;
                for (int i = 0; i < _desktops.Count; i++)
                    if (_desktops[i].Id == _selectedDesktopId) { curIdx = i; break; }
                if (curIdx >= 0)
                {
                    int next = e.KeyCode == Keys.Right ? curIdx + 1 : curIdx - 1;
                    if (next >= 0 && next < _desktops.Count) SwitchToDesktop(_desktops[next], false);
                }
                e.Handled = true;
                return;
            }

            if (e.KeyCode == Keys.Right && _visibleWindows.Count > 0)
            {
                int prev = _selectedWinIdx;
                _selectedWinIdx = (_selectedWinIdx + 1) % _visibleWindows.Count;
                InvalidateWindowCard(prev);
                InvalidateWindowCard(_selectedWinIdx);
            }
            else if (e.KeyCode == Keys.Left && _visibleWindows.Count > 0)
            {
                int prev = _selectedWinIdx;
                _selectedWinIdx = (_selectedWinIdx - 1 + _visibleWindows.Count) % _visibleWindows.Count;
                InvalidateWindowCard(prev);
                InvalidateWindowCard(_selectedWinIdx);
            }
            else if (e.KeyCode == Keys.Enter && _selectedWinIdx >= 0 && _selectedWinIdx < _visibleWindows.Count)
            {
                ActivateWindow(_visibleWindows[_selectedWinIdx]);
            }
            else if (e.KeyCode == Keys.Delete && _selectedWinIdx >= 0 && _selectedWinIdx < _visibleWindows.Count)
            {
                CloseWindow(_visibleWindows[_selectedWinIdx]);
            }
        }

        void ShowWindowContextMenu(WindowInfo w, Point pt)
        {
            if (_winMenu == null) _winMenu = new ContextMenuStrip { Renderer = new DarkMenuRenderer() };
            _winMenu.Items.Clear();

            var moveRoot = new ToolStripMenuItem("Mover para área de trabalho");
            for (int i = 0; i < _desktops.Count; i++)
            {
                var target = _desktops[i];
                var item = new ToolStripMenuItem(target.DisplayName) { Enabled = w.IsPinned || target.Id != w.DesktopId };
                item.Click += (s, e) => MoveWindowToDesktop(w, target);
                moveRoot.DropDownItems.Add(item);
            }
            moveRoot.DropDownItems.Add(new ToolStripSeparator());
            var newItem = new ToolStripMenuItem("+ Nova área de trabalho");
            newItem.Click += (s, e) => MoveWindowToNewDesktop(w);
            moveRoot.DropDownItems.Add(newItem);
            _winMenu.Items.Add(moveRoot);

            var pinItem = new ToolStripMenuItem(w.IsPinned ? "Desfixar de todas as áreas" : "Mostrar em todas as áreas");
            pinItem.Click += (s, e) => { _vd.SetWindowPinned(w.Hwnd, !w.IsPinned); RefreshState(false); };
            _winMenu.Items.Add(pinItem);

            _winMenu.Items.Add(new ToolStripSeparator());
            var closeItem = new ToolStripMenuItem("Fechar janela");
            closeItem.Click += (s, e) => CloseWindow(w);
            _winMenu.Items.Add(closeItem);

            _winMenu.Show(this, pt);
        }

        void ShowDesktopContextMenu(DesktopInfo d, Point pt)
        {
            if (_desktopMenu == null) _desktopMenu = new ContextMenuStrip { Renderer = new DarkMenuRenderer() };
            _desktopMenu.Items.Clear();

            var renItem = new ToolStripMenuItem("Renomear");
            renItem.Click += (s, e) => StartRename(d);
            _desktopMenu.Items.Add(renItem);

            var addItem = new ToolStripMenuItem("Nova área de trabalho");
            addItem.Click += (s, e) => CreateNewDesktop();
            _desktopMenu.Items.Add(addItem);

            if (_desktops.Count > 1)
            {
                _desktopMenu.Items.Add(new ToolStripSeparator());
                var delItem = new ToolStripMenuItem("Fechar esta área");
                delItem.Click += (s, e) => RemoveDesktop(d);
                _desktopMenu.Items.Add(delItem);
            }
            _desktopMenu.Show(this, pt);
        }

        #endregion

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                CloseAndRelease();
                ClearScaledDeskThumbs();
                if (_backdrop != null) { _backdrop.Dispose(); _backdrop = null; }
                if (_winMenu != null) _winMenu.Dispose();
                if (_desktopMenu != null) _desktopMenu.Dispose();
                _toastTimer.Dispose();
                _refreshTimer.Dispose();
                _fontTitle.Dispose(); _fontCard.Dispose(); _fontSmall.Dispose(); _fontPlus.Dispose();
                _brText.Dispose(); _brMuted.Dispose(); _brAccent.Dispose(); _brAccentSoft.Dispose();
                _brCard.Dispose(); _brCardHover.Dispose(); _brCardDrag.Dispose(); _brPreviewBg.Dispose();
                _brStripBg.Dispose(); _brDeskPadCur.Dispose(); _brDeskPadHover.Dispose(); _brDeskPadDrop.Dispose();
                _brDeskFallback.Dispose(); _brDropOverlay.Dispose(); _brNewCard.Dispose(); _brNewHover.Dispose();
                _brNewDrop.Dispose(); _brCloseBtn.Dispose(); _brDanger.Dispose(); _brToastBg.Dispose();
                _penCardBorder.Dispose(); _penAccent2.Dispose(); _penStripLine.Dispose();
                _penDeskHover.Dispose(); _penDeskDrop.Dispose(); _penToast.Dispose(); _penClose.Dispose();
                _sfCenter.Dispose(); _sfCenterH.Dispose(); _sfEllipsis.Dispose();
            }
            base.Dispose(disposing);
        }
    }

    sealed class DragGhostForm : Form
    {
        readonly WindowInfo _w;
        readonly Font _font = new Font("Segoe UI Semibold", 8.5f, FontStyle.Regular, GraphicsUnit.Point);
        readonly Pen _pen = new Pen(Color.FromArgb(255, 96, 205, 255), 2f);
        readonly SolidBrush _brText = new SolidBrush(Color.FromArgb(244, 247, 252));
        readonly StringFormat _sf = new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap };
        IntPtr _thumb;

        public DragGhostForm(WindowInfo w)
        {
            _w = w;
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            TopMost = true;
            DoubleBuffered = true;
            Size = new Size(216, 126);
            BackColor = Color.FromArgb(30, 38, 54);
        }

        protected override bool ShowWithoutActivation { get { return true; } }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= Native.WS_EX_TOOLWINDOW | Native.WS_EX_NOACTIVATE | Native.WS_EX_TRANSPARENT;
                return cp;
            }
        }

        public void AttachLiveThumbnail()
        {
            if (_w.IsMinimized || _w.IsCloakedShell || !IsHandleCreated) return;
            IntPtr thumb;
            if (Native.DwmRegisterThumbnail(Handle, _w.Hwnd, out thumb) == 0 && thumb != IntPtr.Zero)
            {
                _thumb = thumb;
                var props = new Native.DWM_THUMBNAIL_PROPERTIES
                {
                    dwFlags = Native.DWM_TNP_RECTDESTINATION | Native.DWM_TNP_VISIBLE | Native.DWM_TNP_OPACITY | Native.DWM_TNP_SOURCECLIENTAREAONLY,
                    rcDestination = new Native.RECT { Left = 6, Top = 28, Right = Width - 6, Bottom = Height - 6 },
                    opacity = 230,
                    fVisible = true,
                    fSourceClientAreaOnly = false
                };
                Native.DwmUpdateThumbnailProperties(_thumb, ref props);
            }
        }

        public void MoveTo(Point screenPt)
        {
            int x = screenPt.X - Width / 2;
            int y = screenPt.Y - Height / 2;
            if (IsHandleCreated)
                Native.SetWindowPos(Handle, IntPtr.Zero, x, y, 0, 0, Native.SWP_NOSIZE | Native.SWP_NOZORDER | Native.SWP_NOACTIVATE);
            else
                Location = new Point(x, y);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(BackColor);
            g.DrawRectangle(_pen, 1, 1, Width - 3, Height - 3);
            if (_w.IconBitmap != null) g.DrawImage(_w.IconBitmap, 8, 6, 16, 16);
            g.DrawString(_w.Title, _font, _brText, new Rectangle(28, 6, Width - 36, 18), _sf);
            if (_thumb == IntPtr.Zero && _w.IconBitmap != null)
                g.DrawImage(_w.IconBitmap, (Width - 36) / 2, 54, 36, 36);
        }

        protected override void Dispose(bool disposing)
        {
            if (_thumb != IntPtr.Zero)
            {
                Native.DwmUnregisterThumbnail(_thumb);
                _thumb = IntPtr.Zero;
            }
            if (disposing) { _font.Dispose(); _pen.Dispose(); _brText.Dispose(); _sf.Dispose(); }
            base.Dispose(disposing);
        }
    }

    sealed class DarkMenuRenderer : ToolStripProfessionalRenderer
    {
        public DarkMenuRenderer() : base(new DarkColorTable()) { }
        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            e.TextColor = e.Item.Enabled ? Color.FromArgb(244, 247, 252) : Color.FromArgb(130, 140, 160);
            base.OnRenderItemText(e);
        }
    }

    sealed class DarkColorTable : ProfessionalColorTable
    {
        static readonly Color Bg = Color.FromArgb(28, 34, 48);
        static readonly Color Sel = Color.FromArgb(65, 96, 205, 255);
        public override Color ToolStripDropDownBackground { get { return Bg; } }
        public override Color MenuBorder { get { return Color.FromArgb(80, 255, 255, 255); } }
        public override Color MenuItemBorder { get { return Color.FromArgb(100, 96, 205, 255); } }
        public override Color MenuItemSelected { get { return Sel; } }
        public override Color MenuItemSelectedGradientBegin { get { return Sel; } }
        public override Color MenuItemSelectedGradientEnd { get { return Sel; } }
        public override Color ImageMarginGradientBegin { get { return Bg; } }
        public override Color ImageMarginGradientMiddle { get { return Bg; } }
        public override Color ImageMarginGradientEnd { get { return Bg; } }
        public override Color SeparatorDark { get { return Color.FromArgb(60, 255, 255, 255); } }
        public override Color SeparatorLight { get { return Color.Transparent; } }
    }

    #endregion

    static class Program
    {
        [STAThread]
        static void Main(string[] args)
        {
            Native.EnableDpiAwareness();

            bool argShow = false, argExit = false;
            for (int i = 0; i < args.Length; i++)
            {
                if (string.Equals(args[i], "--show", StringComparison.OrdinalIgnoreCase)) argShow = true;
                else if (string.Equals(args[i], "--exit", StringComparison.OrdinalIgnoreCase)
                      || string.Equals(args[i], "--close", StringComparison.OrdinalIgnoreCase)) argExit = true;
            }

            IntPtr existing = Native.FindWindowW(null, DaemonHost.WindowTitle);
            if (argExit)
            {
                if (existing != IntPtr.Zero) Native.PostMessageW(existing, Native.WM_EXIT_APP, IntPtr.Zero, IntPtr.Zero);
                return;
            }
            if (existing != IntPtr.Zero)
            {
                // No-arg relaunch (e.g. rs-launcher startup mod) must NEVER pop the overlay open unexpectedly
                Native.PostMessageW(existing, argShow ? Native.WM_TOGGLE_VIEW : Native.WM_REHOOK, IntPtr.Zero, IntPtr.Zero);
                return;
            }

            Application.ThreadException += (s, e) => Logger.Log("ThreadException: " + e.Exception);
            AppDomain.CurrentDomain.UnhandledException += (s, e) => Logger.Log("UnhandledException: " + e.ExceptionObject);
            try
            {
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                using (new DaemonHost(argShow))
                {
                    Application.Run();
                }
            }
            catch (Exception ex)
            {
                Logger.Log("Fatal: " + ex);
            }
        }
    }
}
