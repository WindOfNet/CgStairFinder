using System;
using System.IO;
using System.Linq;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;
using System.Xml.Linq;

namespace CgStairFinder
{
    /// <summary>
    /// 設定檔的讀寫
    ///
    /// 位置: 優先放在 exe 旁邊 (可攜式, 整個資料夾複製到別台電腦就能用);
    ///       exe 所在資料夾不能寫入時 (e.g. Program Files), 改放 %APPDATA%\CgStairFinder.
    ///       讀取時也依這個順序, 先找到哪個就用哪個.
    /// 舊版: 以前用 .NET ApplicationSettings 存在 %LOCALAPPDATA%\CgStairFinder\CgStairFinder.exe_*\版本\user.config,
    ///       位置會隨 exe 路徑與版本號改變; 新設定檔不存在時, 從最新的 user.config 搬移遊戲目錄.
    /// </summary>
    internal class SettingsStore
    {
        public const string FILE_NAME = "CgStairFinder.json";
        const string LEGACY_FOLDER_PATTERN = "CgStairFinder.exe_*";

        readonly string portablePath;
        readonly string appDataPath;
        readonly string legacyDirectory;

        /// <summary>最後一次成功讀取或寫入的設定檔路徑 (還沒有設定檔時為 null)</summary>
        public string FilePath { get; private set; }

        /// <param name="portableDirectory">exe 所在資料夾</param>
        /// <param name="appDataDirectory">exe 資料夾不能寫入時的備用資料夾</param>
        /// <param name="legacyDirectory">舊版 user.config 的上層資料夾 (%LOCALAPPDATA%\CgStairFinder), null 表示不搬移舊設定</param>
        public SettingsStore(string portableDirectory, string appDataDirectory, string legacyDirectory)
        {
            portablePath = Path.Combine(portableDirectory, FILE_NAME);
            appDataPath = Path.Combine(appDataDirectory, FILE_NAME);
            this.legacyDirectory = legacyDirectory;
        }

        public static SettingsStore CreateDefault()
        {
            return new SettingsStore(
                AppDomain.CurrentDomain.BaseDirectory,
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "CgStairFinder"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CgStairFinder"));
        }

        /// <summary>
        /// 讀取設定. 沒有設定檔時嘗試搬移舊版設定; 檔案損壞時備份成 .bak 並使用預設值. 不會拋出例外
        /// </summary>
        public AppSettings Load()
        {
            foreach (var path in new[] { portablePath, appDataPath })
            {
                if (File.Exists(path))
                {
                    FilePath = path;
                    return ReadOrDefault(path);
                }
            }

            // 第一次使用新版: 搬移舊版的遊戲目錄設定
            var settings = new AppSettings { CgDir = ReadLegacyCgDir(legacyDirectory) };
            if (settings.CgDir != null)
            {
                TrySave(settings);
            }
            return settings;
        }

        /// <summary>
        /// 儲存設定: 先寫 exe 旁邊, 不能寫入時改寫 %APPDATA%. 兩處都失敗時拋出最後的例外
        /// </summary>
        public void Save(AppSettings settings)
        {
            settings.Version = AppSettings.CURRENT_VERSION;
            try
            {
                Write(portablePath, settings);
                FilePath = portablePath;
            }
            catch (Exception ex) when (ex is UnauthorizedAccessException || ex is IOException)
            {
                Write(appDataPath, settings);
                FilePath = appDataPath;
            }
        }

        /// <summary>
        /// 儲存設定, 失敗時回傳 false 而不拋出例外
        /// </summary>
        public bool TrySave(AppSettings settings)
        {
            try
            {
                Save(settings);
                return true;
            }
            catch (Exception ex) when (ex is UnauthorizedAccessException || ex is IOException)
            {
                return false;
            }
        }

        static AppSettings ReadOrDefault(string path)
        {
            try
            {
                using (var stream = File.OpenRead(path))
                {
                    var settings = (AppSettings)new DataContractJsonSerializer(typeof(AppSettings)).ReadObject(stream);
                    return settings ?? new AppSettings();
                }
            }
            catch (Exception ex) when (ex is SerializationException || ex is InvalidCastException || ex is System.Xml.XmlException)
            {
                // 內容損壞 (e.g. 手動編輯打錯字): 先備份, 下次存檔才不會把使用者的內容直接蓋掉
                try
                {
                    File.Copy(path, path + ".bak", true);
                }
                catch (Exception copyEx) when (copyEx is UnauthorizedAccessException || copyEx is IOException) { }
                return new AppSettings();
            }
            catch (Exception ex) when (ex is UnauthorizedAccessException || ex is IOException)
            {
                return new AppSettings();
            }
        }

        /// <summary>
        /// 先寫到暫存檔再取代, 避免寫到一半當機時設定檔毀損
        /// </summary>
        static void Write(string path, AppSettings settings)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var tempPath = path + ".tmp";
            using (var stream = File.Create(tempPath))
            using (var writer = JsonReaderWriterFactory.CreateJsonWriter(stream, new UTF8Encoding(false), false, true, "  "))
            {
                new DataContractJsonSerializer(typeof(AppSettings)).WriteObject(writer, settings);
            }

            if (!File.Exists(path))
            {
                File.Move(tempPath, path);
                return;
            }

            try
            {
                File.Replace(tempPath, path, null);
            }
            catch (Exception ex) when (ex is IOException || ex is PlatformNotSupportedException)
            {
                // 部分檔案系統 (e.g. FAT32 隨身碟) 不支援 Replace, 改用覆蓋複製
                File.Copy(tempPath, path, true);
                File.Delete(tempPath);
            }
        }

        /// <summary>
        /// 從舊版的 user.config 讀取遊戲目錄. 有多份時 (不同 exe 路徑 / 版本) 取最後修改且有值的那份
        /// </summary>
        internal static string ReadLegacyCgDir(string legacyDirectory)
        {
            if (legacyDirectory == null || !Directory.Exists(legacyDirectory))
            {
                return null;
            }

            try
            {
                var configs = Directory.GetDirectories(legacyDirectory, LEGACY_FOLDER_PATTERN)
                    .SelectMany(dir => Directory.GetFiles(dir, "user.config", SearchOption.AllDirectories))
                    .Select(path => new FileInfo(path))
                    .OrderByDescending(f => f.LastWriteTimeUtc);

                foreach (var config in configs)
                {
                    var value = TryReadCgDirFromUserConfig(config.FullName);
                    if (!string.IsNullOrWhiteSpace(value))
                    {
                        return value;
                    }
                }
            }
            catch (Exception ex) when (ex is UnauthorizedAccessException || ex is IOException) { }
            return null;
        }

        static string TryReadCgDirFromUserConfig(string path)
        {
            try
            {
                // <userSettings><CgStairFinder.Settings><setting name="cgDir"><value>...</value></setting>
                return XDocument.Load(path)
                    .Descendants("setting")
                    .FirstOrDefault(e => (string)e.Attribute("name") == "cgDir")
                    ?.Element("value")?.Value;
            }
            catch (Exception)
            {
                // 舊設定檔損壞就不搬移
                return null;
            }
        }
    }
}
