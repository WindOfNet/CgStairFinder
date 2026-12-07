using System;
using System.Linq;

namespace CgStairFinder
{
    /// <summary>
    /// 遊戲客戶端中各個全域變數的位址
    ///
    /// 不直接寫死位址, 而是用特徵碼 (AOB) 在遊戲程式碼中搜尋「存取這些變數的指令」, 再從指令中取出位址.
    /// 客戶端改版時變數位址通常會移動, 但存取它的程式碼多半不變, 因此大多不需要重新分析.
    ///
    /// 特徵碼由 bluecg.exe 分析而來 (exe 有 VMProtect 加殼, 程式碼要等遊戲執行後才會解開, 所以只能從行程記憶體搜尋).
    /// 找不到時, 地圖名稱/座標退回原本寫死的位址; 地圖檔路徑則交給 <see cref="MapFileLocator"/> 改用掃描的方式.
    /// </summary>
    internal class CgMemoryLayout
    {
        /// <summary>遊戲 exe 沒有啟用 ASLR (無 DYNAMIC_BASE), 固定載入在這個位址</summary>
        internal const long IMAGE_BASE = 0x400000;

        /// <summary>地圖名稱 (以系統 ANSI 字碼頁編碼的字串)</summary>
        public long MapNameAddress { get; private set; } = 0x95C870;
        /// <summary>玩家座標 東 (float, 除以 64 為格子座標)</summary>
        public long EastAddress { get; private set; } = 0x95C88C;
        /// <summary>玩家座標 南 (float, 除以 64 為格子座標)</summary>
        public long SouthAddress { get; private set; } = 0x95C890;

        // 地圖檔路徑由以下三個值組成 (遊戲內 sprintf 的格式):
        //   floor == 0 : map\0\{id}.dat              e.g. map\0\1500.dat
        //   floor != 0 : map\{floor}\{sub}\{id}.dat  e.g. map\1\3\2855.dat (迷宮)
        /// <summary>路徑第一段, 0 為一般地圖 (int)</summary>
        public long? MapFloorAddress { get; private set; }
        /// <summary>路徑第二段, floor 不為 0 時才會用到 (int)</summary>
        public long? MapSubAddress { get; private set; }
        /// <summary>地圖編號 (int)</summary>
        public long? MapIdAddress { get; private set; }

        /// <summary>地圖物件表 (NPC / 玩家 / 道具 / 寶箱), 格式見 <see cref="MapObjectReader"/></summary>
        public long ObjectTableAddress { get; private set; } = 0x5991F8;

        /// <summary>三個值的位址都找到了, 可以直接組出地圖檔路徑</summary>
        public bool HasMapFileAddresses => MapFloorAddress.HasValue && MapSubAddress.HasValue && MapIdAddress.HasValue;

        #region 特徵碼

        /// <summary>
        /// 換地圖時設定地圖資訊的函式:
        ///   mov edx,[esp+1C] / mov [floor],eax / push edx / mov edx,[esp+24] / push edx / push ecx / push eax / mov [id],ecx / call ...
        /// </summary>
        static readonly Signature mapFloorAndIdSignature = new Signature(
            "8B 54 24 1C A3 ?? ?? ?? ?? 52 8B 54 24 24 52 51 50 89 0D ?? ?? ?? ?? E8", 5, 19);

        /// <summary>
        /// 組地圖檔路徑前讀取第二段的值:
        ///   mov eax,[esp+8] / mov ecx,[sub] / mov edx,[esp+4] / sub esp,12C
        /// </summary>
        static readonly Signature mapSubSignature = new Signature(
            "8B 44 24 08 8B 0D ?? ?? ?? ?? 8B 54 24 04 81 EC 2C 01 00 00", 6);

        /// <summary>
        /// 複製座標到另一組變數:
        ///   mov edx,[east] / mov eax,[south] / mov [...],edx / mov [...],eax / add esp,10 / ret
        /// </summary>
        static readonly Signature positionSignature = new Signature(
            "8B 15 ?? ?? ?? ?? A1 ?? ?? ?? ?? 89 15 ?? ?? ?? ?? A3 ?? ?? ?? ?? 83 C4 10 C3", 2, 7);

        /// <summary>
        /// 換地圖時複製地圖名稱 (長度上限 24):
        ///   cmp ecx,18 / ja ... / lea edi,[esp+..] / or ecx,-1 / repne scasb / not ecx / sub edi,ecx / mov edx,ecx / mov esi,edi / mov edi,[name] / shr ecx,2 / rep movsd
        /// </summary>
        static readonly Signature mapNameSignature = new Signature(
            "83 F9 18 77 ?? 8D 7C 24 ?? 83 C9 FF F2 AE F7 D1 2B F9 8B D1 8B F7 BF ?? ?? ?? ?? C1 E9 02 F3 A5", 23);

        /// <summary>
        /// 建構物件表 (每筆 0x13C bytes, 共 1000 筆) 的 eh vector constructor iterator 呼叫:
        ///   push dtor / push ctor / push 3E8 / push 13C / push [table] / call ...
        /// 筆數與大小也寫在特徵碼裡: 改版後結構大小改變時找不到, 才不會用錯誤的偏移讀取
        /// </summary>
        static readonly Signature objectTableSignature = new Signature(
            "68 ?? ?? ?? ?? 68 ?? ?? ?? ?? 68 E8 03 00 00 68 3C 01 00 00 68 ?? ?? ?? ?? E8", 21);

