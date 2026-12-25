using System.Drawing.Drawing2D;

namespace PhoneBridge;

sealed partial class BridgeForm
{
    static readonly Color Ink = Color.FromArgb(19, 37, 63);
    static readonly Color Muted = Color.FromArgb(76, 95, 119);
    static readonly Color Blue = Color.FromArgb(35, 84, 217);
    static readonly Color Pale = Color.FromArgb(237, 242, 255);
    static readonly Color Border = Color.FromArgb(220, 228, 239);

    static Label Caption(string name, float size, bool bold = false) => new()
    {
        Name = name, AutoSize = false, ForeColor = Ink, BackColor = Color.Transparent,
        Font = new Font("Segoe UI", size, bold ? FontStyle.Bold : FontStyle.Regular),
        TextAlign = ContentAlignment.MiddleLeft, UseMnemonic = false
    };

    readonly Label brand = Caption("brand", 17, true), status = Caption("status", 16, true),
        detail = Caption("detail", 10), port = Caption("port", 10, true),
        addressLabel = Caption("addressLabel", 10, true), offline = Caption("offline", 10),
        keyLabel = Caption("keyLabel", 10, true), guideTitle = Caption("guideTitle", 13, true),
        safety = Caption("safety", 9.5f);
    readonly Choice languageEn = new("english"), languageKo = new("korean"),
        refresh = new("refresh"), copy = new("copyKey"), show = new("showKey");
    readonly Choice[] tabs = [new("openTab"), new("copyTab"), new("helpTab")];
    readonly ComboBox address = new()
    {
        Name = "address", DropDownStyle = ComboBoxStyle.DropDownList,
        Font = new Font("Consolas", 11), ForeColor = Ink, FlatStyle = FlatStyle.Flat
    };
    readonly TextBox keyBox = new()
    {
        Name = "key", ReadOnly = true, Multiline = true, BorderStyle = BorderStyle.None, BackColor = Color.White,
        ForeColor = Ink, Font = new Font("Consolas", 9.5f), ShortcutsEnabled = true
    };
    readonly TextBox guide = new()
    {
        Name = "guide", ReadOnly = true, Multiline = true, BorderStyle = BorderStyle.None,
        BackColor = Color.White, ForeColor = Ink, ScrollBars = ScrollBars.Vertical, Font = new Font("Segoe UI", 10.5f)
    };
    readonly System.Windows.Forms.Timer resetCopy = new() { Interval = 1800 };

    void InitializeView()
    {
        SuspendLayout();
        AutoScaleMode = AutoScaleMode.None;
        DoubleBuffered = true;
        BackColor = Color.FromArgb(245, 248, 253);
        StartPosition = FormStartPosition.CenterScreen;
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        brand.Text = "Phone Bridge";
        languageEn.Text = "English";
        languageKo.Text = "한국어";
        status.ForeColor = Color.White;
        port.TextAlign = ContentAlignment.MiddleRight;
        port.ForeColor = detail.ForeColor = Color.FromArgb(191, 215, 255);
        safety.ForeColor = Muted;
        offline.ForeColor = Color.FromArgb(160, 65, 25);
        resetCopy.Tick += (_, _) => { resetCopy.Stop(); copy.Text = T("Copy key", "키 복사"); };
        Controls.AddRange([brand, languageEn, languageKo, status, detail, port, addressLabel, address,
            offline, refresh, keyLabel, keyBox, show, copy, guideTitle, .. tabs, guide, safety]);
        for (int i = 0; i < Controls.Count; i++) Controls[i].TabIndex = i;
        MinimumSize = SizeFromClientSize(new Size(Px(744), Px(500)));
        ClientSize = new Size(Px(800), Math.Min(Px(670), Screen.FromControl(this).WorkingArea.Height - Px(60)));
        Resize += (_, _) => LayoutView();
        DpiChanged += (_, _) => LayoutView();
        LayoutView();
        ResumeLayout();
    }

    int Px(int logical) => (int)Math.Round(logical * DeviceDpi / 96f);

