using System.Linq;
using System.Reflection;
using System.Windows.Forms;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CgStairFinder.Tests
{
    /// <summary>
    /// 視窗維持在最上層: 圖釘按鈕與小地圖右鍵選單共用同一個狀態
    /// </summary>
    [TestClass]
    public class TopMostTests
    {
        const BindingFlags Flags = BindingFlags.NonPublic | BindingFlags.Instance;

        [TestMethod]
        public void SetTopMost_視窗與圖釘按鈕狀態一致()
        {
            using (var form = new Main())
            {
                var pin = (ModernButton)typeof(Main).GetField("pinButton", Flags).GetValue(form);
                var setTopMost = typeof(Main).GetMethod("SetTopMost", Flags);

                Assert.IsFalse(form.TopMost);
                Assert.IsFalse(pin.Checked);
                Assert.AreEqual(Theme.GlyphPin, pin.IconGlyph);

                setTopMost.Invoke(form, new object[] { true });
                Assert.IsTrue(form.TopMost);
                Assert.IsTrue(pin.Checked);
                Assert.AreEqual(Theme.GlyphPinned, pin.IconGlyph, "開啟時圖示改為已釘選");

                setTopMost.Invoke(form, new object[] { false });
                Assert.IsFalse(form.TopMost);
                Assert.IsFalse(pin.Checked);
            }
        }

        [TestMethod]
        public void 小地圖右鍵選單_最上層顯示_交給主視窗切換()
        {
            using (var miniMap = new MiniMapControl())
            {
                var raised = 0;
                miniMap.TopMostToggleRequested += (s, e) => raised++;

                var item = miniMap.ContextMenuStrip.Items.OfType<ToolStripMenuItem>().Single(i => i.Text == "最上層顯示");
                item.PerformClick();

                Assert.AreEqual(1, raised, "小地圖不自行切換, 而是通知主視窗 (圖釘按鈕狀態才會同步)");
            }
        }
    }
}
