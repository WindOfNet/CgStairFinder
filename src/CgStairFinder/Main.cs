using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace CgStairFinder
{
    public partial class Main : Form
    {
        public Main()
        {
            InitializeComponent();
            windowListTimer = new Timer(components) { Interval = WINDOW_LIST_REFRESH_INTERVAL };
            Text = DisplayText.APP_TITLE;

            boldFont = new Font(Font, FontStyle.Bold);
            Disposed += (s, e) => boldFont.Dispose();
            // 類型欄寬取最長的類型文字, 讓每列的方向箭頭對齊
            typeColumnWidth = Enum.GetValues(typeof(StairType)).Cast<StairType>()
                .Max(t => TextRenderer.MeasureText(CgStair.Translate(t), boldFont, Size.Empty, TextFormatFlags.NoPadding).Width);

            button3.IconGlyph = Theme.GlyphSwitchWindow;
            button4.IconGlyph = Theme.GlyphLog;
            dirButton.IconGlyph = Theme.GlyphFolder;
            SetDetectButtonState(false);
            SetTopMost(false);
            miniMap.TopMostToggleRequested += (s, e) => PinButton_Click(s, e);
            // 點小地圖圖例切換物件種類的顯示, 立即存檔
            miniMap.HiddenObjectTypesChanged += (s, e) =>
            {
                settings.SetHiddenMapObjectTypes(miniMap.HiddenObjectTypes);
                settingsStore.TrySave(settings);
            };
            ApplyTheme();
        }

        /// <summary>
        /// 套用目前配色 (淺色 / 深色). 寫在程式碼而非 Designer, 讓設計工具維持可開啟;
        /// 自繪控制項 (按鈕、下拉選單、狀態卡片、清單) 繪製時直接讀 <see cref="Theme.Current"/>, 這裡只要重畫
        /// </summary>
        private void ApplyTheme()
        {
            var p = Theme.Current;
            BackColor = p.Background;
            ForeColor = p.Text;
            listPanel.BackColor = p.Border;   // 清單外框
            listBox1.BackColor = p.Surface;
            miniMap.BackColor = p.Background;
            checkBox1.ForeColor = p.Text;
            linkLabel1.LinkColor = p.Accent;
            linkLabel1.ActiveLinkColor = p.AccentHover;
            linkLabel1.VisitedLinkColor = p.Accent;
            linkLabel1.LinkBehavior = LinkBehavior.HoverUnderline;

            themeButton.IconGlyph = Theme.IsDark ? Theme.GlyphSun : Theme.GlyphMoon;
            toolTip1.SetToolTip(themeButton, Theme.IsDark ? "切換為淺色模式" : "切換為深色模式");
            Theme.ApplyTitleBar(this);
            Invalidate(true); // 連同所有子控制項重畫
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            Theme.ApplyTitleBar(this); // 標題列顏色要等視窗建立後才能設定
        }

        /// <summary>
        /// 開始偵測按鈕: 未偵測時為藍色「▶ 開始偵測」, 偵測中為紅色「■ 停止偵測」
        /// </summary>
        private void SetDetectButtonState(bool detecting)
        {
            button1.Text = detecting ? "停止偵測" : "開始偵測";
            button1.IconGlyph = detecting ? Theme.GlyphStop : Theme.GlyphPlay;
            button1.Kind = detecting ? ButtonKind.Danger : ButtonKind.Primary;
        }

        /// <summary>
        /// 視窗維持在最上層 (圖釘按鈕與小地圖右鍵選單共用), 開啟時圖釘顯示為已釘選並以藍色標示
        /// </summary>
        private void SetTopMost(bool topMost)
        {
            TopMost = topMost;
            pinButton.Checked = topMost;
            pinButton.IconGlyph = topMost ? Theme.GlyphPinned : Theme.GlyphPin;
            toolTip1.SetToolTip(pinButton, topMost ? "取消維持在最上層" : "視窗維持在最上層");
        }

        /// <summary>
        /// 切換維持在最上層, 並立即存檔
        /// </summary>
        private void PinButton_Click(object sender, EventArgs e)
        {
            SetTopMost(!TopMost);
            settings.TopMost = TopMost;
            settingsStore.TrySave(settings);
        }

        /// <summary>
        /// 切換淺色 / 深色模式, 並立即存檔
        /// </summary>
        private void ThemeButton_Click(object sender, EventArgs e)
        {
            Theme.SetDark(!Theme.IsDark);
            settings.DarkMode = Theme.IsDark;
            ApplyTheme();
            settingsStore.TrySave(settings);
        }

        #region dll import
        [DllImport("user32.dll")]
        private static extern bool SetForegroundWindow(IntPtr hWnd);
        [DllImport("user32.dll")]
        private static extern int ShowWindow(IntPtr hwnd, int nCmdShow);
        const int SW_RESTORE = 9;
        #endregion

        const string NO_WINDOW_TEXT = "不選擇視窗";
        const int WINDOW_LIST_REFRESH_INTERVAL = 2000; // 遊戲視窗清單的更新間隔 (ms)

        readonly Timer windowListTimer;
        string windowListSignature; // 上次清單內容, 沒變就不重建
        int gameWindowCount;        // 上次清單中的遊戲數量
        string listMapPath;         // 樓梯清單目前顯示的地圖, 換地圖時清單才捲回最上面

        readonly IDictionary<string, DetectLog> logs = new Dictionary<string, DetectLog>();
        readonly MapFileLocator mapFileLocator = new MapFileLocator();
        readonly SettingsStore settingsStore = SettingsStore.CreateDefault();
        AppSettings settings = new AppSettings();

        // 圖片的通行旗標 (讀 GraphicInfo 約 160MB, 在背景讀取; 讀完前小地圖用舊的判斷方式)
        Task<GraphicPassability> passabilityTask;
        string passabilityCgDir;
        const int MINIMAP_MIN_WIDTH = 160;
        readonly MiniMapControl miniMap = new MiniMapControl { Dock = DockStyle.Fill, Visible = false };
        bool miniMapShown;
        int sidePanelWidth;  // 左側控制項區塊的寬度
        int miniMapWidth;    // 小地圖寬度, 隱藏後再顯示時還原
        Size baseMinimumSize; // 不含小地圖時的視窗最小尺寸
        readonly Font boldFont; // 清單中的樓梯類型文字
        readonly int typeColumnWidth;
        CgMemoryLayout memoryLayout;
        int? memoryLayoutProcessId;

        /// <summary>
        /// 一次偵測取得的遊戲狀態
        /// </summary>
        private class DetectState
        {
            public FileInfo MapFile { get; set; }
            // 相對於遊戲目錄的路徑 (e.g. map\1\3\2855.dat). 迷宮與一般地圖可能同檔名, 紀錄要用完整路徑區分
            public string RelativePath { get; set; }
            public string MapName { get; set; } = string.Empty; // e.g. 法蘭城
            public Point? Player { get; set; }                  // 玩家座標 (東, 南), 沒有選擇視窗時為 null
            public IList<MapObject> Objects { get; set; }       // 附近的 NPC / 玩家 / 道具等, 沒有選擇視窗時為 null
        }

        /// <summary>
        /// 清單項目: 保留樓梯資料, 讓繪製時直接依類型決定底色
        /// </summary>
        private class StairListItem
        {
            public CgStair Stair { get; set; }
            public string Direction { get; set; } = string.Empty; // 相對玩家的方向箭頭, 沒有座標時為空
            public string Coordinate => $"東 {Stair.East}, 南 {Stair.South}";
            public string TypeText => CgStair.Translate(Stair.Type);
            public override string ToString() => $"{Coordinate} {Direction} -- {TypeText}";
        }

        private void Main_Load(object sender, EventArgs e)
        {
            settings = settingsStore.Load();
            Theme.SetDark(settings.DarkMode);
            ApplyTheme();

            toolTip1.SetToolTip(comboBox1, "多開遊戲時請選擇要偵測的視窗\n「不選擇視窗」會讀取最後更新的地圖檔, 多個視窗同時移動時結果會來回切換");
            SetCgDirDisplayText();
            GetPassability(); // 先在背景開始讀取
            RefreshGameWindowList(); // 第一次: 有遊戲時自動選第一個
            windowListTimer.Tick += (s, args) => RefreshGameWindowList();
            windowListTimer.Start();

            InitMiniMap();
            checkBox1.Checked = settings.MiniMapVisible; // 預設開啟
            SetTopMost(settings.TopMost);
            miniMap.HiddenObjectTypes = settings.GetHiddenMapObjectTypes();
            RestoreWindowBounds();
        }

        /// <summary>
        /// 還原上次的視窗位置與大小; 沒有紀錄或位置已不在任何螢幕上 (e.g. 拔掉外接螢幕) 時置中顯示
        /// </summary>
        private void RestoreWindowBounds()
        {
            var saved = settings.Window;
            if (saved != null && saved.IsVisibleOn(Screen.AllScreens.Select(s => s.WorkingArea)))
            {
                Bounds = saved.ToRectangle();
                return;
            }
            CenterToScreen();
        }

        private void Main_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (logs.Count > 0)
            {
                e.Cancel = MessageBox.Show(this, "是否要結束程式？ (紀錄將會清除)", "提示", MessageBoxButtons.YesNo, MessageBoxIcon.Information) == DialogResult.No;
            }
        }

        /// <summary>
        /// 關閉時記住視窗位置、大小、小地圖與最上層顯示
        /// </summary>
        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            // 最小化時 Bounds 不是實際位置, 改用還原後的位置
            settings.Window = WindowBounds.From(WindowState == FormWindowState.Normal ? Bounds : RestoreBounds);
            settings.MiniMapVisible = miniMapShown;
            settings.MiniMapWidth = miniMapShown ? miniMap.Width : miniMapWidth;
            settings.TopMost = TopMost;
            settings.DarkMode = Theme.IsDark;
            settingsStore.TrySave(settings); // 關閉時存不了也不打擾使用者
            base.OnFormClosed(e);
        }

        #region 設定 / 視窗清單

        private void SetCgDirDisplayText()
        {
            var cgDir = settings.CgDir;

            if (string.IsNullOrEmpty(cgDir))
            {
                dirButton.Text = "選擇魔力寶貝目錄";
                toolTip1.SetToolTip(dirButton, "按一下選擇魔力寶貝的安裝資料夾");
                return;
            }

            dirButton.Text = cgDir;
            toolTip1.SetToolTip(dirButton, $"遊戲目錄: {cgDir}\n按一下可重新選擇");
        }

        private void DirButton_Click(object sender, EventArgs e)
        {
            using (var dialog = new FolderBrowserDialog { Description = "選擇魔力寶貝資料夾", SelectedPath = settings.CgDir })
            {
                // 按取消時不更動原本的設定
                if (dialog.ShowDialog(this) != DialogResult.OK)
                {
                    return;
                }

                settings.CgDir = dialog.SelectedPath;
            }
            SetCgDirDisplayText();
            GetPassability();

            if (!settingsStore.TrySave(settings))
            {
                MessageBox.Show(this, "無法儲存設定檔, 下次開啟程式時需要重新選擇魔力寶貝資料夾", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        /// <summary>
        /// 更新遊戲視窗下拉選單 (每 2 秒一次, 取代原本的「刷新」按鈕).
        /// 行程與視窗標題都沒變時不重建, 並保留目前的選擇; 規則見 <see cref="GameWindowList.ChooseSelectedIndex"/>
        /// </summary>
        private void RefreshGameWindowList()
        {
            // 偵測中選單是鎖住的, 而且偵測的遊戲關閉時要由 Timer1_Tick 停止偵測, 不能被這裡改掉選擇;
            // 使用者展開選單時更新會打斷選擇
            if (timer1.Enabled || comboBox1.DroppedDown)
            {
                return;
            }

            var processes = GameWindowList.GetGameProcesses();
            var signature = GameWindowList.GetSignature(processes);
            if (signature == windowListSignature)
            {
                processes.ForEach(p => p.Dispose());
                return;
            }

            var index = GameWindowList.ChooseSelectedIndex(
                (comboBox1.SelectedItem as Process)?.Id, gameWindowCount, processes.Select(p => p.Id).ToList());

            comboBox1.BeginUpdate();
            foreach (var p in comboBox1.Items.OfType<Process>())
            {
                p.Dispose();
            }
            comboBox1.Items.Clear();
            comboBox1.Items.Add(NO_WINDOW_TEXT);
            comboBox1.Items.AddRange(processes.ToArray<object>());
            comboBox1.DisplayMember = "MainWindowTitle";
            comboBox1.SelectedIndex = index;
            comboBox1.EndUpdate();

            windowListSignature = signature;
            gameWindowCount = processes.Count;
        }

        /// <summary>
        /// 切換到選擇的遊戲視窗
        /// </summary>
        private void Button3_Click(object sender, EventArgs e)
        {
            if (!(comboBox1.SelectedItem is Process process) || process.HasExited)
            {
                return;
            }

            ShowWindow(process.MainWindowHandle, SW_RESTORE);
            SetForegroundWindow(process.MainWindowHandle);
        }

        #endregion

        #region 小地圖

        /// <summary>
        /// 把小地圖放進主視窗右側: 左側控制項固定寬度, 小地圖填滿剩餘空間
        /// (在程式碼中加入, 不放進 Designer)
        /// </summary>
        private void InitMiniMap()
        {
            Controls.Add(miniMap);
            miniMap.BringToFront(); // Dock = Fill 的控制項要在最上層, 才會填滿其他 Dock 控制項以外的空間

            // 以目前 (已依 DPI 縮放後) 的大小為準
            sidePanelWidth = ClientSize.Width;
            baseMinimumSize = MinimumSize;
            // 上次的寬度, 沒有紀錄時預設接近正方形
            miniMapWidth = Math.Max(settings.MiniMapWidth ?? ClientSize.Height, MINIMAP_MIN_WIDTH);
        }

        private void CheckBox1_CheckedChanged(object sender, EventArgs e)
        {
            SetMiniMapVisible(checkBox1.Checked);
        }

        /// <summary>
        /// 顯示 / 隱藏小地圖, 同時加寬 / 縮回主視窗, 左側控制項維持原本寬度
        /// </summary>
        private void SetMiniMapVisible(bool visible)
        {
            if (visible == miniMapShown)
            {
                return;
            }
            miniMapShown = visible;

            SuspendLayout();
            if (visible)
            {
                tableLayoutPanel2.Dock = DockStyle.Left;
                tableLayoutPanel2.Width = sidePanelWidth;
                miniMap.Visible = true;
                ClientSize = new Size(sidePanelWidth + miniMapWidth, ClientSize.Height);
                MinimumSize = new Size(baseMinimumSize.Width + MINIMAP_MIN_WIDTH, baseMinimumSize.Height);
            }
            else
            {
                miniMapWidth = miniMap.Width; // 記住寬度, 再次顯示時還原
                miniMap.Visible = false;
                tableLayoutPanel2.Dock = DockStyle.Fill;
                MinimumSize = baseMinimumSize;
                ClientSize = new Size(sidePanelWidth, ClientSize.Height);
            }
            ResumeLayout();
        }

        private void UpdateMiniMap(FileInfo mapFile, CgMapData data, IList<CgStair> cgStairs, Point? player, IList<MapObject> objects)
        {
            if (miniMapShown)
            {
                miniMap.UpdateMap(mapFile, data, cgStairs, player, objects);
            }
        }

        #endregion

        #region 偵測

        /// <summary>
        /// 按下開始偵測按鈕觸發
        /// </summary>
        private void Button1_Click(object sender, EventArgs e)
        {
            if (timer1.Enabled)
            {
                Stop();
                return;
            }

            var cgDir = settings.CgDir;
            if (string.IsNullOrEmpty(cgDir) ||
                !Directory.Exists(Path.Combine(cgDir, "map")))
            {
                MessageBox.Show(this, "啟動失敗, 請確認路徑是否正確", "訊息", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            // 多開時「不選擇視窗」會在各視窗的地圖之間切換, 先提醒
            var gameCount = comboBox1.Items.OfType<Process>().Count();
            if (!(comboBox1.SelectedItem is Process) && gameCount > 1 &&
                MessageBox.Show(this,
                    $"目前開啟了 {gameCount} 個遊戲視窗。\n\n" +
                    "「不選擇視窗」會讀取最後更新的地圖檔, 多個視窗同時移動時, 偵測結果會在不同視窗的地圖之間切換。\n" +
                    "建議在下拉選單選擇要偵測的遊戲視窗。\n\n仍要繼續嗎？",
                    "提示", MessageBoxButtons.YesNo, MessageBoxIcon.Information) == DialogResult.No)
            {
                return;
            }

            Start();
        }

        private void Start()
        {
            timer1.Interval = 10; // 第一次馬上偵測, 之後在 Timer1_Tick 改回 500ms
            timer1.Start();
            SetDetectButtonState(true);
            comboBox1.Enabled = false;
        }

        private void Stop()
        {
            timer1.Stop();
            Text = DisplayText.APP_TITLE;
            statusCard.ShowIdle();
            listBox1.Items.Clear();
            listMapPath = null;
            miniMap.ClearMap();
            SetDetectButtonState(false);
            comboBox1.Enabled = true;
            RefreshGameWindowList(); // 偵測期間沒有更新, 停止後馬上更新一次
        }

        /// <summary>
        /// 啟動偵測後, 計時器每次的觸發行為
        /// </summary>
        private void Timer1_Tick(object sender, EventArgs e)
        {
            timer1.Interval = 500;
            var selectedProcess = comboBox1.SelectedItem as Process;

            try
            {
                var state = selectedProcess != null ? ReadGameState(selectedProcess) : GetLatestMapFileState();
                var data = CgMapData.Load(state.MapFile, GetPassability());
                var cgStairs = CgMapStairFinder.GetStairs(data);
                var teleports = CgMapStairFinder.GetTeleports(data);

                Text = DisplayText.GetDetectingTitle(state.MapName, state.MapFile.Name);
                statusCard.ShowDetecting(
                    string.IsNullOrEmpty(state.MapName) ? state.MapFile.Name : state.MapName,
                    DisplayText.GetStatusDetail(state.Player, state.RelativePath));
                UpdateMiniMap(state.MapFile, data, cgStairs, state.Player, state.Objects); // 小地圖自己會標出傳送點
                ShowStairs(state.RelativePath, cgStairs, teleports, state.Player);

                // 紀錄: 樓梯在前, 傳送點在後
                var points = cgStairs.Concat(teleports).ToList();
                if (points.Count > 0)
                {
                    logs[state.RelativePath] = new DetectLog { MapCode = state.RelativePath, MapName = state.MapName, CgStairs = points, DetectTime = DateTime.Now };
                }
            }
            // 遊戲執行中會同時寫入地圖檔, 讀到寫一半的檔案時等下一次再讀
            catch (Exception ex) when (ex is IOException || ex is InvalidDataException) { }
            catch (Exception ex)
            {
                Stop();
                MessageBox.Show(this, $"發生錯誤, 自動偵測已停止\n\n{ex.Message}", "訊息", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        /// <summary>
        /// 目前遊戲目錄的圖片通行旗標; 還在背景讀取或讀不到時回傳 null.
        /// 第一次呼叫 (或遊戲目錄改變) 時開始讀取; 小地圖每次偵測都會重建, 讀完後的下一次偵測就會套用
        /// </summary>
        private GraphicPassability GetPassability()
        {
            var cgDir = settings.CgDir;
            if (string.IsNullOrEmpty(cgDir))
            {
                return null;
            }

            if (passabilityTask == null || !string.Equals(passabilityCgDir, cgDir, StringComparison.OrdinalIgnoreCase))
            {
                passabilityCgDir = cgDir;
                passabilityTask = Task.Run(() => GraphicPassability.TryLoad(cgDir));
            }
            return passabilityTask.Status == TaskStatus.RanToCompletion ? passabilityTask.Result : null;
        }

        /// <summary>
        /// 有選擇視窗: 從遊戲記憶體讀取地圖名稱、地圖檔路徑、玩家座標、附近的地圖物件
        /// </summary>
        private DetectState ReadGameState(Process process)
        {
            if (process.HasExited)
            {
                throw new Exception("視窗偵測失敗");
            }

            var hProcess = ProcessMemory.Open(process.Id);
            if (hProcess == IntPtr.Zero)
            {
                // 遊戲以系統管理員身分執行時, 一般權限無法開啟
                throw new Exception("無法開啟遊戲行程\n若遊戲是以系統管理員身分執行, 本程式也需要以系統管理員身分執行");
            }

            try
            {
                // 特徵碼搜尋只在第一次或換視窗時做
                if (memoryLayoutProcessId != process.Id)
                {
                    memoryLayout = CgMemoryLayout.Resolve(hProcess);
                    memoryLayoutProcessId = process.Id;
                }

                var path = mapFileLocator.GetMapFilePath(process.Id, hProcess, memoryLayout);
                var mapFile = path == null ? null : new FileInfo(Path.Combine(settings.CgDir, path));
                if (mapFile == null || !mapFile.Exists)
                {
                    throw new Exception("無法讀取地圖檔");
                }

                var nameBytes = ProcessMemory.ReadBytes(hProcess, memoryLayout.MapNameAddress, 32);
                var east = ProcessMemory.ReadSingle(hProcess, memoryLayout.EastAddress);
                var south = ProcessMemory.ReadSingle(hProcess, memoryLayout.SouthAddress);

                return new DetectState
                {
                    MapFile = mapFile,
                    RelativePath = path,
                    MapName = GameText.Decode(nameBytes), // 遊戲字串固定為 Big5
                    // 座標為 float, 除以 64 才是格子座標
                    Player = east.HasValue && south.HasValue ? new Point((int)(east.Value / 64), (int)(south.Value / 64)) : (Point?)null,
                    // 只畫在小地圖上, 小地圖關閉時不用讀
                    Objects = miniMapShown ? MapObjectReader.Read(hProcess, memoryLayout) : null
                };
            }
            finally
            {
                ProcessMemory.Close(hProcess);
            }
        }

        /// <summary>
        /// 不選擇視窗: 取 map 資料夾下最後修改的地圖檔
        /// 多開遊戲時, 最後修改的檔案會在各視窗的地圖之間變動, 所以多開時應選擇特定視窗
        /// </summary>
        private DetectState GetLatestMapFileState()
        {
            var mapDir = new DirectoryInfo(Path.Combine(settings.CgDir, "map"));
            var mapFile = mapDir
                .GetFiles("*.dat", SearchOption.AllDirectories)
                .OrderByDescending(f => f.LastWriteTime)
                .FirstOrDefault();
            if (mapFile == null)
            {
                throw new Exception("map 資料夾中找不到地圖檔");
            }

            return new DetectState
            {
                MapFile = mapFile,
                // 與從遊戲記憶體取得的路徑相同格式: map\...\xxx.dat
                RelativePath = MapFileLocator.GetRelativeMapPath(mapDir.FullName, mapFile.FullName)
            };
        }

        /// <summary>
        /// 顯示清單: 樓梯在前, 傳送點 (每一格各一筆) 在後.
        /// 每次偵測 (500ms) 都會呼叫: 內容沒變時不重建; 內容改變 (e.g. 人物移動造成方向改變) 時保留捲動位置,
        /// 只有換地圖時才回到最上面, 否則使用者往下捲動看清單時會一直被拉回頂端
        /// </summary>
        private void ShowStairs(string mapPath, IList<CgStair> cgStairs, IList<CgStair> teleports, Point? player)
        {
            var items = new List<object>();
            if (cgStairs.Count == 0)
            {
                // 迷宮裡沒有樓梯通常代表還沒探索到, 有傳送點時仍先提示
                items.Add(teleports.Count == 0 ? "沒有找到任何樓梯或傳送點" : "沒有找到任何樓梯");
            }
            items.AddRange(cgStairs.Concat(teleports).Select(c => new StairListItem
            {
                Stair = c,
                Direction = player.HasValue ? DisplayText.GetDirectionArrow(c.East - player.Value.X, c.South - player.Value.Y) : string.Empty
            }));

            var sameMap = mapPath == listMapPath;
            if (sameMap && items.Select(i => i.ToString()).SequenceEqual(listBox1.Items.Cast<object>().Select(i => i.ToString())))
            {
                return;
            }

            var topIndex = listBox1.TopIndex;
            listBox1.BeginUpdate();
            try
            {
                listBox1.Items.Clear();
                listBox1.Items.AddRange(items.ToArray());
                // 換地圖時要明確捲回最上面: 在 BeginUpdate 期間清空再加入, ListBox 不一定會重設捲動位置
                if (listBox1.Items.Count > 0)
                {
                    listBox1.TopIndex = sameMap ? Math.Min(topIndex, listBox1.Items.Count - 1) : 0;
                }
                listMapPath = mapPath;
            }
            finally
            {
                listBox1.EndUpdate();
            }
        }

        #endregion

        /// <summary>
        /// 繪製清單項目: 左側色條 + 淡色底, 座標 / 方向 / 類型分欄顯示
        /// </summary>
        private void ListBox_DrawItem(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0)
            {
                return;
            }

            var g = e.Graphics;
            var p = Theme.Current;
            var item = ((ListBox)sender).Items[e.Index];
            using (var surface = new SolidBrush(p.Surface))
            {
                g.FillRectangle(surface, e.Bounds);
            }

            const TextFormatFlags flags = TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine;
            if (!(item is StairListItem stair))
            {
                // 一般訊息 (e.g. 沒有找到任何樓梯)
                TextRenderer.DrawText(g, item.ToString(), Font, e.Bounds, p.SubtleText, flags | TextFormatFlags.HorizontalCenter);
                return;
            }

            // 每列上下留 2px 間隔
            var row = Rectangle.FromLTRB(e.Bounds.Left + 2, e.Bounds.Top + 2, e.Bounds.Right - 2, e.Bounds.Bottom - 2);
            var color = Theme.GetStairColor(stair.Stair.Type);
            using (var tint = new SolidBrush(Theme.GetStairTint(stair.Stair.Type)))
            using (var bar = new SolidBrush(color))
            {
                g.FillRectangle(tint, row);
                g.FillRectangle(bar, row.Left, row.Top, 4, row.Height);
            }

            var content = Rectangle.FromLTRB(row.Left + 12, row.Top, row.Right - 10, row.Bottom);
            TextRenderer.DrawText(g, stair.Coordinate, Font, content, p.Text, flags);
            TextRenderer.DrawText(g, stair.TypeText, boldFont, content, Theme.GetStairTextColor(stair.Stair.Type), flags | TextFormatFlags.Right);

            // 方向箭頭放在類型欄左邊的固定位置
            var arrowArea = Rectangle.FromLTRB(content.Right - typeColumnWidth - 34, content.Top, content.Right - typeColumnWidth - 8, content.Bottom);
            TextRenderer.DrawText(g, stair.Direction, boldFont, arrowArea, p.Text, flags | TextFormatFlags.HorizontalCenter);
        }

        /// <summary>
        /// 輸出紀錄: 寫到暫存檔並用記事本開啟
        /// </summary>
        private void Button4_Click(object sender, EventArgs e)
        {
            if (logs.Count == 0)
            {
                MessageBox.Show(this, "沒有任何紀錄", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            var tmpPath = Path.GetTempFileName();
            File.WriteAllText(tmpPath, DisplayText.FormatDetectLogs(logs.Values));
            Process.Start("notepad.exe", tmpPath);
        }

        private void LinkLabel1_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
        {
            Process.Start("https://github.com/WindOfNet/CgStairFinder");
        }
    }
}
