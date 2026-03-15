using System;
using System.Runtime.InteropServices;

namespace PanbotWin.Presentation.Helpers
{
    internal static class DwmThumbnailHelper
    {
        [DllImport("dwmapi.dll", PreserveSig = true)]
        internal static extern int DwmRegisterThumbnail(IntPtr dest, IntPtr src, out IntPtr thumb);

        [DllImport("dwmapi.dll", PreserveSig = true)]
        internal static extern int DwmUnregisterThumbnail(IntPtr thumb);

        [DllImport("dwmapi.dll", PreserveSig = true)]
        internal static extern int DwmUpdateThumbnailProperties(IntPtr thumb, ref DWM_THUMBNAIL_PROPERTIES props);

        [DllImport("dwmapi.dll")]
        internal static extern int DwmIsCompositionEnabled(out bool enabled);

        [StructLayout(LayoutKind.Sequential)]
        internal struct RECT
        {
            public int left;
            public int top;
            public int right;
            public int bottom;
        }

        [Flags]
        internal enum DWM_TNP : uint
        {
            DWM_TNP_RECTDESTINATION = 0x00000001,
            DWM_TNP_RECTSOURCE = 0x00000002,
            DWM_TNP_OPACITY = 0x00000004,
            DWM_TNP_VISIBLE = 0x00000008,
            DWM_TNP_SOURCECLIENTAREAONLY = 0x00000010
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct DWM_THUMBNAIL_PROPERTIES
        {
            public DWM_TNP dwFlags;
            public RECT rcDestination;
            public RECT rcSource;
            public byte opacity;
            [MarshalAs(UnmanagedType.Bool)]
            public bool fVisible;
            [MarshalAs(UnmanagedType.Bool)]
            public bool fSourceClientAreaOnly;
        }

        internal static bool IsCompositionEnabled()
        {
            DwmIsCompositionEnabled(out bool enabled);
            return enabled;
        }
    }
}
