using System;
using System.IO;
using System.Text;

namespace CgStairFinder.Tests
{
    /// <summary>
    /// 在測試中產生地圖檔 (.dat): 檔頭 20 bytes ("MAP" + 補 0 + 寬 + 高), 之後為地面 / 物件 / 旗標三層 ushort 陣列
    /// </summary>
    internal class MapFileBuilder
    {
        public const ushort FLAG_WALKABLE = 0xC000;
        public const ushort FLAG_WALL = 0xC100;
        public const ushort FLAG_TRANSITION = 0xC00A; // 49162 場景轉換
        public const ushort FLAG_STAIR = 0xC003;      // 49155 迷宮樓梯
        public const ushort GROUND_DEFAULT = 1;

        public int Width { get; }
        public int Height { get; }
        public ushort[] Ground { get; }
        public ushort[] Objects { get; }
        public ushort[] Flags { get; }

        /// <summary>
        /// 預設整張地圖都是已探索、可通行、沒有物件
        /// </summary>
        public MapFileBuilder(int width, int height)
        {
            Width = width;
            Height = height;
            Ground = Fill(width * height, GROUND_DEFAULT);
            Objects = new ushort[width * height];
            Flags = Fill(width * height, FLAG_WALKABLE);
        }

        static ushort[] Fill(int count, ushort value)
        {
            var array = new ushort[count];
            for (var i = 0; i < count; i++)
            {
                array[i] = value;
            }
            return array;
        }

        int Index(int east, int south) => east + south * Width;

        public MapFileBuilder SetCell(int east, int south, ushort? ground = null, ushort? obj = null, ushort? flag = null)
        {
            var i = Index(east, south);
            if (ground.HasValue) Ground[i] = ground.Value;
            if (obj.HasValue) Objects[i] = obj.Value;
            if (flag.HasValue) Flags[i] = flag.Value;
            return this;
        }

        public MapFileBuilder SetStair(int east, int south, ushort gnum) => SetCell(east, south, obj: gnum, flag: FLAG_STAIR);

        public byte[] ToBytes()
        {
            using (var ms = new MemoryStream())
            using (var bw = new BinaryWriter(ms))
            {
                bw.Write(Encoding.ASCII.GetBytes("MAP"));
                bw.Write(new byte[9]);
                bw.Write(Width);
                bw.Write(Height);
                foreach (var layer in new[] { Ground, Objects, Flags })
                {
                    foreach (var v in layer)
                    {
                        bw.Write(v);
                    }
                }
                bw.Flush();
                return ms.ToArray();
            }
        }

        /// <summary>
        /// 寫到暫存資料夾, 回傳檔案資訊
        /// </summary>
        public FileInfo Save(string directory, string fileName = "1500.dat") => SaveBytes(directory, fileName, ToBytes());

        public static FileInfo SaveBytes(string directory, string fileName, byte[] bytes)
        {
            Directory.CreateDirectory(directory);
            var path = Path.Combine(directory, fileName);
            File.WriteAllBytes(path, bytes);
            return new FileInfo(path);
        }

        public static string NewTempDirectory()
        {
            var dir = Path.Combine(Path.GetTempPath(), "CgStairFinder.Tests", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            return dir;
        }
    }
}
