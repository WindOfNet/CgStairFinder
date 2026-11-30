using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace CgStairFinder
{
    /// <summary>
    /// 簡易小地圖 (仿遊戲內 45 度菱形視角)
    /// 黑色=未探索 白色=已探索 深灰=牆壁 紅色=上樓 綠色=下樓 洋紅=傳送
    /// </summary>
    public class MiniMapForm : Form
    {
        static readonly Color UnexploredColor = Color.Black;
        static readonly Color WalkableColor = Color.White;
        static readonly Color WallColor = Color.FromArgb(80, 80, 80);
        static readonly Color UpColor = Color.Red;
        static readonly Color DownColor = Color.LimeGreen;
        static readonly Color TeleportColor = Color.Magenta;
        static readonly Color PlayerColor = Color.DeepSkyBlue;

        const int MARGIN = 24;

        Bitmap mapBitmap;
        int mapWidth, mapHeight;
        string mapKey; // 檔案路徑 + 修改時間, 用來判斷是否需要重新讀檔
        IList<CgStair> stairs = new List<CgStair>();
        IList<Point> teleports = new List<Point>();
        Point? player;

        public MiniMapForm()
        {
            Text = "小地圖";
            BackColor = Color.Black;
            ForeColor = Color.White;
            DoubleBuffered = true;
            ResizeRedraw = true;
            ShowInTaskbar = false;
            FormBorderStyle = FormBorderStyle.SizableToolWindow;
            StartPosition = FormStartPosition.Manual;
            ClientSize = new Size(360, 240);
            MinimumSize = new Size(160, 120);
            Font = new Font("微軟正黑體", 9F);

            var topMostItem = new ToolStripMenuItem("最上層顯示") { CheckOnClick = true };
            topMostItem.CheckedChanged += (s, e) => TopMost = topMostItem.Checked;
            ContextMenuStrip = new ContextMenuStrip();
            ContextMenuStrip.Items.Add(topMostItem);
        }

        /// <summary>
        /// 更新小地圖資料; 地圖檔沒有變動時只更新樓梯與人物位置
        /// </summary>
        public void UpdateMap(FileInfo mapFile, IList<CgStair> cgStairs, Point? playerPosition)
        {
            mapFile.Refresh();
            var key = $"{mapFile.FullName}|{mapFile.LastWriteTimeUtc.Ticks}|{mapFile.Length}";
            if (key != mapKey)
            {
                var data = CgMapData.Load(mapFile);
                mapBitmap?.Dispose();
                mapBitmap = BuildBitmap(data, out teleports);
                mapWidth = data.Width;
                mapHeight = data.Height;
                mapKey = key;
                Text = $"小地圖 - {mapFile.Name}";
            }

            stairs = cgStairs ?? new List<CgStair>();
            player = playerPosition;
            Invalidate();
        }

        public void ClearMap()
        {
            mapBitmap?.Dispose();
            mapBitmap = null;
            mapKey = null;
            stairs = new List<CgStair>();
            teleports = new List<Point>();
            player = null;
            Text = "小地圖";
            Invalidate();
        }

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
        /// </summary>
        Matrix GetTransform()
        {
            var area = new RectangleF(MARGIN, MARGIN, ClientSize.Width - MARGIN * 2, ClientSize.Height - MARGIN * 2);
            var diagonal = (float)(mapWidth + mapHeight);
            var cw = Math.Max(Math.Min(area.Width / diagonal, area.Height * 2 / diagonal), 0.01f);
            var ch = cw / 2;
            var ox = area.X + (area.Width - diagonal * cw) / 2;
            var oy = area.Y + (area.Height - diagonal * ch) / 2 + mapWidth * ch;
            return new Matrix(cw, -ch, cw, ch, ox, oy);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics;
            DrawCompass(g);

            if (mapBitmap == null)
            {
                TextRenderer.DrawText(g, "等待偵測...", Font, ClientRectangle, Color.Gray,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                return;
            }

            using (var transform = GetTransform())
            {
                var state = g.Save();
                g.InterpolationMode = InterpolationMode.NearestNeighbor;
                g.PixelOffsetMode = PixelOffsetMode.Half;
                g.Transform = transform;
                g.DrawImage(mapBitmap, new Rectangle(0, 0, mapWidth, mapHeight), 0, 0, mapWidth, mapHeight, GraphicsUnit.Pixel);
                g.Restore(state);

                // 地圖外框, 讓未探索 (黑色) 的範圍也看得出來
                var corners = new[] { new PointF(0, 0), new PointF(mapWidth, 0), new PointF(mapWidth, mapHeight), new PointF(0, mapHeight) };
                transform.TransformPoints(corners);
                using (var borderPen = new Pen(Color.FromArgb(60, 60, 60)))
                {
                    g.DrawPolygon(borderPen, corners);
                }

                // 樓梯 / 人物用固定的最小尺寸畫, 避免大地圖縮小後看不到
                var cellHalfWidth = transform.Elements[0];
                var size = Math.Max(cellHalfWidth, 4f);
                g.SmoothingMode = SmoothingMode.AntiAlias;

                // 傳送點在點陣圖上只有 1 格, 縮小後幾乎看不到, 另外畫醒目標記
                foreach (var t in teleports)
                {
                    DrawDiamond(g, CellCenter(transform, t.X, t.Y), size, TeleportColor);
                }

                foreach (var stair in stairs)
                {
                    var color = stair.Type == StairType.Up ? UpColor
                              : stair.Type == StairType.Down ? DownColor
                              : TeleportColor;
                    DrawDiamond(g, CellCenter(transform, stair.East, stair.South), size, color);
                }

                if (player.HasValue)
                {
                    var p = CellCenter(transform, player.Value.X, player.Value.Y);
                    var r = Math.Max(cellHalfWidth * 0.8f, 3.5f);
                    using (var brush = new SolidBrush(PlayerColor))
                    {
                        g.FillEllipse(brush, p.X - r, p.Y - r, r * 2, r * 2);
                    }
                    g.DrawEllipse(Pens.Black, p.X - r, p.Y - r, r * 2, r * 2);
                }
            }
        }

        static PointF CellCenter(Matrix transform, int east, int south)
        {
            var pts = new[] { new PointF(east + 0.5f, south + 0.5f) };
            transform.TransformPoints(pts);
            return pts[0];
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
            {
                g.FillPolygon(brush, points);
            }
            g.DrawPolygon(Pens.Black, points);
        }

        void DrawCompass(Graphics g)
        {
            const TextFormatFlags flags = TextFormatFlags.NoPadding;
            var w = ClientSize.Width;
            var h = ClientSize.Height;
            TextRenderer.DrawText(g, "北", Font, new Point(4, 4), ForeColor, flags);
            TextRenderer.DrawText(g, "東", Font, new Point(w - 18, 4), ForeColor, flags);
            TextRenderer.DrawText(g, "西", Font, new Point(4, h - 20), ForeColor, flags);
            TextRenderer.DrawText(g, "南", Font, new Point(w - 18, h - 20), ForeColor, flags);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                mapBitmap?.Dispose();
                ContextMenuStrip?.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