    void LayoutView()
    {
        int w = (int)Math.Round(ClientSize.Width * 96d / DeviceDpi);
        int h = (int)Math.Round(ClientSize.Height * 96d / DeviceDpi);
        void Place(Control c, int x, int y, int width, int height) =>
            c.SetBounds(Px(x), Px(y), Px(Math.Max(width, 1)), Px(Math.Max(height, 1)));
        SuspendLayout();
        Place(brand, 73, 12, 295, 46);
        Place(languageEn, w - 207, 17, 90, 35);
        Place(languageKo, w - 111, 17, 87, 35);
        Place(status, 82, 80, w - 260, 35);
        Place(detail, 84, 116, w - 260, 24);
        Place(port, w - 185, 92, 137, 35);
        Place(addressLabel, 44, 172, 115, 44);
        Place(address, 159, 181, w - 328, 30);
        Place(offline, 159, 172, w - 328, 44);
        Place(refresh, w - 144, 177, 100, 35);
        Place(keyLabel, 44, 229, 115, 44);
        Place(keyBox, 159, revealed ? 235 : 243, w - 375, 36);
        Place(show, w - 209, 234, 66, 35);
        Place(copy, w - 137, 234, 93, 35);
        Place(guideTitle, 25, 297, w - 50, 38);
        int segment = (w - 64) / 3;
        for (int i = 0; i < 3; i++)
            Place(tabs[i], 24 + (segment + 8) * i, 340, segment, 39);
        Place(guide, 44, 409, w - 79, h - 468);
        Place(safety, 26, h - 41, w - 52, 35);
        ResumeLayout();
        Invalidate(true);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        int w = ClientSize.Width;
        void Card(int top, int height, Color fill, bool border = false)
        {
            using var shape = new GraphicsPath();
            shape.AddRoundedRectangle(new Rectangle(Px(24), Px(top), w - Px(48), height),
                new Size(Px(13), Px(13)));
            using var brush = new SolidBrush(fill);
            g.FillPath(brush, shape);
            if (!border) return;
            using var outline = new Pen(Border, Math.Max(1, Px(1)));
            g.DrawPath(outline, shape);
        }
        if (Icon != null) g.DrawIcon(Icon, new Rectangle(Px(24), Px(16), Px(38), Px(38)));
        Card(68, Px(84), Ink);
        Color indicator = state == "failed" ? Color.Salmon
            : state == "starting" || address.Items.Count == 0 ? Color.Gold : Color.FromArgb(77, 229, 183);
        using var glow = new SolidBrush(Color.FromArgb(45, indicator));
        using var dot = new SolidBrush(indicator);
        g.FillEllipse(glow, Px(43), Px(97), Px(26), Px(26));
        g.FillEllipse(dot, Px(50), Px(104), Px(12), Px(12));
        Card(164, Px(118), Color.White, true);
        using var line = new Pen(Border);
        g.DrawLine(line, Px(44), Px(223), w - Px(44), Px(223));
        if (ClientSize.Height > Px(435)) Card(391, ClientSize.Height - Px(435), Color.White, true);
    }

    sealed class Choice : Button
    {
        bool selected;
        [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
        public bool Selected
        {
            set { selected = value; AccessibleDescription = value ? Text : null; Invalidate(); }
        }

        public Choice(string name)
        {
            Name = name;
            Font = new Font("Segoe UI", 10, FontStyle.Bold);
            Cursor = Cursors.Hand;
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            UseVisualStyleBackColor = false;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var radius = Math.Max(5, DeviceDpi / 12);
            using var shape = new GraphicsPath();
            shape.AddRoundedRectangle(new Rectangle(0, 0, Width - 1, Height - 1), new Size(radius, radius));
            bool hover = ClientRectangle.Contains(PointToClient(MousePosition));
            using var fill = new SolidBrush(selected ? Blue : hover ? Color.FromArgb(218, 228, 255) : Pale);
            g.FillPath(fill, shape);
            var color = selected ? Color.White : Blue;
            TextRenderer.DrawText(g, Text, Font, ClientRectangle, color,
                TextFormatFlags.VerticalCenter | TextFormatFlags.HorizontalCenter | TextFormatFlags.NoPrefix);
            if (Focused && ShowFocusCues)
                ControlPaint.DrawFocusRectangle(g, Rectangle.Inflate(ClientRectangle, -4, -4), color, fill.Color);
        }
    }
}
