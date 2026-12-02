using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CgStairFinder.Tests
{
    [TestClass]
    public class DisplayTextTests
    {
        // 遊戲畫面: 北在左上, 東在右上, 南在右下, 西在左下
        [TestMethod]
        [DataRow(1, 0, "↗", DisplayName = "正東: 右上")]
        [DataRow(0, 1, "↘", DisplayName = "正南: 右下")]
        [DataRow(-1, 0, "↙", DisplayName = "正西: 左下")]
        [DataRow(0, -1, "↖", DisplayName = "正北: 左上")]
        [DataRow(1, 1, "→", DisplayName = "東南: 右")]
        [DataRow(-1, -1, "←", DisplayName = "西北: 左")]
        [DataRow(1, -1, "↑", DisplayName = "東北: 上")]
        [DataRow(-1, 1, "↓", DisplayName = "西南: 下")]
        [DataRow(10, 3, "↗", DisplayName = "偏東 (約 73 度)")]
        [DataRow(10, 6, "→", DisplayName = "東偏南 (約 59 度)")]
        [DataRow(0, 0, "↘", DisplayName = "站在樓梯上 (atan2(0,0)=0)")]
        public void GetDirectionArrow_依相對位置回傳畫面方向(int deltaEast, int deltaSouth, string expected)
        {
            Assert.AreEqual(expected, DisplayText.GetDirectionArrow(deltaEast, deltaSouth));
        }

        [TestMethod]
        public void GetDirectionArrow_八個方向各佔45度()
        {
            // 繞一圈, 每個箭頭都應該出現, 且相鄰角度的箭頭只會在扇區邊界改變
            var seen = new System.Collections.Generic.HashSet<string>();
            for (var deg = 0; deg < 360; deg++)
            {
                var r = deg * System.Math.PI / 180;
                seen.Add(DisplayText.GetDirectionArrow((int)System.Math.Round(System.Math.Sin(r) * 1000), (int)System.Math.Round(System.Math.Cos(r) * 1000)));
            }
            Assert.AreEqual(8, seen.Count);
        }

        [TestMethod]
        [DataRow("", "")]
        [DataRow(@"C:\cg\map\0\1.dat", @"C:\cg\map\0\1.dat", DisplayName = "17 字: 不縮短")]
        [DataRow(@"C:\cg\map\0\12.dat", @"C:\cg\map\0\12.dat", DisplayName = "18 字: 不縮短")]
        [DataRow(@"C:\cg\map\0\123.dat", @"...cg\map\0\123.dat", DisplayName = "19 字: 保留最後 16 字")]
        [DataRow(@"C:\Users\someone\Desktop\bluecg\map\0\1500.dat", @"...g\map\0\1500.dat")]
        public void ShortenPath_超過長度時只保留最後16字(string path, string expected)
        {
            Assert.AreEqual(expected, DisplayText.ShortenPath(path));
        }

        [TestMethod]
        public void GetStatusDetail_有座標時顯示座標與地圖檔()
        {
            Assert.AreEqual(@"東 25, 南 18 · map\1\3\1399.dat", DisplayText.GetStatusDetail(new System.Drawing.Point(25, 18), @"map\1\3\1399.dat"));
        }

        [TestMethod]
        public void GetStatusDetail_沒有座標時只顯示地圖檔()
        {
            // 「不選擇視窗」模式讀不到人物座標
            Assert.AreEqual(@"map\0\1500.dat", DisplayText.GetStatusDetail(null, @"map\0\1500.dat"));
        }

        [TestMethod]
        public void GetDetectingTitle_有地圖名稱時顯示名稱與檔名()
        {
            Assert.AreEqual("CgStairFinder - 里謝里雅堡 (1500.dat)", DisplayText.GetDetectingTitle("里謝里雅堡", "1500.dat"));
        }

        [TestMethod]
        [DataRow(null)]
        [DataRow("")]
        public void GetDetectingTitle_沒有地圖名稱時只顯示檔名(string mapName)
        {
            Assert.AreEqual("CgStairFinder - 1500.dat", DisplayText.GetDetectingTitle(mapName, "1500.dat"));
        }
    }
}
