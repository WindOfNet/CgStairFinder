using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CgStairFinder.Tests
{
    [TestClass]
    public class ThemeTests
    {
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
        public void GetStairTint_每種類型的淡色都比原色亮()
        {
            foreach (StairType type in Enum.GetValues(typeof(StairType)))
            {
                var color = Theme.GetStairColor(type);
                var tint = Theme.GetStairTint(type);
                Assert.IsTrue(tint.R >= color.R && tint.G >= color.G && tint.B >= color.B, $"{type} 的淡色應比原色亮");
                Assert.IsTrue(tint.GetBrightness() > 0.85f, $"{type} 的淡色應接近白色, 文字才看得清楚");
            }
        }
    }
}
