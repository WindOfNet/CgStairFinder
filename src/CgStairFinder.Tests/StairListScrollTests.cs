using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CgStairFinder.Tests
{
    /// <summary>
    /// 主視窗樓梯清單每 500ms 更新一次, 不能把使用者往下捲動的位置拉回頂端
    /// </summary>
    [TestClass]
    public class StairListScrollTests
    {
        Main form;
        ListBox list;
        MethodInfo showStairs;

        [TestInitialize]
        public void Init()
        {
            form = new Main();
            list = (ListBox)typeof(Main).GetField("listBox1", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(form);
            showStairs = typeof(Main).GetMethod("ShowStairs", BindingFlags.NonPublic | BindingFlags.Instance);
            list.CreateControl();
        }

        [TestCleanup]
        public void Cleanup() => form.Dispose();

        static IList<CgStair> Teleports(int count) =>
            Enumerable.Range(0, count).Select(i => new CgStair { East = i, South = 5, Type = StairType.Teleport }).ToList();

        void Show(string mapPath, IList<CgStair> teleports, Point? player) =>
            showStairs.Invoke(form, new object[] { mapPath, new List<CgStair>(), teleports, player });

        [TestMethod]
        public void 同一張地圖_內容沒變_保留捲動位置()
        {
            var teleports = Teleports(30);
            Show("map\\0\\1.dat", teleports, new Point(0, 0));
            list.TopIndex = 10;

            Show("map\\0\\1.dat", teleports, new Point(0, 0));

            Assert.AreEqual(10, list.TopIndex);
        }

        [TestMethod]
        public void 同一張地圖_人物移動造成方向改變_保留捲動位置()
        {
            var teleports = Teleports(30);
            Show("map\\0\\1.dat", teleports, new Point(0, 0));
            list.TopIndex = 10;

            Show("map\\0\\1.dat", teleports, new Point(20, 20)); // 方向箭頭改變, 清單需要重建

            Assert.AreEqual(10, list.TopIndex);
            StringAssert.Contains(list.Items[11].ToString(), DisplayText.GetDirectionArrow(10 - 20, 5 - 20));
        }

        [TestMethod]
        public void 換到另一張地圖_回到最上面()
        {
            Show("map\\0\\1.dat", Teleports(30), new Point(0, 0));
            list.TopIndex = 10;

            Show("map\\0\\2.dat", Teleports(30), new Point(0, 0));

            Assert.AreEqual(0, list.TopIndex);
        }

        [TestMethod]
        public void 同一張地圖_項目變少_捲動位置不超出範圍()
        {
            Show("map\\0\\1.dat", Teleports(30), new Point(0, 0));
            list.TopIndex = 25;

            Show("map\\0\\1.dat", Teleports(3), new Point(0, 0));

            Assert.AreEqual(4, list.Items.Count); // 「沒有找到任何樓梯」+ 3 個傳送點
            Assert.IsTrue(list.TopIndex < list.Items.Count);
        }
    }
}
