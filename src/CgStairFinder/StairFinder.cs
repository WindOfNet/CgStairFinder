using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Reflection;

namespace CgStairFinder
{
    public enum StairType
    {
        [Description(Defined.STAIR_TYPE_UP_DISPLAY_TEXT)]
        Up, // 上樓
        [Description(Defined.STAIR_TYPE_DOWN_DISPLAY_TEXT)]
        Down, // 下樓
        [Description(Defined.STAIR_TYPE_MOVEABLE_DISPLAY_TEXT)]
        Jump, // 可移動
        [Description(Defined.STAIR_TYPE_UNKNOW_DISPLAY_TEXT)]
        Unknow,
        [Description(Defined.STAIR_TYPE_TELEPORT_DISPLAY_TEXT)]
        Teleport // 傳送點 (場景轉換), 不是樓梯; 排在最後, 紀錄依類型排序時會在樓梯之後
    }

    public struct CgStair
    {
        public int East { get; set; } // 座標 東
        public int South { get; set; } // 座標 南
        public StairType Type { get; set; }

        // 顯示文字取自 StairType 的 [Description], 只用反射讀一次
        static readonly IDictionary<StairType, string> displayTexts =
            Enum.GetValues(typeof(StairType)).Cast<StairType>().ToDictionary(
                t => t,
                t => typeof(StairType).GetField(t.ToString()).GetCustomAttribute<DescriptionAttribute>().Description);

        public static string Translate(StairType stairType) => displayTexts[stairType];
    }

    /// <summary>
    /// 從地圖資料中找出迷宮樓梯
    /// </summary>
    public static class CgMapStairFinder
    {
        // 旗標層的值: 49154 怪物? / 49155 迷宮樓梯 / 49162 可過地圖 / 49163 法蘭城租屋
        const ushort FLAG_STAIR = 49155; // 0xC003

        static StairType GetStType(ushort gnum)
        {
            // 從物件編號(gnum)得知物件圖片(從bin取出)是上樓或下樓
            switch (gnum)
            {
                case 12000:
                case 12001:
                case 13268:
                case 13270:
                case 13272:
                case 13274:
                case 13996:
                case 13998:
                case 15561:
                case 15887:
                case 15889:
                case 15891:
                case 17952:
                case 17954:
                case 17956:
                case 17958:
                case 17960:
                case 17962:
                case 17964:
                case 17966:
                case 17968:
                case 17970:
                case 17972:
                case 17974:
                case 17976:
                case 17978:
                case 17980:
                case 17982:
                case 17984:
                case 17986:
                case 17988:
                case 17990:
                case 17992:
                case 17994:
                case 17996:
                case 17998:
                case 16610:
                case 16611:
                case 16626:
                case 16627:
                case 16628:
                case 16629:
                    return StairType.Up;

                case 12002:
                case 12003:
                case 13269:
                case 13271:
                case 13273:
                case 13275:
                case 13997:
                case 13999:
                case 15562:
                case 15888:
                case 15890:
                case 15892:
                case 17953:
                case 17955:
                case 17957:
                case 17959:
                case 17961:
                case 17963:
                case 17965:
                case 17967:
                case 17969:
                case 17971:
                case 17973:
                case 17975:
                case 17977:
                case 17979:
                case 17981:
                case 17983:
                case 17985:
                case 17987:
                case 17989:
                case 17991:
                case 17993:
                case 17995:
                case 17997:
                case 17999:
                case 16612:
                case 16613:
                case 16614:
                case 16615:
                    return StairType.Down;

                case 14676:
                case 0:
                    return StairType.Jump;

                default:
                    return StairType.Unknow;
            }
        }

        public static IList<CgStair> GetStairs(CgMapData data)
        {
            var result = new List<CgStair>();
            for (var south = 0; south < data.Height; south++)
            {
                for (var east = 0; east < data.Width; east++)
                {
                    if (data.GetFlag(east, south) == FLAG_STAIR)
                    {
                        // 樓梯是上樓還是下樓, 要看同一格物件層的圖片編號
                        result.Add(new CgStair { East = east, South = south, Type = GetStType(data.GetObject(east, south)) });
                    }
                }
            }
            return result;
        }

        /// <summary>
        /// 找出所有傳送點 (場景轉換) 的格子, 每一格各一筆, 判斷規則同小地圖 (<see cref="CgMapData.GetCellType"/>)
        /// </summary>
        public static IList<CgStair> GetTeleports(CgMapData data)
        {
            var result = new List<CgStair>();
            for (var south = 0; south < data.Height; south++)
            {
                for (var east = 0; east < data.Width; east++)
                {
                    if (data.GetCellType(east, south) == MapCellType.Teleport)
                    {
                        result.Add(new CgStair { East = east, South = south, Type = StairType.Teleport });
                    }
                }
            }
            return result;
        }
    }
}
