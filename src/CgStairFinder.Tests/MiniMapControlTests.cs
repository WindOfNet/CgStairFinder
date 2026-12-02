using System.Collections.Generic;
using System.Drawing;
using System.IO;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CgStairFinder.Tests
{
    [TestClass]
    public class MiniMapControlTests
    {
        string tempDir;

        [TestInitialize]
        public void Init() => tempDir = MapFileBuilder.NewTempDirectory();

        [TestCleanup]
        public void Cleanup() => Directory.Delete(tempDir, true);

        static Bitmap Render(MiniMapControl control)
        {
            var bitmap = new Bitmap(control.Width, control.Height);
            control.DrawToBitmap(bitmap, new Rectangle(Point.Empty, control.Size));
            return bitmap;
        }

        static int CountPixels(Bitmap bitmap, Color color) => CountPixels(bitmap, color, new Rectangle(Point.Empty, bitmap.Size));

        static int CountPixels(Bitmap bitmap, Color color, Rectangle area)
        {
            var count = 0;
            for (var y = area.Top; y < area.Bottom; y++)
            {
                for (var x = area.Left; x < area.Right; x++)
                {
                    if (bitmap.GetPixel(x, y).ToArgb() == color.ToArgb())
                    {
                        count++;
                    }
                }
            }
            return count;
        }

        [TestMethod]
        [DataRow(StairType.Up, DisplayName = "上樓: 紅色")]
        [DataRow(StairType.Down, DisplayName = "下樓: 綠色")]
        public void UpdateMap_樓梯以主題顏色畫出(StairType type)
        {
            var file = new MapFileBuilder(5, 5).Save(tempDir);
            var data = CgMapData.Load(file);
            var stairs = new List<CgStair> { new CgStair { East = 2, South = 2, Type = type } };

            using (var control = new MiniMapControl { Size = new Size(300, 300) })
            {
                control.UpdateMap(file, data, stairs, new Point(0, 0));
                using (var bitmap = Render(control))
                {
                    Assert.IsTrue(CountPixels(bitmap, Theme.GetStairColor(type)) > 10, "應畫出樓梯顏色的菱形");
                    Assert.IsTrue(CountPixels(bitmap, Theme.MapWalkable) > 1000, "可通行的格子應為地圖的淺色");
                }
            }
        }

        [TestMethod]
        public void ClearMap_清除地圖後不再畫出地圖()
        {
            var file = new MapFileBuilder(5, 5).Save(tempDir);
            var data = CgMapData.Load(file);

            using (var control = new MiniMapControl { Size = new Size(300, 300) })
            {
                control.UpdateMap(file, data, new List<CgStair>(), null);
                control.ClearMap();
                using (var bitmap = Render(control))
                {
                    // 四個角落是白色的方位文字, 只看中間區域
                    Assert.AreEqual(0, CountPixels(bitmap, Theme.MapWalkable, new Rectangle(40, 40, 220, 220)), "清除後不應再畫出地圖");
                }
            }
        }

        [TestMethod]
        public void UpdateMap_小地圖尺寸很小時_不會拋出例外()
        {
            var file = new MapFileBuilder(300, 200).Save(tempDir);
            var data = CgMapData.Load(file);

            using (var control = new MiniMapControl { Size = new Size(10, 10) })
            {
                control.UpdateMap(file, data, new List<CgStair>(), new Point(5, 5));
                Render(control).Dispose();
            }
        }
    }
}
