using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CgStairFinder.Tests
{
    [TestClass]
    public class MapFileLocatorTests
    {
        [TestMethod]
        [DataRow(0, 3, 1500, @"map\0\1500.dat", DisplayName = "一般地圖: 第二段不使用")]
        [DataRow(0, 0, 1, @"map\0\1.dat")]
        [DataRow(1, 3, 2855, @"map\1\3\2855.dat", DisplayName = "迷宮")]
        [DataRow(2, 0, 100, @"map\2\0\100.dat")]
        public void BuildMapPath_依遊戲規則組出路徑(int floor, int sub, int id, string expected)
        {
            Assert.AreEqual(expected, MapFileLocator.BuildMapPath(floor, sub, id));
        }

        [TestMethod]
        [DataRow(0, 0, 0, DisplayName = "登入畫面: 編號為 0")]
        [DataRow(0, 0, -1)]
        [DataRow(-1, 0, 1500)]
        [DataRow(1, -1, 1500)]
        public void BuildMapPath_值不合理時回傳null(int floor, int sub, int id)
        {
            Assert.IsNull(MapFileLocator.BuildMapPath(floor, sub, id));
        }

        [TestMethod]
        [DataRow(@"map\0\1500.dat")]
        [DataRow(@"map\1\3\2855.dat")]
        [DataRow(@"MAP\0\1500.DAT")]
        [DataRow(@"map\1500.dat")]
        public void IsMapFilePath_合法路徑(string path)
        {
            Assert.IsTrue(MapFileLocator.IsMapFilePath(path));
        }

        [TestMethod]
        [DataRow(null)]
        [DataRow("")]
        [DataRow(@"map\0\abc.dat")]
        [DataRow(@"data\0\1500.dat")]
        [DataRow(@"map\0\1500.dat1")]
        [DataRow(@"xmap\0\1500.dat")]
        [DataRow(@"map\0\\1500.dat")]
        public void IsMapFilePath_不合法路徑(string path)
        {
            Assert.IsFalse(MapFileLocator.IsMapFilePath(path));
        }

        [TestMethod]
        public void BuildMapPath_組出的路徑都符合掃描用的格式()
        {
            // 備案的掃描方式與特徵碼方式, 必須認得同樣格式的路徑
            Assert.IsTrue(MapFileLocator.IsMapFilePath(MapFileLocator.BuildMapPath(0, 3, 1500)));
            Assert.IsTrue(MapFileLocator.IsMapFilePath(MapFileLocator.BuildMapPath(1, 3, 2855)));
        }

        [TestMethod]
        [DataRow(@"C:\cg\map", @"C:\cg\map\0\1500.dat", @"map\0\1500.dat")]
        [DataRow(@"C:\cg\map\", @"C:\cg\map\0\1500.dat", @"map\0\1500.dat", DisplayName = "目錄結尾有反斜線")]
        [DataRow(@"C:\cg\map", @"C:\cg\map\1\3\2855.dat", @"map\1\3\2855.dat")]
        [DataRow(@"C:\CG\MAP", @"c:\cg\map\0\1500.dat", @"map\0\1500.dat", DisplayName = "不分大小寫")]
        public void GetRelativeMapPath_轉成與遊戲記憶體相同格式的相對路徑(string mapDir, string file, string expected)
        {
            Assert.AreEqual(expected, MapFileLocator.GetRelativeMapPath(mapDir, file));
        }

        [TestMethod]
        [DataRow(@"C:\cg\map", @"C:\other\map\0\1500.dat")]
        [DataRow(@"C:\cg\map", @"C:\cg\mapx\0\1500.dat", DisplayName = "前綴相同但不是同一個資料夾")]
        public void GetRelativeMapPath_檔案不在map資料夾下_拋出例外(string mapDir, string file)
        {
            Assert.ThrowsExactly<ArgumentException>(() => MapFileLocator.GetRelativeMapPath(mapDir, file));
        }
    }
}
