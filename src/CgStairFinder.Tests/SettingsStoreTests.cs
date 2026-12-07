using System.Collections.Generic;
using System.Linq;
using System.Drawing;
using System.IO;
using System.Text;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CgStairFinder.Tests
{
    [TestClass]
    public class SettingsStoreTests
    {
        string root;
        string portableDir;
        string appDataDir;
        string legacyDir;

        [TestInitialize]
        public void Init()
        {
            root = MapFileBuilder.NewTempDirectory();
            portableDir = Path.Combine(root, "exe");
            appDataDir = Path.Combine(root, "appdata");
            legacyDir = Path.Combine(root, "localappdata");
            Directory.CreateDirectory(portableDir);
        }

        [TestCleanup]
        public void Cleanup() => Directory.Delete(root, true);

        SettingsStore CreateStore(string portable = null) => new SettingsStore(portable ?? portableDir, appDataDir, legacyDir);

        string PortableFile => Path.Combine(portableDir, SettingsStore.FILE_NAME);
        string AppDataFile => Path.Combine(appDataDir, SettingsStore.FILE_NAME);

        static AppSettings Sample() => new AppSettings
        {
            CgDir = @"D:\遊戲\魔力寶貝",
            Window = new WindowBounds { X = 100, Y = -20, Width = 640, Height = 400 },
            MiniMapVisible = false,
            MiniMapWidth = 333,
            TopMost = true,
            DarkMode = true,
            HiddenMapObjects = new List<string> { "Pet", "Player" },
        };

        static void AssertSame(AppSettings expected, AppSettings actual)
        {
            Assert.AreEqual(expected.CgDir, actual.CgDir);
            Assert.AreEqual(expected.Window?.ToRectangle(), actual.Window?.ToRectangle());
            Assert.AreEqual(expected.MiniMapVisible, actual.MiniMapVisible);
            Assert.AreEqual(expected.MiniMapWidth, actual.MiniMapWidth);
            Assert.AreEqual(expected.TopMost, actual.TopMost);
            Assert.AreEqual(expected.DarkMode, actual.DarkMode);
            CollectionAssert.AreEqual(expected.HiddenMapObjects, actual.HiddenMapObjects);
        }

        static void AssertDefaults(AppSettings settings)
        {
            Assert.IsNull(settings.CgDir);
            Assert.IsNull(settings.Window);
            Assert.IsTrue(settings.MiniMapVisible, "小地圖預設開啟");
            Assert.IsNull(settings.MiniMapWidth);
            Assert.IsFalse(settings.TopMost);
            Assert.IsFalse(settings.DarkMode, "預設為淺色模式");
            Assert.AreEqual(0, settings.HiddenMapObjects.Count, "地圖物件預設全部顯示");
            Assert.AreEqual(AppSettings.CURRENT_VERSION, settings.Version);
        }

        [TestMethod]
        public void Load_沒有任何設定檔_回傳預設值且不建立檔案()
        {
            var store = CreateStore();

            AssertDefaults(store.Load());
            Assert.IsNull(store.FilePath);
            Assert.IsFalse(File.Exists(PortableFile));
        }

        [TestMethod]
        public void Save_優先存在exe旁邊_讀回相同內容()
        {
            var store = CreateStore();
            store.Save(Sample());

            Assert.AreEqual(PortableFile, store.FilePath);
            Assert.IsFalse(File.Exists(AppDataFile));
            AssertSame(Sample(), CreateStore().Load());
        }

        [TestMethod]
        public void Save_exe旁邊無法寫入_改存AppData()
        {
            // 用一個「檔案」當成 exe 資料夾, 在它底下建立設定檔一定會失敗
            var notWritable = Path.Combine(root, "readonly.bin");
            File.WriteAllText(notWritable, "");
            var store = CreateStore(notWritable);

            store.Save(Sample());

            Assert.AreEqual(AppDataFile, store.FilePath);
            AssertSame(Sample(), CreateStore(notWritable).Load());
        }

        [TestMethod]
        public void Load_兩處都有設定檔_使用exe旁邊的()
        {
            CreateStore().Save(new AppSettings { CgDir = "portable" });
            Directory.CreateDirectory(appDataDir);
            File.Copy(PortableFile, AppDataFile);
            CreateStore().Save(new AppSettings { CgDir = "portable-new" });

            var store = CreateStore();
            Assert.AreEqual("portable-new", store.Load().CgDir);
            Assert.AreEqual(PortableFile, store.FilePath);
        }

        [TestMethod]
        public void Load_只有AppData有設定檔_讀取AppData的()
        {
            Directory.CreateDirectory(appDataDir);
            File.WriteAllText(AppDataFile, "{\"cgDir\":\"C:\\\\cg\"}");

            var store = CreateStore();
            Assert.AreEqual(@"C:\cg", store.Load().CgDir);
            Assert.AreEqual(AppDataFile, store.FilePath);
        }

        [TestMethod]
        public void Save_覆蓋既有設定檔_不留下暫存檔()
        {
            var store = CreateStore();
            store.Save(new AppSettings { CgDir = "first" });
            store.Save(new AppSettings { CgDir = "second" });

            Assert.AreEqual("second", CreateStore().Load().CgDir);
            Assert.IsFalse(File.Exists(PortableFile + ".tmp"));
        }

        [TestMethod]
        public void Save_JSON格式易讀_中文路徑不跳脫()
        {
            CreateStore().Save(Sample());
            var json = File.ReadAllText(PortableFile, Encoding.UTF8);

            StringAssert.Contains(json, "\"cgDir\"");
            StringAssert.Contains(json, @"D:\\遊戲\\魔力寶貝");
            StringAssert.Contains(json, "\n", "應為多行縮排格式, 方便手動編輯");
        }

        [TestMethod]
        public void Load_缺少欄位_使用預設值()
        {
            File.WriteAllText(PortableFile, "{\"version\":1,\"cgDir\":\"C:\\\\cg\"}");

            var settings = CreateStore().Load();

            Assert.AreEqual(@"C:\cg", settings.CgDir);
            Assert.IsTrue(settings.MiniMapVisible, "JSON 沒有 miniMapVisible 時應為預設的 true");
            Assert.IsNull(settings.Window);
        }

        [TestMethod]
        public void Load_有不認得的欄位_忽略()
        {
            File.WriteAllText(PortableFile, "{\"cgDir\":\"C:\\\\cg\",\"futureOption\":123}");

            Assert.AreEqual(@"C:\cg", CreateStore().Load().CgDir);
        }

        [TestMethod]
        [DataRow("{ 這不是 JSON")]
        [DataRow("{\"cgDir\":123,\"miniMapVisible\":\"abc\"}")]
        [DataRow("")]
        public void Load_內容損壞_回傳預設值並備份原檔(string content)
        {
            File.WriteAllText(PortableFile, content);

            AssertDefaults(CreateStore().Load());
            Assert.AreEqual(content, File.ReadAllText(PortableFile + ".bak"), "損壞的檔案應備份, 避免下次存檔時直接蓋掉");
        }

        #region 舊版 user.config 搬移

        void WriteLegacyConfig(string exeFolder, string version, string cgDir, System.DateTime lastWrite)
        {
            var dir = Path.Combine(legacyDir, exeFolder, version);
            Directory.CreateDirectory(dir);
            var path = Path.Combine(dir, "user.config");
            File.WriteAllText(path,
                "<?xml version=\"1.0\" encoding=\"utf-8\"?><configuration><userSettings><CgStairFinder.Settings>" +
                $"<setting name=\"cgDir\" serializeAs=\"String\"><value>{cgDir}</value></setting>" +
                "</CgStairFinder.Settings></userSettings></configuration>");
            File.SetLastWriteTimeUtc(path, lastWrite);
        }

        [TestMethod]
        public void Load_沒有新設定檔_從最新的舊版userconfig搬移遊戲目錄並存檔()
        {
            WriteLegacyConfig("CgStairFinder.exe_Url_aaa", "3.2.0.0", @"C:\old", new System.DateTime(2024, 1, 1));
            WriteLegacyConfig("CgStairFinder.exe_Url_bbb", "3.3.0.0", @"C:\new", new System.DateTime(2025, 1, 1));
            WriteLegacyConfig("CgStairFinder.exe_Url_ccc", "3.4.0.0", "", new System.DateTime(2026, 1, 1)); // 最新但沒有值

            var store = CreateStore();
            var settings = store.Load();

            Assert.AreEqual(@"C:\new", settings.CgDir);
            Assert.AreEqual(PortableFile, store.FilePath, "搬移後應立即存成新設定檔, 之後不再讀舊版");
            Assert.AreEqual(@"C:\new", CreateStore().Load().CgDir);
        }

        [TestMethod]
        public void Load_已有新設定檔_不讀舊版userconfig()
        {
            WriteLegacyConfig("CgStairFinder.exe_Url_aaa", "3.3.0.0", @"C:\legacy", new System.DateTime(2025, 1, 1));
            File.WriteAllText(PortableFile, "{\"cgDir\":\"C:\\\\current\"}");

            Assert.AreEqual(@"C:\current", CreateStore().Load().CgDir);
        }

        [TestMethod]
        public void ReadLegacyCgDir_只看CgStairFinder的資料夾_忽略損壞的檔案()
        {
            // build.ps1 下載的參考組件也放在 %LOCALAPPDATA%\CgStairFinder\refasm, 不能被當成設定
            Directory.CreateDirectory(Path.Combine(legacyDir, "refasm"));
            File.WriteAllText(Path.Combine(legacyDir, "refasm", "user.config"), "<configuration/>");
            var brokenDir = Path.Combine(legacyDir, "CgStairFinder.exe_Url_broken", "1.0.0.0");
            Directory.CreateDirectory(brokenDir);
            File.WriteAllText(Path.Combine(brokenDir, "user.config"), "<not xml");

            Assert.IsNull(SettingsStore.ReadLegacyCgDir(legacyDir));
            Assert.IsNull(SettingsStore.ReadLegacyCgDir(Path.Combine(root, "not-exists")));
            Assert.IsNull(SettingsStore.ReadLegacyCgDir(null));
        }

        #endregion

        #region 視窗位置

        static readonly Rectangle[] screens = { new Rectangle(0, 0, 1920, 1040) };

        [TestMethod]
        [DataRow(100, 100, 600, 400, true, DisplayName = "在螢幕內")]
        [DataRow(-300, 100, 600, 400, true, DisplayName = "左邊超出, 標題列仍看得到")]
        [DataRow(1900, 100, 600, 400, false, DisplayName = "幾乎全在螢幕右側外")]
        [DataRow(100, 1035, 600, 400, false, DisplayName = "標題列在螢幕下方外")]
        [DataRow(100, -100, 600, 400, false, DisplayName = "標題列在螢幕上方外")]
        [DataRow(2500, 100, 600, 400, false, DisplayName = "在已拔掉的第二螢幕上")]
        [DataRow(100, 100, 0, 400, false, DisplayName = "寬度不合理")]
        public void WindowBounds_IsVisibleOn_標題列要看得到才還原(int x, int y, int width, int height, bool expected)
        {
            var bounds = new WindowBounds { X = x, Y = y, Width = width, Height = height };

            Assert.AreEqual(expected, bounds.IsVisibleOn(screens));
        }

        [TestMethod]
        public void WindowBounds_多螢幕時在任一螢幕可見即可()
        {
            var bounds = new WindowBounds { X = 2500, Y = 100, Width = 600, Height = 400 };

            Assert.IsTrue(bounds.IsVisibleOn(new[] { screens[0], new Rectangle(1920, 0, 1920, 1080) }));
        }

        #endregion

        [TestMethod]
        public void HiddenMapObjectTypes_存成名稱_不認得的名稱忽略()
        {
            var settings = new AppSettings();
            settings.SetHiddenMapObjectTypes(new[] { MapObjectType.Pet, MapObjectType.Npc, MapObjectType.Pet });

            CollectionAssert.AreEqual(new List<string> { "Npc", "Pet" }, settings.HiddenMapObjects);

            settings.HiddenMapObjects = new List<string> { "Pet", "Dragon", "99", "Item" };
            CollectionAssert.AreEqual(new[] { MapObjectType.Pet, MapObjectType.Item }, settings.GetHiddenMapObjectTypes().ToArray());
        }
    }
}
