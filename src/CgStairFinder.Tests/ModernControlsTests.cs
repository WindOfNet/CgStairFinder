using System.Drawing;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CgStairFinder.Tests
{
    [TestClass]
    public class ModernControlsTests
    {
        [TestCleanup]
        public void Cleanup() => Theme.SetDark(false);

        static Bitmap Render(System.Windows.Forms.Control control)
        {
            var bitmap = new Bitmap(control.Width, control.Height);
            control.DrawToBitmap(bitmap, new Rectangle(Point.Empty, control.Size));
            return bitmap;
        }

        [TestMethod]
        public void StatusCard_預設為待機狀態()
        {
            using (var card = new StatusCard())
            {
                Assert.IsFalse(card.Detecting);
                Assert.AreEqual("尚未開始偵測", card.Title);
            }
        }

        [TestMethod]
        public void StatusCard_偵測中顯示地圖_停止後回到待機()
        {
            using (var card = new StatusCard())
            {
                card.ShowDetecting("龜裂的地下道地下1樓", @"東 25, 南 18 · map\1\3\1399.dat");
                Assert.IsTrue(card.Detecting);
                Assert.AreEqual("龜裂的地下道地下1樓", card.Title);
                Assert.AreEqual(@"東 25, 南 18 · map\1\3\1399.dat", card.Detail);

                card.ShowIdle();
                Assert.IsFalse(card.Detecting);
                Assert.AreEqual("尚未開始偵測", card.Title);
            }
        }

        [TestMethod]
        [DataRow(false)]
        [DataRow(true)]
        public void 自繪控制項_以目前配色繪製(bool dark)
        {
            Theme.SetDark(dark);
            var surface = Theme.Current.Surface;

            using (var card = new StatusCard { Size = new Size(240, 84) })
            using (var combo = new FlatComboBox { Size = new Size(240, 28) })
            using (var button = new ModernButton { Size = new Size(120, 30), Text = "紀錄" })
            {
                combo.Items.Add("BlueCG");
                combo.SelectedIndex = 0;
                foreach (System.Windows.Forms.Control control in new System.Windows.Forms.Control[] { card, combo, button })
                {
                    using (var bitmap = Render(control))
                    {
                        // 取控制項中間偏左上的一點 (避開文字), 應為目前配色的卡片底色
                        var pixel = bitmap.GetPixel(control.Width - 8, control.Height / 2 + (control is StatusCard ? 30 : 0));
                        Assert.AreEqual(surface.ToArgb(), pixel.ToArgb(), $"{control.GetType().Name} 在{(dark ? "深色" : "淺色")}模式的底色不對");
                    }
                }
            }
        }

        [TestMethod]
        [DataRow(false)]
        [DataRow(true)]
        public void ModernButton_開關按鈕開啟時_以淡藍底標示(bool dark)
        {
            Theme.SetDark(dark);
            using (var button = new ModernButton { Size = new Size(30, 30), Kind = ButtonKind.Subtle })
            {
                Color Center() { using (var b = Render(button)) { return b.GetPixel(4, 15); } }

                var off = Center();
                button.Checked = true;
                var on = Center();

                Assert.AreEqual(Theme.Current.Background.ToArgb(), off.ToArgb(), "未開啟時與視窗底色相同");
                Assert.AreEqual(Theme.Blend(Theme.Current.Background, Theme.Current.Accent, 0.18f).ToArgb(), on.ToArgb(), "開啟時為淡藍底");
            }
        }

        [TestMethod]
        public void ModernButton_主要與危險樣式_以實心色塊繪製()
        {
            using (var button = new ModernButton { Size = new Size(110, 32), Kind = ButtonKind.Primary })
            using (var bitmap = Render(button))
            {
                Assert.AreEqual(Theme.Current.Accent.ToArgb(), bitmap.GetPixel(6, 16).ToArgb());
            }
            using (var button = new ModernButton { Size = new Size(110, 32), Kind = ButtonKind.Danger })
            using (var bitmap = Render(button))
            {
                Assert.AreEqual(Theme.Current.Danger.ToArgb(), bitmap.GetPixel(6, 16).ToArgb());
            }
        }
    }
}
