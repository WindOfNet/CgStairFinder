using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace CgStairFinder
{
    public partial class Main : Form
    {
        public Main()
        {
            InitializeComponent();
            ApplyTheme();
        }

        /// <summary>
        /// 套用配色 (寫在程式碼而非 Designer, 讓設計工具維持可開啟)
        /// </summary>
        private void ApplyTheme()
        {
            BackColor = Theme.Background;
            ForeColor = Theme.Text;
            label1.ForeColor = Theme.SubtleText;
            label2.ForeColor = Theme.SubtleText;
            listBox1.BackColor = Theme.Surface;
            Theme.StyleLink(linkLabel1);
            Theme.StyleLink(linkLabel2);
            Theme.StyleButton(button2);
            Theme.StyleButton(button3);
            Theme.StyleButton(button4);
            SetDetectButtonState(false);

            boldFont = new Font(Font, FontStyle.Bold);
            Disposed += (s, e) => boldFont.Dispose();
            // 類型欄寬取最長的類型文字, 讓每列的方向箭頭對齊
            typeColumnWidth = Enum.GetValues(typeof(StairType)).Cast<StairType>()
                .Max(t => TextRenderer.MeasureText(CgStair.Translate(t), boldFont, Size.Empty, TextFormatFlags.NoPadding).Width);
        }

        /// <summary>
        /// 開始偵測按鈕: 未偵測時為藍色「開始偵測」, 偵測中為紅色「停止偵測」
        /// </summary>
        private void SetDetectButtonState(bool detecting)
        {
            button1.Text = detecting ? "停止偵測" : "開始偵測";
            Theme.StylePrimaryButton(button1,
                detecting ? Theme.Danger : Theme.Accent,
                detecting ? Theme.DangerHover : Theme.AccentHover);
        }

        #region dll import
        [DllImport("user32.dll")]
        private static extern bool SetForegroundWindow(IntPtr hWnd);
        [DllImport("user32.dll")]
        private static extern int ShowWindow(IntPtr hwnd, int nCmdShow);
        const int SW_RESTORE = 9;
        #endregion

        const string NO_WINDOW_TEXT = "不選擇視窗";
        const int PATH_DISPLAY_LENGTH = 16; // 路徑太長時只顯示最後幾個字

        readonly IDictionary<string, DetectLog> logs = new Dictionary<string, DetectLog>();
        readonly MapFileLocator mapFileLocator = new MapFileLocator();
        MiniMapForm miniMap;
        Font boldFont; // 清單中的樓梯類型文字
        int typeColumnWidth;
        CgMemoryLayout memoryLayout;
        int? memoryLayoutProcessId;

        /// <summary>
        /// 一次偵測取得的遊戲狀態
        /// </summary>
        private class DetectState
        {
            public FileInfo MapFile { get; set; }
            public string MapName { get; set; } = string.Empty; // e.g. 法蘭城
            public Point? Player { get; set; }                  // 玩家座標 (東, 南), 沒有選擇視窗時為 null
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
            SetCgDirDisplayText();
            CgListReload(true);
        }

        private void Main_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (logs.Count > 0)
            {
                e.Cancel = MessageBox.Show(this, "是否要結束程式？ (紀錄將會清除)", "提示", MessageBoxButtons.YesNo, MessageBoxIcon.Information) == DialogResult.No;
            }
        }

        #region 設定 / 視窗清單

        private void SetCgDirDisplayText()
        {
            var cgDir = Settings.Default.cgDir;

            if (string.IsNullOrEmpty(cgDir))
            {
                linkLabel2.Text = "未設定魔力寶貝目錄";
                return;
            }

            linkLabel2.Text = cgDir;
            toolTip1.SetToolTip(linkLabel2, linkLabel2.Text);
        }

        private void LinkLabel2_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
        {
            using (var dialog = new FolderBrowserDialog { Description = "選擇魔力寶貝資料夾", SelectedPath = Settings.Default.cgDir })
            {
                // 按取消時不更動原本的設定
                if (dialog.ShowDialog(this) != DialogResult.OK)
                {
                    return;
                }

                Settings.Default.cgDir = dialog.SelectedPath;
                Settings.Default.Save();
            }
            SetCgDirDisplayText();
        }

        private void CgListReload(bool selectFirstItem)
        {
            foreach (var p in comboBox1.Items.OfType<Process>())
            {
                p.Dispose();
            }

            comboBox1.Items.Clear();
            comboBox1.Items.Add(NO_WINDOW_TEXT);
            comboBox1.Items.AddRange(Process.GetProcessesByName("bluecg"));
            comboBox1.Items.AddRange(Process.GetProcessesByName("bluehd"));
            comboBox1.Items.AddRange(Process.GetProcessesByName("cg"));
            comboBox1.DisplayMember = "MainWindowTitle";
            comboBox1.SelectedIndex = selectFirstItem && comboBox1.Items.Count > 1 ? 1 : 0;
        }

        private void Button2_Click(object sender, EventArgs e)
        {
            CgListReload(false);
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

        private void CheckBox1_CheckedChanged(object sender, EventArgs e)
        {
            if (!checkBox1.Checked)
            {
                miniMap?.Hide();
                return;
            }

            if (miniMap == null || miniMap.IsDisposed)
            {
                miniMap = new MiniMapForm { Owner = this, Location = new Point(Right, Top) };
                // 關閉小地圖視窗時只隱藏, 並取消勾選
                miniMap.FormClosing += (s, args) =>
                {
                    if (args.CloseReason == CloseReason.UserClosing)
                    {
                        args.Cancel = true;
                        checkBox1.Checked = false;
                    }
                };
            }
            miniMap.Show();
        }

        private void UpdateMiniMap(FileInfo mapFile, CgMapData data, IList<CgStair> cgStairs, Point? player)
        {
            if (miniMap != null && miniMap.Visible)
            {
                miniMap.UpdateMap(mapFile, data, cgStairs, player);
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

            var cgDir = Settings.Default.cgDir;
            if (string.IsNullOrEmpty(cgDir) ||
                !Directory.Exists(Path.Combine(cgDir, "map")))
            {
                MessageBox.Show(this, "啟動失敗, 請確認路徑是否正確", "訊息", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            Start();
        }

        private void Start()
        {
            timer1.Interval = 10; // 第一次馬上偵測, 之後在 Timer1_Tick 改回 500ms
            timer1.Start();
            SetDetectButtonState(true);
            button2.Enabled = false;
            comboBox1.Enabled = false;
        }

        private void Stop()
        {
            timer1.Stop();
            label2.ResetText();
            listBox1.Items.Clear();
            miniMap?.ClearMap();
            SetDetectButtonState(false);
            button2.Enabled = true;
            comboBox1.Enabled = true;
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
                var data = CgMapData.Load(state.MapFile);
                var cgStairs = CgMapStairFinder.GetStairs(data);

                label2.Text = ShortenPath(state.MapFile.FullName);
                UpdateMiniMap(state.MapFile, data, cgStairs, state.Player);
                ShowStairs(cgStairs, state.Player);

                if (cgStairs.Count > 0)
                {
                    logs[state.MapFile.Name] = new DetectLog { MapCode = state.MapFile.Name, MapName = state.MapName, CgStairs = cgStairs, DetectTime = DateTime.Now };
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
        /// 有選擇視窗: 從遊戲記憶體讀取地圖名稱、地圖檔路徑、玩家座標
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
                var mapFile = path == null ? null : new FileInfo(Path.Combine(Settings.Default.cgDir, path));
                if (mapFile == null || !mapFile.Exists)
                {
                    throw new Exception("無法讀取地圖檔");
                }

                var nameBytes = ProcessMemory.ReadBytes(hProcess, memoryLayout.MapNameAddress, 32) ?? new byte[0];
                var east = ProcessMemory.ReadSingle(hProcess, memoryLayout.EastAddress);
                var south = ProcessMemory.ReadSingle(hProcess, memoryLayout.SouthAddress);

                return new DetectState
                {
                    MapFile = mapFile,
                    MapName = Encoding.Default.GetString(nameBytes.TakeWhile(x => x != 0).ToArray()),
                    // 座標為 float, 除以 64 才是格子座標
                    Player = east.HasValue && south.HasValue ? new Point((int)(east.Value / 64), (int)(south.Value / 64)) : (Point?)null
                };
            }
            finally
            {
                ProcessMemory.Close(hProcess);
            }
        }

        /// <summary>
        /// 不選擇視窗: 取 map 資料夾下最後修改的地圖檔
        /// </summary>
        private DetectState GetLatestMapFileState()
        {
            var mapFile = new DirectoryInfo(Path.Combine(Settings.Default.cgDir, "map"))
                .GetFiles("*.dat", SearchOption.AllDirectories)
                .OrderByDescending(f => f.LastWriteTime)
                .FirstOrDefault();
            if (mapFile == null)
            {
                throw new Exception("map 資料夾中找不到地圖檔");
            }

            Text = mapFile.Name;
            return new DetectState { MapFile = mapFile };
        }

        private void ShowStairs(IList<CgStair> cgStairs, Point? player)
        {
            listBox1.BeginUpdate();
            try
            {
                listBox1.Items.Clear();
                if (cgStairs.Count == 0)
                {
                    listBox1.Items.Add("沒有找到任何樓梯");
                    return;
                }

                foreach (var c in cgStairs)
                {
                    listBox1.Items.Add(new StairListItem
                    {
                        Stair = c,
                        Direction = player.HasValue ? GetDirectionArrow(c.East - player.Value.X, c.South - player.Value.Y) : string.Empty
                    });
                }
            }
            finally
            {
                listBox1.EndUpdate();
            }
        }

        // 遊戲畫面為 45 度菱形視角, 以「南」為 0 度、「東」為 90 度計算角度, 每 45 度一個方向
        static readonly string[] directionArrows = { "↘", "→", "↗", "↑", "↖", "←", "↙", "↓" };

        /// <summary>
        /// 樓梯相對於玩家的方向 (畫面上的箭頭)
        /// </summary>
        static string GetDirectionArrow(int deltaEast, int deltaSouth)
        {
            var degrees = Math.Atan2(deltaEast, deltaSouth) / Math.PI * 180;
            var sector = (int)Math.Round(degrees / 45);
            return directionArrows[(sector % 8 + 8) % 8];
        }

        static string ShortenPath(string path)
        {
            return path.Length > PATH_DISPLAY_LENGTH + 2
                ? $"...{path.Substring(path.Length - PATH_DISPLAY_LENGTH)}"
                : path;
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
            var item = ((ListBox)sender).Items[e.Index];
            using (var surface = new SolidBrush(Theme.Surface))
            {
                g.FillRectangle(surface, e.Bounds);
            }

            const TextFormatFlags flags = TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine;
            if (!(item is StairListItem stair))
            {
                // 一般訊息 (e.g. 沒有找到任何樓梯)
                TextRenderer.DrawText(g, item.ToString(), Font, e.Bounds, Theme.SubtleText, flags | TextFormatFlags.HorizontalCenter);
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
            TextRenderer.DrawText(g, stair.Coordinate, Font, content, Theme.Text, flags);
            TextRenderer.DrawText(g, stair.TypeText, boldFont, content, color, flags | TextFormatFlags.Right);

            // 方向箭頭放在類型欄左邊的固定位置
            var arrowArea = Rectangle.FromLTRB(content.Right - typeColumnWidth - 34, content.Top, content.Right - typeColumnWidth - 8, content.Bottom);
            TextRenderer.DrawText(g, stair.Direction, boldFont, arrowArea, Theme.Text, flags | TextFormatFlags.HorizontalCenter);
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

            var sb = new StringBuilder();
            foreach (var log in logs.Values.OrderBy(x => x.DetectTime))
            {
                var stairs = string.Join(" | ", from a in log.CgStairs
                                                orderby a.Type
                                                select $"{a.East}, {a.South} -- {CgStair.Translate(a.Type)}");
                sb.AppendLine($"{log.DetectTime:yyyy-MM-dd HH:mm:ss} {log.MapCode}({log.MapName}): {stairs}");
            }

            sb.AppendLine();
            sb.AppendLine();
            sb.AppendLine("powered by CgStairFinder (https://github.com/WindOfNet/CgStairFinder/releases/latest)");

            var tmpPath = Path.GetTempFileName();
            File.WriteAllText(tmpPath, sb.ToString());
            Process.Start("notepad.exe", tmpPath);
        }

        private void LinkLabel1_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
        {
            Process.Start("https://github.com/WindOfNet/CgStairFinder");
        }
    }
}
