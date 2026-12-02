using System;
using System.Drawing;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CgStairFinder.Tests
{
    [TestClass]
    public class ThemeTests
    {
        // Theme.Current 是全域狀態, 每個測試結束都還原成淺色, 避免影響其他測試
        [TestCleanup]
        public void Cleanup() => Theme.SetDark(false);

        [TestMethod]
        public void GetStairColor_上樓紅色_下樓綠色()
        {
            var up = Theme.GetStairColor(StairType.Up);
            var down = Theme.GetStairColor(StairType.Down);

            Assert.IsTrue(up.R > up.G && up.R > up.B, "上樓應為紅色系");
            Assert.IsTrue(down.G > down.R && down.G > down.B, "下樓應為綠色系");
        }

        [TestMethod]
        public void GetStairColor_傳送點為洋紅色()
        {
            var teleport = Theme.GetStairColor(StairType.Teleport);

            Assert.IsTrue(teleport.R > 150 && teleport.B > 150 && teleport.G < 100, "傳送點應為洋紅色系");
        }

        [TestMethod]
        public void GetStairTint_淺色模式_每種類型的淡色都比原色亮()
        {
            foreach (StairType type in Enum.GetValues(typeof(StairType)))
            {
                var color = Theme.GetStairColor(type);
                var tint = Theme.GetStairTint(type);
                Assert.IsTrue(tint.R >= color.R && tint.G >= color.G && tint.B >= color.B, $"{type} 的淡色應比原色亮");
                Assert.IsTrue(tint.GetBrightness() > 0.85f, $"{type} 的淡色應接近白色, 文字才看得清楚");
            }
        }

        [TestMethod]
        public void GetStairTint_深色模式_底色接近深色卡片但看得出類型()
        {
            Theme.SetDark(true);
            foreach (StairType type in Enum.GetValues(typeof(StairType)))
            {
                var tint = Theme.GetStairTint(type);
                Assert.IsTrue(tint.GetBrightness() < 0.35f, $"{type} 的底色在深色模式應為深色, 淺色文字才看得清楚");
                Assert.AreNotEqual(Theme.Dark.Surface.ToArgb(), tint.ToArgb(), $"{type} 的底色應混入樓梯顏色");
            }
        }

        [TestMethod]
        public void GetStairTextColor_深色模式下比原色亮()
        {
            var normal = Theme.GetStairTextColor(StairType.Up);
            Theme.SetDark(true);
            var dark = Theme.GetStairTextColor(StairType.Up);

            Assert.AreEqual(Theme.StairUp.ToArgb(), normal.ToArgb(), "淺色模式直接使用樓梯顏色");
            Assert.IsTrue(dark.GetBrightness() > normal.GetBrightness(), "深色模式要調亮, 在深色底上才看得清楚");
        }

        [TestMethod]
        public void SetDark_切換目前配色()
        {
            Assert.AreSame(Theme.Light, Theme.Current);
            Assert.IsFalse(Theme.IsDark);

            Theme.SetDark(true);
            Assert.AreSame(Theme.Dark, Theme.Current);
            Assert.IsTrue(Theme.IsDark);

            Theme.SetDark(false);
            Assert.AreSame(Theme.Light, Theme.Current);
        }

        [TestMethod]
        public void 深淺兩組配色_文字與底色都有足夠對比()
        {
            foreach (var p in new[] { Theme.Light, Theme.Dark })
            {
                var diff = Math.Abs(p.Text.GetBrightness() - p.Surface.GetBrightness());
                Assert.IsTrue(diff > 0.6f, "主要文字與卡片底色的亮度差應夠大");
                Assert.IsTrue(Math.Abs(p.SubtleText.GetBrightness() - p.Surface.GetBrightness()) > 0.3f, "次要文字也要看得清楚");
            }
        }

        [TestMethod]
        public void 小地圖配色_與模式無關且可通行格子與底色對比明顯()
        {
            var light = Theme.MapBackground;
            Theme.SetDark(true);
            Assert.AreEqual(light.ToArgb(), Theme.MapBackground.ToArgb(), "小地圖兩種模式共用, 切換時不用重建點陣圖");
            Assert.IsTrue(Theme.MapWalkable.GetBrightness() - Theme.MapBackground.GetBrightness() > 0.6f);
            Assert.IsTrue(Theme.MapWall.GetBrightness() > Theme.MapBackground.GetBrightness(), "牆壁要和未探索區域分得出來");
        }

        [TestMethod]
        public void Blend_依比例混色()
        {
            Assert.AreEqual(Color.FromArgb(100, 100, 100).ToArgb(), Theme.Blend(Color.Black, Color.FromArgb(200, 200, 200), 0.5f).ToArgb());
            Assert.AreEqual(Color.White.ToArgb(), Theme.Blend(Color.Black, Color.White, 1f).ToArgb());
        }
    }
}
