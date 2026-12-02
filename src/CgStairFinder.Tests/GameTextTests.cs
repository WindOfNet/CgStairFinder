using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CgStairFinder.Tests
{
    [TestClass]
    public class GameTextTests
    {
        // 從執行中的 bluecg 讀出的地圖名稱 (Big5)
        static readonly byte[] mapNameFromGame = { 0xA8, 0xBD, 0xC1, 0xC2, 0xA8, 0xBD, 0xB6, 0xAE, 0xB3, 0xF9 };

        [TestMethod]
        public void Decode_以Big5解碼_與系統字碼頁無關()
        {
            Assert.AreEqual("里謝里雅堡", GameText.Decode(mapNameFromGame));
        }

        [TestMethod]
        public void Decode_遇到0結尾即停止()
        {
            // 記憶體一次讀 32 bytes, 字串後面是 0 與殘留資料
            var buffer = new byte[32];
            mapNameFromGame.CopyTo(buffer, 0);
            buffer[11] = 0x41;

            Assert.AreEqual("里謝里雅堡", GameText.Decode(buffer));
        }

        [TestMethod]
        public void Decode_沒有0結尾_解碼全部()
        {
            Assert.AreEqual("里謝里雅堡", GameText.Decode(mapNameFromGame));
            Assert.AreEqual("ABC", GameText.Decode(new byte[] { 0x41, 0x42, 0x43 }));
        }

        [TestMethod]
        public void Decode_讀取失敗或空字串_回傳空字串()
        {
            Assert.AreEqual(string.Empty, GameText.Decode(null));
            Assert.AreEqual(string.Empty, GameText.Decode(new byte[0]));
            Assert.AreEqual(string.Empty, GameText.Decode(new byte[32]));
        }
    }
}
