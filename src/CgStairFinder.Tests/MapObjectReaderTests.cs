using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CgStairFinder.Tests
{
    /// <summary>
    /// 物件表與物件結構的解析. 欄位偏移與數值取自執行中的 bluecg (里謝里雅堡)
    /// </summary>
    [TestClass]
    public class MapObjectReaderTests
    {
        const int KIND_NPC = 0x1000, KIND_PLAYER = 0x100, KIND_PET = 0x200, KIND_ITEM = 0x400;

        /// <summary>
        /// 物件表中的一筆 (放在 table 的第 index 筆)
        /// </summary>
        static void WriteEntry(byte[] table, int index, ushort state, int graphicId, int kind, uint objectAddress,
            string entryName = null, string itemName = null)
        {
            var offset = index * MapObjectReader.ENTRY_SIZE;
            BitConverter.GetBytes(state).CopyTo(table, offset + 0x000);
            BitConverter.GetBytes(1).CopyTo(table, offset + 0x002);
            BitConverter.GetBytes(graphicId).CopyTo(table, offset + 0x008);
            BitConverter.GetBytes(kind).CopyTo(table, offset + 0x114);
            BitConverter.GetBytes(objectAddress).CopyTo(table, offset + 0x11C);
            if (entryName != null)
            {
                GameText.Big5.GetBytes(entryName).CopyTo(table, offset + 0x054);
            }
            if (itemName != null)
            {
                GameText.Big5.GetBytes(itemName).CopyTo(table, offset + 0x0C9);
            }
        }

        static byte[] BuildObject(float east, float south, string name = null)
        {
            var obj = new byte[MapObjectReader.OBJECT_SIZE];
            BitConverter.GetBytes(east).CopyTo(obj, 0x274);
            BitConverter.GetBytes(south).CopyTo(obj, 0x278);
            if (name != null)
            {
                GameText.Big5.GetBytes(name).CopyTo(obj, 0x0C4);
            }
            return obj;
        }

        static byte[] NewTable(int count = 3) => new byte[MapObjectReader.ENTRY_SIZE * count];

        [TestMethod]
        public void GetObjectAddress_使用中_回傳物件指標()
        {
            var table = NewTable();
            WriteEntry(table, 1, 2, 14059, KIND_NPC, 0x3ADACC0);

            Assert.AreEqual(0x3ADACC0L, MapObjectReader.GetObjectAddress(table, MapObjectReader.ENTRY_SIZE));
        }

        [TestMethod]
        public void GetObjectAddress_物件已消失_回傳0()
        {
            // 實測: 道具被撿走後狀態變 0, 其他欄位 (名稱 / 圖片) 仍留著
            var table = NewTable();
            WriteEntry(table, 0, 0, 26225, KIND_ITEM, 0x3B1A580, itemName: "生命力回復藥 （400）");

            Assert.AreEqual(0L, MapObjectReader.GetObjectAddress(table, 0));
        }

        [TestMethod]
        public void Parse_NPC_名稱座標種類()
        {
            var table = NewTable();
            WriteEntry(table, 0, 2, 14059, KIND_NPC, 0x3ADACC0, entryName: "法蘭城士兵");

            var o = MapObjectReader.Parse(table, 0, BuildObject(31 * 64, 85 * 64, "法蘭城士兵"));

            Assert.AreEqual("法蘭城士兵", o.Name);
            Assert.AreEqual(31, o.East);
            Assert.AreEqual(85, o.South);
            Assert.AreEqual(MapObjectType.Npc, o.Type);
            Assert.AreEqual(14059, o.GraphicId);
        }

        [TestMethod]
        [DataRow(KIND_PLAYER, MapObjectType.Player)]
        [DataRow(KIND_PET, MapObjectType.Pet)]
        [DataRow(KIND_ITEM, MapObjectType.Item)]
        [DataRow(0x800, MapObjectType.Other)]
        public void Parse_種類(int kind, MapObjectType expected)
        {
            var table = NewTable();
            WriteEntry(table, 0, 2, 100, kind, 1);

            Assert.AreEqual(expected, MapObjectReader.Parse(table, 0, BuildObject(64, 64, "x")).Type);
        }

        [TestMethod]
        public void Parse_寶箱_名稱只在物件結構()
        {
            var table = NewTable();
            WriteEntry(table, 0, 2, 27894, KIND_ITEM, 1);

            var o = MapObjectReader.Parse(table, 0, BuildObject(23 * 64, 22 * 64, "寶箱"));

            Assert.AreEqual("寶箱", o.Name);
            Assert.AreEqual(MapObjectType.Item, o.Type);
        }

        [TestMethod]
        public void Parse_物件結構沒有名稱_道具用物件表的道具名稱()
        {
            var table = NewTable();
            WriteEntry(table, 0, 2, 26225, KIND_ITEM, 1, itemName: "生命力回復藥 （400）");

            Assert.AreEqual("生命力回復藥 （400）", MapObjectReader.Parse(table, 0, BuildObject(33 * 64, 89 * 64)).Name);
        }

        [TestMethod]
        public void Parse_物件結構沒有名稱_NPC用物件表的名稱()
        {
            var table = NewTable();
            WriteEntry(table, 0, 2, 14008, KIND_NPC, 1, entryName: "接力受理報名");

            Assert.AreEqual("接力受理報名", MapObjectReader.Parse(table, 0, BuildObject(32 * 64, 70 * 64)).Name);
        }

        [TestMethod]
        public void Parse_移動中的小數座標_取整數格子()
        {
            var table = NewTable();
            WriteEntry(table, 0, 2, 100, KIND_PLAYER, 1);

            var o = MapObjectReader.Parse(table, 0, BuildObject(40 * 64 + 31.5f, 77 * 64 + 10f, "玩家"));

            Assert.AreEqual(40, o.East);
            Assert.AreEqual(77, o.South);
        }

        [TestMethod]
        public void Parse_沒有圖片_不顯示()
        {
            // 實測有圖片編號 0、沒有名稱的物件, 遊戲中看不到
            var table = NewTable();
            WriteEntry(table, 0, 2, 0, KIND_NPC, 1);

            Assert.IsNull(MapObjectReader.Parse(table, 0, BuildObject(28 * 64, 87 * 64)));
        }

        [TestMethod]
        [DataRow(float.NaN)]
        [DataRow(-64f)]
        [DataRow(1e30f)]
        public void Parse_座標不合理_不顯示(float east)
        {
            var table = NewTable();
            WriteEntry(table, 0, 2, 100, KIND_NPC, 1);

            Assert.IsNull(MapObjectReader.Parse(table, 0, BuildObject(east, 64, "x")));
        }
    }
}
