using System;
using System.IO;

namespace CgStairFinder
{
    /// <summary>
    /// 小地圖上每一格的種類
    /// </summary>
    public enum MapCellType
    {
        Unexplored, // 未探索 (沒有地圖資料, 或地圖外的空地)
        Walkable,   // 已探索, 可通行
        Wall,       // 已探索, 不可通行 (牆壁 / 障礙物)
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
        // 地面編號 0 = 沒資料, 100 = 地圖外的黑色空地 (實測 2855.dat)
        const ushort GROUND_NONE = 0;
        const ushort GROUND_VOID = 100;
        // 物件編號 200~265 為不顯示的標記物件, 不視為障礙物
        const ushort OBJECT_HIDDEN_MIN = 200;
        const ushort OBJECT_HIDDEN_MAX = 265;

        public int Width { get; private set; }  // 東
        public int Height { get; private set; } // 南
        public ushort[] Ground { get; private set; }
        public ushort[] Objects { get; private set; }
        public ushort[] Flags { get; private set; }

        // 圖片的通行旗標 (null = 沒有讀到 GraphicInfo, 用舊的判斷方式); useOffset 見 GraphicPassability.UsesOffset
        GraphicPassability passability;
        bool useOffset;

        /// <summary>
        /// 讀取地圖檔; passability 為圖片的通行旗標, 沒有時物件一律視為障礙物 (標記物件除外)
        /// </summary>
        public static CgMapData Load(FileInfo file, GraphicPassability passability = null)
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
                var data = new CgMapData
                {
                    Width = width,
                    Height = height,
                    Ground = ReadLayer(br, count),
                    Objects = ReadLayer(br, count),
                    Flags = ReadLayer(br, count),
                    passability = passability
                };
                data.useOffset = passability != null && passability.UsesOffset(data.Ground, data.Objects);
                return data;
            }
        }

        static ushort[] ReadLayer(BinaryReader br, int count)
        {
            var bytes = br.ReadBytes(count * 2);
            var layer = new ushort[count];
            Buffer.BlockCopy(bytes, 0, layer, 0, bytes.Length);
            return layer;
        }

        int IndexOf(int east, int south) => east + south * Width;

        public ushort GetFlag(int east, int south) => Flags[IndexOf(east, south)];

        public ushort GetObject(int east, int south) => Objects[IndexOf(east, south)];

        public MapCellType GetCellType(int east, int south)
        {
            var index = IndexOf(east, south);
            var flag = Flags[index];
            var ground = Ground[index];
            var obj = Objects[index];
            var high = flag >> 8;
            var low = flag & 0xFF;

            // 旗標為 0 = 伺服器還沒送來的區塊; 地面 100 = 地圖外的空地
            if (high == 0 || ground == GROUND_NONE || ground == GROUND_VOID)
            {
                return MapCellType.Unexplored;
            }
            // 牆壁 (0xC1) 與其他不是「可通行」的旗標, 一律視為不可通行
            if (high != FLAG_HIGH_WALKABLE)
            {
                return MapCellType.Wall;
            }
            if (low == FLAG_LOW_TRANSITION)
            {
                return MapCellType.Teleport;
            }
            // 城鎮 / 迷宮的旗標層大多全是「可通行」, 牆壁、建築、水面要看圖片本身的通行旗標
            // 地面: 水面等 (護城河、水池) 不可通行; 查不到的地面當作可通行
            if (passability?.IsWalkable(ground, useOffset) == false)
            {
                return MapCellType.Wall;
            }
            if (obj != 0 && IsBlockingObject(obj))
            {
                return MapCellType.Wall;
            }
            return MapCellType.Walkable;
        }

        /// <summary>
        /// 物件是否擋路. 佔多格的物件 (建築等), 其他格在地圖檔中標成物件 2, 它的旗標也是障礙
        /// </summary>
        bool IsBlockingObject(ushort obj)
        {
            var walkable = passability?.IsWalkable(obj, useOffset);
            if (walkable.HasValue)
            {
                return !walkable.Value;
            }
            // 沒有 GraphicInfo 或查不到: 牆壁 / 岩石等都放在物件層, 有物件就當作障礙物 (不顯示的標記物件除外)
            return obj < OBJECT_HIDDEN_MIN || obj > OBJECT_HIDDEN_MAX;
        }
    }
}
