using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CgStairFinder.Tests
{
    [TestClass]
    public class DetectLogFormatTests
    {
        static CgStair Point(int east, int south, StairType type) => new CgStair { East = east, South = south, Type = type };

        static string[] Lines(string text) => text.Split(new[] { Environment.NewLine }, StringSplitOptions.None);

        [TestMethod]
        public void FormatDetectLogs_每張地圖一段_每個樓梯一行()
        {
            var logs = new[]
            {
                new DetectLog
                {
                    MapCode = @"map\1\3\2855.dat", MapName = "某某迷宮", DetectTime = new DateTime(2026, 12, 2, 10, 30, 15),
                    CgStairs = new List<CgStair> { Point(40, 14, StairType.Teleport), Point(56, 78, StairType.Down), Point(12, 34, StairType.Up) },
                },
            };

            var lines = Lines(DisplayText.FormatDetectLogs(logs));

            CollectionAssert.AreEqual(new[]
            {
                @"2026-12-02 10:30:15  某某迷宮  map\1\3\2855.dat",
                "  上樓　  東 12, 南 34",
                "  下樓　  東 56, 南 78",
                "  傳送　  東 40, 南 14",
                "",
            }, lines.Take(5).ToArray());
        }

        [TestMethod]
        public void FormatDetectLogs_類型文字補齊_座標對齊()
        {
            var logs = new[]
            {
                new DetectLog
                {
                    MapCode = @"map\0\1.dat", MapName = "", DetectTime = DateTime.Now,
                    CgStairs = new List<CgStair> { Point(1, 2, StairType.Up), Point(3, 4, StairType.Jump) },
                },
            };

            var lines = Lines(DisplayText.FormatDetectLogs(logs));

            // 「上樓」補一個全形空白, 與「可移動」同寬
            Assert.AreEqual("  上樓　  東 1, 南 2", lines[1]);
            Assert.AreEqual("  可移動  東 3, 南 4", lines[2]);
            Assert.AreEqual(lines[1].IndexOf('東'), lines[2].IndexOf('東'));
        }

        [TestMethod]
        public void FormatDetectLogs_沒有地圖名稱_標題只有時間與檔案()
        {
            var logs = new[]
            {
                new DetectLog { MapCode = @"map\0\1500.dat", MapName = "", DetectTime = new DateTime(2026, 1, 2, 3, 4, 5), CgStairs = new List<CgStair>() },
            };

            Assert.AreEqual(@"2026-01-02 03:04:05  map\0\1500.dat", Lines(DisplayText.FormatDetectLogs(logs))[0]);
        }

        [TestMethod]
        public void FormatDetectLogs_多張地圖依偵測時間排序_段落間空一行_最後附上網址()
        {
            var logs = new[]
            {
                new DetectLog { MapCode = "B", MapName = "", DetectTime = new DateTime(2026, 1, 1, 12, 0, 0), CgStairs = new List<CgStair> { Point(1, 1, StairType.Up) } },
                new DetectLog { MapCode = "A", MapName = "", DetectTime = new DateTime(2026, 1, 1, 11, 0, 0), CgStairs = new List<CgStair> { Point(2, 2, StairType.Down) } },
            };

            var lines = Lines(DisplayText.FormatDetectLogs(logs));

            StringAssert.EndsWith(lines[0], "A");
            Assert.AreEqual("", lines[2]);
            StringAssert.EndsWith(lines[3], "B");
            StringAssert.Contains(lines.Last(l => l.Length > 0), "github.com/WindOfNet/CgStairFinder");
        }
    }
}
