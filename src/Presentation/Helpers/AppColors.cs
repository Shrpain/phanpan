using System.Drawing;

namespace PanbotWin.Presentation.Helpers
{
    /// <summary>
    /// Bảng màu tập trung cho toàn bộ giao diện dark theme.
    /// Thay đổi ở đây sẽ được áp dụng nhất quán trên toàn app.
    /// </summary>
    public static class AppColors
    {
        // ── Nền ──────────────────────────────────────────────────
        public static readonly Color Background     = Color.FromArgb(18, 20, 27);   // Toàn form
        public static readonly Color Sidebar        = Color.FromArgb(24, 27, 36);   // Panel trái
        public static readonly Color Surface        = Color.FromArgb(30, 33, 44);   // Card / panel
        public static readonly Color SurfaceHover   = Color.FromArgb(38, 42, 56);   // Hover states
        public static readonly Color InputBg        = Color.FromArgb(22, 25, 34);   // Textbox nền

        // ── Accent ───────────────────────────────────────────────
        public static readonly Color Accent         = Color.FromArgb(99, 132, 255); // Xanh dương chính
        public static readonly Color AccentHover    = Color.FromArgb(79, 115, 245); // Hover accent
        public static readonly Color AccentGreen    = Color.FromArgb(56, 207, 130); // Thành công
        public static readonly Color AccentRed      = Color.FromArgb(255, 85, 100); // Lỗi
        public static readonly Color AccentYellow   = Color.FromArgb(255, 196, 60); // Cảnh báo

        // ── Text ─────────────────────────────────────────────────
        public static readonly Color TextPrimary    = Color.FromArgb(220, 223, 235);
        public static readonly Color TextSecondary  = Color.FromArgb(130, 138, 165);
        public static readonly Color TextMuted      = Color.FromArgb(70, 78, 105);
        public static readonly Color TextPlaceholder= Color.FromArgb(72, 80, 108);

        // ── Border ───────────────────────────────────────────────
        public static readonly Color Border         = Color.FromArgb(42, 47, 65);
        public static readonly Color BorderActive   = Color.FromArgb(99, 132, 255);

        // ── Console ──────────────────────────────────────────────
        public static readonly Color ConsoleBg      = Color.FromArgb(12, 14, 20);
        public static readonly Color ConsoleLog     = Color.FromArgb(200, 205, 225);
        public static readonly Color ConsoleInfo    = Color.FromArgb(110, 190, 255);
        public static readonly Color ConsoleWarn    = Color.FromArgb(255, 196, 60);
        public static readonly Color ConsoleError   = Color.FromArgb(255, 100, 100);

        // ── Status Indicator ─────────────────────────────────────
        public static readonly Color StatusOnline   = Color.FromArgb(56, 207, 130);
        public static readonly Color StatusOffline  = Color.FromArgb(100, 108, 135);
        public static readonly Color StatusBusy     = Color.FromArgb(255, 168, 60);
    }
}
