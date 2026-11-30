using System;
using System.IO;

namespace CgStairFinder
{
    /// <summary>
    /// 小地圖上每一格的種類
    /// </summary>
    public enum MapCellType
    {
        Unexplored, // 未探索 (旗標為 0, 沒有地圖資料)
        Walkable,   // 已探索, 可通行
        Wall,       // 已探索, 不可通行
        Teleport    // 場景轉換點 (傳送)
    }

    /// <summary>
    /// 讀取地圖檔 (*.dat) 的三層資料: 地面 / 物件 / 旗標
    /// http://cgsword.com/filesystem_graphicmap.htm#mapdat
    /// </summary>
    public class CgMapData
    {
        const int HEADER_SIZE = 20;

        // 旗標層 高位元組: 0xC0 可通行, 0xC1 不可通行, 0 沒地圖
        const int FLAG_HIGH_WALKABLE = 0xC0;
        const int FLAG_HIGH_WALL = 0xC1;
        // 旗標層 低位元組: 0x0A 場景轉換 (49162), 0x03 迷宮樓梯 (49155)
        const int FLAG_LOW_TRANSITION = 0x0A;

        public int Width { get; private set; }  // 東
        public int Height { get; private set; } // 南
        public ushort[] Ground { get; private set; }
        public ushort[] Objects { get; private set; }
        public ushort[] Flags { get; private set; }

        public static CgMapData Load(FileInfo file)
        {
            using (var stream = file.Open(FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            using (var br = new BinaryReader(stream))
            {
                stream.Seek(12, SeekOrigin.Begin);
                var width = br.ReadInt32();
                var height = br.ReadInt32();
                if (width <= 0 || height <= 0 || (long)width * height * 6 + HEADER_SIZE > stream.Length)
                {
                    throw new InvalidDataException("地圖檔格式不正確");
                }

                var count = width * height;
                return new CgMapData
                {
                    Width = width,
                    Height = height,
                    Ground = ReadLayer(br, count),
                    Objects = ReadLayer(br, count),
                    Flags = ReadLayer(br, count)
                };
            }
        }

        static ushort[] ReadLayer(BinaryReader br, int count)
        {
            var bytes = br.ReadBytes(count * 2);
            var layer = new ushort[count];
            Buffer.BlockCopy(bytes, 0, layer, 0, bytes.Length);
            return layer;
        }

        public ushort GetFlag(int east, int south) => Flags[east + south * Width];

        public MapCellType GetCellType(int east, int south)
        {
            var flag = GetFlag(east, south);
            var high = flag >> 8;
            var low = flag & 0xFF;

            if (high == 0)
            {
                return MapCellType.Unexplored;
            }
            if (low == FLAG_LOW_TRANSITION)
            {
                return MapCellType.Teleport;
            }
            if (high == FLAG_HIGH_WALL)
            {
                return MapCellType.Wall;
            }
            if (high == FLAG_HIGH_WALKABLE)
            {
                return MapCellType.Walkable;
            }
            // 未知的旗標, 至少代表有地圖資料, 當作牆壁處理
            return MapCellType.Wall;
        }
    }
}
