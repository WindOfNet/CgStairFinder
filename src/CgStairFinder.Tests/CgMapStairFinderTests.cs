using System.IO;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CgStairFinder.Tests
{
    [TestClass]
    public class CgMapStairFinderTests
    {
        string tempDir;

        [TestInitialize]
        public void Init() => tempDir = MapFileBuilder.NewTempDirectory();

        [TestCleanup]
        public void Cleanup() => Directory.Delete(tempDir, true);

        CgMapData Load(MapFileBuilder builder) => CgMapData.Load(builder.Save(tempDir));

        [TestMethod]
        public void GetStairs_沒有樓梯_回傳空清單()
        {
            var data = Load(new MapFileBuilder(5, 5).SetCell(2, 2, flag: MapFileBuilder.FLAG_TRANSITION));

            Assert.AreEqual(0, CgMapStairFinder.GetStairs(data).Count);
        }

        [TestMethod]
        public void GetStairs_找出所有樓梯並依物件編號判斷類型()
        {
            var data = Load(new MapFileBuilder(4, 3)
                .SetStair(1, 0, 12000)  // 上樓
                .SetStair(3, 0, 1)      // 不明
                .SetStair(0, 2, 12002)  // 下樓
                .SetStair(2, 2, 14676)  // 可移動
                .SetCell(2, 1, obj: 12000, flag: MapFileBuilder.FLAG_TRANSITION)); // 不是樓梯旗標, 不算

            var stairs = CgMapStairFinder.GetStairs(data);

            // 依 南 -> 東 的順序
            CollectionAssert.AreEqual(
                new[] { "1,0,Up", "3,0,Unknow", "0,2,Down", "2,2,Jump" },
                stairs.Select(s => $"{s.East},{s.South},{s.Type}").ToArray());
        }

        [TestMethod]
        [DataRow((ushort)12000, StairType.Up)]
        [DataRow((ushort)13268, StairType.Up)]
        [DataRow((ushort)17998, StairType.Up)]
        [DataRow((ushort)16629, StairType.Up)]
        [DataRow((ushort)12003, StairType.Down)]
        [DataRow((ushort)13999, StairType.Down)]
        [DataRow((ushort)17999, StairType.Down)]
        [DataRow((ushort)16615, StairType.Down)]
        [DataRow((ushort)14676, StairType.Jump)]
        [DataRow((ushort)0, StairType.Jump)]
        [DataRow((ushort)12004, StairType.Unknow)]
        public void GetStairs_物件編號對應樓梯類型(ushort gnum, StairType expected)
        {
            var data = Load(new MapFileBuilder(2, 2).SetStair(1, 1, gnum));

            Assert.AreEqual(expected, CgMapStairFinder.GetStairs(data).Single().Type);
        }

        [TestMethod]
        public void Translate_回傳各類型的顯示文字()
        {
            Assert.AreEqual(Defined.STAIR_TYPE_UP_DISPLAY_TEXT, CgStair.Translate(StairType.Up));
            Assert.AreEqual(Defined.STAIR_TYPE_DOWN_DISPLAY_TEXT, CgStair.Translate(StairType.Down));
            Assert.AreEqual(Defined.STAIR_TYPE_MOVEABLE_DISPLAY_TEXT, CgStair.Translate(StairType.Jump));
            Assert.AreEqual(Defined.STAIR_TYPE_UNKNOW_DISPLAY_TEXT, CgStair.Translate(StairType.Unknow));
        }
    }
}
