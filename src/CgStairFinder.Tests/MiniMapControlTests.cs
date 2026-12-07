using System.Collections.Generic;
using System.Linq;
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
        [DataRow(MapObjectType.Npc)]
        [DataRow(MapObjectType.Item)]
        public void UpdateMap_地圖物件以種類顏色畫出(MapObjectType type)
        {
            var file = new MapFileBuilder(5, 5).Save(tempDir);
            var data = CgMapData.Load(file);
            var objects = new List<MapObject> { new MapObject { Name = "寶箱", East = 2, South = 2, Type = type, GraphicId = 1 } };

            using (var control = new MiniMapControl { Size = new Size(300, 300) })
            {
                control.UpdateMap(file, data, new List<CgStair>(), null);
                using (var bitmap = Render(control))
                {
                    Assert.AreEqual(0, CountPixels(bitmap, Theme.GetObjectColor(type)), "沒有物件時不應出現物件顏色");
                }

                control.UpdateMap(file, data, new List<CgStair>(), null, objects);
                using (var bitmap = Render(control))
                {
                    Assert.IsTrue(CountPixels(bitmap, Theme.GetObjectColor(type)) > 10, "應畫出物件顏色的圓點");
                }
            }
        }

        [TestMethod]
        public void HiddenObjectTypes_隱藏的種類不畫出_其他種類照畫()
        {
            var file = new MapFileBuilder(5, 5).Save(tempDir);
            var data = CgMapData.Load(file);
            var objects = new List<MapObject>
            {
                new MapObject { Name = "士兵", East = 1, South = 1, Type = MapObjectType.Npc, GraphicId = 1 },
                new MapObject { Name = "寶箱", East = 3, South = 3, Type = MapObjectType.Item, GraphicId = 1 },
            };

            using (var control = new MiniMapControl { Size = new Size(300, 300) })
            {
                control.HiddenObjectTypes = new[] { MapObjectType.Npc };
                control.UpdateMap(file, data, new List<CgStair>(), null, objects);
                using (var bitmap = Render(control))
                {
                    Assert.AreEqual(0, CountPixels(bitmap, Theme.ObjectNpc), "隱藏的 NPC 不應畫出 (圖例也改成空心灰色)");
                    Assert.IsTrue(CountPixels(bitmap, Theme.ObjectItem) > 10, "道具照常畫出");
                }
            }
        }

        [TestMethod]
        public void ToggleObjectType_切換顯示並通知()
        {
            using (var control = new MiniMapControl())
            {
                var changed = 0;
                control.HiddenObjectTypesChanged += (s, e) => changed++;

                control.ToggleObjectType(MapObjectType.Pet);
                CollectionAssert.AreEqual(new[] { MapObjectType.Pet }, control.HiddenObjectTypes.ToArray());

                control.ToggleObjectType(MapObjectType.Pet);
                Assert.AreEqual(0, control.HiddenObjectTypes.Count());
                Assert.AreEqual(2, changed);
            }
        }

        /// <summary>
        /// 在控制項下方找出圖例中各物件種類可點的位置
        /// </summary>
        static HashSet<MapObjectType> FindLegendTypes(MiniMapControl control)
        {
            var found = new HashSet<MapObjectType>();
            for (var y = control.Height - 80; y < control.Height; y += 2)
            {
                for (var x = 0; x < control.Width; x += 2)
                {
                    if (control.HitLegend(new Point(x, y)) is MapObjectType type)
                    {
                        found.Add(type);
                    }
                }
            }
            return found;
        }

        [TestMethod]
        public void 圖例_有讀取物件時_列出所有可切換的種類()
        {
            var file = new MapFileBuilder(5, 5).Save(tempDir);
            var data = CgMapData.Load(file);

            using (var control = new MiniMapControl { Size = new Size(400, 400) })
            {
                // 即使目前沒有物件 (或種類已隱藏), 也要列出才能切換回來
                control.HiddenObjectTypes = new[] { MapObjectType.Pet };
                control.UpdateMap(file, data, new List<CgStair>(), null, new List<MapObject>());
                Render(control).Dispose();

                CollectionAssert.AreEquivalent(
                    new[] { MapObjectType.Npc, MapObjectType.Player, MapObjectType.Pet, MapObjectType.Item },
                    FindLegendTypes(control).ToArray());
            }
        }

        [TestMethod]
        public void 圖例_沒有讀取物件_不選擇視窗時_不列出物件種類()
        {
            var file = new MapFileBuilder(5, 5).Save(tempDir);
            var data = CgMapData.Load(file);

            using (var control = new MiniMapControl { Size = new Size(400, 400) })
            {
                control.UpdateMap(file, data, new List<CgStair>(), null);
                Render(control).Dispose();

                Assert.AreEqual(0, FindLegendTypes(control).Count);
            }
        }

        [TestMethod]
        public void UpdateMap_地圖物件在地圖範圍外_不會拋出例外()
        {
            var file = new MapFileBuilder(5, 5).Save(tempDir);
            var data = CgMapData.Load(file);
            // 換地圖的瞬間, 物件可能還是上一張地圖的座標
            var objects = new List<MapObject> { new MapObject { Name = "遠方", East = 99, South = 99, Type = MapObjectType.Npc, GraphicId = 1 } };

            using (var control = new MiniMapControl { Size = new Size(300, 300) })
            {
                control.UpdateMap(file, data, new List<CgStair>(), null, objects);
                Render(control).Dispose();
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
