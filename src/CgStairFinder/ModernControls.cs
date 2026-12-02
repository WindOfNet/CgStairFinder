using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace CgStairFinder
{
    public enum ButtonKind
    {
        Normal,   // 卡片底色 + 細框
        Primary,  // 主要動作: 藍色實心
        Danger,   // 停止: 紅色實心
        Subtle,   // 無框, 滑鼠移入才顯示底色 (e.g. 遊戲目錄、深色模式切換)
    }

    /// <summary>
    /// 扁平圓角按鈕, 可加上 Segoe 圖示字元; 顏色取自 <see cref="Theme.Current"/>
    /// </summary>
    public class ModernButton : Button
    {
        ButtonKind kind = ButtonKind.Normal;
        string iconGlyph;
        bool isChecked;
        bool hover, pressed;

        public ModernButton()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            FlatStyle = FlatStyle.Flat;
            Cursor = Cursors.Hand;
        }

        [DefaultValue(ButtonKind.Normal)]
        public ButtonKind Kind
        {
            get => kind;
            set { kind = value; Invalidate(); }
        }

        /// <summary>Segoe 圖示字元 (見 Theme.Glyph*), null 表示不顯示圖示</summary>
        [DefaultValue(null)]
        public string IconGlyph
        {
            get => iconGlyph;
            set { iconGlyph = value; Invalidate(); }
        }

        /// <summary>開關型按鈕的「開啟」狀態 (e.g. 維持在最上層): 以淡藍底與藍色圖示標示</summary>
        [DefaultValue(false)]
        public bool Checked
        {
            get => isChecked;
            set { isChecked = value; Invalidate(); }
        }

        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; pressed = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left) { pressed = true; Invalidate(); } base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { pressed = false; Invalidate(); base.OnMouseUp(e); }

        void GetColors(out Color back, out Color fore, out Color border)
        {
            var p = Theme.Current;
            border = Color.Empty;
            switch (kind)
            {
                case ButtonKind.Primary:
                    back = hover ? p.AccentHover : p.Accent;
                    fore = Color.White;
                    break;
                case ButtonKind.Danger:
                    back = hover ? p.DangerHover : p.Danger;
                    fore = Color.White;
                    break;
                case ButtonKind.Subtle:
                    back = pressed ? p.SurfacePressed : hover ? p.SurfaceHover : p.Background;
                    fore = p.Text;
                    break;
                default:
                    back = pressed ? p.SurfacePressed : hover ? p.SurfaceHover : p.Surface;
                    fore = p.Text;
                    border = p.Border;
                    break;
            }
            if (isChecked && (kind == ButtonKind.Normal || kind == ButtonKind.Subtle))
            {
                back = Theme.Blend(p.Background, p.Accent, hover ? 0.28f : 0.18f);
                fore = IsDarkAccentText(p) ? Theme.Blend(p.Accent, Color.White, 0.45f) : p.Accent;
            }
            if (!Enabled)
            {
                back = Theme.Blend(back, p.Background, 0.5f);
                fore = p.SubtleText;
            }
        }

        // 深色模式下藍色文字在深色底上太暗, 要調亮
        static bool IsDarkAccentText(Palette p) => p == Theme.Dark;

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(Parent?.BackColor ?? Theme.Current.Background);
            GetColors(out var back, out var fore, out var border);
            Theme.FillRounded(g, ClientRectangle, 5, back, border);

            // 內容: [圖示] 文字, 依 TextAlign 置左或置中
            const TextFormatFlags flags = TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix;
            var hasIcon = !string.IsNullOrEmpty(iconGlyph) && Theme.IconFontFamily != null;
            using (var iconFont = hasIcon ? new Font(Theme.IconFontFamily, Font.Size + 1) : null)
            {
                var iconSize = hasIcon ? TextRenderer.MeasureText(g, iconGlyph, iconFont, Size.Empty, flags) : Size.Empty;
                var gap = hasIcon && Text.Length > 0 ? 6 : 0;
                var maxTextWidth = Width - 20 - iconSize.Width - gap;
                var textSize = TextRenderer.MeasureText(g, Text, Font, Size.Empty, flags);
                var textWidth = Math.Min(textSize.Width, Math.Max(0, maxTextWidth));
                var contentWidth = iconSize.Width + gap + textWidth;

                var x = TextAlign == ContentAlignment.MiddleLeft || TextAlign == ContentAlignment.TopLeft || TextAlign == ContentAlignment.BottomLeft
                    ? 10
                    : (Width - contentWidth) / 2;
                if (hasIcon)
                {
                    TextRenderer.DrawText(g, iconGlyph, iconFont, new Rectangle(x, 0, iconSize.Width, Height), fore, flags | TextFormatFlags.VerticalCenter);
                    x += iconSize.Width + gap;
                }
                TextRenderer.DrawText(g, Text, Font, new Rectangle(x, 0, textWidth, Height), fore,
                    flags | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            }

            if (Focused && ShowFocusCues)
            {
                var r = ClientRectangle;
                r.Inflate(-3, -3);
                ControlPaint.DrawFocusRectangle(g, r);
            }
        }
    }

    /// <summary>
    /// 扁平下拉選單: 本體 (外框、文字、下拉箭頭) 以 UserPaint 完全自行繪製, 展開的選單項目以目前配色繪製 (DropDownList 樣式).
    /// 不能只在 WM_PAINT 之後疊畫: DrawToBitmap 等其他繪製路徑會露出系統樣式
    /// </summary>
    public class FlatComboBox : ComboBox
    {
        public FlatComboBox()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            DrawMode = DrawMode.OwnerDrawFixed;
            DropDownStyle = ComboBoxStyle.DropDownList;
            FlatStyle = FlatStyle.Flat;
            ItemHeight = 22;
        }

        // 狀態改變時本體要重畫
        protected override void OnSelectedIndexChanged(EventArgs e) { base.OnSelectedIndexChanged(e); Invalidate(); }
        protected override void OnEnabledChanged(EventArgs e) { base.OnEnabledChanged(e); Invalidate(); }
        protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
        protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }
        protected override void OnDropDown(EventArgs e) { base.OnDropDown(e); Invalidate(); }
        protected override void OnDropDownClosed(EventArgs e) { base.OnDropDownClosed(e); Invalidate(); }

        protected override void OnDrawItem(DrawItemEventArgs e)
        {
            if (e.Index < 0)
            {
                return;
            }
            var p = Theme.Current;
            var selected = (e.State & DrawItemState.Selected) != 0 && (e.State & DrawItemState.ComboBoxEdit) == 0;
            using (var brush = new SolidBrush(selected ? Theme.Blend(p.Surface, p.Accent, 0.25f) : p.Surface))
            {
                e.Graphics.FillRectangle(brush, e.Bounds);
            }
            var r = e.Bounds;
            r.X += 6;
            TextRenderer.DrawText(e.Graphics, GetItemText(Items[e.Index]), Font, r, p.Text,
                TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
        }

        /// <summary>
        /// 本體: 圓角外框 + 目前選項文字 + 下拉箭頭 (停用時也保持可讀)
        /// </summary>
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            {
                var p = Theme.Current;
                var back = Enabled ? (Focused || DroppedDown ? p.SurfaceHover : p.Surface) : p.Background;
                g.Clear(Parent?.BackColor ?? p.Background);
                Theme.FillRounded(g, ClientRectangle, 5, back, p.Border);

                var fore = Enabled ? p.Text : p.SubtleText;
                var textRect = new Rectangle(8, 0, Width - 34, Height);
                TextRenderer.DrawText(g, SelectedIndex >= 0 ? GetItemText(SelectedItem) : "", Font, textRect, fore,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);

                var chevronRect = new Rectangle(Width - 26, 0, 20, Height);
                if (Theme.IconFontFamily != null)
                {
                    using (var iconFont = new Font(Theme.IconFontFamily, 8f))
                    {
                        TextRenderer.DrawText(g, Theme.GlyphChevronDown, iconFont, chevronRect, p.SubtleText,
                            TextFormatFlags.VerticalCenter | TextFormatFlags.HorizontalCenter | TextFormatFlags.NoPadding);
                    }
                }
                else
                {
                    TextRenderer.DrawText(g, "▾", Font, chevronRect, p.SubtleText, TextFormatFlags.VerticalCenter | TextFormatFlags.HorizontalCenter);
                }
            }
        }
    }

    /// <summary>
    /// 頂部狀態卡片: 偵測狀態標籤 (● 偵測中 / 已停止)、目前地圖名稱 (大字)、細節 (座標與地圖檔)
    /// </summary>
    public class StatusCard : Control
    {
        bool detecting;
        string title = "尚未開始偵測";
        string detail = "選擇遊戲視窗後按「開始偵測」";

        public StatusCard()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        }

        public bool Detecting => detecting;
        public string Title => title;
        public string Detail => detail;

        public void ShowDetecting(string mapTitle, string mapDetail)
        {
            if (detecting && title == mapTitle && detail == mapDetail)
            {
                return; // 每 500ms 更新一次, 沒變就不重畫
            }
            detecting = true;
            title = mapTitle;
            detail = mapDetail;
            Invalidate();
        }

        public void ShowIdle()
        {
            detecting = false;
            title = "尚未開始偵測";
            detail = "選擇遊戲視窗後按「開始偵測」";
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            var p = Theme.Current;
            g.Clear(Parent?.BackColor ?? p.Background);
            Theme.FillRounded(g, ClientRectangle, 6, p.Surface, p.Border);

            const TextFormatFlags flags = TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis;
            var x = 12;
            var y = 10;

            // 狀態標籤: 圓點 + 文字, 外圍淡色膠囊
            var statusText = detecting ? "偵測中" : "已停止";
            var statusColor = detecting ? p.Success : p.SubtleText;
            using (var smallFont = new Font(Font.FontFamily, Font.Size - 0.5f))
            {
                // 寬度用含邊距的量測值 (NoPadding 量出來的中文寬度偏窄, 最後一個字會超出底色)
                var textSize = TextRenderer.MeasureText(g, statusText, smallFont);
                var pill = new Rectangle(x, y, 18 + textSize.Width + 4, textSize.Height + 4);
                Theme.FillRounded(g, pill, pill.Height / 2f, Theme.Blend(p.Surface, statusColor, 0.14f), Color.Empty);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using (var dot = new SolidBrush(statusColor))
                {
                    g.FillEllipse(dot, pill.X + 8, pill.Y + pill.Height / 2f - 3.5f, 7, 7);
                }
                g.SmoothingMode = SmoothingMode.Default;
                TextRenderer.DrawText(g, statusText, smallFont, new Rectangle(pill.X + 16, pill.Y, pill.Width - 16, pill.Height), statusColor,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
                y = pill.Bottom + 6;
            }

            using (var titleFont = new Font(Font.FontFamily, Font.Size + 3, FontStyle.Bold))
            {
                var height = TextRenderer.MeasureText(g, "國", titleFont, Size.Empty, flags).Height;
                TextRenderer.DrawText(g, title, titleFont, new Rectangle(x, y, Width - x * 2, height), p.Text, flags);
                y += height + 3;
            }
            TextRenderer.DrawText(g, detail, Font, new Rectangle(x, y, Width - x * 2, Height - y), p.SubtleText, flags);
        }
    }
}
