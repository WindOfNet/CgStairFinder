using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Runtime.Serialization;

namespace CgStairFinder
{
    /// <summary>
    /// 程式設定, 以 JSON 存檔 (讀寫見 <see cref="SettingsStore"/>)
    /// 注意: DataContractJsonSerializer 反序列化時不會執行建構式與屬性初始值, 預設值統一在 <see cref="SetDefaults"/> 設定,
    /// JSON 中缺少的欄位才會是預設值
    /// </summary>
    [DataContract]
    internal class AppSettings
    {
        /// <summary>設定檔格式版本, 之後調整欄位時用來轉換舊資料</summary>
        public const int CURRENT_VERSION = 1;

        [DataMember(Name = "version", Order = 0)]
        public int Version { get; set; }

        /// <summary>魔力寶貝安裝目錄 (含 map 資料夾)</summary>
        [DataMember(Name = "cgDir", Order = 1, EmitDefaultValue = false)]
        public string CgDir { get; set; }

        /// <summary>主視窗位置與大小 (含小地圖), null 表示置中顯示</summary>
        [DataMember(Name = "window", Order = 2, EmitDefaultValue = false)]
        public WindowBounds Window { get; set; }

        [DataMember(Name = "miniMapVisible", Order = 3)]
        public bool MiniMapVisible { get; set; }

        /// <summary>小地圖寬度, null 表示預設寬度</summary>
        [DataMember(Name = "miniMapWidth", Order = 4, EmitDefaultValue = false)]
        public int? MiniMapWidth { get; set; }

        [DataMember(Name = "topMost", Order = 5)]
        public bool TopMost { get; set; }

        [DataMember(Name = "darkMode", Order = 6)]
        public bool DarkMode { get; set; }

        /// <summary>小地圖上不顯示的地圖物件種類 (存 <see cref="MapObjectType"/> 的名稱, e.g. "Pet")</summary>
        [DataMember(Name = "hiddenMapObjects", Order = 7)]
        public List<string> HiddenMapObjects { get; set; }

        /// <summary>
        /// 不顯示的地圖物件種類; 不認得的名稱 (e.g. 之後版本才有的種類) 忽略
        /// </summary>
        public IList<MapObjectType> GetHiddenMapObjectTypes()
        {
            return (HiddenMapObjects ?? new List<string>())
                .Select(name => Enum.TryParse(name, out MapObjectType type) && Enum.IsDefined(typeof(MapObjectType), type) ? (MapObjectType?)type : null)
                .Where(t => t.HasValue)
                .Select(t => t.Value)
                .Distinct()
                .ToList();
        }

        public void SetHiddenMapObjectTypes(IEnumerable<MapObjectType> types)
        {
            HiddenMapObjects = types.Distinct().OrderBy(t => t).Select(t => t.ToString()).ToList();
        }

        public AppSettings()
        {
            SetDefaults(default(StreamingContext));
        }

        [OnDeserializing]
        void SetDefaults(StreamingContext context)
        {
            Version = CURRENT_VERSION;
            CgDir = null;
            Window = null;
            MiniMapVisible = true;
            MiniMapWidth = null;
            TopMost = false;
            DarkMode = false;
            HiddenMapObjects = new List<string>();
        }
    }

    [DataContract]
    internal class WindowBounds
    {
        [DataMember(Name = "x", Order = 0)] public int X { get; set; }
        [DataMember(Name = "y", Order = 1)] public int Y { get; set; }
        [DataMember(Name = "width", Order = 2)] public int Width { get; set; }
        [DataMember(Name = "height", Order = 3)] public int Height { get; set; }

        public static WindowBounds From(Rectangle r) => new WindowBounds { X = r.X, Y = r.Y, Width = r.Width, Height = r.Height };

        public Rectangle ToRectangle() => new Rectangle(X, Y, Width, Height);

        /// <summary>
        /// 視窗標題列是否還在某個螢幕的可見範圍內 (例如拔掉外接螢幕後, 存下的位置可能已經看不到)
        /// </summary>
        public bool IsVisibleOn(IEnumerable<Rectangle> screens)
        {
            if (Width <= 0 || Height <= 0)
            {
                return false;
            }

            // 至少要看得到標題列的一部分 (高 30, 寬 100), 才拖得回來
            var titleBar = new Rectangle(X, Y, Width, 30);
            return screens.Any(s =>
            {
                var visible = Rectangle.Intersect(s, titleBar);
                return visible.Width >= 100 && visible.Height >= 10;
            });
        }
    }
}
