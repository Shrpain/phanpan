using System;
using System.Drawing;
using System.Windows.Forms;
using PanbotWin.Presentation.Helpers;

namespace PanbotWin.Presentation.Forms
{
    partial class MainForm
    {
        private System.ComponentModel.IContainer components = null;

        // ── Sidebar ─────────────────────────────────────────────────────────────
        private Panel pnlSidebar;
        private Panel pnlLogo;
        private Label lblAppTitle;
        private Label lblAppSubtitle;

        // ── Login Group ─────────────────────────────────────────────────────────
        private Panel pnlLoginCard;
        private Label lblLoginHeader;
        private Label lblUserIcon;
        private TextBox txtUser;
        private Label lblPassIcon;
        private TextBox txtPass;
        private Label lblCaptchaNote;
        private TextBox txtCaptcha;
        private Button btnLogin;
        private Panel pnlStatusDot;
        private Label lblStatusText;

        // ── Account Info ─────────────────────────────────────────────────────────
        private Panel pnlAccountCard;
        private Label lblAccountHeader;
        private Label lblDisplayName;
        private Label lblWallet;
        private Label lblToken;

        // ── Sidebar Buttons ──────────────────────────────────────────────────────
        // ── Sidebar Buttons ──────────────────────────────────────────────────────
        private Panel pnlAIContainer;
        private Label lblAiHeader;
        private Label lblAiId;
        private ComboBox cboStrategy;
        private Label lblAiHistoryTitle;
        private Label lblAiPrediction;
        private RichTextBox rtbAiStatus;
        private FlowLayoutPanel flpAiHistory;
        private Panel pnlAiFooter;
        private FlowLayoutPanel flpAiCircles;
        private Button btnAiSettings;

        // ── Game Menu Section ───────────────────────────────────────────────────
        private Panel pnlGameMenuSection;
        private Label lblGameMenuHeader;
        private ComboBox cboGames;
        private Label lblResultsHeader;
        private Panel pnlGameResults;

        // ── Main Area ────────────────────────────────────────────────────────────
        private Panel pnlMain;
        private Panel pnlBrowserChrome;
        private Panel circle1;
        private Panel circle2;
        private Panel circle3;
        private TextBox fakeAddress;
        private Button btnGo;
        private Panel pnlBrowser;

        // ── Bottom Tabs ──────────────────────────────────────────────────────────
        private Panel pnlBottom;
        private Panel pnlBottomTabs;
        private Button btnTabConsole;
        private Button btnTabHistory;
        private Button btnTabJson;
        private Panel pnlTabContent;
        private RichTextBox rtbConsole;
        private ListBox lstHistory;
        private RichTextBox rtbJson;

        // ── Prediction badge ─────────────────────────────────────────────────────
        // private Panel pnlPrediction; // Removed prediction panel
        // private Label lblPrediction; // Removed prediction panel
        // private Label lblPredictionSub; // Removed prediction sub label

