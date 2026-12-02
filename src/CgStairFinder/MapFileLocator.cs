using System;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace CgStairFinder
{
    /// <summary>
    /// 從遊戲行程記憶體找出當前地圖檔路徑 (e.g. map\0\1500.dat, map\1\3\2855.dat)
    ///
    /// 1. 優先讀取 <see cref="CgMemoryLayout"/> 以特徵碼找到的全域變數, 依遊戲的規則組出路徑
    /// 2. 特徵碼找不到時 (例如客戶端版本不同), 改為掃描堆疊/堆積中的路徑字串, 找到後依 process id 快取位址.
    ///    這個方式抓的是第一個符合的字串, 記憶體中若殘留舊地圖的路徑可能會抓錯, 只當作備案
    /// </summary>
    internal class MapFileLocator
    {
        const long SCAN_LIMIT = 0x80000000L; // 遊戲是 32 位元行程
        const int MAX_PATH_LENGTH = 32;

        static readonly Regex mapFilePattern = new Regex(@"^map\\(\d+\\)*\d+\.dat$", RegexOptions.IgnoreCase);
        static readonly byte[] prefix = Encoding.ASCII.GetBytes(@"map\");

        int? cachedProcessId;
        long cachedAddress;

        /// <summary>
        /// 取得當前地圖檔相對路徑, 找不到時回傳 null
        /// </summary>
        public string GetMapFilePath(int processId, IntPtr hProcess, CgMemoryLayout layout)
        {
            if (layout.HasMapFileAddresses)
            {
                return BuildPathFromGlobals(hProcess, layout);
            }

            if (cachedProcessId == processId)
            {
                var path = ReadPathAt(hProcess, cachedAddress);
                if (path != null)
                {
                    return path;
                }
            }

            cachedProcessId = null;
            var address = Scan(hProcess);
            if (!address.HasValue)
            {
                return null;
            }

            cachedProcessId = processId;
            cachedAddress = address.Value;
            return ReadPathAt(hProcess, cachedAddress);
        }

        /// <summary>
        /// 依遊戲組路徑的規則 (sprintf "%s\%d\%d.dat" / "%s\%d\%d\%d.dat") 組出地圖檔路徑
        /// </summary>
        private static string BuildPathFromGlobals(IntPtr hProcess, CgMemoryLayout layout)
        {
            var floor = ProcessMemory.ReadInt32(hProcess, layout.MapFloorAddress.Value);
            var sub = ProcessMemory.ReadInt32(hProcess, layout.MapSubAddress.Value);
            var id = ProcessMemory.ReadInt32(hProcess, layout.MapIdAddress.Value);
            if (!floor.HasValue || !sub.HasValue || !id.HasValue)
            {
                return null;
            }

            return BuildMapPath(floor.Value, sub.Value, id.Value);
        }

        /// <summary>
        /// 遊戲組地圖檔路徑的規則: floor 為 0 時是 map\0\{id}.dat, 否則是 map\{floor}\{sub}\{id}.dat.
        /// 值不合理時 (還沒進入任何地圖, e.g. 登入畫面時編號為 0) 回傳 null
        /// </summary>
        internal static string BuildMapPath(int floor, int sub, int id)
        {
            if (floor < 0 || sub < 0 || id <= 0)
            {
                return null;
            }

            return floor == 0
                ? $@"map\0\{id}.dat"
                : $@"map\{floor}\{sub}\{id}.dat";
        }

        /// <summary>
        /// 是否為地圖檔相對路徑的格式 (map\數字\...\數字.dat, 不分大小寫)
        /// </summary>
        internal static bool IsMapFilePath(string path) => path != null && mapFilePattern.IsMatch(path);

        /// <summary>
        /// map 資料夾下的檔案轉成相對於遊戲目錄的路徑, 格式與 <see cref="BuildMapPath"/> 相同 (e.g. map\1\3\2855.dat)
        /// </summary>
        internal static string GetRelativeMapPath(string mapDirectory, string mapFilePath)
        {
            var dir = mapDirectory.TrimEnd('\\');
            if (!mapFilePath.StartsWith(dir + @"\", StringComparison.OrdinalIgnoreCase))
            {
                throw new ArgumentException($"{mapFilePath} 不在 {mapDirectory} 之下", nameof(mapFilePath));
            }
            return Path.Combine("map", mapFilePath.Substring(dir.Length + 1));
        }

        private static string ReadPathAt(IntPtr hProcess, long address)
        {
            var buffer = ProcessMemory.ReadBytes(hProcess, address, MAX_PATH_LENGTH);
            if (buffer == null)
            {
                return null;
            }

            var length = Array.IndexOf(buffer, (byte)0);
            if (length <= 0)
            {
                return null;
            }

            var path = Encoding.ASCII.GetString(buffer, 0, length);
            return mapFilePattern.IsMatch(path) ? path : null;
        }

        /// <summary>
        /// 掃描所有可讀寫的私有記憶體 (堆疊/堆積), 尋找 map\...dat 字串
        /// </summary>
        private static long? Scan(IntPtr hProcess)
        {
            foreach (var mbi in ProcessMemory.EnumRegions(hProcess, 0, SCAN_LIMIT))
            {
                if (mbi.State == ProcessMemory.MEM_COMMIT && mbi.Type == ProcessMemory.MEM_PRIVATE && mbi.Protect == ProcessMemory.PAGE_READWRITE)
                {
                    var found = ScanRegion(hProcess, mbi.BaseAddress.ToInt64(), mbi.RegionSize.ToInt64());
                    if (found.HasValue)
                    {
                        return found;
                    }
                }
            }

            return null;
        }

        private static long? ScanRegion(IntPtr hProcess, long regionStart, long regionSize)
        {
            const int chunkSize = 1024 * 1024;
            var buffer = new byte[chunkSize + MAX_PATH_LENGTH];

            for (long offset = 0; offset < regionSize; offset += chunkSize)
            {
                var size = (int)Math.Min(chunkSize + MAX_PATH_LENGTH, regionSize - offset);
                var count = ProcessMemory.Read(hProcess, regionStart + offset, buffer, 0, size);
                if (count == 0)
                {
                    continue;
                }

                for (var i = 0; i + prefix.Length <= count; i++)
                {
                    if (!StartsWithPrefix(buffer, i) || (i > 0 && buffer[i - 1] != 0))
                    {
                        continue;
                    }

                    var end = Array.IndexOf(buffer, (byte)0, i, Math.Min(MAX_PATH_LENGTH, count - i));
                    if (end < 0)
                    {
                        continue;
                    }

                    var path = Encoding.ASCII.GetString(buffer, i, end - i);
                    if (mapFilePattern.IsMatch(path))
                    {
                        return regionStart + offset + i;
                    }
                }
            }

            return null;
        }

        private static bool StartsWithPrefix(byte[] buffer, int index)
        {
            for (var j = 0; j < prefix.Length; j++)
            {
                var b = buffer[index + j];
                // 'M' / 'm', 'A' / 'a', 'P' / 'p' 不分大小寫
                if (j < 3 ? (b | 0x20) != prefix[j] : b != prefix[j])
                {
                    return false;
                }
            }
            return true;
        }
    }
}
