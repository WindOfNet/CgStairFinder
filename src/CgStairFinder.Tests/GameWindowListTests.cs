using System.Diagnostics;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CgStairFinder.Tests
{
    /// <summary>
    /// 遊戲視窗下拉選單自動更新時的選取規則 (0 = 不選擇視窗, i + 1 = 第 i 個遊戲)
    /// </summary>
    [TestClass]
    public class GameWindowListTests
    {
        [TestMethod]
        public void 原本選的遊戲還在_繼續選它_即使順序改變()
        {
            Assert.AreEqual(2, GameWindowList.ChooseSelectedIndex(200, 2, new[] { 300, 200, 100 }));
        }

        [TestMethod]
        public void 原本選的遊戲已關閉_改選第一個遊戲()
        {
            Assert.AreEqual(1, GameWindowList.ChooseSelectedIndex(200, 2, new[] { 100, 300 }));
        }

        [TestMethod]
        public void 原本選的遊戲已關閉且沒有其他遊戲_選不選擇視窗()
        {
            Assert.AreEqual(0, GameWindowList.ChooseSelectedIndex(200, 1, new int[0]));
        }

        [TestMethod]
        public void 啟動時或原本沒有遊戲_開了遊戲後自動選第一個()
        {
            Assert.AreEqual(1, GameWindowList.ChooseSelectedIndex(null, 0, new[] { 100, 200 }));
        }

        [TestMethod]
        public void 使用者自己選了不選擇視窗_不會被改掉()
        {
            // 上次清單就有遊戲, 代表「不選擇視窗」是使用者自己選的
            Assert.AreEqual(0, GameWindowList.ChooseSelectedIndex(null, 1, new[] { 100, 200 }));
        }

        [TestMethod]
        public void 沒有任何遊戲_選不選擇視窗()
        {
            Assert.AreEqual(0, GameWindowList.ChooseSelectedIndex(null, 0, new int[0]));
        }

        [TestMethod]
        public void GetSignature_相同行程內容相同_行程不同時改變()
        {
            using (var self = Process.GetCurrentProcess())
            {
                var a = GameWindowList.GetSignature(new[] { self });
                var b = GameWindowList.GetSignature(new[] { self });

                Assert.AreEqual(a, b);
                StringAssert.StartsWith(a, self.Id.ToString());
                Assert.AreNotEqual(a, GameWindowList.GetSignature(new Process[0]));
            }
        }
    }
}
