using System;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CgStairFinder.Tests
{
    /// <summary>
    /// 讀取記憶體的共用方法. 不需要遊戲, 改讀測試程式自己的記憶體
    /// </summary>
    [TestClass]
    public class ProcessMemoryTests
    {
        IntPtr hProcess;
        GCHandle pinned;
        long address;

        [TestInitialize]
        public void Init()
        {
            hProcess = ProcessMemory.Open(Process.GetCurrentProcess().Id);
            Assert.AreNotEqual(IntPtr.Zero, hProcess);

            // 固定一塊已知內容的記憶體: int 12345, float 1.5f, 位元組 1~4
            var data = BitConverter.GetBytes(12345)
                .Concat(BitConverter.GetBytes(1.5f))
                .Concat(new byte[] { 1, 2, 3, 4 })
                .ToArray();
            pinned = GCHandle.Alloc(data, GCHandleType.Pinned);
            address = pinned.AddrOfPinnedObject().ToInt64();
        }

        [TestCleanup]
        public void Cleanup()
        {
            pinned.Free();
            ProcessMemory.Close(hProcess);
        }

        [TestMethod]
        public void ReadInt32_ReadSingle_ReadBytes_讀到正確的值()
        {
            Assert.AreEqual(12345, ProcessMemory.ReadInt32(hProcess, address));
            Assert.AreEqual(1.5f, ProcessMemory.ReadSingle(hProcess, address + 4));
            CollectionAssert.AreEqual(new byte[] { 1, 2, 3, 4 }, ProcessMemory.ReadBytes(hProcess, address + 8, 4));
        }

        [TestMethod]
        public void Read_指定buffer位置_寫入正確的位置()
        {
            var buffer = new byte[6];
            var count = ProcessMemory.Read(hProcess, address + 8, buffer, 2, 4);

            Assert.AreEqual(4, count);
            CollectionAssert.AreEqual(new byte[] { 0, 0, 1, 2, 3, 4 }, buffer);
        }

        [TestMethod]
        public void 讀取無效位址_回傳null而不是拋出例外()
        {
            Assert.IsNull(ProcessMemory.ReadInt32(hProcess, 0));
            Assert.IsNull(ProcessMemory.ReadSingle(hProcess, 0));
            Assert.IsNull(ProcessMemory.ReadBytes(hProcess, 0, 4));
        }

        [TestMethod]
        public void EnumRegions_包含測試資料所在的區塊()
        {
            var region = ProcessMemory.EnumRegions(hProcess, address & ~0xFFFL, (address & ~0xFFFL) + 1).Single();

            Assert.AreEqual(ProcessMemory.MEM_COMMIT, region.State);
            Assert.IsTrue(region.BaseAddress.ToInt64() <= address);
            Assert.IsTrue(region.BaseAddress.ToInt64() + region.RegionSize.ToInt64() > address);
        }

        [TestMethod]
        public void Open_不存在的行程_回傳Zero()
        {
            // pid 0 是 System Idle Process, 不能開啟
            Assert.AreEqual(IntPtr.Zero, ProcessMemory.Open(0));
        }

        [TestMethod]
        public void Close_Zero不會拋出例外()
        {
            ProcessMemory.Close(IntPtr.Zero);
        }
    }
}
