using System.Runtime.InteropServices;

namespace vibeRacingDashboards
{
    /// <summary>One monitor, in physical pixels. Id is the device itself, so it stays the same when Windows numbers the screens again.</summary>
    sealed record ScreenInfo(string Id, int Left, int Top, int Width, int Height, bool Primary)
    {
        /// <summary>1 = the most left one; 0 = not counted.</summary>
        public int Number { get; init; }
        public string Label { get { return "Screen " + Number + ": " + Name; } }
        public string Name { get { return Width + " x " + Height + (Primary ? " (main screen)" : ""); } }
    }

    enum Place { Window, FullScreen, Hide }

    static class Screens
    {
        /// <summary>
        /// Where the dashboard goes. A chosen screen that isn't there means hide: Windows would put the window on another
        /// screen, and that can be the one you race on.
        /// </summary>
        public static (Place Place, ScreenInfo Screen) Decide(DashSettings s, IReadOnlyList<ScreenInfo> screens)
        {
            if (!s.FullScreen || s.Screen == null) return (Place.Window, null);
            var found = screens.FirstOrDefault(x => x.Id == s.Screen);
            return found != null ? (Place.FullScreen, found) : (Place.Hide, null);
        }

        /// <summary>All screens from left to right.</summary>
        public static List<ScreenInfo> All()
        {
            var list = new List<ScreenInfo>();
            EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, (IntPtr m, IntPtr dc, ref RECT r, IntPtr data) =>
            {
                var i = new MONITORINFOEX { Size = Marshal.SizeOf<MONITORINFOEX>() };
                if (GetMonitorInfo(m, ref i))
                {
                    list.Add(new ScreenInfo(DeviceId(i.Device), i.Monitor.Left, i.Monitor.Top, i.Monitor.Right - i.Monitor.Left, i.Monitor.Bottom - i.Monitor.Top, (i.Flags & 1) != 0));
                }
                return true;
            }, IntPtr.Zero);
            return list.OrderBy(s => s.Left).ThenBy(s => s.Top).Select((s, i) => s with { Number = i + 1 }).ToList();
        }

        /// <summary>
        /// The monitor that is on. Windows also lists monitors that are connected but switched off, often first and with
        /// every display. Without an id (some virtual screens) the display name is the best there is.
        /// </summary>
        static string DeviceId(string display)
        {
            const int Active = 1, InterfaceName = 1;
            for (int n = 0; ; n++)
            {
                var d = new DISPLAY_DEVICE { Size = Marshal.SizeOf<DISPLAY_DEVICE>() };
                if (!EnumDisplayDevices(display, n, ref d, InterfaceName)) return display;
                if ((d.StateFlags & Active) != 0 && !string.IsNullOrEmpty(d.DeviceID)) return d.DeviceID;
            }
        }

        /// <summary>Moves a window to a rectangle in physical pixels, without giving it the focus.</summary>
        public static void Move(IntPtr window, int x, int y, int w, int h) { SetWindowPos(window, IntPtr.Zero, x, y, w, h, 0x0004 | 0x0010 | 0x0020); }   // no z-order, no activate, frame changed

        [StructLayout(LayoutKind.Sequential)] struct RECT { public int Left, Top, Right, Bottom; }
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        struct MONITORINFOEX { public int Size; public RECT Monitor, Work; public int Flags; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string Device; }
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        struct DISPLAY_DEVICE
        {
            public int Size;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string DeviceName;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string DeviceString;
            public int StateFlags;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string DeviceID;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string DeviceKey;
        }
        delegate bool MonitorProc(IntPtr monitor, IntPtr dc, ref RECT r, IntPtr data);
        [DllImport("user32.dll")] static extern bool EnumDisplayMonitors(IntPtr dc, IntPtr clip, MonitorProc proc, IntPtr data);
        [DllImport("user32.dll", CharSet = CharSet.Unicode, EntryPoint = "GetMonitorInfoW")] static extern bool GetMonitorInfo(IntPtr m, ref MONITORINFOEX i);
        [DllImport("user32.dll", CharSet = CharSet.Unicode, EntryPoint = "EnumDisplayDevicesW")] static extern bool EnumDisplayDevices(string device, int n, ref DISPLAY_DEVICE d, int flags);
        [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr w, IntPtr after, int x, int y, int cx, int cy, int flags);
    }
}
