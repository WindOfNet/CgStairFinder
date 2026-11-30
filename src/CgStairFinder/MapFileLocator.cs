using System;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;

namespace CgStairFinder
{
    /// <summary>
    /// 從遊戲行程記憶體找出當前地圖檔路徑 (e.g. map\0\1500.dat)
    /// 該字串位於主執行緒堆疊上, 位址會隨系統/啟動環境變動, 因此用掃描的方式尋找, 找到後快取位址
    /// </summary>
    internal class MapFileLocator
    {
        #region dll import
        [StructLayout(LayoutKind.Sequential)]
        private struct MEMORY_BASIC_INFORMATION
        {
            public IntPtr BaseAddress;
            public IntPtr AllocationBase;
            public uint AllocationProtect;
            public IntPtr RegionSize;
            public uint State;
            public uint Protect;
            public uint Type;
        }

        [DllImport("kernel32.dll")]
        private static extern IntPtr VirtualQueryEx(IntPtr hProcess, IntPtr lpAddress, out MEMORY_BASIC_INFORMATION lpBuffer, IntPtr dwLength);
        [DllImport("kernel32.dll")]
        private static extern bool ReadProcessMemory(IntPtr hProcess, IntPtr lpBaseAddress, byte[] lpBuffer, IntPtr nSize, out IntPtr lpNumberOfBytesRead);
        #endregion

        const uint MEM_COMMIT = 0x1000;
        const uint MEM_PRIVATE = 0x20000;
        const uint PAGE_READWRITE = 0x04;
        const long SCAN_LIMIT = 0x80000000L; // 遊戲是 32 位元行程
        const int MAX_PATH_LENGTH = 32;

        static readonly Regex mapFilePattern = new Regex(@"^map\\(\d+\\)?\d+\.dat$", RegexOptions.IgnoreCase);
        static readonly byte[] prefix = Encoding.ASCII.GetBytes(@"map\");

        int? cachedProcessId;
        long cachedAddress;

        /// <summary>
        /// 取得當前地圖檔相對路徑, 找不到時回傳 null
        /// </summary>
        public string GetMapFilePath(int processId, IntPtr hProcess)
        {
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

        private static string ReadPathAt(IntPtr hProcess, long address)
        {
            var buffer = new byte[MAX_PATH_LENGTH];
            if (!ReadProcessMemory(hProcess, new IntPtr(address), buffer, new IntPtr(buffer.Length), out _))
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
            long address = 0;
            var mbiSize = new IntPtr(Marshal.SizeOf(typeof(MEMORY_BASIC_INFORMATION)));

            while (address < SCAN_LIMIT &&
                   VirtualQueryEx(hProcess, new IntPtr(address), out var mbi, mbiSize) != IntPtr.Zero)
            {
                var regionSize = mbi.RegionSize.ToInt64();
                if (regionSize <= 0)
                {
                    break;
                }

                if (mbi.State == MEM_COMMIT && mbi.Type == MEM_PRIVATE && mbi.Protect == PAGE_READWRITE)
                {
                    var found = ScanRegion(hProcess, address, regionSize);
                    if (found.HasValue)
                    {
                        return found;
                    }
                }

                address += regionSize;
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
                if (!ReadProcessMemory(hProcess, new IntPtr(regionStart + offset), buffer, new IntPtr(size), out var read))
                {
                    continue;
                }

                var count = (int)read.ToInt64();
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
