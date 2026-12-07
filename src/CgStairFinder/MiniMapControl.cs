using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace CgStairFinder
{
    /// <summary>
    /// 簡易小地圖 (仿遊戲內 45 度菱形視角), 畫在深色圓角卡片中
    /// 卡片底色=未探索 淺色=已探索 灰藍=牆壁 紅色=上樓 綠色=下樓 洋紅=傳送 藍點=人物 (顏色見 Theme)
    /// 有選擇遊戲視窗時, 另外畫出附近的地圖物件 (NPC / 玩家 / 寵物 / 道具): 依種類上色的圓點 + 名稱小字;
    /// 點圖例中的物件種類可切換是否顯示 (樓梯 / 傳送點 / 人物一律顯示)
    /// 滑鼠滾輪以游標為中心縮放, 放大後可用左鍵拖曳平移, 卡片上方的「重設縮放」按鈕回到 100%
    /// 換地圖時維持目前的縮放倍率 (不自動重設)
    /// 嵌在主視窗右側 (字型沿用主視窗); 卡片外的底色 (BackColor) 由主視窗依淺色 / 深色模式設定
    /// </summary>
    public class MiniMapControl : Control
    {
        static readonly Color UnexploredColor = Theme.MapBackground;
        static readonly Color WalkableColor = Theme.MapWalkable;
        static readonly Color WallColor = Theme.MapWall;
        static readonly Color UpColor = Theme.StairUp;
        static readonly Color DownColor = Theme.StairDown;
        static readonly Color TeleportColor = Theme.Teleport;
        static readonly Color PlayerColor = Theme.Player;
        static readonly Color MarkerOutline = Color.FromArgb(15, 18, 24);

        const int MARGIN = 24;       // 卡片內緣到地圖的距離 (留給方位文字)
        const int CARD_INSET = 8;    // 卡片與控制項邊緣的距離 (左側緊貼主視窗的控制項區塊, 已有間距)
        const int CARD_RADIUS = 8;
        const float MAX_ZOOM = 16f;
        const float ZOOM_STEP = 1.25f; // 滾輪每一格的縮放倍率
        const string RESET_BUTTON_TEXT = "重設縮放";

        Bitmap mapBitmap;
        int mapWidth, mapHeight;
        IList<CgStair> stairs = new List<CgStair>();
        IList<Point> teleports = new List<Point>();
        Point? player;
        IList<MapObject> mapObjects = new List<MapObject>();
        bool objectsAvailable; // 有讀取地圖物件 (有選擇遊戲視窗), 才顯示物件種類的圖例
        Font objectFont; // 物件名稱的小字, 依控制項字型縮小

        // 圖例中可切換的物件種類: 隱藏的種類不畫圓點與名稱
        static readonly MapObjectType[] ToggleableObjectTypes = { MapObjectType.Npc, MapObjectType.Player, MapObjectType.Pet, MapObjectType.Item };
        readonly HashSet<MapObjectType> hiddenObjectTypes = new HashSet<MapObjectType>();
        readonly List<LegendItem> legendHitItems = new List<LegendItem>(); // 上次繪製時可點的圖例項目與範圍
        MapObjectType? legendHover;
        MapObjectType? legendPressed;

        // 縮放: 畫面座標 = 完整顯示整張地圖時的座標 * zoom + pan
        float zoom = 1f;
        PointF pan;
        Point? dragStart;
        PointF dragStartPan;

        // 「重設縮放」按鈕直接畫在卡片上 (卡片固定深色, 不用跟隨主視窗配色的 ModernButton)
        bool resetButtonHover;
        bool resetButtonPressed;

        /// <summary>右鍵選單按下「最上層顯示」, 由主視窗切換 (與標題列旁的圖釘按鈕同一個設定)</summary>
        public event EventHandler TopMostToggleRequested;

        /// <summary>點圖例切換物件種類的顯示後觸發, 由主視窗存檔</summary>
        public event EventHandler HiddenObjectTypesChanged;

        /// <summary>
        /// 不顯示的地圖物件種類 (設定檔還原時由主視窗設定)
        /// </summary>
        public IEnumerable<MapObjectType> HiddenObjectTypes
        {
            get => hiddenObjectTypes.OrderBy(t => t).ToList();
            set
            {
                hiddenObjectTypes.Clear();
                hiddenObjectTypes.UnionWith(value ?? Enumerable.Empty<MapObjectType>());
                Invalidate();
            }
        }

        /// <summary>
        /// 切換物件種類的顯示 (點圖例)
        /// </summary>
        internal void ToggleObjectType(MapObjectType type)
        {
            if (!hiddenObjectTypes.Remove(type))
            {
                hiddenObjectTypes.Add(type);
            }
            Invalidate();
            HiddenObjectTypesChanged?.Invoke(this, EventArgs.Empty);
        }

        public MiniMapControl()
        {
            BackColor = Theme.Current.Background;
            ForeColor = Theme.MapText;
            DoubleBuffered = true;
            ResizeRedraw = true;
            // 可取得焦點, 才收得到滑鼠滾輪訊息
            SetStyle(ControlStyles.Selectable, true);

            // 小地圖已嵌在主視窗, 最上層顯示作用在整個主視窗; 交給主視窗切換, 圖釘按鈕的狀態才會同步
            var topMostItem = new ToolStripMenuItem("最上層顯示");
            topMostItem.Click += (s, e) => TopMostToggleRequested?.Invoke(this, EventArgs.Empty);
            var resetZoomItem = new ToolStripMenuItem(RESET_BUTTON_TEXT);
            resetZoomItem.Click += (s, e) => ResetZoom();
            ContextMenuStrip = new ContextMenuStrip();
            // 主視窗的最上層顯示可能由設定還原, 開啟選單時同步勾選狀態
            ContextMenuStrip.Opening += (s, e) => topMostItem.Checked = FindForm()?.TopMost == true;
            ContextMenuStrip.Items.Add(topMostItem);
            ContextMenuStrip.Items.Add(resetZoomItem);
        }

        /// <summary>
        /// 更新小地圖; 地圖資料由呼叫端讀好傳入 (同一份資料也用來找樓梯, 每次只讀一次檔)
        /// </summary>
        public void UpdateMap(FileInfo mapFile, CgMapData data, IList<CgStair> cgStairs, Point? playerPosition, IList<MapObject> objects = null)
        {
            // 地圖點陣圖每格只有 1 像素, 每次重建的成本很低, 不另外判斷檔案是否變動
            mapBitmap?.Dispose();
            mapBitmap = BuildBitmap(data, out teleports);
            mapWidth = data.Width;
            mapHeight = data.Height;

            // 換地圖時維持目前的縮放倍率, 只把平移量限制在新地圖的範圍內 (地圖大小可能不同)
            if (!dragStart.HasValue)
            {
                ClampPan();
            }

            stairs = cgStairs ?? new List<CgStair>();
            player = playerPosition;
            mapObjects = objects ?? new List<MapObject>();
            objectsAvailable = objects != null;
            UpdateCursor();
            Invalidate();
        }

        /// <summary>
        /// 停止偵測時清除地圖; 縮放倍率保留, 下次開始偵測時沿用
        /// </summary>
        public void ClearMap()
        {
            mapBitmap?.Dispose();
            mapBitmap = null;
            stairs = new List<CgStair>();
            teleports = new List<Point>();
            player = null;
            mapObjects = new List<MapObject>();
            objectsAvailable = false;
            legendHitItems.Clear();
            legendHover = legendPressed = null;
            dragStart = null;
            resetButtonHover = resetButtonPressed = false;
            UpdateCursor();
            Invalidate();
        }

        #region 縮放 / 平移

        /// <summary>
        /// 重設縮放 (回到 100%, 完整顯示整張地圖)
        /// </summary>
        void ResetZoom()
        {
            zoom = 1f;
            pan = PointF.Empty;
            dragStart = null;
            UpdateCursor();
            Invalidate();
        }

        /// <summary>
        /// 游標: 「重設縮放」按鈕與可點的圖例上為手形, 放大後可拖曳時為移動, 其他為預設
        /// </summary>
        void UpdateCursor()
        {
            var location = PointToClient(MousePosition);
            Cursor = IsOverResetButton(location) || HitLegend(location).HasValue ? Cursors.Hand
                   : mapBitmap != null && zoom > 1f ? Cursors.SizeAll
                   : Cursors.Default;
        }

        /// <summary>
        /// 「重設縮放」按鈕的範圍: 卡片上方中央 (有地圖時才顯示)
        /// </summary>
        Rectangle ResetButtonBounds
        {
            get
            {
                var card = CardBounds;
                var size = TextRenderer.MeasureText(RESET_BUTTON_TEXT, Font, Size.Empty, TextFormatFlags.NoPadding);
                var width = size.Width + 16;
                var height = size.Height + 8;
                return new Rectangle(card.X + (card.Width - width) / 2, card.Y + 6, width, height);
            }
        }

        bool IsOverResetButton(Point location) => mapBitmap != null && ResetButtonBounds.Contains(location);

        /// <summary>
        /// 位置上的圖例物件種類 (可點切換顯示), 沒有時回傳 null
        /// </summary>
        internal MapObjectType? HitLegend(Point location)
        {
            if (mapBitmap == null)
            {
                return null;
            }
            return legendHitItems.FirstOrDefault(i => i.Bounds.Contains(location))?.ObjectType;
        }

        void InvalidateLegend() => Invalidate(new Rectangle(0, CardBounds.Bottom - 80, Width, 80));

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            if (mapBitmap == null)
            {
                return;
            }

            var newZoom = zoom * (float)Math.Pow(ZOOM_STEP, e.Delta / 120f);
            newZoom = Math.Max(1f, Math.Min(newZoom, MAX_ZOOM));
            if (newZoom == zoom)
            {
                return;
            }

            // 以游標為中心縮放: 游標下的地圖位置保持不動
            pan = new PointF(
                e.X - (e.X - pan.X) * newZoom / zoom,
                e.Y - (e.Y - pan.Y) * newZoom / zoom);
            zoom = newZoom;
            ClampPan();
            UpdateCursor();
            Invalidate();
        }

        /// <summary>
        /// 滑鼠移進小地圖時取得焦點, 不用先點一下就能直接用滾輪縮放
        /// (只在主視窗是作用中視窗時, 避免把焦點從其他程式搶過來)
        /// </summary>
        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            if (FindForm()?.ContainsFocus == true)
            {
                Focus();
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            Focus();
            if (e.Button != MouseButtons.Left)
            {
                return;
            }

            if (IsOverResetButton(e.Location))
            {
                resetButtonPressed = true;
                Invalidate(ResetButtonBounds);
            }
            else if (HitLegend(e.Location) is MapObjectType type)
            {
                legendPressed = type;
            }
            else if (mapBitmap != null && zoom > 1f)
            {
                dragStart = e.Location;
                dragStartPan = pan;
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (dragStart.HasValue)
            {
                pan = new PointF(dragStartPan.X + e.X - dragStart.Value.X, dragStartPan.Y + e.Y - dragStart.Value.Y);
                ClampPan();
                Invalidate();
                return;
            }

            var hover = IsOverResetButton(e.Location);
            if (hover != resetButtonHover)
            {
                resetButtonHover = hover;
                Invalidate(ResetButtonBounds);
            }
            var hoverLegend = HitLegend(e.Location);
            if (hoverLegend != legendHover)
            {
                legendHover = hoverLegend;
                InvalidateLegend();
            }
            UpdateCursor();
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button != MouseButtons.Left)
            {
                return;
            }

            dragStart = null;
            if (resetButtonPressed)
            {
                resetButtonPressed = false;
                Invalidate(ResetButtonBounds);
                // 和一般按鈕一樣, 在按鈕上放開才算按下
                if (IsOverResetButton(e.Location))
                {
                    ResetZoom();
                }
            }

            if (legendPressed.HasValue)
            {
                var type = legendPressed.Value;
                legendPressed = null;
                if (HitLegend(e.Location) == type)
                {
                    ToggleObjectType(type);
                }
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (legendHover.HasValue)
            {
                legendHover = null;
                InvalidateLegend();
            }
            if (resetButtonHover)
            {
                resetButtonHover = false;
                Invalidate(ResetButtonBounds);
            }
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            ClampPan();
        }

        /// <summary>
        /// 限制平移範圍: 視窗中心一定要落在地圖範圍內, 避免把地圖拖出畫面
        /// </summary>
        void ClampPan()
        {
            if (mapBitmap == null || zoom <= 1f)
            {
                pan = PointF.Empty;
                return;
            }

            // 把卡片中心換算成地圖座標, 限制在地圖範圍內, 再換算回畫面調整平移量
            var card = CardBounds;
            var center = new PointF(card.X + card.Width / 2f, card.Y + card.Height / 2f);
            using (var transform = GetTransform())
            using (var inverse = transform.Clone())
            {
                inverse.Invert();
                var points = new[] { center };
                inverse.TransformPoints(points);
                points[0] = new PointF(Math.Max(0, Math.Min(points[0].X, mapWidth)), Math.Max(0, Math.Min(points[0].Y, mapHeight)));
                transform.TransformPoints(points);
                pan = new PointF(pan.X + center.X - points[0].X, pan.Y + center.Y - points[0].Y);
            }
        }

        #endregion

        /// <summary>
        /// 每一格畫成 1 個像素, 繪製時再用矩陣轉成菱形
        /// </summary>
        static Bitmap BuildBitmap(CgMapData data, out IList<Point> teleportCells)
        {
            teleportCells = new List<Point>();
            var pixels = new int[data.Width * data.Height];
            for (var s = 0; s < data.Height; s++)
            {
                for (var e = 0; e < data.Width; e++)
                {
                    Color color;
                    switch (data.GetCellType(e, s))
                    {
                        case MapCellType.Walkable: color = WalkableColor; break;
                        case MapCellType.Wall: color = WallColor; break;
                        case MapCellType.Teleport:
                            color = TeleportColor;
                            teleportCells.Add(new Point(e, s));
                            break;
                        default: color = UnexploredColor; break;
                    }
                    pixels[e + s * data.Width] = color.ToArgb();
                }
            }

            var bitmap = new Bitmap(data.Width, data.Height, PixelFormat.Format32bppArgb);
            var bits = bitmap.LockBits(new Rectangle(0, 0, data.Width, data.Height), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
            try
            {
                for (var row = 0; row < data.Height; row++)
                {
                    Marshal.Copy(pixels, row * data.Width, bits.Scan0 + row * bits.Stride, data.Width);
                }
            }
            finally
            {
                bitmap.UnlockBits(bits);
            }
            return bitmap;
        }

        /// <summary>
        /// 地圖座標 (東, 南) 轉成畫面座標的矩陣.
        /// 北在左上, 東在右上, 南在右下, 西在左下 (同遊戲內小地圖)
        /// x = (東 + 南) * cw, y = (南 - 東) * ch
        /// 再套用縮放: * zoom + pan
        /// </summary>
        /// <summary>
        /// 深色卡片的範圍: 上、右、下留邊, 左側直接接主視窗的控制項區塊
        /// </summary>
        Rectangle CardBounds => Rectangle.FromLTRB(0, CARD_INSET, Math.Max(1, ClientSize.Width - CARD_INSET), Math.Max(CARD_INSET + 1, ClientSize.Height - CARD_INSET));

        Matrix GetTransform()
        {
            var card = CardBounds;
            var area = new RectangleF(card.X + MARGIN, card.Y + MARGIN, card.Width - MARGIN * 2, card.Height - MARGIN * 2);
            var diagonal = (float)(mapWidth + mapHeight);
            var cw = Math.Max(Math.Min(area.Width / diagonal, area.Height * 2 / diagonal), 0.01f);
            var ch = cw / 2;
            var ox = area.X + (area.Width - diagonal * cw) / 2;
            var oy = area.Y + (area.Height - diagonal * ch) / 2 + mapWidth * ch;
            return new Matrix(cw * zoom, -ch * zoom, cw * zoom, ch * zoom, ox * zoom + pan.X, oy * zoom + pan.Y);
        }

        PointF[] GetMapCorners()
        {
            return new[] { new PointF(0, 0), new PointF(mapWidth, 0), new PointF(mapWidth, mapHeight), new PointF(0, mapHeight) };
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(BackColor);
            var card = CardBounds;
            Theme.FillRounded(g, card, CARD_RADIUS, Theme.MapBackground, Theme.MapBorder);

            if (mapBitmap == null)
            {
                DrawCompass(g, card);
                TextRenderer.DrawText(g, "等待偵測...", Font, card, Theme.MapSubtleText,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                return;
            }

            // 放大後地圖不能畫出卡片外
            var clip = g.Clip;
            using (var cardPath = Theme.RoundedRect(new RectangleF(card.X + 1, card.Y + 1, card.Width - 2, card.Height - 2), CARD_RADIUS))
            {
                g.SetClip(cardPath);
                DrawMap(g);
            }
            g.Clip = clip;

            // 放大後地圖會蓋到角落, 方位、按鈕、倍率、圖例最後畫
            DrawCompass(g, card);
            DrawLegend(g, card);
            var button = ResetButtonBounds;
            DrawResetButton(g, button);
            if (zoom > 1f)
            {
                var text = $"{zoom * 100:0}%";
                var size = TextRenderer.MeasureText(g, text, Font, Size.Empty, TextFormatFlags.NoPadding);
                DrawLabel(g, text, new Point(card.X + (card.Width - size.Width) / 2, button.Bottom + 6), Theme.MapSubtleText);
            }
        }

        /// <summary>
        /// 「重設縮放」按鈕: 深色卡片上的圓角按鈕, 已是 100% 時文字變淡
        /// </summary>
        void DrawResetButton(Graphics g, Rectangle bounds)
        {
            var ratio = resetButtonPressed ? 0.06f : resetButtonHover ? 0.2f : 0.12f;
            var back = Theme.Blend(Theme.MapBackground, Theme.MapText, ratio);
            Theme.FillRounded(g, bounds, 5, back, Theme.MapBorder);
            TextRenderer.DrawText(g, RESET_BUTTON_TEXT, Font, bounds, zoom > 1f ? Theme.MapText : Theme.MapSubtleText,
                TextFormatFlags.NoPadding | TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
        }

        /// <summary>
        /// 文字加上卡片底色, 放大後疊在淺色地圖上才看得清楚
        /// </summary>
        void DrawLabel(Graphics g, string text, Point location, Color color)
        {
            const TextFormatFlags flags = TextFormatFlags.NoPadding;
            var size = TextRenderer.MeasureText(g, text, Font, Size.Empty, flags);
            using (var brush = new SolidBrush(Theme.MapBackground))
            {
                g.FillRectangle(brush, location.X - 3, location.Y - 2, size.Width + 6, size.Height + 4);
            }
            TextRenderer.DrawText(g, text, Font, location, color, flags);
        }

        sealed class LegendItem
        {
            public readonly Color Color;
            public readonly string Text;
            public readonly bool Round; // true: 圓點 (人物 / 物件), false: 菱形 (樓梯 / 傳送)
            public readonly MapObjectType? ObjectType; // 可點切換顯示的物件種類
            public Rectangle Bounds; // 繪製後的範圍 (點擊判斷用)

            public LegendItem(Color color, string text, bool round, MapObjectType? objectType = null)
            {
                Color = color;
                Text = text;
                Round = round;
                ObjectType = objectType;
            }
        }

        /// <summary>
        /// 卡片下方中央的圖例: ◆上樓 ◆下樓 ◆傳送 ●人物;
        /// 有讀取地圖物件時, 上面再加一列物件種類 (●NPC ●玩家 ●寵物 ●道具), 點一下切換顯示, 隱藏的種類畫成空心灰色
        /// </summary>
        void DrawLegend(Graphics g, Rectangle card)
        {
            legendHitItems.Clear();
            // .NET 4.6 沒有 ValueTuple, 用小類別表示圖例項目
            var items = new[]
            {
                new LegendItem(UpColor, CgStair.Translate(StairType.Up), false),
                new LegendItem(DownColor, CgStair.Translate(StairType.Down), false),
                new LegendItem(TeleportColor, CgStair.Translate(StairType.Teleport), false),
                new LegendItem(PlayerColor, "人物", true),
            };
            var bottom = DrawLegendRow(g, card, items, card.Bottom - 8);

            if (!objectsAvailable || !bottom.HasValue)
            {
                return;
            }

            // 固定列出可切換的種類 (目前沒有該種物件也要列出, 才能切換); 「其他」只在有出現時列出
            var types = ToggleableObjectTypes.ToList();
            if (mapObjects.Any(o => o.Type == MapObjectType.Other))
            {
                types.Add(MapObjectType.Other);
            }
            var objectItems = types
                .Select(t => new LegendItem(Theme.GetObjectColor(t), DisplayText.GetObjectTypeText(t), true, t))
                .ToArray();
            if (DrawLegendRow(g, card, objectItems, bottom.Value - 4).HasValue)
            {
                legendHitItems.AddRange(objectItems);
            }
        }

        /// <summary>
        /// 畫一列圖例, 底部對齊 bottom, 回傳這列的頂端; 卡片太窄時不顯示 (避免蓋到方位文字), 回傳 null
        /// </summary>
        int? DrawLegendRow(Graphics g, Rectangle card, LegendItem[] items, int bottom)
        {
            const TextFormatFlags flags = TextFormatFlags.NoPadding;
            const int markerWidth = 12, markerGap = 4, itemGap = 12;
            var widths = items.Select(i => markerWidth + markerGap + TextRenderer.MeasureText(g, i.Text, Font, Size.Empty, flags).Width).ToList();
            var total = widths.Sum() + itemGap * (items.Length - 1);
            if (total + 80 > card.Width) // 左右各留位置給「西」「南」
            {
                return null;
            }

            var textHeight = TextRenderer.MeasureText(g, "國", Font, Size.Empty, flags).Height;
            var x = card.X + (card.Width - total) / 2;
            var y = bottom - textHeight;
            using (var back = new SolidBrush(Theme.MapBackground))
            {
                g.FillRectangle(back, x - 6, y - 3, total + 12, textHeight + 6);
            }

            var smoothing = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            for (var i = 0; i < items.Length; i++)
            {
                var center = new PointF(x + markerWidth / 2f, y + textHeight / 2f);
                var objectType = items[i].ObjectType;
                var hidden = objectType.HasValue && hiddenObjectTypes.Contains(objectType.Value);
                items[i].Bounds = new Rectangle(x - 3, y - 2, widths[i] + 6, textHeight + 4);
                if (objectType.HasValue && objectType == legendHover)
                {
                    Theme.FillRounded(g, items[i].Bounds, 4, Theme.Blend(Theme.MapBackground, Theme.MapText, 0.15f), Theme.MapBorder);
                }

                if (hidden)
                {
                    // 隱藏: 空心灰色圓圈 + 淡色文字
                    using (var pen = new Pen(Theme.MapSubtleText, 1.2f))
                    {
                        g.DrawEllipse(pen, center.X - 3.5f, center.Y - 3.5f, 7, 7);
                    }
                }
                else if (items[i].Round)
                {
                    using (var brush = new SolidBrush(items[i].Color))
                    {
                        g.FillEllipse(brush, center.X - 4, center.Y - 4, 8, 8);
                    }
                }
                else
                {
                    DrawDiamond(g, center, 6, items[i].Color);
                }
                TextRenderer.DrawText(g, items[i].Text, Font, new Point(x + markerWidth + markerGap, y), hidden ? Theme.MapSubtleText : Theme.MapText, flags);
                x += widths[i] + itemGap;
            }
            g.SmoothingMode = smoothing;
            return y - 3;
        }

        void DrawMap(Graphics g)
        {
            using (var transform = GetTransform())
            {
                var state = g.Save();
                g.InterpolationMode = InterpolationMode.NearestNeighbor;
                g.PixelOffsetMode = PixelOffsetMode.Half;
                g.Transform = transform;
                g.DrawImage(mapBitmap, new Rectangle(0, 0, mapWidth, mapHeight), 0, 0, mapWidth, mapHeight, GraphicsUnit.Pixel);
                g.Restore(state);

                // 地圖外框, 讓未探索 (與卡片同色) 的範圍也看得出來
                var corners = GetMapCorners();
                transform.TransformPoints(corners);
                using (var borderPen = new Pen(Theme.MapBorder))
                {
                    g.DrawPolygon(borderPen, corners);
                }

                // 樓梯 / 人物用固定的最小尺寸畫, 避免大地圖縮小後看不到
                var cellHalfWidth = transform.Elements[0];
                var size = Math.Max(cellHalfWidth, 4f);
                g.SmoothingMode = SmoothingMode.AntiAlias;

                // 物件圓點先畫, 樓梯 / 傳送點畫在上面, 不會被 NPC 等物件蓋住
                var objectLabels = DrawObjects(g, transform, cellHalfWidth);

                // 名稱不能蓋住的範圍: 樓梯 / 傳送點 / 自己的位置
                var reserved = new List<RectangleF>();

                // 傳送點在點陣圖上只有 1 格, 縮小後幾乎看不到, 另外畫醒目標記
                foreach (var t in teleports)
                {
                    var c = CellCenter(transform, t.X, t.Y);
                    DrawDiamond(g, c, size, TeleportColor);
                    reserved.Add(GetDiamondBounds(c, size));
                }

                foreach (var stair in stairs)
                {
                    var color = stair.Type == StairType.Up ? UpColor
                              : stair.Type == StairType.Down ? DownColor
                              : TeleportColor;
                    var c = CellCenter(transform, stair.East, stair.South);
                    DrawDiamond(g, c, size, color);
                    reserved.Add(GetDiamondBounds(c, size));
                }

                if (player.HasValue)
                {
                    var p = CellCenter(transform, player.Value.X, player.Value.Y);
                    var r = Math.Max(cellHalfWidth * 0.8f, 3.5f);
                    reserved.Add(new RectangleF(p.X - r - 1, p.Y - r - 1, r * 2 + 2, r * 2 + 2));
                    using (var brush = new SolidBrush(PlayerColor))
                    {
                        g.FillEllipse(brush, p.X - r, p.Y - r, r * 2, r * 2);
                    }
                    using (var outline = new Pen(Color.White, 1.5f))
                    {
                        g.DrawEllipse(outline, p.X - r, p.Y - r, r * 2, r * 2);
                    }
                }

                // 名稱最後畫, 不會被其他標記蓋住; 但要避開樓梯 / 傳送點 / 自己的位置
                DrawObjectLabels(g, objectLabels, reserved);
            }
        }

        sealed class ObjectLabel
        {
            public MapObject Object;
            public PointF Center;
            public float Radius;
        }

        /// <summary>
        /// 地圖物件: 依種類上色的圓點, 回傳之後要畫名稱的物件 (只有在地圖範圍內且有名稱的)
        /// </summary>
        List<ObjectLabel> DrawObjects(Graphics g, Matrix transform, float cellHalfWidth)
        {
            var labels = new List<ObjectLabel>();
            var r = Math.Max(cellHalfWidth * 0.6f, 3f);
            using (var outline = new Pen(MarkerOutline))
            {
                foreach (var o in mapObjects)
                {
                    if (hiddenObjectTypes.Contains(o.Type) || o.East < 0 || o.East >= mapWidth || o.South < 0 || o.South >= mapHeight)
                    {
                        continue;
                    }

                    var p = CellCenter(transform, o.East, o.South);
                    using (var brush = new SolidBrush(Theme.GetObjectColor(o.Type)))
                    {
                        g.FillEllipse(brush, p.X - r, p.Y - r, r * 2, r * 2);
                    }
                    g.DrawEllipse(outline, p.X - r, p.Y - r, r * 2, r * 2);

                    if (!string.IsNullOrEmpty(o.Name))
                    {
                        labels.Add(new ObjectLabel { Object = o, Center = p, Radius = r });
                    }
                }
            }
            return labels;
        }

        /// <summary>
        /// 物件名稱: 小字畫在圓點上方, 加半透明底色.
        /// 城鎮裡物件很多, 名稱互相重疊時只畫優先的 (道具 / 寶箱 > NPC > 玩家 > 寵物), 放大後空間變大就會顯示更多
        /// reserved 為不能蓋住的範圍 (樓梯 / 傳送點 / 自己的位置). 上方放不下時改放圓點下方, 都放不下就略過
        /// </summary>
        void DrawObjectLabels(Graphics g, List<ObjectLabel> labels, List<RectangleF> reserved)
        {
            const TextFormatFlags flags = TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.PreserveGraphicsClipping;
            var font = ObjectFont;
            var placed = new List<RectangleF>(reserved);
            using (var back = new SolidBrush(Color.FromArgb(200, Theme.MapBackground)))
            {
                foreach (var label in labels.OrderBy(l => GetLabelPriority(l.Object.Type)))
                {
                    var size = TextRenderer.MeasureText(g, label.Object.Name, font, Size.Empty, flags);
                    var x = label.Center.X - size.Width / 2f - 2;
                    var above = new RectangleF(x, label.Center.Y - label.Radius - size.Height - 3, size.Width + 4, size.Height + 2);
                    var below = new RectangleF(x, label.Center.Y + label.Radius + 1, size.Width + 4, size.Height + 2);
                    RectangleF bounds;
                    if (!placed.Any(b => b.IntersectsWith(above)))
                    {
                        bounds = above;
                    }
                    else if (!placed.Any(b => b.IntersectsWith(below)))
                    {
                        bounds = below;
                    }
                    else
                    {
                        continue;
                    }

                    placed.Add(bounds);
                    g.FillRectangle(back, bounds);
                    TextRenderer.DrawText(g, label.Object.Name, font, new Point((int)Math.Round(bounds.X + 2), (int)Math.Round(bounds.Y + 1)),
                        Theme.Blend(Theme.GetObjectColor(label.Object.Type), Color.White, 0.3f), flags);
                }
            }
        }

        static int GetLabelPriority(MapObjectType type)
        {
            switch (type)
            {
                case MapObjectType.Item: return 0;
                case MapObjectType.Npc: return 1;
                case MapObjectType.Player: return 2;
                case MapObjectType.Pet: return 3;
                default: return 4;
            }
        }

        Font ObjectFont => objectFont ?? (objectFont = new Font(Font.FontFamily, Math.Max(Font.Size * 0.85f, 6f), Font.Style, Font.Unit));

        protected override void OnFontChanged(EventArgs e)
        {
            base.OnFontChanged(e);
            objectFont?.Dispose();
            objectFont = null;
        }

        static PointF CellCenter(Matrix transform, int east, int south)
        {
            var pts = new[] { new PointF(east + 0.5f, south + 0.5f) };
            transform.TransformPoints(pts);
            return pts[0];
        }

        /// <summary>DrawDiamond 畫出的範圍 (含外框)</summary>
        static RectangleF GetDiamondBounds(PointF center, float halfWidth)
        {
            var halfHeight = halfWidth / 2 + 1;
            return new RectangleF(center.X - halfWidth - 1, center.Y - halfHeight - 1, halfWidth * 2 + 2, halfHeight * 2 + 2);
        }

        static void DrawDiamond(Graphics g, PointF center, float halfWidth, Color color)
        {
            var halfHeight = halfWidth / 2 + 1;
            var points = new[]
            {
                new PointF(center.X - halfWidth, center.Y),
                new PointF(center.X, center.Y - halfHeight),
                new PointF(center.X + halfWidth, center.Y),
                new PointF(center.X, center.Y + halfHeight)
            };
            using (var brush = new SolidBrush(color))
            using (var outline = new Pen(MarkerOutline))
            {
                g.FillPolygon(brush, points);
                g.DrawPolygon(outline, points);
            }
        }

        void DrawCompass(Graphics g, Rectangle card)
        {
            const int pad = 8;
            DrawLabel(g, "北", new Point(card.Left + pad, card.Top + pad), Theme.MapText);
            DrawLabel(g, "東", new Point(card.Right - pad - 14, card.Top + pad), Theme.MapText);
            DrawLabel(g, "西", new Point(card.Left + pad, card.Bottom - pad - 16), Theme.MapText);
            DrawLabel(g, "南", new Point(card.Right - pad - 14, card.Bottom - pad - 16), Theme.MapText);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                mapBitmap?.Dispose();
                objectFont?.Dispose();
                ContextMenuStrip?.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
