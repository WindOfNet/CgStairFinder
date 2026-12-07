using System;
using System.IO;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CgStairFinder.Tests
{
    [TestClass]
    public class CgMapDataTests
    {
        string tempDir;

        [TestInitialize]
        public void Init() => tempDir = MapFileBuilder.NewTempDirectory();

        [TestCleanup]
        public void Cleanup() => Directory.Delete(tempDir, true);

        CgMapData Load(MapFileBuilder builder) => CgMapData.Load(builder.Save(tempDir));

        [TestMethod]
        public void Load_讀取寬高與三層資料()
        {
            var builder = new MapFileBuilder(3, 2)
                .SetCell(2, 1, ground: 7, obj: 8, flag: 9)
                .SetCell(1, 0, ground: 4, obj: 5, flag: 6);

            var data = Load(builder);

            Assert.AreEqual(3, data.Width);
            Assert.AreEqual(2, data.Height);
            // 索引為 east + south * width
            Assert.AreEqual(7, data.Ground[2 + 1 * 3]);
            Assert.AreEqual((ushort)8, data.GetObject(2, 1));
            Assert.AreEqual((ushort)9, data.GetFlag(2, 1));
            Assert.AreEqual((ushort)5, data.GetObject(1, 0));
            Assert.AreEqual((ushort)6, data.GetFlag(1, 0));
        }

        [TestMethod]
        public void Load_檔案長度不足_拋出InvalidDataException()
        {
            var bytes = new MapFileBuilder(10, 10).ToBytes();
            Array.Resize(ref bytes, bytes.Length - 1); // 遊戲寫到一半的檔案
            var file = MapFileBuilder.SaveBytes(tempDir, "1.dat", bytes);

            Assert.ThrowsExactly<InvalidDataException>(() => CgMapData.Load(file));
        }

        [TestMethod]
        [DataRow(0, 5)]
        [DataRow(5, 0)]
        [DataRow(-1, 5)]
        public void Load_寬高不合理_拋出InvalidDataException(int width, int height)
        {
            var bytes = new MapFileBuilder(1, 1).ToBytes();
            BitConverter.GetBytes(width).CopyTo(bytes, 12);
            BitConverter.GetBytes(height).CopyTo(bytes, 16);
            var file = MapFileBuilder.SaveBytes(tempDir, "1.dat", bytes);

            Assert.ThrowsExactly<InvalidDataException>(() => CgMapData.Load(file));
        }

        [TestMethod]
        public void Load_檔案被其他程式開啟寫入中_仍可讀取()
        {
            // 遊戲執行中會同時寫入地圖檔, 讀檔時要允許共用寫入
            var file = new MapFileBuilder(4, 4).Save(tempDir);
            using (new FileStream(file.FullName, FileMode.Open, FileAccess.ReadWrite, FileShare.ReadWrite))
            {
                var data = CgMapData.Load(file);
                Assert.AreEqual(4, data.Width);
            }
        }

        [TestMethod]
        [DataRow((ushort)0x0000, (ushort)1, (ushort)0, MapCellType.Unexplored, DisplayName = "旗標為 0: 伺服器還沒送來的區塊")]
        [DataRow((ushort)0xC000, (ushort)0, (ushort)0, MapCellType.Unexplored, DisplayName = "地面 0: 沒資料")]
        [DataRow((ushort)0xC000, (ushort)100, (ushort)0, MapCellType.Unexplored, DisplayName = "地面 100: 地圖外的空地")]
        [DataRow((ushort)0xC100, (ushort)1, (ushort)0, MapCellType.Wall, DisplayName = "旗標 0xC1: 不可通行")]
        [DataRow((ushort)0xC200, (ushort)1, (ushort)0, MapCellType.Wall, DisplayName = "其他非 0xC0 的旗標: 不可通行")]
        [DataRow((ushort)0xC00A, (ushort)1, (ushort)0, MapCellType.Teleport, DisplayName = "低位元組 0x0A: 場景轉換")]
        [DataRow((ushort)0xC000, (ushort)1, (ushort)0, MapCellType.Walkable, DisplayName = "可通行且沒有物件")]
        [DataRow((ushort)0xC000, (ushort)1, (ushort)500, MapCellType.Wall, DisplayName = "可通行但有物件: 障礙物")]
        [DataRow((ushort)0xC000, (ushort)1, (ushort)199, MapCellType.Wall, DisplayName = "物件 199: 障礙物")]
        [DataRow((ushort)0xC000, (ushort)1, (ushort)200, MapCellType.Walkable, DisplayName = "物件 200: 不顯示的標記物件")]
        [DataRow((ushort)0xC000, (ushort)1, (ushort)265, MapCellType.Walkable, DisplayName = "物件 265: 不顯示的標記物件")]
        [DataRow((ushort)0xC000, (ushort)1, (ushort)266, MapCellType.Wall, DisplayName = "物件 266: 障礙物")]
        public void GetCellType_依旗標地面物件判斷格子類型(ushort flag, ushort ground, ushort obj, MapCellType expected)
        {
            var data = Load(new MapFileBuilder(2, 2).SetCell(1, 1, ground: ground, obj: obj, flag: flag));

            Assert.AreEqual(expected, data.GetCellType(1, 1));
        }

        // 實際編號: 17089 牆壁 (0), 17111 地毯 (45), 15000 迷宮碎石 (1), 5001 護城河的水 (0), 1215 地板 (1)
        static GraphicPassability RealFlags() => GraphicPassabilityTests.Build(
            (17089, 0), (17111, 45), (15000, 1), (5001, 0), (1215, 1), (2, 0), (200, 1));

        [TestMethod]
        [DataRow((ushort)0xC000, (ushort)1215, (ushort)0, MapCellType.Walkable, DisplayName = "地板, 沒有物件")]
        [DataRow((ushort)0xC000, (ushort)1215, (ushort)17089, MapCellType.Wall, DisplayName = "物件旗標 0 (牆壁): 障礙物")]
        [DataRow((ushort)0xC000, (ushort)1215, (ushort)17111, MapCellType.Walkable, DisplayName = "物件旗標非 0 (地毯): 可通行")]
        [DataRow((ushort)0xC000, (ushort)1215, (ushort)15000, MapCellType.Walkable, DisplayName = "迷宮地上的碎石: 可通行")]
        [DataRow((ushort)0xC000, (ushort)1215, (ushort)2, MapCellType.Wall, DisplayName = "物件 2 (佔多格物件的其他格): 障礙物")]
        [DataRow((ushort)0xC000, (ushort)5001, (ushort)0, MapCellType.Wall, DisplayName = "地面旗標 0 (水面): 障礙物")]
        [DataRow((ushort)0xC000, (ushort)5001, (ushort)17111, MapCellType.Wall, DisplayName = "水面上的可通行物件: 仍是障礙物")]
        [DataRow((ushort)0xC000, (ushort)9999, (ushort)0, MapCellType.Walkable, DisplayName = "查不到的地面: 可通行")]
        [DataRow((ushort)0xC000, (ushort)1215, (ushort)500, MapCellType.Wall, DisplayName = "查不到的物件: 照舊當障礙物")]
        [DataRow((ushort)0xC000, (ushort)1215, (ushort)250, MapCellType.Walkable, DisplayName = "查不到的標記物件: 照舊可通行")]
        [DataRow((ushort)0xC100, (ushort)1215, (ushort)17111, MapCellType.Wall, DisplayName = "旗標 0xC1 仍是障礙物")]
        [DataRow((ushort)0xC00A, (ushort)5001, (ushort)17089, MapCellType.Teleport, DisplayName = "場景轉換優先")]
        [DataRow((ushort)0x0000, (ushort)5001, (ushort)17089, MapCellType.Unexplored, DisplayName = "未探索優先")]
        public void GetCellType_有圖片通行旗標_依圖片判斷(ushort flag, ushort ground, ushort obj, MapCellType expected)
        {
            var file = new MapFileBuilder(2, 2).SetCell(1, 1, ground: ground, obj: obj, flag: flag).Save(tempDir);
            var data = CgMapData.Load(file, RealFlags());

            Assert.AreEqual(expected, data.GetCellType(1, 1));
        }

        [TestMethod]
        public void GetCellType_地圖的編號大多在加200000的一組_改查那一組()
        {
            // 5001 在原本的一組是水 (障礙), 加 200000 後是可通行的地板; 地圖其他格都只在加 200000 的一組查得到
            var flags = GraphicPassabilityTests.Build((5001, 0), (205001, 1), (223042, 1), (223043, 1));
            var builder = new MapFileBuilder(3, 1)
                .SetCell(0, 0, ground: 23042)
                .SetCell(1, 0, ground: 5001)
                .SetCell(2, 0, ground: 23043);

            var data = CgMapData.Load(builder.Save(tempDir), flags);

            Assert.AreEqual(MapCellType.Walkable, data.GetCellType(1, 0));
        }
    }
}
