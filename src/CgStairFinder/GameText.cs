using System;
using System.Text;

namespace CgStairFinder
{
    /// <summary>
    /// 遊戲記憶體中的字串 (e.g. 地圖名稱)
    /// 遊戲客戶端以 Big5 編碼, 與這台電腦的系統字碼頁無關; 不能用 Encoding.Default,
    /// 否則在簡體 / 英文等非繁體中文的 Windows 上 (e.g. 用 Locale Emulator 開遊戲) 會變成亂碼
    /// </summary>
    internal static class GameText
    {
        public static readonly Encoding Big5 = Encoding.GetEncoding(950);

        /// <summary>
        /// 以 Big5 解碼, 遇到 0 結尾即停止
        /// </summary>
        public static string Decode(byte[] bytes)
        {
            if (bytes == null)
            {
                return string.Empty;
            }

            var length = Array.IndexOf(bytes, (byte)0);
            return Big5.GetString(bytes, 0, length < 0 ? bytes.Length : length);
        }
    }
}
