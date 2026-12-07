using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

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
        /// 地圖物件種類的顯示文字 (小地圖圖例)
        /// </summary>
        public static string GetObjectTypeText(MapObjectType type)
        {
            switch (type)
            {
                case MapObjectType.Npc: return "NPC";
                case MapObjectType.Player: return "玩家";
                case MapObjectType.Pet: return "寵物";
                case MapObjectType.Item: return "道具";
                default: return "其他";
            }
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

        const string RELEASE_URL = "https://github.com/WindOfNet/CgStairFinder/releases/latest";

        /// <summary>
        /// 匯出紀錄的文字: 每張地圖一段, 標題列為時間 / 地圖名稱 / 檔案, 之後每個樓梯或傳送點各一行, 段落間空一行
        /// <code>
        /// 2026-12-02 10:30:15  某某迷宮  map\1\3\2855.dat
        ///   上樓　  東 12, 南 34
        ///   可移動  東 56, 南 78
        ///   傳送　  東 40, 南 14
        /// </code>
        /// </summary>
        public static string FormatDetectLogs(IEnumerable<DetectLog> logs)
        {
            // 類型文字長度不一 (上樓 / 可移動), 用全形空白補齊, 記事本中座標才會對齊
            var typeWidth = Enum.GetValues(typeof(StairType)).Cast<StairType>().Max(t => CgStair.Translate(t).Length);

            var sb = new StringBuilder();
            foreach (var log in logs.OrderBy(x => x.DetectTime))
            {
                var title = string.IsNullOrEmpty(log.MapName) ? "" : $"  {log.MapName}";
                sb.AppendLine($"{log.DetectTime:yyyy-MM-dd HH:mm:ss}{title}  {log.MapCode}");

                // 依類型排序 (上樓 > 下樓 > 可移動 > 不明 > 傳送), 同類型維持原本的順序
                foreach (var point in log.CgStairs.OrderBy(a => a.Type))
                {
                    sb.AppendLine($"  {CgStair.Translate(point.Type).PadRight(typeWidth, '　')}  東 {point.East}, 南 {point.South}");
                }
                sb.AppendLine();
            }

            sb.AppendLine();
            sb.AppendLine($"powered by CgStairFinder ({RELEASE_URL})");
            return sb.ToString();
        }

        /// <summary>
        /// 狀態卡片第二行: 人物座標與地圖檔, e.g. 東 25, 南 18 · map\1\3\1399.dat; 沒有座標時只顯示地圖檔
        /// </summary>
        public static string GetStatusDetail(System.Drawing.Point? player, string relativePath)
        {
            return player.HasValue
                ? $"東 {player.Value.X}, 南 {player.Value.Y} · {relativePath}"
                : relativePath;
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
