using System;
using System.Collections.Generic;

namespace CgStairFinder
{
    /// <summary>
    /// 地圖物件的種類 (物件表 +0x114 的值)
    /// </summary>
    public enum MapObjectType
    {
        Other,
        Npc,     // 0x1000
        Player,  // 0x100 其他玩家 (自己的角色不在物件表裡)
        Pet,     // 0x200 跟著玩家的寵物
        Item     // 0x400 地上的道具 / 寶箱
    }

    /// <summary>
    /// 伺服器送來的動態物件 (NPC / 玩家 / 寵物 / 道具 / 寶箱).
    /// 這些物件不在地圖檔裡, 只能從遊戲記憶體讀取, 而且伺服器只會送玩家附近的物件
    /// </summary>
    public class MapObject
    {
        public string Name { get; set; }
        public int East { get; set; }
        public int South { get; set; }
        public MapObjectType Type { get; set; }
        public int GraphicId { get; set; }
    }

    /// <summary>
    /// 從遊戲記憶體的物件表讀取地圖物件 (調查過程見 docs/object-detection-research.md)
    ///
    /// 物件表: 全域陣列, 每筆 <see cref="ENTRY_SIZE"/> bytes, 共 <see cref="ENTRY_COUNT"/> 筆, 位址見 <see cref="CgMemoryLayout.ObjectTableAddress"/>
    ///   +0x000 ushort  2 = 使用中 (物件消失後變 0, 其他欄位不會清除)
    ///   +0x004 int     伺服器物件 ID
    ///   +0x008 int     圖片編號
    ///   +0x054 Big5    名稱 (NPC / 玩家 / 寵物)
    ///   +0x0C9 Big5    名稱 (道具)
    ///   +0x114 int     種類, 見 <see cref="MapObjectType"/>
    ///   +0x11C uint    物件結構的指標 (物件消失後變 0)
    ///
    /// 物件結構 (堆積上):
    ///   +0x0C4 Big5    名稱 (寶箱的名稱只在這裡)
    ///   +0x274 float   東座標 * 64 (移動中會是小數)
    ///   +0x278 float   南座標 * 64
    /// </summary>
    internal static class MapObjectReader
    {
        internal const int ENTRY_SIZE = 0x13C;
        internal const int ENTRY_COUNT = 1000;
        internal const int OBJECT_SIZE = 0x27C; // 讀到座標為止

        const int ENTRY_STATE = 0x000;
        const int ENTRY_GRAPHIC = 0x008;
        const int ENTRY_NAME = 0x054;
        const int ENTRY_ITEM_NAME = 0x0C9;
        const int ENTRY_KIND = 0x114;
        const int ENTRY_OBJECT = 0x11C;
        const int OBJECT_NAME = 0x0C4;
        const int OBJECT_EAST = 0x274;
        const int OBJECT_SOUTH = 0x278;

        const ushort STATE_IN_USE = 2;
        const int NAME_LENGTH = 32;

        /// <summary>
        /// 讀取物件表中所有使用中的物件; 讀取失敗時回傳空清單 (物件只是附加資訊, 不影響樓梯偵測)
        /// </summary>
        public static IList<MapObject> Read(IntPtr hProcess, CgMemoryLayout layout)
        {
            var result = new List<MapObject>();
            var table = ProcessMemory.ReadBytes(hProcess, layout.ObjectTableAddress, ENTRY_SIZE * ENTRY_COUNT);
            if (table == null)
            {
                return result;
            }

            for (var i = 0; i < ENTRY_COUNT; i++)
            {
                var objectAddress = GetObjectAddress(table, i * ENTRY_SIZE);
                if (objectAddress == 0)
                {
                    continue;
                }

                var obj = ProcessMemory.ReadBytes(hProcess, objectAddress, OBJECT_SIZE);
                var mapObject = obj == null ? null : Parse(table, i * ENTRY_SIZE, obj);
                if (mapObject != null)
                {
                    result.Add(mapObject);
                }
            }
            return result;
        }

        /// <summary>
        /// 物件表中該筆對應的物件結構位址; 不是使用中的物件回傳 0
        /// </summary>
        internal static long GetObjectAddress(byte[] table, int offset)
        {
            if (BitConverter.ToUInt16(table, offset + ENTRY_STATE) != STATE_IN_USE)
            {
                return 0;
            }
            return BitConverter.ToUInt32(table, offset + ENTRY_OBJECT);
        }

        /// <summary>
        /// 由物件表的一筆 (table 從 offset 開始) 與它指向的物件結構組出物件;
        /// 沒有圖片 (遊戲中看不到的物件) 或座標不合理時回傳 null
        /// </summary>
        internal static MapObject Parse(byte[] table, int offset, byte[] obj)
        {
            var graphicId = BitConverter.ToInt32(table, offset + ENTRY_GRAPHIC);
            if (graphicId == 0)
            {
                return null;
            }

            var east = BitConverter.ToSingle(obj, OBJECT_EAST);
            var south = BitConverter.ToSingle(obj, OBJECT_SOUTH);
            // 讀到正在釋放 / 重新配置的物件時, 座標可能是垃圾值
            if (!IsValidCoordinate(east) || !IsValidCoordinate(south))
            {
                return null;
            }

            var type = GetType(BitConverter.ToInt32(table, offset + ENTRY_KIND));
            return new MapObject
            {
                Name = GetName(table, offset, obj, type),
                East = (int)(east / 64),
                South = (int)(south / 64),
                Type = type,
                GraphicId = graphicId
            };
        }

        static bool IsValidCoordinate(float value) => !float.IsNaN(value) && value >= 0 && value < 2000 * 64;

        static MapObjectType GetType(int kind)
        {
            switch (kind)
            {
                case 0x1000: return MapObjectType.Npc;
                case 0x100: return MapObjectType.Player;
                case 0x200: return MapObjectType.Pet;
                case 0x400: return MapObjectType.Item;
                default: return MapObjectType.Other;
            }
        }

        /// <summary>
        /// 名稱: 物件結構的名稱優先 (寶箱只有這裡有), 沒有時用物件表的名稱 (道具的名稱在另一個欄位)
        /// </summary>
        static string GetName(byte[] table, int offset, byte[] obj, MapObjectType type)
        {
            var name = DecodeName(obj, OBJECT_NAME);
            if (name.Length == 0)
            {
                name = DecodeName(table, offset + (type == MapObjectType.Item ? ENTRY_ITEM_NAME : ENTRY_NAME));
            }
            return name.Trim();
        }

        static string DecodeName(byte[] bytes, int offset)
        {
            var buffer = new byte[NAME_LENGTH];
            Array.Copy(bytes, offset, buffer, 0, Math.Min(NAME_LENGTH, bytes.Length - offset));
            return GameText.Decode(buffer);
        }
    }
}
