using System;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CgStairFinder.Tests
{
    /// <summary>
    /// 特徵碼比對. 測試資料是從執行中的 bluecg.exe 讀出的實際機器碼, 放在原本的位址上
    /// </summary>
    [TestClass]
    public class CgMemoryLayoutTests
    {
        const long BASE = CgMemoryLayout.IMAGE_BASE;
        const int IMAGE_SIZE = 0xA00000; // 要大於變數所在位址 (最大約 0x970430), 位址才會被視為在映像範圍內

        // bluecg 實際的機器碼與位址
        static readonly (long Address, string Bytes)[] bluecgCode =
        {
            // 換地圖時設定 floor / id: mov [0x92A21C],eax ... mov [0x970430],ecx
            (0x4610A0, "8B 54 24 1C A3 1C A2 92 00 52 8B 54 24 24 52 51 50 89 0D 30 04 97 00 E8"),
            // 組路徑前讀取 sub: mov ecx,[0x961F74]
            (0x4619C0, "8B 44 24 08 8B 0D 74 1F 96 00 8B 54 24 04 81 EC 2C 01 00 00"),
            // 複製座標: mov edx,[0x95C88C] / mov eax,[0x95C890]
            (0x461287, "8B 15 8C C8 95 00 A1 90 C8 95 00 89 15 E8 6C BF 00 A3 E4 6C BF 00 83 C4 10 C3"),
            // 複製地圖名稱: mov edi,0x95C870
            (0x4FF485, "83 F9 18 77 1F 8D 7C 24 2C 83 C9 FF F2 AE F7 D1 2B F9 8B D1 8B F7 BF 70 C8 95 00 C1 E9 02 F3 A5"),
            // 建構物件表: push 0x4394D0 / push 0x439480 / push 3E8 / push 13C / push 0x5991F8 / call
            (0x439430, "68 D0 94 43 00 68 80 94 43 00 68 E8 03 00 00 68 3C 01 00 00 68 F8 91 59 00 E8 52 87 0F 00"),
        };

        static byte[] Parse(string hex) => hex.Split(' ').Select(h => Convert.ToByte(h, 16)).ToArray();

        static byte[] BuildImage(int size, params (long Address, string Bytes)[] code)
        {
            var image = new byte[size];
            foreach (var (address, bytes) in code)
            {
                Parse(bytes).CopyTo(image, (int)(address - BASE));
            }
            return image;
        }

        [TestMethod]
        public void FromImage_bluecg實際程式碼_找到所有變數位址()
        {
            var layout = CgMemoryLayout.FromImage(BuildImage(IMAGE_SIZE, bluecgCode));

            Assert.AreEqual(0x92A21CL, layout.MapFloorAddress);
            Assert.AreEqual(0x961F74L, layout.MapSubAddress);
            Assert.AreEqual(0x970430L, layout.MapIdAddress);
            Assert.AreEqual(0x95C88CL, layout.EastAddress);
            Assert.AreEqual(0x95C890L, layout.SouthAddress);
            Assert.AreEqual(0x95C870L, layout.MapNameAddress);
            Assert.AreEqual(0x5991F8L, layout.ObjectTableAddress);
            Assert.IsTrue(layout.HasMapFileAddresses);
        }

        [TestMethod]
        public void FromImage_物件表位址改變_取出新的位址()
        {
            var code = bluecgCode.ToArray();
            code[4].Bytes = code[4].Bytes.Replace("68 F8 91 59 00", "68 00 00 5A 00");

            var layout = CgMemoryLayout.FromImage(BuildImage(IMAGE_SIZE, code));

            Assert.AreEqual(0x5A0000L, layout.ObjectTableAddress);
        }

        [TestMethod]
        public void FromImage_物件表每筆大小改變_不採用特徵碼()
        {
            // 改版後結構大小不同時, 欄位偏移可能也變了, 不能拿新位址配舊的偏移讀取
            var code = bluecgCode.ToArray();
            code[4].Bytes = code[4].Bytes.Replace("68 F8 91 59 00", "68 00 00 5A 00").Replace("68 3C 01 00 00", "68 40 01 00 00");

            var layout = CgMemoryLayout.FromImage(BuildImage(IMAGE_SIZE, code));

            Assert.AreEqual(0x5991F8L, layout.ObjectTableAddress); // 預設值
        }

        [TestMethod]
        public void FromImage_程式碼搬到其他位址_仍找得到()
        {
            // 改版時程式碼位置通常會移動, 特徵碼不依賴程式碼本身的位址
            var moved = bluecgCode.Select((c, i) => (BASE + 0x1000 + i * 0x100L, c.Bytes)).ToArray();

            var layout = CgMemoryLayout.FromImage(BuildImage(IMAGE_SIZE, moved));

            Assert.AreEqual(0x970430L, layout.MapIdAddress);
            Assert.AreEqual(0x95C870L, layout.MapNameAddress);
        }

        [TestMethod]
        public void FromImage_變數位址改變_取出新的位址()
        {
            // 改版時變數位址會移動: 把 mov [0x970430],ecx 改成 mov [0x980000],ecx
            var code = bluecgCode.ToArray();
            code[0].Bytes = code[0].Bytes.Replace("30 04 97 00", "00 00 98 00");

            var layout = CgMemoryLayout.FromImage(BuildImage(IMAGE_SIZE, code));

            Assert.AreEqual(0x980000L, layout.MapIdAddress);
        }

        [TestMethod]
        public void FromImage_找不到特徵碼_名稱與座標用預設位址_地圖路徑交給掃描()
        {
            var layout = CgMemoryLayout.FromImage(new byte[0x1000]);

            Assert.AreEqual(0x95C870L, layout.MapNameAddress);
            Assert.AreEqual(0x95C88CL, layout.EastAddress);
            Assert.AreEqual(0x95C890L, layout.SouthAddress);
            Assert.IsNull(layout.MapIdAddress);
            Assert.IsFalse(layout.HasMapFileAddresses);
        }

        [TestMethod]
        public void FromImage_只找到部分特徵碼_不能組地圖路徑()
        {
            // 少了 sub 的特徵碼, 三個值不齊全就不能組路徑
            var layout = CgMemoryLayout.FromImage(BuildImage(IMAGE_SIZE, bluecgCode[0]));

            Assert.AreEqual(0x970430L, layout.MapIdAddress);
            Assert.IsNull(layout.MapSubAddress);
            Assert.IsFalse(layout.HasMapFileAddresses);
        }

        [TestMethod]
        public void FromImage_取出的位址不在映像範圍內_視為找不到()
        {
            // 映像只有 0x100000 bytes, 0x970430 等位址都超出範圍, 可能是誤判, 不採用
            var moved = bluecgCode.Select((c, i) => (BASE + 0x1000 + i * 0x100L, c.Bytes)).ToArray();

            var layout = CgMemoryLayout.FromImage(BuildImage(0x100000, moved));

            Assert.IsNull(layout.MapIdAddress);
            Assert.AreEqual(0x95C870L, layout.MapNameAddress); // 預設值
        }

        [TestMethod]
        public void FromImage_特徵碼中非萬用字元的位元組不同_不採用()
        {
            var code = bluecgCode.ToArray();
            code[0].Bytes = code[0].Bytes.Replace("8B 54 24 1C A3", "8B 54 24 1D A3");

            var layout = CgMemoryLayout.FromImage(BuildImage(IMAGE_SIZE, code));

            Assert.IsNull(layout.MapIdAddress);
        }
    }
}
