using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using Microsoft.VisualBasic.FileIO;
using Microsoft.Win32;

namespace GoCleaner
{
    /// <summary>Borra lo que el usuario eligió. Devuelve cuántos bytes se liberaron de verdad.</summary>
    internal static class Deleter
    {
        public static long Delete(CleanItem it, DeleteMode mode, out bool ok)
        {
            ok = false;
            try
            {
                switch (it.Type)
                {
                    case ItemType.File:
                    case ItemType.Shortcut:
                        if (!File.Exists(Native.LongPath(it.Path)) && !File.Exists(it.Path)) { ok = true; return 0; }
                        if (mode == DeleteMode.RecycleBin && it.Type == ItemType.File)
                        {
                            FileSystem.DeleteFile(it.Path, UIOption.OnlyErrorDialogs, RecycleOption.SendToRecycleBin, UICancelOption.DoNothing);
                            ok = !File.Exists(it.Path);
                            return ok ? it.Size : 0;
                        }
                        Native.SetFileAttributesW(Native.LongPath(it.Path), Native.ATTR_NORMAL);
                        ok = Native.DeleteFileW(Native.LongPath(it.Path));
                        return ok ? it.Size : 0;

                    case ItemType.Dir:
                        if (!Directory.Exists(it.Path)) { ok = true; return 0; }
                        if (mode == DeleteMode.RecycleBin)
                        {
                            FileSystem.DeleteDirectory(it.Path, UIOption.OnlyErrorDialogs, RecycleOption.SendToRecycleBin, UICancelOption.DoNothing);
                            ok = !Directory.Exists(it.Path);
                            return ok ? it.Size : 0;
                        }
                        long freed = 0;
                        int failed = 0;
                        DeleteTree(it.Path, ref freed, ref failed);
                        Native.RemoveDirectoryW(Native.LongPath(it.Path));
                        ok = failed == 0;
                        return freed;

                    case ItemType.RegKey:
                    case ItemType.UninstallEntry:
                        if (!BackupRegistry(it)) return 0;
                        using (var b = RegistryKey.OpenBaseKey(it.Hive, it.View))
                            b.DeleteSubKeyTree(it.SubKey, false);
                        ok = true;
                        return 0;
                }
            }
            catch { }
            return 0;
        }

        /// <summary>Borra todo lo que hay dentro de una carpeta (sin seguir enlaces). Lo que está en uso se saltea.</summary>
        private static void DeleteTree(string dir, ref long freed, ref int failed)
        {
            var subdirs = new List<string>();
            WIN32_FIND_DATA d;
            IntPtr h = Native.FindFirstFileExW(Native.LongPath(Native.Join(dir, "*")), 1, out d, 0, IntPtr.Zero, 2);
            if (h == Native.INVALID) return;
            try
            {
                do
                {
                    string name = d.cFileName;
                    if (name == "." || name == "..") continue;
                    string full = Native.Join(dir, name);
                    if ((d.dwFileAttributes & Native.ATTR_DIRECTORY) != 0)
                    {
                        if ((d.dwFileAttributes & Native.ATTR_REPARSE) != 0) Native.RemoveDirectoryW(Native.LongPath(full)); // quita el enlace, no su destino
                        else subdirs.Add(full);
                        continue;
                    }
                    long size = Native.Size(ref d);
                    string lp = Native.LongPath(full);
                    if ((d.dwFileAttributes & Native.ATTR_READONLY) != 0) Native.SetFileAttributesW(lp, Native.ATTR_NORMAL);
                    if (Native.DeleteFileW(lp)) freed += size;
                    else failed++;
                } while (Native.FindNextFileW(h, out d));
            }
            finally
            {
                Native.FindClose(h);
            }
            foreach (string s in subdirs)
            {
                DeleteTree(s, ref freed, ref failed);
                Native.RemoveDirectoryW(Native.LongPath(s));
            }
        }

        /// <summary>Exporta la clave a un .reg antes de borrarla, para poder restaurarla con doble clic.</summary>
        private static bool BackupRegistry(CleanItem it)
        {
            try
            {
                Directory.CreateDirectory(Config.RegistryBackupFolder);
                string hive = it.Hive == RegistryHive.CurrentUser ? "HKCU" : "HKLM";
                string safeName = string.Join("_", it.SubKey.Split(Path.GetInvalidFileNameChars()));
                safeName = safeName.Replace('\\', '_');
                if (safeName.Length > 120) safeName = safeName.Substring(safeName.Length - 120);
                string file = Path.Combine(Config.RegistryBackupFolder, DateTime.Now.ToString("yyyyMMdd-HHmmss") + "_" + hive + "_" + safeName + ".reg");
                string view = it.View == RegistryView.Registry32 ? " /reg:32" : it.View == RegistryView.Registry64 ? " /reg:64" : "";
                var psi = new ProcessStartInfo("reg.exe", "export \"" + hive + "\\" + it.SubKey + "\" \"" + file + "\" /y" + view)
                {
                    CreateNoWindow = true, UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true
                };
                using (var p = Process.Start(psi))
                {
                    p.WaitForExit(15000);
                    return p.ExitCode == 0 && File.Exists(file);
                }
            }
            catch { return false; }
        }
    }
}
