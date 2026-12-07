using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CgStairFinder.Tests
{
    /// <summary>
    /// 用實際的遊戲地圖檔測試. 需要設定環境變數 CGSTAIRFINDER_CGDIR 為魔力寶貝安裝目錄 (含 map 資料夾),
    /// 沒有設定或找不到時略過 (Inconclusive), 不算失敗
    /// </summary>
    [TestClass]
    [TestCategory("Integration")]
    public class RealMapFilesTests
    {
        public const string CG_DIR_VARIABLE = "CGSTAIRFINDER_CGDIR";

        public TestContext TestContext { get; set; }

        /// <summary>
        /// map 資料夾下所有副檔名剛好是 .dat 的檔案 (Directory.GetFiles 的 *.dat 也會比對到 .dat1 等副檔名)
        /// </summary>
        static IList<FileInfo> GetMapFiles()
        {
            var cgDir = Environment.GetEnvironmentVariable(CG_DIR_VARIABLE);
            if (string.IsNullOrEmpty(cgDir))
            {
                Assert.Inconclusive($"未設定環境變數 {CG_DIR_VARIABLE} (魔力寶貝安裝目錄), 略過實際地圖檔測試");
            }

            var mapDir = new DirectoryInfo(Path.Combine(cgDir, "map"));
            if (!mapDir.Exists)
            {
                Assert.Inconclusive($"找不到 {mapDir.FullName}, 略過實際地圖檔測試");
            }

            var files = mapDir.GetFiles("*.dat", SearchOption.AllDirectories)
                .Where(f => string.Equals(f.Extension, ".dat", StringComparison.OrdinalIgnoreCase))
                .ToList();
            if (files.Count == 0)
            {
                Assert.Inconclusive($"{mapDir.FullName} 中沒有地圖檔");
            }
            return files;
        }

        static bool HasMapHeader(FileInfo file)
        {
            using (var stream = file.Open(FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            {
                var header = new byte[3];
                return stream.Read(header, 0, 3) == 3 && header[0] == 'M' && header[1] == 'A' && header[2] == 'P';
            }
        }

        [TestMethod]
        public void 所有地圖檔_讀取時只會成功或拋出InvalidDataException()
        {
            // 格式錯誤的檔案應該以 InvalidDataException 回報, Timer1_Tick 會略過它; 其他例外會讓偵測停止
            var files = GetMapFiles();
            var invalid = new List<string>();
            foreach (var file in files)
            {
                try
                {
                    CgMapData.Load(file);
                }
                catch (InvalidDataException)
                {
                    invalid.Add(file.Name);
                }
                catch (Exception ex)
                {
                    Assert.Fail($"{file.FullName} 拋出非預期的例外: {ex}");
                }
            }
            TestContext.WriteLine($"共 {files.Count} 個檔案, 格式不正確 {invalid.Count} 個: {string.Join(", ", invalid)}");
        }

        [TestMethod]
        public void 檔頭正確的地圖檔_都能完整解析並找出樓梯()
        {
            var files = GetMapFiles().Where(HasMapHeader).ToList();
            var stairCount = 0;
            var typeCounts = new Dictionary<StairType, int>();

            foreach (var file in files)
            {
                var data = CgMapData.Load(file);
                var stairs = CgMapStairFinder.GetStairs(data);
                foreach (var stair in stairs)
                {
                    Assert.IsTrue(stair.East >= 0 && stair.East < data.Width && stair.South >= 0 && stair.South < data.Height,
                        $"{file.Name} 的樓梯座標超出地圖範圍");
                    typeCounts[stair.Type] = typeCounts.TryGetValue(stair.Type, out var n) ? n + 1 : 1;
                }
                stairCount += stairs.Count;

                var teleports = CgMapStairFinder.GetTeleports(data);
                foreach (var t in teleports)
                {
                    Assert.IsTrue(t.East >= 0 && t.East < data.Width && t.South >= 0 && t.South < data.Height,
                        $"{file.Name} 的傳送點座標超出地圖範圍");
                }
                typeCounts[StairType.Teleport] = (typeCounts.TryGetValue(StairType.Teleport, out var tc) ? tc : 0) + teleports.Count;

                // 小地圖會用到每一格的類型
                for (var s = 0; s < data.Height; s++)
                {
                    for (var e = 0; e < data.Width; e++)
                    {
                        data.GetCellType(e, s);
                    }
                }
            }

            TestContext.WriteLine($"共 {files.Count} 個地圖檔, {stairCount} 個樓梯: " +
                string.Join(", ", typeCounts.Select(kv => $"{CgStair.Translate(kv.Key)} {kv.Value}")));
            Assert.IsTrue(files.Count > 0);
        }

        [TestMethod]
        public void 圖片通行旗標_可以讀取_並套用到所有地圖檔()
        {
            var files = GetMapFiles().Where(HasMapHeader).ToList();
            var cgDir = Environment.GetEnvironmentVariable(CG_DIR_VARIABLE);

            var watch = System.Diagnostics.Stopwatch.StartNew();
            var passability = GraphicPassability.TryLoad(cgDir);
            watch.Stop();
            if (passability == null)
            {
                Assert.Inconclusive($"{cgDir}\\bin 中沒有 GraphicInfo, 略過");
            }

            int oldWalls = 0, newWalls = 0;
            foreach (var file in files)
            {
                var before = CgMapData.Load(file);
                var after = CgMapData.Load(file, passability);
                for (var s = 0; s < after.Height; s++)
                {
                    for (var e = 0; e < after.Width; e++)
                    {
                        if (before.GetCellType(e, s) == MapCellType.Wall) oldWalls++;
                        if (after.GetCellType(e, s) == MapCellType.Wall) newWalls++;
                    }
                }
            }

            TestContext.WriteLine($"GraphicInfo {passability.Count} 筆, 讀取 {watch.ElapsedMilliseconds}ms; " +
                $"{files.Count} 個地圖檔的障礙物格子: 舊規則 {oldWalls}, 依圖片旗標 {newWalls}");
            Assert.IsTrue(passability.Count > 1000);
        }

        [TestMethod]
        public void 最大的地圖檔_小地圖可以繪製()
        {
            var file = GetMapFiles().Where(HasMapHeader).OrderByDescending(f => f.Length).First();
            var data = CgMapData.Load(file);

            using (var control = new MiniMapControl { Size = new Size(400, 300) })
            using (var bitmap = new Bitmap(400, 300))
            {
                control.UpdateMap(file, data, CgMapStairFinder.GetStairs(data), new Point(data.Width / 2, data.Height / 2));
                control.DrawToBitmap(bitmap, new Rectangle(0, 0, 400, 300));
            }
            TestContext.WriteLine($"{file.Name}: {data.Width} x {data.Height}");
        }
    }
}
