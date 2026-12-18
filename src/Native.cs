using System;
using System.Runtime.InteropServices;

namespace GoCleaner
{
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    internal struct WIN32_FIND_DATA
    {
        public uint dwFileAttributes;
        public uint ftCreationLow, ftCreationHigh;
        public uint ftAccessLow, ftAccessHigh;
        public uint ftWriteLow, ftWriteHigh;
        public uint nFileSizeHigh, nFileSizeLow;
        public uint dwReserved0, dwReserved1;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)] public string cFileName;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 14)] public string cAlternateFileName;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct SHQUERYRBINFO
    {
        public int cbSize;
        public long i64Size;
        public long i64NumItems;
    }

    internal static class Native
    {
        public const uint ATTR_READONLY = 0x1;
        public const uint ATTR_DIRECTORY = 0x10;
        public const uint ATTR_NORMAL = 0x80;
        public const uint ATTR_REPARSE = 0x400;
        public static readonly IntPtr INVALID = new IntPtr(-1);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        public static extern IntPtr FindFirstFileExW(string lpFileName, int fInfoLevelId, out WIN32_FIND_DATA lpFindFileData,
            int fSearchOp, IntPtr lpSearchFilter, int dwAdditionalFlags);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        public static extern bool FindNextFileW(IntPtr hFindFile, out WIN32_FIND_DATA lpFindFileData);

        [DllImport("kernel32.dll")]
        public static extern bool FindClose(IntPtr hFindFile);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        public static extern bool DeleteFileW(string lpFileName);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        public static extern bool RemoveDirectoryW(string lpPathName);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        public static extern bool SetFileAttributesW(string lpFileName, uint dwFileAttributes);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        public static extern uint GetFileAttributesW(string lpFileName);

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        public static extern int SHEmptyRecycleBinW(IntPtr hwnd, string pszRootPath, uint dwFlags);

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        public static extern int SHQueryRecycleBinW(string pszRootPath, ref SHQUERYRBINFO pSHQueryRBInfo);

        /// <summary>Convierte una ruta normal en ruta larga (\\?\) para superar el límite de 260 caracteres.</summary>
        public static string LongPath(string path)
        {
            if (path.StartsWith(@"\\?\", StringComparison.Ordinal)) return path;
            if (path.StartsWith(@"\\", StringComparison.Ordinal)) return @"\\?\UNC\" + path.Substring(2);
            return @"\\?\" + path;
        }

        public static string Join(string dir, string name)
        {
            return dir.EndsWith("\\", StringComparison.Ordinal) ? dir + name : dir + "\\" + name;
        }

        public static long Size(ref WIN32_FIND_DATA d)
        {
            return ((long)d.nFileSizeHigh << 32) | d.nFileSizeLow;
        }

        public static DateTime FileTime(uint low, uint high)
        {
            long ft = ((long)high << 32) | low;
            if (ft <= 0) return DateTime.MinValue;
            try { return DateTime.FromFileTime(ft); } catch { return DateTime.MinValue; }
        }
    }
}
