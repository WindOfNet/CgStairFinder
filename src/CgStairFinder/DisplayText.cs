using System;

namespace CgStairFinder
{
    /// <summary>
    /// 畫面上顯示文字的規則 (不依賴 UI, 方便測試)
    /// </summary>
    internal static class DisplayText
    {
        public const string APP_TITLE = "CgStairFinder";
        const int PATH_DISPLAY_LENGTH = 16; // 路徑太長時只顯示最後幾個字

        // 遊戲畫面為 45 度菱形視角, 以「南」為 0 度、「東」為 90 度計算角度, 每 45 度一個方向
        static readonly string[] directionArrows = { "↘", "→", "↗", "↑", "↖", "←", "↙", "↓" };

        /// <summary>
        /// 樓梯相對於玩家的方向 (畫面上的箭頭)
        /// </summary>
        public static string GetDirectionArrow(int deltaEast, int deltaSouth)
        {
            var degrees = Math.Atan2(deltaEast, deltaSouth) / Math.PI * 180;
            var sector = (int)Math.Round(degrees / 45);
            return directionArrows[(sector % 8 + 8) % 8];
        }

        /// <summary>
        /// 路徑太長時只保留最後幾個字, 前面以 ... 表示
        /// </summary>
        public static string ShortenPath(string path)
        {
            return path.Length > PATH_DISPLAY_LENGTH + 2
                ? $"...{path.Substring(path.Length - PATH_DISPLAY_LENGTH)}"
                : path;
        }

        /// <summary>
        /// 偵測中的視窗標題: 顯示目前地圖, 多開時可分辨每個 CgStairFinder 在偵測哪張地圖
        /// e.g. CgStairFinder - 里謝里雅堡 (1500.dat), 沒有地圖名稱時只顯示檔名
        /// </summary>
        public static string GetDetectingTitle(string mapName, string mapFileName)
        {
            return string.IsNullOrEmpty(mapName)
                ? $"{APP_TITLE} - {mapFileName}"
                : $"{APP_TITLE} - {mapName} ({mapFileName})";
        }
    }
}
