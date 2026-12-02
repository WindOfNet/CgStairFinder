using System;
using System.Collections.Generic;

namespace CgStairFinder
{
    public class DetectLog
    {
        public string MapCode { get; set; } // 地圖檔相對路徑 (e.g. map\1\3\2855.dat), 同時是紀錄的 key
        public string MapName { get; set; }
        public IList<CgStair> CgStairs { get; set; }
        public DateTime DetectTime { get; set; }
    }
}
