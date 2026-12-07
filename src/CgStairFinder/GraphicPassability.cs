using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace CgStairFinder
{
    /// <summary>
    /// 地圖圖片 (地面 / 物件) 能不能通行, 讀自遊戲目錄的 bin\GraphicInfo*.bin
    ///
    /// GraphicInfo 每筆 40 bytes: +28 佔地 東 / +29 佔地 南 (byte), +30 通行旗標 (byte, 0 = 障礙, 其他值 = 可通行),
    /// +36 地圖編號 (uint, 地圖檔物件層 / 地面層存的就是這個編號).
    /// 實測: 牆壁、建築、雕像為 0; 地毯、迷宮地上的碎石、骨頭為 1 (或 2 / 44 / 45); 護城河、水池的地面也是 0.
    ///
    /// 地圖檔的編號只有 ushort, 部分新地圖的圖片登錄在 EX 檔, 編號為「地圖檔的值 + 200000」.
    /// 用哪一組無法從檔頭判斷, 由 <see cref="UsesOffset"/> 依整張地圖的命中率推測.
    /// </summary>
    public class GraphicPassability
    {
        internal const int RECORD_SIZE = 40;
        internal const uint OFFSET = 200000;

        const byte UNKNOWN = 0, WALKABLE = 1, BLOCKED = 2;

        // 地圖編號 0 ~ 65535 與 200000 ~ 265535 兩組; 同一個編號出現多次時以先讀到的為準
        readonly byte[] normal = new byte[ushort.MaxValue + 1];
        readonly byte[] offset = new byte[ushort.MaxValue + 1];

        /// <summary>讀到的圖片筆數 (只算地圖檔用得到的兩組編號)</summary>
        public int Count { get; private set; }

        internal void Add(uint mapId, byte flag)
        {
            byte[] table;
            uint index;
            if (mapId <= ushort.MaxValue)
            {
                table = normal;
                index = mapId;
            }
            else if (mapId >= OFFSET && mapId - OFFSET <= ushort.MaxValue)
            {
                table = offset;
                index = mapId - OFFSET;
            }
            else
            {
                return;
            }

            if (mapId != 0 && table[index] == UNKNOWN)
            {
                table[index] = flag == 0 ? BLOCKED : WALKABLE;
                Count++;
            }
        }

        /// <summary>
        /// 加入 GraphicInfo 檔中連續的多筆資料 (length 為 byte 數, 不足一筆的尾端忽略)
        /// </summary>
        internal void AddRecords(byte[] buffer, int length)
        {
            for (var i = 0; i + RECORD_SIZE <= length; i += RECORD_SIZE)
            {
                Add(BitConverter.ToUInt32(buffer, i + 36), buffer[i + 30]);
            }
        }

        /// <summary>
        /// 圖片能不能通行; 兩組編號都查不到時回傳 null
        /// </summary>
        public bool? IsWalkable(ushort id, bool useOffset)
        {
            var value = (useOffset ? offset : normal)[id];
            if (value == UNKNOWN)
            {
                value = (useOffset ? normal : offset)[id];
            }
            return value == UNKNOWN ? (bool?)null : value == WALKABLE;
        }

        /// <summary>
        /// 這張地圖的圖片編號是否要加 <see cref="OFFSET"/>: 比較兩組編號各查得到幾格, 取查得到較多的一組
        /// </summary>
        public bool UsesOffset(ushort[] ground, ushort[] objects)
        {
            int normalHits = 0, offsetHits = 0;
            foreach (var layer in new[] { ground, objects })
            {
                foreach (var id in layer)
                {
                    if (id == 0)
                    {
                        continue;
                    }
                    if (normal[id] != UNKNOWN) normalHits++;
                    if (offset[id] != UNKNOWN) offsetHits++;
                }
            }
            return offsetHits > normalHits;
        }

        /// <summary>
        /// 讀取遊戲目錄下的 GraphicInfo; 找不到或讀取失敗時回傳 null (小地圖改用舊的判斷方式)
        /// </summary>
        public static GraphicPassability TryLoad(string cgDir)
        {
            try
            {
                var files = GetInfoFiles(Path.Combine(cgDir, "bin")).ToList();
                if (files.Count == 0)
                {
                    return null;
                }

                var result = new GraphicPassability();
                var buffer = new byte[RECORD_SIZE * 16384];
                foreach (var file in files)
                {
                    using (var stream = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite, 4096, FileOptions.SequentialScan))
                    {
                        int length;
                        while ((length = ReadFull(stream, buffer)) > 0)
                        {
                            result.AddRecords(buffer, length);
                        }
                    }
                }
                return result.Count > 0 ? result : null;
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is ArgumentException || ex is NotSupportedException)
            {
                return null;
            }
        }

        static int ReadFull(Stream stream, byte[] buffer)
        {
            var total = 0;
            int read;
            while (total < buffer.Length && (read = stream.Read(buffer, total, buffer.Length - total)) > 0)
            {
                total += read;
            }
            return total;
        }

        static readonly Regex baseFileName = new Regex(@"^GraphicInfo_\d+\.bin$", RegexOptions.IgnoreCase);

        /// <summary>
        /// 要讀取的 GraphicInfo 檔, 依優先順序: bin 底下的主檔 (GraphicInfo_數字.bin) → bin 底下其他的 → Puk2 / Puk3 等資料夾.
        /// ga、seasonal 等資料夾是其他用途的圖檔, 不讀取
        /// </summary>
        internal static IEnumerable<string> GetInfoFiles(string binDir)
        {
            if (!Directory.Exists(binDir))
            {
                return Enumerable.Empty<string>();
            }

            // *.bin 也會比對到 .bin2 等副檔名, 另外檢查
            IEnumerable<string> Find(string dir) => Directory.GetFiles(dir, "GraphicInfo*.bin")
                .Where(f => string.Equals(Path.GetExtension(f), ".bin", StringComparison.OrdinalIgnoreCase))
                .OrderBy(f => baseFileName.IsMatch(Path.GetFileName(f)) ? 0 : 1)
                .ThenBy(f => Path.GetFileName(f), StringComparer.OrdinalIgnoreCase);

            return Find(binDir).Concat(Directory.GetDirectories(binDir, "Puk*")
                .OrderBy(d => d, StringComparer.OrdinalIgnoreCase)
                .SelectMany(Find))
                .ToList();
        }
    }
}
