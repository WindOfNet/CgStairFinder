using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace CgStairFinder
{
    /// <summary>
    /// 一組介面配色 (淺色 / 深色各一組)
    /// </summary>
    internal sealed class Palette
    {
        public Color Background;     // 視窗底色
        public Color Surface;        // 卡片、清單、按鈕的底色
        public Color SurfaceHover;
        public Color SurfacePressed;
        public Color Border;
        public Color Text;
        public Color SubtleText;
        public Color Accent;         // 主要按鈕、連結
        public Color AccentHover;
        public Color Danger;         // 停止偵測
        public Color DangerHover;
        public Color Success;        // 偵測中狀態
        public float TintRatio;      // 清單底色混入樓梯顏色的比例 (深色模式要高一點才看得出來)
    }

    /// <summary>
    /// 介面配色與共用繪圖工具 (接近 Windows 11 Fluent 樣式)
    /// - 主視窗配色依 <see cref="Current"/> 切換淺色 / 深色
    /// - 小地圖是固定的深色卡片, 兩種模式共用, 切換時不用重建地圖點陣圖
    /// - 樓梯顏色 (上樓紅 / 下樓綠 / 傳送洋紅) 主視窗清單與小地圖共用
    /// </summary>
    internal static class Theme
    {
        public static readonly Palette Light = new Palette
        {
            Background = Color.FromArgb(243, 243, 243),
            Surface = Color.White,
            SurfaceHover = Color.FromArgb(234, 234, 234),
            SurfacePressed = Color.FromArgb(222, 222, 222),
            Border = Color.FromArgb(214, 214, 214),
            Text = Color.FromArgb(27, 27, 27),
            SubtleText = Color.FromArgb(110, 110, 110),
            Accent = Color.FromArgb(0, 103, 192),
            AccentHover = Color.FromArgb(0, 90, 168),
            Danger = Color.FromArgb(196, 43, 28),
            DangerHover = Color.FromArgb(168, 36, 24),
            Success = Color.FromArgb(16, 124, 16),
            TintRatio = 0.12f,
        };

        public static readonly Palette Dark = new Palette
        {
            Background = Color.FromArgb(32, 32, 32),
            Surface = Color.FromArgb(45, 45, 45),
            SurfaceHover = Color.FromArgb(55, 55, 55),
            SurfacePressed = Color.FromArgb(65, 65, 65),
            Border = Color.FromArgb(68, 68, 68),
            Text = Color.FromArgb(240, 240, 240),
            SubtleText = Color.FromArgb(160, 160, 160),
            Accent = Color.FromArgb(0, 120, 212),
            AccentHover = Color.FromArgb(16, 132, 224),
            Danger = Color.FromArgb(196, 43, 28),
            DangerHover = Color.FromArgb(214, 60, 44),
            Success = Color.FromArgb(108, 203, 95),
            TintRatio = 0.22f,
        };

        /// <summary>目前使用的配色</summary>
        public static Palette Current { get; private set; } = Light;

        public static bool IsDark => Current == Dark;

        public static void SetDark(bool dark) => Current = dark ? Dark : Light;

        #region 小地圖 (深色卡片, 兩種模式共用)

        public static readonly Color MapBackground = Color.FromArgb(28, 33, 42);   // 卡片底色, 也是未探索格子的顏色
        public static readonly Color MapBorder = Color.FromArgb(56, 64, 78);       // 卡片外框與地圖範圍框
        public static readonly Color MapWalkable = Color.FromArgb(226, 231, 238);
        public static readonly Color MapWall = Color.FromArgb(88, 98, 116);
        public static readonly Color MapText = Color.FromArgb(205, 211, 221);
        public static readonly Color MapSubtleText = Color.FromArgb(128, 137, 152);
        public static readonly Color Player = Color.FromArgb(56, 189, 248);

        // 地圖物件: NPC 橘 / 其他玩家 紫 / 寵物 青綠 / 道具 (寶箱) 黃 / 其他 灰
        // 避開樓梯 (紅 / 綠)、傳送 (洋紅)、自己 (天藍) 的顏色
        public static readonly Color ObjectNpc = Color.FromArgb(249, 115, 22);
        public static readonly Color ObjectPlayer = Color.FromArgb(167, 139, 250);
        public static readonly Color ObjectPet = Color.FromArgb(45, 212, 191);
        public static readonly Color ObjectItem = Color.FromArgb(250, 204, 21);
        public static readonly Color ObjectOther = Color.FromArgb(160, 160, 160);

        public static Color GetObjectColor(MapObjectType type)
        {
            switch (type)
            {
                case MapObjectType.Npc: return ObjectNpc;
                case MapObjectType.Player: return ObjectPlayer;
                case MapObjectType.Pet: return ObjectPet;
                case MapObjectType.Item: return ObjectItem;
                default: return ObjectOther;
            }
        }

        #endregion

        #region 樓梯

        // 上樓紅 / 下樓綠 / 可移動灰 / 傳送洋紅
        public static readonly Color StairUp = Color.FromArgb(220, 38, 38);
        public static readonly Color StairDown = Color.FromArgb(22, 163, 74);
        public static readonly Color StairJump = Color.FromArgb(120, 120, 120);
        public static readonly Color StairUnknown = Color.FromArgb(160, 160, 160);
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
        /// 清單底色: 目前配色的卡片底色混入一點樓梯顏色
        /// </summary>
        public static Color GetStairTint(StairType type) => Blend(Current.Surface, GetStairColor(type), Current.TintRatio);

        /// <summary>
        /// 清單中的類型文字顏色: 深色模式下調亮, 文字才看得清楚
        /// </summary>
        public static Color GetStairTextColor(StairType type)
        {
            var color = GetStairColor(type);
            return IsDark ? Blend(color, Color.White, 0.35f) : color;
        }

        #endregion

        public static Color Blend(Color from, Color to, float ratio)
        {
            return Color.FromArgb(
                (int)Math.Round(from.R + (to.R - from.R) * ratio),
                (int)Math.Round(from.G + (to.G - from.G) * ratio),
                (int)Math.Round(from.B + (to.B - from.B) * ratio));
        }

        #region 圖示字型

        /// <summary>
        /// Windows 內建的圖示字型: Windows 11 為 Segoe Fluent Icons, Windows 10 為 Segoe MDL2 Assets (字碼相同).
        /// 都沒有時為 null, 按鈕只顯示文字
        /// </summary>
        public static readonly string IconFontFamily = FindIconFont();

        static string FindIconFont()
        {
            using (var fonts = new InstalledFontCollection())
            {
                var names = fonts.Families.Select(f => f.Name).ToList();
                return new[] { "Segoe Fluent Icons", "Segoe MDL2 Assets" }.FirstOrDefault(names.Contains);
            }
        }

        // Segoe 圖示字碼
        public const string GlyphPlay = "";
        public const string GlyphStop = "";
        public const string GlyphSwitchWindow = "";   // OpenInNewWindow
        public const string GlyphLog = "";            // History
        public const string GlyphFolder = "";
        public const string GlyphMoon = "";           // QuietHours: 切換到深色
        public const string GlyphSun = "";            // Brightness: 切換到淺色
        public const string GlyphChevronDown = "";
        public const string GlyphPin = "";            // 未釘選: 按一下維持在最上層
        public const string GlyphPinned = "";         // 已釘選

        #endregion

        /// <summary>
        /// 圓角矩形路徑
        /// </summary>
        public static GraphicsPath RoundedRect(RectangleF rect, float radius)
        {
            var path = new GraphicsPath();
            var d = Math.Min(radius * 2, Math.Min(rect.Width, rect.Height));
            if (d <= 0)
            {
                path.AddRectangle(rect);
                return path;
            }
            path.AddArc(rect.X, rect.Y, d, d, 180, 90);
            path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
            path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
            path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        /// <summary>
        /// 填滿圓角矩形並畫外框 (border 為 Color.Empty 時不畫框)
        /// </summary>
        public static void FillRounded(Graphics g, RectangleF rect, float radius, Color fill, Color border)
        {
            var smoothing = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            // 外框畫在半像素內, 避免被裁掉
            var r = new RectangleF(rect.X + 0.5f, rect.Y + 0.5f, rect.Width - 1, rect.Height - 1);
            using (var path = RoundedRect(r, radius))
            using (var brush = new SolidBrush(fill))
            {
                g.FillPath(brush, path);
                if (border != Color.Empty)
                {
                    using (var pen = new Pen(border))
                    {
                        g.DrawPath(pen, path);
                    }
                }
            }
            g.SmoothingMode = smoothing;
        }

        #region 標題列深色模式

        [DllImport("dwmapi.dll")]
        static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

        const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;          // Windows 10 20H1 以後
        const int DWMWA_USE_IMMERSIVE_DARK_MODE_BEFORE_20H1 = 19;

        /// <summary>
        /// 讓標題列跟著深色 / 淺色模式; 舊版 Windows 不支援時忽略
        /// </summary>
        public static void ApplyTitleBar(Form form)
        {
            if (!form.IsHandleCreated)
            {
                return;
            }
            var value = IsDark ? 1 : 0;
            try
            {
                if (DwmSetWindowAttribute(form.Handle, DWMWA_USE_IMMERSIVE_DARK_MODE, ref value, sizeof(int)) != 0)
                {
                    DwmSetWindowAttribute(form.Handle, DWMWA_USE_IMMERSIVE_DARK_MODE_BEFORE_20H1, ref value, sizeof(int));
                }
            }
            catch (DllNotFoundException) { }
            catch (EntryPointNotFoundException) { }
        }

        #endregion
    }
}
