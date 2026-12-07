using System;
using System.IO;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CgStairFinder.Tests
{
    /// <summary>
    /// 圖片通行旗標 (bin\GraphicInfo*.bin). 編號與旗標取自 bluecg 的實際檔案
    /// </summary>
    [TestClass]
    public class GraphicPassabilityTests
    {
        string cgDir;

        [TestInitialize]
        public void Init() => cgDir = MapFileBuilder.NewTempDirectory();

        [TestCleanup]
        public void Cleanup() => Directory.Delete(cgDir, true);

        /// <summary>
        /// GraphicInfo 的一筆: +30 通行旗標, +36 地圖編號 (其他欄位不影響)
        /// </summary>
        internal static byte[] Record(uint mapId, byte flag)
        {
            var record = new byte[GraphicPassability.RECORD_SIZE];
            BitConverter.GetBytes(12345).CopyTo(record, 0); // 圖片編號
            record[28] = 1; // 佔地 東
            record[29] = 1; // 佔地 南
            record[30] = flag;
            BitConverter.GetBytes(mapId).CopyTo(record, 36);
            return record;
        }

        internal static GraphicPassability Build(params (uint mapId, byte flag)[] records)
        {
            var passability = new GraphicPassability();
            foreach (var (mapId, flag) in records)
            {
                passability.Add(mapId, flag);
            }
            return passability;
        }

        void WriteInfo(string relativePath, params byte[][] records)
        {
            var path = Path.Combine(cgDir, "bin", relativePath);
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllBytes(path, records.SelectMany(r => r).ToArray());
        }

        [TestMethod]
        public void TryLoad_讀取通行旗標_0為障礙_其他值可通行()
        {
            WriteInfo("GraphicInfo_66.bin",
                Record(17089, 0),   // 牆壁
                Record(17111, 45),  // 地毯
                Record(10334, 2),
                Record(15000, 1));  // 迷宮地上的碎石

            var p = GraphicPassability.TryLoad(cgDir);

            Assert.AreEqual(false, p.IsWalkable(17089, false));
            Assert.AreEqual(true, p.IsWalkable(17111, false));
            Assert.AreEqual(true, p.IsWalkable(10334, false));
            Assert.AreEqual(true, p.IsWalkable(15000, false));
            Assert.IsNull(p.IsWalkable(9999, false), "查不到的編號");
            Assert.AreEqual(4, p.Count);
        }

        [TestMethod]
        public void TryLoad_同一個編號_以主檔為準()
        {
            WriteInfo("GraphicInfoEX_5.bin", Record(500, 0));
            WriteInfo("GraphicInfo_66.bin", Record(500, 1));
            WriteInfo(@"Puk2\GraphicInfo_PUK2_2.bin", Record(500, 0), Record(600, 0));

            var p = GraphicPassability.TryLoad(cgDir);

            Assert.AreEqual(true, p.IsWalkable(500, false));
            Assert.AreEqual(false, p.IsWalkable(600, false), "Puk 資料夾也要讀取");
        }

        [TestMethod]
        public void TryLoad_不讀ga與seasonal資料夾和其他副檔名()
        {
            WriteInfo("GraphicInfo_66.bin", Record(1, 1));
            WriteInfo(@"ga\graphicinfo_ga_99.bin", Record(700, 0));
            WriteInfo(@"seasonal\halloween\graphicinfo_ga_99.bin", Record(701, 0));
            WriteInfo("GraphicInfo_66.bin2", Record(702, 0));

            var p = GraphicPassability.TryLoad(cgDir);

            Assert.IsNull(p.IsWalkable(700, false));
            Assert.IsNull(p.IsWalkable(701, false));
            Assert.IsNull(p.IsWalkable(702, false));
        }

        [TestMethod]
        public void TryLoad_沒有bin資料夾或沒有資料_回傳null()
        {
            Assert.IsNull(GraphicPassability.TryLoad(cgDir));

            WriteInfo("GraphicInfo_66.bin", Record(0, 0)); // 地圖編號 0 = 不是地圖圖片
            Assert.IsNull(GraphicPassability.TryLoad(cgDir));
        }

        [TestMethod]
        public void TryLoad_檔案結尾不足一筆_忽略()
        {
            var bytes = Record(800, 0).Concat(Record(801, 0).Take(30)).ToArray();
            Directory.CreateDirectory(Path.Combine(cgDir, "bin"));
            File.WriteAllBytes(Path.Combine(cgDir, "bin", "GraphicInfo_66.bin"), bytes);

            var p = GraphicPassability.TryLoad(cgDir);

            Assert.AreEqual(false, p.IsWalkable(800, false));
            Assert.IsNull(p.IsWalkable(801, false));
        }

        [TestMethod]
        public void IsWalkable_加200000的編號_優先查指定的一組_查不到再查另一組()
        {
            var p = Build((5001, 0), (205001, 1), (223042, 1), (17089, 0));

            Assert.AreEqual(false, p.IsWalkable(5001, false));
            Assert.AreEqual(true, p.IsWalkable(5001, true));
            Assert.AreEqual(true, p.IsWalkable(23042, false), "只有加 200000 的一組有");
            Assert.AreEqual(false, p.IsWalkable(17089, true), "只有原本的一組有");
        }

        [TestMethod]
        public void UsesOffset_取查得到較多的一組()
        {
            var p = Build((1, 1), (2, 1), (200003, 1), (200004, 1), (200005, 1));

            Assert.IsFalse(p.UsesOffset(new ushort[] { 1, 2, 0 }, new ushort[] { 0, 0, 3 }));
            Assert.IsTrue(p.UsesOffset(new ushort[] { 3, 4, 1 }, new ushort[] { 5, 0, 0 }));
        }
    }
}
