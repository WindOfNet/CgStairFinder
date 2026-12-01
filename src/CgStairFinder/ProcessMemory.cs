using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace CgStairFinder
{
    /// <summary>
    /// 讀取其他行程記憶體的共用方法
    /// </summary>
    internal static class ProcessMemory
    {
        #region dll import
        [StructLayout(LayoutKind.Sequential)]
        public struct MEMORY_BASIC_INFORMATION
        {
            public IntPtr BaseAddress;
            public IntPtr AllocationBase;
            public uint AllocationProtect;
            public IntPtr RegionSize;
            public uint State;
            public uint Protect;
            public uint Type;
        }

        [DllImport("kernel32.dll")]
        private static extern IntPtr OpenProcess(uint dwDesiredAccess, bool bInheritHandle, int dwProcessId);
        [DllImport("kernel32.dll")]
        private static extern bool CloseHandle(IntPtr hObject);
        [DllImport("kernel32.dll")]
        private static extern IntPtr VirtualQueryEx(IntPtr hProcess, IntPtr lpAddress, out MEMORY_BASIC_INFORMATION lpBuffer, IntPtr dwLength);
        [DllImport("kernel32.dll")]
        private static extern bool ReadProcessMemory(IntPtr hProcess, IntPtr lpBaseAddress, byte[] lpBuffer, IntPtr nSize, out IntPtr lpNumberOfBytesRead);
        #endregion

        public const uint MEM_COMMIT = 0x1000;
        public const uint MEM_PRIVATE = 0x20000;
        public const uint PAGE_READWRITE = 0x04;
        public const uint PAGE_EXECUTE_ANY = 0x10 | 0x20 | 0x40 | 0x80; // PAGE_EXECUTE / _READ / _READWRITE / _WRITECOPY
        public const uint PAGE_GUARD = 0x100;

        const uint PROCESS_QUERY_INFORMATION = 0x0400; // VirtualQueryEx 需要
        const uint PROCESS_VM_READ = 0x0010;           // ReadProcessMemory 需要

        /// <summary>
        /// 以唯讀權限開啟行程, 失敗回傳 IntPtr.Zero. 用完要呼叫 <see cref="Close"/>
        /// </summary>
        public static IntPtr Open(int processId)
        {
            return OpenProcess(PROCESS_QUERY_INFORMATION | PROCESS_VM_READ, false, processId);
        }

        public static void Close(IntPtr hProcess)
        {
            if (hProcess != IntPtr.Zero)
            {
                CloseHandle(hProcess);
            }
        }

        /// <summary>
        /// 讀取記憶體到 buffer 的指定位置, 回傳實際讀到的 byte 數 (失敗為 0)
        /// </summary>
        public static int Read(IntPtr hProcess, long address, byte[] buffer, int offset, int size)
        {
            if (offset == 0)
            {
                return ReadProcessMemory(hProcess, new IntPtr(address), buffer, new IntPtr(size), out var read) ? (int)read.ToInt64() : 0;
            }

            var temp = new byte[size];
            var count = Read(hProcess, address, temp, 0, size);
            Array.Copy(temp, 0, buffer, offset, count);
            return count;
        }

        /// <summary>
        /// 讀取指定長度的資料, 沒有完整讀到時回傳 null
        /// </summary>
        public static byte[] ReadBytes(IntPtr hProcess, long address, int size)
        {
            var buffer = new byte[size];
            return Read(hProcess, address, buffer, 0, size) == size ? buffer : null;
        }

        public static int? ReadInt32(IntPtr hProcess, long address)
        {
            var buffer = ReadBytes(hProcess, address, 4);
            return buffer == null ? (int?)null : BitConverter.ToInt32(buffer, 0);
        }

        public static float? ReadSingle(IntPtr hProcess, long address)
        {
            var buffer = ReadBytes(hProcess, address, 4);
            return buffer == null ? (float?)null : BitConverter.ToSingle(buffer, 0);
        }

        /// <summary>
        /// 列舉 [start, end) 範圍內的記憶體區塊
        /// </summary>
        public static IEnumerable<MEMORY_BASIC_INFORMATION> EnumRegions(IntPtr hProcess, long start, long end)
        {
            var address = start;
            var mbiSize = new IntPtr(Marshal.SizeOf(typeof(MEMORY_BASIC_INFORMATION)));

            while (address < end &&
                   VirtualQueryEx(hProcess, new IntPtr(address), out var mbi, mbiSize) != IntPtr.Zero)
            {
                var regionSize = mbi.RegionSize.ToInt64();
                if (regionSize <= 0)
                {
                    yield break;
                }

                yield return mbi;
                address = mbi.BaseAddress.ToInt64() + regionSize;
            }
        }
    }
}