        // ── Status Bar ───────────────────────────────────────────────────────────
        private Panel pnlStatusBar;
        private Label lblStatusBarLeft;
        private Label lblStatusBarRight;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null)) components.Dispose();
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        private void InitializeComponent()
        {
            this.components = new System.ComponentModel.Container();
            SuspendLayout();

            // ── Form ─────────────────────────────────────────────────────────────
            AutoScaleMode  = AutoScaleMode.Font;
            ClientSize     = new Size(1320, 860);
            Text           = "PanbotWin  ·  HitClub Automation";
            StartPosition  = FormStartPosition.CenterScreen;
            BackColor      = AppColors.Background;
            ForeColor      = AppColors.TextPrimary;
            Font           = new Font("Segoe UI", 9F);
            MinimumSize    = new Size(1100, 700);
            FormBorderStyle = FormBorderStyle.Sizable;

            // ────────────────────────────────────────────────────────────────────
            // SIDEBAR
            // ────────────────────────────────────────────────────────────────────
            pnlSidebar = new Panel
            {
                Dock      = DockStyle.Left,
                Width     = 300,
                BackColor = AppColors.Surface,
                AutoScroll = true,
                BorderStyle = BorderStyle.None,
                Padding = new Padding(0)
            };


            // Logo panel
            pnlLogo = new Panel
            {
                Dock      = DockStyle.Top,
                Height    = 72,
                BackColor = Color.Transparent,
                Padding   = new Padding(20, 16, 20, 0)
            };

            lblAppTitle = new Label
            {
                Text      = "● PanbotWin",
                ForeColor = AppColors.Accent,
                Font      = new Font("Segoe UI", 14F, FontStyle.Bold),
                AutoSize  = false,
                Dock      = DockStyle.Top,
                Height    = 32,
                TextAlign = ContentAlignment.MiddleLeft,
                Padding   = new Padding(20, 0, 0, 0)
            };

            lblAppSubtitle = new Label
            {
                Text      = "HitClub Automation Suite",
                ForeColor = AppColors.TextMuted,
                Font      = new Font("Segoe UI", 8F),
                AutoSize  = false,
                Dock      = DockStyle.Top,
                Height    = 20,
                TextAlign = ContentAlignment.MiddleLeft,
                Padding   = new Padding(22, 0, 0, 0)
            };
            pnlLogo.Controls.Add(lblAppSubtitle);
            pnlLogo.Controls.Add(lblAppTitle);

            // Separator after logo
            var sepLogo = MakeSeparator();

            // ── Login Card ────────────────────────────────────────────────────
            pnlLoginCard = new Panel
            {
                Dock      = DockStyle.Top,
                Height    = 235,
                BackColor = AppColors.Surface,
                Margin    = new Padding(12, 8, 12, 0),
                Padding   = new Padding(18, 14, 18, 14)
            };

            lblLoginHeader = new Label
            {
                Text      = "ĐĂNG NHẬP HỆ THỐNG",
                ForeColor = AppColors.TextSecondary,
                Font      = new Font("Segoe UI", 10F, FontStyle.Bold),
                AutoSize  = false,
                Dock      = DockStyle.Top,
                Height    = 22,
                TextAlign = ContentAlignment.MiddleLeft,
                Padding   = new Padding(18, 0, 0, 0),
                BackColor = Color.Transparent
            };

            // Username row
            var pnlUser = MakeInputRow("👤", out lblUserIcon, out txtUser);
            StyleInput(txtUser, "Tên đăng nhập");

            // Password row
            var pnlPass = MakeInputRow("🔒", out lblPassIcon, out txtPass);
            StyleInput(txtPass, "Mật khẩu");
            txtPass.UseSystemPasswordChar = true;

            // Captcha row
            lblCaptchaNote = new Label
            {
                Text      = "Mã xác nhận (tự động điền):",
                ForeColor = AppColors.TextSecondary,
                Font      = new Font("Segoe UI", 8F),
                AutoSize  = false,
                Dock      = DockStyle.Top,
                Height    = 20,
                TextAlign = ContentAlignment.MiddleLeft,
                Padding   = new Padding(18, 0, 0, 0),
                BackColor = Color.Transparent
            };

            txtCaptcha = new TextBox
            {
                Text        = "",
                ReadOnly    = true,
                TextAlign   = HorizontalAlignment.Center,
                BackColor   = AppColors.InputBg,
                ForeColor   = AppColors.AccentGreen,
                BorderStyle = BorderStyle.FixedSingle,
                Font        = new Font("Consolas", 10F, FontStyle.Bold),
                Dock        = DockStyle.Top,
                Height      = 28
            };

            // Login button
            btnLogin = MakeAccentButton("🔑  Đăng Nhập", AppColors.Accent);
            btnLogin.Click += BtnLogin_Click;

            // Status row
            var pnlStatus = new Panel
            {
                Dock      = DockStyle.Top,
                Height    = 24,
                BackColor = Color.Transparent
            };
            pnlStatusDot = new Panel
            {
                Size      = new Size(8, 8),
                Location  = new Point(18, 8),
                BackColor = AppColors.StatusOffline
            };
            MakeCircle(pnlStatusDot);
            lblStatusText = new Label
            {
                Text      = "Chưa đăng nhập",
                ForeColor = AppColors.TextMuted,
                Font      = new Font("Segoe UI", 8F),
                AutoSize  = false,
                Location  = new Point(32, 5),
                Size      = new Size(200, 16)
            };
            pnlStatus.Controls.Add(pnlStatusDot);
            pnlStatus.Controls.Add(lblStatusText);

            // Assemble login card (bottom → top because DockStyle.Top stacks reverse)
            pnlLoginCard.Controls.Add(pnlStatus);
            pnlLoginCard.Controls.Add(btnLogin);
            pnlLoginCard.Controls.Add(txtCaptcha);
            pnlLoginCard.Controls.Add(lblCaptchaNote);
            pnlLoginCard.Controls.Add(pnlPass);
            pnlLoginCard.Controls.Add(pnlUser);
            pnlLoginCard.Controls.Add(lblLoginHeader);

            // Set presets
            txtUser.Text = "deamor";
            txtPass.Text = "20030410";

            // ── Account Card ──────────────────────────────────────────────────
            pnlAccountCard = new Panel
            {
                Dock      = DockStyle.Top,
                Height    = 110,
                BackColor = AppColors.Surface,
                Padding   = new Padding(0)
            };

            lblAccountHeader = new Label
            {
                Text      = "THÔNG TIN TÀI KHOẢN",
                ForeColor = AppColors.TextSecondary,
                Font      = new Font("Segoe UI", 10F, FontStyle.Bold),
                AutoSize  = false,
                Dock      = DockStyle.Top,
                Height    = 24,
                TextAlign = ContentAlignment.MiddleLeft,
                Padding   = new Padding(18, 0, 0, 0),
                BackColor = Color.Transparent
            };

            lblDisplayName = MakeInfoLabel("👤  Họ tên: (chưa đăng nhập)");
            lblWallet      = MakeInfoLabel("💰  Số dư: 0 VND");
            lblToken       = MakeInfoLabel("🔑  Token: (chưa có)");

            pnlAccountCard.Controls.Add(lblToken);
            pnlAccountCard.Controls.Add(lblWallet);
            pnlAccountCard.Controls.Add(lblDisplayName);
            pnlAccountCard.Controls.Add(lblAccountHeader);

            // ── Game Menu Section ──────────────────────────────────────────────
            pnlGameMenuSection = new Panel
            {
                Dock      = DockStyle.Top,
                Height    = 220,
                BackColor = Color.Transparent,
                Padding   = new Padding(18, 10, 18, 10)
            };
            
            lblGameMenuHeader = new Label
            {
                Text      = "CHỌN TRÒ CHƠI",
                ForeColor = AppColors.TextSecondary,
                Font      = new Font("Segoe UI", 10F, FontStyle.Bold),
                AutoSize  = false,
                Dock      = DockStyle.Top,
                Height    = 24,
                TextAlign = ContentAlignment.MiddleLeft,
                BackColor = Color.Transparent
            };
            
            cboGames = new ComboBox
            {
                Dock          = DockStyle.Top,
                DropDownStyle = ComboBoxStyle.DropDownList,
                BackColor     = AppColors.InputBg,
                ForeColor     = AppColors.TextPrimary,
                FlatStyle     = FlatStyle.Flat,
                Font          = new Font("Segoe UI", 10F, FontStyle.Bold),
                Height        = 32
            };
            // Thêm các game mặc định
            cboGames.Items.AddRange(new object[] { "Tài Xỉu", "Tài Xỉu MD5", "Xóc Đĩa", "Mini Poker" });
            cboGames.SelectedIndex = 0;
            
            lblResultsHeader = new Label
            {
                Text      = "KẾT QUẢ MỚI NHẤT",
                ForeColor = AppColors.TextSecondary,
                Font      = new Font("Segoe UI", 10F, FontStyle.Bold),
                AutoSize  = false,
                Dock      = DockStyle.Top,
                Height    = 24,
                TextAlign = ContentAlignment.MiddleLeft,
                Padding   = new Padding(0, 10, 0, 0),
                BackColor = Color.Transparent
            };
            
            pnlGameResults = new Panel
            {
                Dock      = DockStyle.Fill,
                BackColor = AppColors.InputBg,
                Padding   = new Padding(5),
                AutoScroll = true
            };
            
            pnlGameMenuSection.Controls.Add(pnlGameResults);
            pnlGameMenuSection.Controls.Add(lblResultsHeader);
            pnlGameMenuSection.Controls.Add(cboGames);
            pnlGameMenuSection.Controls.Add(lblGameMenuHeader);
            
            // ── AI Prediction UI ────────────────────────────────────────
            pnlAIContainer = new Panel
            {
                Dock = DockStyle.Top,
                Height = 220,
                BackColor = Color.Transparent,
                Padding = new Padding(18, 5, 18, 5)
            };
            
            lblAiHeader = new Label
            {
                Text = "⚡ AI DỰ ĐOÁN",
                ForeColor = AppColors.Accent,
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                AutoSize = true,
                Location = new Point(18, 10),
                BackColor = Color.Transparent
            };

            lblAiId = new Label
            {
                Text = "ID: —",
                ForeColor = AppColors.TextMuted,
                Font = new Font("Consolas", 8F),
                AutoSize = true,
                Location = new Point(200, 12),
                TextAlign = ContentAlignment.TopRight,
                BackColor = Color.Transparent
            };

            // Prediction Box (Squared, Right Edge)
            lblAiPrediction = new Label
            {
                Text = "—",
                Font = new Font("Segoe UI", 24F, FontStyle.Bold),
                ForeColor = AppColors.TextMuted,
                AutoSize = false,
                Size = new Size(80, 80),
                Location = new Point(200, 35),
                TextAlign = ContentAlignment.MiddleCenter,
                BackColor = Color.FromArgb(30, 33, 44),
                BorderStyle = BorderStyle.FixedSingle
            };

            // Compact Status/Logs (Left)
            rtbAiStatus = new RichTextBox
            {
                Location = new Point(18, 35),
                Size = new Size(175, 80),
                ReadOnly = true,
                BackColor = AppColors.ConsoleBg,
                ForeColor = AppColors.ConsoleLog,
                Font = new Font("Consolas", 8F),
                BorderStyle = BorderStyle.None
            };

            // Prediction Accuracy Track (New Row)
            lblAiHistoryTitle = new Label {
                Text = "Lịch sử đoán:",
                Font = new Font("Segoe UI", 8F),
                ForeColor = AppColors.TextSecondary,
                Location = new Point(18, 122),
                AutoSize = true
            };

            flpAiHistory = new FlowLayoutPanel
            {
                Location = new Point(18, 140),
                Size = new Size(264, 24),
                AutoSize = false,
                Padding = new Padding(0),
                FlowDirection = FlowDirection.LeftToRight,
                BackColor = Color.Transparent
            };

            pnlAiFooter = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 40,
                BackColor = Color.Transparent
            };

            flpAiCircles = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoSize = false,
                Padding = new Padding(0, 10, 0, 0),
                FlowDirection = FlowDirection.LeftToRight
            };

            btnAiSettings = new Button
            {
                Text = "Cài đặt AI",
                Width = 100,
                Height = 32,
                Dock = DockStyle.Right,
                BackColor = Color.FromArgb(60, 70, 90),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 8F, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnAiSettings.FlatAppearance.BorderSize = 0;

            cboStrategy = new ComboBox
            {
                Width = 80,
                Height = 32,
                Dock = DockStyle.Left,
                BackColor = Color.FromArgb(40, 45, 60),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 8F, FontStyle.Bold),
                DropDownStyle = ComboBoxStyle.DropDownList,
                Margin = new Padding(0, 0, 5, 0)
            };
            cboStrategy.Items.AddRange(new object[] { "3 Tay", "4 Tay", "6 Tay" });
            cboStrategy.SelectedIndex = 0; // Default 3 Tay

            pnlAiFooter.Controls.Add(cboStrategy);
            pnlAiFooter.Controls.Add(flpAiCircles);
            pnlAiFooter.Controls.Add(btnAiSettings);

            pnlAIContainer.Controls.Add(flpAiHistory);
            pnlAIContainer.Controls.Add(lblAiHistoryTitle);
            pnlAIContainer.Controls.Add(rtbAiStatus);
            pnlAIContainer.Controls.Add(lblAiPrediction);
            pnlAIContainer.Controls.Add(lblAiId);
            pnlAIContainer.Controls.Add(lblAiHeader);
            pnlAIContainer.Controls.Add(pnlAiFooter);

            

            // ── Status Bar ────────────────────────────────────────────────────
            pnlStatusBar = new Panel
            {
                Dock      = DockStyle.Bottom,
                Height    = 26,
                BackColor = Color.FromArgb(13, 15, 22),
                Padding   = new Padding(12, 0, 12, 0)
            };
            lblStatusBarLeft = new Label
            {
                Dock      = DockStyle.Left,
                AutoSize  = false,
                Width     = 500,
                Text      = "✓ Sẵn sàng",
                ForeColor = AppColors.AccentGreen,
                Font      = new Font("Segoe UI", 8F),
                TextAlign = ContentAlignment.MiddleLeft
            };
            lblStatusBarRight = new Label
            {
                Dock      = DockStyle.Right,
                AutoSize  = false,
                Width     = 250,
                Text      = DateTime.Now.ToString("yyyy-MM-dd  HH:mm"),
                ForeColor = AppColors.TextMuted,
                Font      = new Font("Segoe UI", 8F),
                TextAlign = ContentAlignment.MiddleRight
            };
            pnlStatusBar.Controls.Add(lblStatusBarLeft);
            pnlStatusBar.Controls.Add(lblStatusBarRight);

            
            pnlBottom = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 220,
                BackColor = AppColors.Surface
            };

            pnlBottomTabs = new Panel
            {
                Dock = DockStyle.Top,
                Height = 32,
                BackColor = Color.FromArgb(22, 25, 34)
            };
            btnTabConsole = MakeTabButton("Console");
            btnTabHistory = MakeTabButton("Lịch sử");
            btnTabJson    = MakeTabButton("JSON");

            btnTabConsole.Location = new Point(0, 0);
            btnTabHistory.Location = new Point(90, 0);
            btnTabJson.Location    = new Point(180, 0);

            btnTabConsole.Click += (s, e) => SwitchTab(0);
            btnTabHistory.Click += (s, e) => SwitchTab(1);
            btnTabJson.Click    += (s, e) => SwitchTab(2);

            pnlBottomTabs.Controls.Add(btnTabConsole);
            pnlBottomTabs.Controls.Add(btnTabHistory);
            pnlBottomTabs.Controls.Add(btnTabJson);

            // Tab content panels
            pnlTabContent = new Panel
            {
                Dock      = DockStyle.Fill,
                BackColor = AppColors.ConsoleBg,
                Padding   = new Padding(0)
            };

            rtbConsole = new RichTextBox
            {
                Dock        = DockStyle.Fill,
                ReadOnly    = true,
                BackColor   = AppColors.ConsoleBg,
                ForeColor   = AppColors.ConsoleLog,
                Font        = new Font("Consolas", 9F),
                BorderStyle = BorderStyle.None,
                ScrollBars  = RichTextBoxScrollBars.Vertical
            };
            lstHistory = new ListBox
            {
                Dock        = DockStyle.Fill,
                BackColor   = AppColors.ConsoleBg,
                ForeColor   = AppColors.TextPrimary,
                Font        = new Font("Segoe UI", 9F),
                BorderStyle = BorderStyle.None,
                Visible     = false,
                DrawMode    = DrawMode.OwnerDrawFixed,
                ItemHeight  = 20
            };
            lstHistory.DrawItem += LstHistory_DrawItem;
            rtbJson = new RichTextBox
            {
                Dock        = DockStyle.Fill,
                ReadOnly    = true,
                BackColor   = AppColors.ConsoleBg,
                ForeColor   = Color.FromArgb(106, 217, 178),
                Font        = new Font("Consolas", 10F),
                Text        = "{\n  \"status\": \"waiting...\"\n}",
                BorderStyle = BorderStyle.None,
                Visible     = false
            };

            pnlTabContent.Controls.Add(rtbConsole);
            pnlTabContent.Controls.Add(lstHistory);
            pnlTabContent.Controls.Add(rtbJson);

            pnlBottom.Controls.Add(pnlTabContent); // Fill (Inner-most)
            pnlBottom.Controls.Add(pnlBottomTabs);  // Top (Outer-most)

            // ── Browser Chrome Bar ────────────────────────────────────────────
            pnlBrowserChrome = new Panel
            {
                Dock      = DockStyle.Top,
                Height    = 38,
                BackColor = Color.FromArgb(22, 25, 34),
                Padding   = new Padding(0)
            };

            circle1 = MakeTrafficDot(Color.FromArgb(255, 95, 87),  new Point(14, 12));
            circle2 = MakeTrafficDot(Color.FromArgb(255, 188, 46), new Point(34, 12));
            circle3 = MakeTrafficDot(Color.FromArgb(40, 200, 64),  new Point(54, 12));

            fakeAddress = new TextBox
            {
                Text        = "https://v.hitclub.bh/",
                BorderStyle = BorderStyle.None,
                BackColor   = Color.FromArgb(30, 33, 44),
                ForeColor   = AppColors.TextSecondary,
                Font        = new Font("Segoe UI", 9F),
                Location    = new Point(82, 10),
                Width       = 600,
                ReadOnly    = false
            };

            btnGo = new Button
            {
                Text      = "▶",
                Width     = 36,
                Height    = 26,
                Location  = new Point(702, 6),
                BackColor = AppColors.Accent,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font      = new Font("Segoe UI", 10F, FontStyle.Bold),
                Cursor    = Cursors.Hand
            };
            btnGo.FlatAppearance.BorderSize = 0;
            btnGo.Click += BtnGo_Click;

            pnlBrowserChrome.Controls.Add(circle1);
            pnlBrowserChrome.Controls.Add(circle2);
            pnlBrowserChrome.Controls.Add(circle3);
            pnlBrowserChrome.Controls.Add(fakeAddress);
            pnlBrowserChrome.Controls.Add(btnGo);

            // ── Browser content ───────────────────────────────────────────────
            pnlMain = new Panel
            {
                Dock      = DockStyle.Fill,
                BackColor = Color.Transparent,
                Padding   = new Padding(0)
            };

            pnlBrowser = new Panel
            {
                Dock      = DockStyle.Fill,
                BackColor = Color.FromArgb(14, 16, 22),
                Margin    = new Padding(0)
            };

            // 1. Assemble Main Area ('pnlMain')
            // To ensure correct docking: Add INNER-most control FIRST (index 0), then OUTER-most LAST.
            pnlMain.Controls.Add(pnlBrowser);       // Fill (Inner-most)
            pnlMain.Controls.Add(pnlBottom);        // Bottom (Above status)
            pnlMain.Controls.Add(pnlStatusBar);     // Bottom (Outer-most)
            pnlMain.Controls.Add(pnlBrowserChrome); // Top (Outer-most)

            // 2. Assemble Sidebar ('pnlSidebar')
            // Controls dock Top. Inner-most at bottom (AI), outer-most at top (Logo).
            var sepLogin = MakeSeparator();
            var sepAccount = MakeSeparator();
            var sepGameMenu = MakeSeparator();

            pnlSidebar.Controls.Add(pnlAIContainer);
            pnlSidebar.Controls.Add(sepGameMenu);
            pnlSidebar.Controls.Add(pnlGameMenuSection);
            pnlSidebar.Controls.Add(sepAccount);
            pnlSidebar.Controls.Add(pnlAccountCard);
            pnlSidebar.Controls.Add(sepLogin);
            pnlSidebar.Controls.Add(pnlLoginCard);
            pnlSidebar.Controls.Add(sepLogo);
            pnlSidebar.Controls.Add(pnlLogo);

            // 3. Add to Form
            Controls.Add(pnlMain);    // Fill
            Controls.Add(pnlSidebar); // Left

            // Activate first tab
            SwitchTab(0);

            ResumeLayout(true);
        }

        // ── Helper Factory Methods ───────────────────────────────────────────────

        private Panel MakeInputRow(string icon, out Label iconLabel, out TextBox textBox)
        {
            var row = new Panel
            {
                Dock      = DockStyle.Top,
                Height    = 36,
                BackColor = Color.Transparent
            };
            iconLabel = new Label
            {
                Text      = icon,
                AutoSize  = false,
                Width     = 30,
                Height    = 26,
                Location  = new Point(18, 5),
                TextAlign = ContentAlignment.MiddleCenter,
                ForeColor = AppColors.TextMuted,
                Font      = new Font("Segoe UI", 10F)
            };
            textBox = new TextBox
            {
                BackColor   = AppColors.InputBg,
                ForeColor   = AppColors.TextPrimary,
                BorderStyle = BorderStyle.FixedSingle,
                Font        = new Font("Segoe UI", 9.5F),
                Location    = new Point(52, 5),
                Width       = 200,
                Height      = 26
            };
            row.Controls.Add(iconLabel);
            row.Controls.Add(textBox);
            return row;
        }

        private void StyleInput(TextBox tb, string placeholder)
        {
            tb.ForeColor = AppColors.TextSecondary;
            tb.GotFocus  += (s, e) => { if (tb.ForeColor == AppColors.TextSecondary) { tb.Text = ""; tb.ForeColor = AppColors.TextPrimary; } };
            tb.LostFocus += (s, e) => { if (string.IsNullOrWhiteSpace(tb.Text)) { tb.ForeColor = AppColors.TextSecondary; } };
        }

        private Button MakeAccentButton(string text, Color backColor)
        {
            var btn = new Button
            {
                Text      = text,
                BackColor = backColor,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Dock      = DockStyle.Top,
                Height    = 36,
                Font      = new Font("Segoe UI", 10F, FontStyle.Bold),
                Cursor    = Cursors.Hand
            };
            btn.FlatAppearance.BorderSize  = 0;
            btn.FlatAppearance.MouseOverBackColor = ControlPaint.Light(backColor, 0.1f);
            return btn;
        }

        private Button MakeTabButton(string text)
        {
            var btn = new Button
            {
                Text      = text,
                Width     = 90,
                Height    = 32,
                BackColor = Color.Transparent,
                ForeColor = AppColors.TextSecondary,
                FlatStyle = FlatStyle.Flat,
                Font      = new Font("Segoe UI", 8.5F),
                Cursor    = Cursors.Hand
            };
            btn.FlatAppearance.BorderSize = 0;
            return btn;
        }

        private Panel MakeSeparator()
        {
            return new Panel
            {
                Dock      = DockStyle.Top,
                Height    = 1,
                BackColor = AppColors.Border
            };
        }

        private Label MakeInfoLabel(string text)
        {
            return new Label
            {
                Text      = text,
                ForeColor = AppColors.TextSecondary,
                Font      = new Font("Segoe UI", 8.5F),
                AutoSize  = false,
                Dock      = DockStyle.Top,
                Height    = 22,
                TextAlign = ContentAlignment.MiddleLeft,
                Padding   = new Padding(18, 0, 0, 0),
                BackColor = Color.Transparent
            };
        }

        private Panel MakeTrafficDot(Color color, Point location)
        {
            var p = new Panel
            {
                BackColor = color,
                Size      = new Size(12, 12),
                Location  = location
            };
            MakeCircle(p);
            return p;
        }

        private void MakeCircle(Panel p)
        {
            // Dùng Region để bo tròn
            p.Paint += (s, e) =>
            {
                var c = (Panel)s;
                using (var path = new System.Drawing.Drawing2D.GraphicsPath())
                {
                    path.AddEllipse(0, 0, c.Width - 1, c.Height - 1);
                    c.Region = new Region(path);
                }
            };
        }

        /// <summary>Workaround để có padding trong TextBox WinForms</summary>
        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wp, IntPtr lp);
        private void ApplyPaddingHack(TextBox tb)
        {
            // EM_SETMARGINS = 0xD3
            tb.HandleCreated += (s, e) =>
                SendMessage(tb.Handle, 0xD3, new IntPtr(3), new IntPtr((6 << 16) | 6));
        }

        private void SwitchTab(int index)
        {
            rtbConsole.Visible = (index == 0);
            lstHistory.Visible = (index == 1);
            rtbJson.Visible    = (index == 2);

            Color active   = AppColors.Accent;
            Color inactive = Color.Transparent;

            btnTabConsole.BackColor = index == 0 ? active : inactive;
            btnTabHistory.BackColor = index == 1 ? active : inactive;
            btnTabJson.BackColor    = index == 2 ? active : inactive;

            btnTabConsole.ForeColor = index == 0 ? Color.White : AppColors.TextSecondary;
            btnTabHistory.ForeColor = index == 1 ? Color.White : AppColors.TextSecondary;
            btnTabJson.ForeColor    = index == 2 ? Color.White : AppColors.TextSecondary;

            // Bring visible tab to front
            if (index == 0) rtbConsole.BringToFront();
            else if (index == 1) lstHistory.BringToFront();
            else rtbJson.BringToFront();
        }

        #endregion
    }
}
