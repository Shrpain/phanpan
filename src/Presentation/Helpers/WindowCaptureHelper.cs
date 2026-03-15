using System;
using System.Runtime.InteropServices;
using System.Drawing;
using System.Drawing.Imaging;
using System.Windows.Forms;
using System.Diagnostics;
using System.Collections.Generic;

namespace PanbotWin.Presentation.Helpers
{
    /// <summary>
    /// Helper class for capturing window content and managing browser windows
    /// </summary>
    public static class WindowCaptureHelper
    {
        #region Win32 API

        [DllImport("user32.dll")]
        private static extern IntPtr FindWindow(string lpClassName, string lpWindowName);

        [DllImport("user32.dll")]
        private static extern IntPtr FindWindowEx(IntPtr hwndParent, IntPtr hwndChildAfter, string lpszClass, string lpszWindow);

        [DllImport("user32.dll")]
        private static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);

        [DllImport("user32.dll")]
        private static extern bool PrintWindow(IntPtr hWnd, IntPtr hdcBlt, uint nFlags);

        [DllImport("gdi32.dll")]
        private static extern IntPtr CreateCompatibleDC(IntPtr hdc);

        [DllImport("gdi32.dll")]
        private static extern IntPtr CreateCompatibleBitmap(IntPtr hdc, int nWidth, int nHeight);

        [DllImport("gdi32.dll")]
        private static extern IntPtr SelectObject(IntPtr hdc, IntPtr hgdiobj);

        [DllImport("gdi32.dll")]
        private static extern bool DeleteDC(IntPtr hdc);

        [DllImport("gdi32.dll")]
        private static extern bool DeleteObject(IntPtr hObject);

        [DllImport("user32.dll")]
        private static extern int GetWindowText(IntPtr hWnd, System.Text.StringBuilder text, int count);

        [DllImport("user32.dll")]
        private static extern bool EnumWindows(EnumWindowsProc enumProc, IntPtr lParam);

        private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

        [StructLayout(LayoutKind.Sequential)]
        private struct RECT
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }

        #endregion

        private const uint PW_CLIENTONLY = 0x00000001;

        /// <summary>
        /// Find Microsoft Edge window
        /// </summary>
        public static IntPtr FindEdgeWindow()
        {
            // Prefer process-based lookup to avoid grabbing other Chromium windows
            try
            {
                foreach (var p in Process.GetProcessesByName("msedge"))
                {
                    if (p.MainWindowHandle != IntPtr.Zero)
                        return p.MainWindowHandle;
                }
            }
            catch { }

            // Fallback to class-based search (may match other Chromium apps)
            IntPtr edgeWnd = FindWindow("Chrome_WidgetWin_1", null);
            return edgeWnd;
        }

        /// <summary>
        /// Find the main content window of a browser
        /// </summary>
        public static IntPtr FindBrowserContentWindow(IntPtr browserWindow)
        {
            if (browserWindow == IntPtr.Zero) return IntPtr.Zero;

            // Try to find the content view for Chromium-based browsers (Edge/Chrome)
            IntPtr contentWnd = FindWindowEx(browserWindow, IntPtr.Zero, "Chrome_RenderWidgetHostHWND", null);

            // Firefox fallback (not used for Edge, but harmless)
            if (contentWnd == IntPtr.Zero)
            {
                contentWnd = FindWindowEx(browserWindow, IntPtr.Zero, "MozillaContentWindowClass", null);
            }

            return contentWnd;
        }

        /// <summary>
        /// Capture window content to bitmap
        /// </summary>
        public static Bitmap CaptureWindow(IntPtr hWnd)
        {
            if (hWnd == IntPtr.Zero) return null;

            if (!GetWindowRect(hWnd, out RECT rect))
                return null;

            int width = rect.Right - rect.Left;
            int height = rect.Bottom - rect.Top;

            if (width <= 0 || height <= 0) return null;

            IntPtr hdcScreen = IntPtr.Zero;
            IntPtr hdcMemDC = IntPtr.Zero;
            IntPtr hBitmap = IntPtr.Zero;
            IntPtr hOldBitmap = IntPtr.Zero;

            try
            {
                hdcScreen = GetDC(IntPtr.Zero);
                hdcMemDC = CreateCompatibleDC(hdcScreen);
                hBitmap = CreateCompatibleBitmap(hdcScreen, width, height);
                hOldBitmap = SelectObject(hdcMemDC, hBitmap);

                // Try PrintWindow first (often returns black for GPU-composited Chromium windows)
                bool pwOk = PrintWindow(hWnd, hdcMemDC, PW_CLIENTONLY);
                if (pwOk)
                {
                    var bmp = Image.FromHbitmap(hBitmap);
                    return bmp;
                }
            }
            catch
            {
                // ignore and fallback below
            }
            finally
            {
                if (hBitmap != IntPtr.Zero)
                {
                    SelectObject(hdcMemDC, hOldBitmap);
                    DeleteObject(hBitmap);
                }
                if (hdcMemDC != IntPtr.Zero)
                    DeleteDC(hdcMemDC);
                if (hdcScreen != IntPtr.Zero)
                    ReleaseDC(IntPtr.Zero, hdcScreen);
            }

            // Fallback: capture from screen (works if window is visible and not minimized)
            try
            {
                var bmp2 = new Bitmap(width, height, PixelFormat.Format32bppArgb);
                using (var g = Graphics.FromImage(bmp2))
                {
                    g.CopyFromScreen(rect.Left, rect.Top, 0, 0, new Size(width, height), CopyPixelOperation.SourceCopy);
                }
                return bmp2;
            }
            catch
            {
                return null;
            }
        }

        [DllImport("user32.dll")]
        private static extern IntPtr GetDC(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern int ReleaseDC(IntPtr hWnd, IntPtr hDC);

        /// <summary>
        /// Get window title
        /// </summary>
        public static string GetWindowTitle(IntPtr hWnd)
        {
            if (hWnd == IntPtr.Zero) return string.Empty;

            var sb = new System.Text.StringBuilder(256);
            GetWindowText(hWnd, sb, 256);
            return sb.ToString();
        }

        /// <summary>
        /// Get URL from Edge browser (best-effort; Omnibox classes may change)
        /// </summary>
        public static string GetEdgeUrl()
        {
            var edgeWnd = FindEdgeWindow();
            if (edgeWnd == IntPtr.Zero) return string.Empty;

            // Try to find address bar
            var addressBar = FindWindowEx(edgeWnd, IntPtr.Zero, "Chrome_OmniboxView", null);
            if (addressBar == IntPtr.Zero)
            {
                addressBar = FindWindowEx(edgeWnd, IntPtr.Zero, "Omnibox", null);
            }

            if (addressBar != IntPtr.Zero)
            {
                return GetWindowTitle(addressBar);
            }

            return string.Empty;
        }

        /// <summary>
        /// Determines whether Edge is running
        /// </summary>
        public static bool IsEdgeRunning() => FindEdgeWindow() != IntPtr.Zero;

        /// <summary>
        /// Open URL in Microsoft Edge
        /// </summary>
        public static void OpenInEdge(string url)
        {
            if (string.IsNullOrWhiteSpace(url)) return;

            try
            {
                var startInfo = new ProcessStartInfo
                {
                    FileName = "msedge.exe",
                    Arguments = $"\"{url}\"",
                    UseShellExecute = true
                };
                Process.Start(startInfo);
            }
            catch
            {
                // Fallback to default browser
                try
                {
                    Process.Start(new ProcessStartInfo
                    {
                        FileName = url,
                        UseShellExecute = true
                    });
                }
                catch { }
            }
        }
    }
}
