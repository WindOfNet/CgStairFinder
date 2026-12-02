using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;

namespace CgStairFinder
{
    /// <summary>
    /// 遊戲視窗下拉選單的資料與選取規則 (定期自動更新, 取代原本的「刷新」按鈕)
    /// 下拉選單第 0 項固定是「不選擇視窗」, 之後依序是各遊戲行程
    /// </summary>
    internal static class GameWindowList
    {
        /// <summary>支援的遊戲客戶端行程名稱</summary>
        public static readonly string[] ProcessNames = { "bluecg", "bluehd", "cg" };

        public static List<Process> GetGameProcesses() => ProcessNames.SelectMany(Process.GetProcessesByName).ToList();

        /// <summary>
        /// 清單內容的識別字串 (行程 id + 視窗標題). 與上次相同時不重建下拉選單, 避免閃爍;
        /// 視窗標題含目前地圖名稱, 換地圖時會改變, 選單顯示的文字也要跟著更新
        /// </summary>
        public static string GetSignature(IEnumerable<Process> processes)
        {
            return string.Join("\n", processes.Select(p => $"{p.Id}\t{GetTitle(p)}"));
        }

        static string GetTitle(Process process)
        {
            try
            {
                return process.MainWindowTitle;
            }
            catch (InvalidOperationException)
            {
                return string.Empty; // 行程剛好結束
            }
        }

        /// <summary>
        /// 重建清單後要選取的項目 (0 = 不選擇視窗, i + 1 = processIds[i])
        /// - 原本選的遊戲還在: 繼續選它
        /// - 原本選的遊戲已關閉: 改選第一個遊戲, 沒有遊戲時選「不選擇視窗」
        /// - 原本是「不選擇視窗」: 上次清單沒有任何遊戲 (使用者沒得選) 而現在有時, 自動選第一個遊戲; 否則尊重使用者的選擇
        /// </summary>
        /// <param name="selectedProcessId">目前選取的遊戲行程 id, 選「不選擇視窗」時為 null</param>
        /// <param name="previousGameCount">上次清單中的遊戲數量</param>
        /// <param name="processIds">新清單的遊戲行程 id</param>
        public static int ChooseSelectedIndex(int? selectedProcessId, int previousGameCount, IList<int> processIds)
        {
            if (selectedProcessId.HasValue)
            {
                var index = processIds.IndexOf(selectedProcessId.Value);
                if (index >= 0)
                {
                    return index + 1;
                }
                return processIds.Count > 0 ? 1 : 0;
            }

            return previousGameCount == 0 && processIds.Count > 0 ? 1 : 0;
        }
    }
}