        #endregion

        /// <summary>
        /// 在遊戲行程的程式碼中搜尋特徵碼, 找出各變數的位址
        /// </summary>
        public static CgMemoryLayout Resolve(IntPtr hProcess)
        {
            var image = ReadExecutableImage(hProcess);
            return image == null ? new CgMemoryLayout() : FromImage(image);
        }

        /// <summary>
        /// 在 exe 映像 (image[0] 對應位址 <see cref="IMAGE_BASE"/>) 中搜尋特徵碼;
        /// 找不到或取出的位址不在映像範圍內時, 該變數維持預設值
        /// </summary>
        internal static CgMemoryLayout FromImage(byte[] image)
        {
            var layout = new CgMemoryLayout();

            bool IsInImage(long address) => address >= IMAGE_BASE && address < IMAGE_BASE + image.Length;

            var floorAndId = mapFloorAndIdSignature.Find(image);
            if (floorAndId != null && floorAndId.All(IsInImage))
            {
                layout.MapFloorAddress = floorAndId[0];
                layout.MapIdAddress = floorAndId[1];
            }

            var sub = mapSubSignature.Find(image);
            if (sub != null && sub.All(IsInImage))
            {
                layout.MapSubAddress = sub[0];
            }

            var position = positionSignature.Find(image);
            if (position != null && position.All(IsInImage))
            {
                layout.EastAddress = position[0];
                layout.SouthAddress = position[1];
            }

            var name = mapNameSignature.Find(image);
            if (name != null && name.All(IsInImage))
            {
                layout.MapNameAddress = name[0];
            }

            var objectTable = objectTableSignature.Find(image);
            if (objectTable != null && objectTable.All(IsInImage))
            {
                layout.ObjectTableAddress = objectTable[0];
            }

            return layout;
        }

        /// <summary>
        /// 讀取 exe 映像中可執行的區塊, 依位址放進同一個 buffer (其他區塊留 0), 避免特徵碼剛好跨區塊時找不到
        /// </summary>
        private static byte[] ReadExecutableImage(IntPtr hProcess)
        {
            // PE 檔頭: e_lfanew 在 0x3C, SizeOfImage 在 e_lfanew + 0x50
            var dosHeader = ProcessMemory.ReadBytes(hProcess, IMAGE_BASE, 0x40);
            if (dosHeader == null || dosHeader[0] != 'M' || dosHeader[1] != 'Z')
            {
                return null;
            }

            var peOffset = BitConverter.ToInt32(dosHeader, 0x3C);
            var signature = ProcessMemory.ReadInt32(hProcess, IMAGE_BASE + peOffset);
            var sizeOfImage = ProcessMemory.ReadInt32(hProcess, IMAGE_BASE + peOffset + 0x50);
            if (signature != 0x4550 /* "PE\0\0" */ || !sizeOfImage.HasValue || sizeOfImage <= 0 || sizeOfImage > 0x10000000)
            {
                return null;
            }

            var image = new byte[sizeOfImage.Value];
            var imageEnd = IMAGE_BASE + image.Length;

            foreach (var mbi in ProcessMemory.EnumRegions(hProcess, IMAGE_BASE, imageEnd))
            {
                if (mbi.State != ProcessMemory.MEM_COMMIT ||
                    (mbi.Protect & ProcessMemory.PAGE_EXECUTE_ANY) == 0 ||
                    (mbi.Protect & ProcessMemory.PAGE_GUARD) != 0)
                {
                    continue;
                }

                var start = Math.Max(mbi.BaseAddress.ToInt64(), IMAGE_BASE);
                var end = Math.Min(mbi.BaseAddress.ToInt64() + mbi.RegionSize.ToInt64(), imageEnd);
                if (end > start)
                {
                    ProcessMemory.Read(hProcess, start, image, (int)(start - IMAGE_BASE), (int)(end - start));
                }
            }

            return image;
        }

        /// <summary>
        /// 特徵碼: 以空白分隔的 16 進位 byte, ?? 為任意值; offsets 為指令中 32 位元絕對位址所在的位置
        /// </summary>
        private class Signature
        {
            readonly byte[] bytes;
            readonly bool[] mask; // true = 必須相符
            readonly int[] offsets;

            public Signature(string pattern, params int[] offsets)
            {
                var tokens = pattern.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                bytes = tokens.Select(t => t == "??" ? (byte)0 : Convert.ToByte(t, 16)).ToArray();
                mask = tokens.Select(t => t != "??").ToArray();
                this.offsets = offsets;
            }

            /// <summary>
            /// 回傳第一個符合處取出的位址 (依 offsets 順序), 找不到回傳 null
            /// </summary>
            public long[] Find(byte[] image)
            {
                var first = bytes[0];
                for (var i = Array.IndexOf(image, first); i >= 0 && i + bytes.Length <= image.Length; i = Array.IndexOf(image, first, i + 1))
                {
                    if (IsMatch(image, i))
                    {
                        return offsets.Select(o => (long)BitConverter.ToUInt32(image, i + o)).ToArray();
                    }
                }
                return null;
            }

            private bool IsMatch(byte[] image, int index)
            {
                for (var j = 0; j < bytes.Length; j++)
                {
                    if (mask[j] && image[index + j] != bytes[j])
                    {
                        return false;
                    }
                }
                return true;
            }
        }
    }
}
