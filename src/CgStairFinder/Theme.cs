using System.Drawing;
using System.Windows.Forms;

namespace CgStairFinder
{
    /// <summary>
    /// 介面配色 (淺色, 接近 Windows 11 樣式); 主視窗與小地圖共用樓梯顏色
    /// </summary>
    internal static class Theme
    {
        public static readonly Color Background = Color.FromArgb(243, 243, 243);
        public static readonly Color Surface = Color.White;
        public static readonly Color Border = Color.FromArgb(209, 209, 209);
        public static readonly Color SurfaceHover = Color.FromArgb(234, 234, 234);
        public static readonly Color SurfacePressed = Color.FromArgb(222, 222, 222);
        public static readonly Color Text = Color.FromArgb(27, 27, 27);
        public static readonly Color SubtleText = Color.FromArgb(110, 110, 110);

        public static readonly Color Accent = Color.FromArgb(0, 103, 192);
        public static readonly Color AccentHover = Color.FromArgb(0, 90, 168);
        public static readonly Color Danger = Color.FromArgb(196, 43, 28);
        public static readonly Color DangerHover = Color.FromArgb(168, 36, 24);

        // 樓梯: 上樓紅 / 下樓綠 / 可移動灰
        public static readonly Color StairUp = Color.FromArgb(220, 38, 38);
        public static readonly Color StairDown = Color.FromArgb(22, 163, 74);
        public static readonly Color StairJump = Color.FromArgb(120, 120, 120);
        public static readonly Color StairUnknown = Color.FromArgb(160, 160, 160);
        // 傳送點: 洋紅 (小地圖也用這個顏色)
        public static readonly Color Teleport = Color.FromArgb(217, 33, 217);

        public static Color GetStairColor(StairType type)
        {
            switch (type)
            {
                case StairType.Up: return StairUp;
                case StairType.Down: return StairDown;
                case StairType.Jump: return StairJump;
                case StairType.Teleport: return Teleport;
                default: return StairUnknown;
            }
        }

        /// <summary>
        /// 樓梯顏色的淡色版本, 用於清單底色
        /// </summary>
        public static Color GetStairTint(StairType type)
        {
            var c = GetStairColor(type);
            const float ratio = 0.12f;
            return Color.FromArgb(
                (int)(255 - (255 - c.R) * ratio),
                (int)(255 - (255 - c.G) * ratio),
                (int)(255 - (255 - c.B) * ratio));
        }

        /// <summary>
        /// 一般按鈕: 白底細框
        /// </summary>
        public static void StyleButton(Button button)
        {
            button.FlatStyle = FlatStyle.Flat;
            button.BackColor = Surface;
            button.ForeColor = Text;
            button.FlatAppearance.BorderColor = Border;
            button.FlatAppearance.MouseOverBackColor = SurfaceHover;
            button.FlatAppearance.MouseDownBackColor = SurfacePressed;
            button.Cursor = Cursors.Hand;
        }

        /// <summary>
        /// 主要按鈕: 實心色塊白字
        /// </summary>
        public static void StylePrimaryButton(Button button, Color color, Color hoverColor)
        {
            button.FlatStyle = FlatStyle.Flat;
            button.BackColor = color;
            button.ForeColor = Color.White;
            button.FlatAppearance.BorderSize = 0;
            button.FlatAppearance.MouseOverBackColor = hoverColor;
            button.FlatAppearance.MouseDownBackColor = hoverColor;
            button.Cursor = Cursors.Hand;
        }

        public static void StyleLink(LinkLabel link)
        {
            link.LinkColor = Accent;
            link.ActiveLinkColor = AccentHover;
            link.VisitedLinkColor = Accent;
            link.LinkBehavior = LinkBehavior.HoverUnderline;
        }
    }
}
