using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace GoCleaner
{
    internal sealed class DirNode
    {
        public static readonly DirNode[] NoDirs = new DirNode[0];
        public static readonly FileEntry[] NoFiles = new FileEntry[0];

        public string Name;
        public DirNode Parent;
        public long Size;
        public long Files;
        public long Dirs;
        public DateTime Modified;
        public DirNode[] Children = NoDirs;     // ordenadas de mayor a menor
        public FileEntry[] BigFiles = NoFiles;  // archivos >= 1 MB, de mayor a menor
        public long SmallFilesSize;
        public int SmallFilesCount;
        public bool Denied;
        public bool Reparse;
        public DateTime Newest;   // archivo modificado más reciente en todo el subárbol
        public bool HasExe;       // hay algún .exe en el subárbol (indica programa instalado)

        public string FullPath
        {
            get { return Parent == null ? Name : Native.Join(Parent.FullPath, Name); }
        }
    }

    internal sealed class FileEntry
    {
        public string Name;
        public DirNode Parent;
        public long Size;
        public DateTime Modified;

        public string FullPath
        {
            get { return Native.Join(Parent.FullPath, Name); }
        }
    }

    internal static class FileTypes
    {
        public static readonly string[] Names =
        {
            "Videos", "Imágenes", "Música y audio", "Documentos", "Comprimidos",
            "Instaladores e imágenes de disco", "Programas y librerías", "Discos virtuales y bases de datos",
            "Temporales, logs y volcados", "Código y desarrollo", "Juegos y recursos de apps", "Otros"
        };
        public const int Other = 11;
        private static readonly Dictionary<string, int> map = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        static FileTypes()
        {
            Add(0, "mp4 mkv avi mov wmv flv webm m4v mpg mpeg 3gp ts m2ts vob");
            Add(1, "jpg jpeg png gif bmp tif tiff webp heic heif raw cr2 nef arw dng psd ico svg");
            Add(2, "mp3 wav flac aac ogg wma m4a opus aiff mid");
            Add(3, "pdf doc docx xls xlsx ppt pptx odt ods odp txt rtf csv epub md");
            Add(4, "zip rar 7z tar gz bz2 xz tgz cab zst");
            Add(5, "iso img msi msix msixbundle appx appxbundle esd wim vhd_setup");
            Add(6, "exe dll sys ocx drv mui pak bin so jar");
            Add(7, "vhd vhdx vmdk vdi qcow2 avhdx db sqlite sqlite3 mdf ldf ndf edb pst ost");
            Add(8, "tmp temp log etl dmp hdmp mdmp bak old cache chk");
            Add(9, "cs js ts jsx tsx py java c cpp h hpp go rs php rb json xml yml yaml lock pdb obj lib nupkg whl class map");
            Add(10, "wad client package pak bundle assets resource ress vpk forge bsa ba2 ucas utoc big arc rpf pck uasset umap sii scs gpk upk");
        }

        private static void Add(int idx, string exts)
        {
            foreach (string e in exts.Split(' ')) map["." + e] = idx;
        }

        public static int Of(string name)
        {
            int dot = name.LastIndexOf('.');
            if (dot <= 0) return Other;
            int idx;
            return map.TryGetValue(name.Substring(dot), out idx) ? idx : Other;
        }
    }

    internal sealed class Scanner
    {
        public const long BigFileThreshold = 1024 * 1024;
        private const int TopCapacity = 1000;
        private const int ParallelDepth = 7;

        public long FilesScanned, DirsScanned, BytesScanned, DeniedDirs;
        public volatile string CurrentPath = "";
        public volatile bool Cancel;
        public readonly long[] TypeSizes = new long[FileTypes.Names.Length];
        public readonly long[] TypeCounts = new long[FileTypes.Names.Length];

        private readonly List<FileEntry> heap = new List<FileEntry>(TopCapacity + 1);
        private readonly object heapLock = new object();
        private long topThreshold;
        private readonly ParallelOptions popts;

        public Scanner()
        {
            int threads = Math.Max(4, Environment.ProcessorCount * 2);
            popts = new ParallelOptions { MaxDegreeOfParallelism = threads };
            int w, io;
            ThreadPool.GetMinThreads(out w, out io);
            if (w < threads * 2) ThreadPool.SetMinThreads(threads * 2, io);
        }

        public DirNode ScanRoot(string path)
        {
            var root = new DirNode { Name = path };
            ScanDir(root, path, 0);
            return root;
        }

        private void ScanDir(DirNode node, string path, int depth)
        {
            if (Cancel) return;
            List<DirNode> subs = null;
            List<FileEntry> big = null;
            long localSize = 0, localFiles = 0, smallSize = 0;
            int smallCount = 0;
            long[] tSize = null, tCount = null;
            DateTime newest = DateTime.MinValue;
            bool hasExe = false;

            try
            {
                WIN32_FIND_DATA d;
                string pattern = Native.LongPath(Native.Join(path, "*"));
                IntPtr h = Native.FindFirstFileExW(pattern, 1 /*Basic*/, out d, 0, IntPtr.Zero, 2 /*LargeFetch*/);
                if (h == Native.INVALID)
                {
                    node.Denied = true;
                    Interlocked.Increment(ref DeniedDirs);
                    return;
                }
                tSize = new long[FileTypes.Names.Length];
                tCount = new long[FileTypes.Names.Length];
                try
                {
                    do
                    {
                        string name = d.cFileName;
                        if ((d.dwFileAttributes & Native.ATTR_DIRECTORY) != 0)
                        {
                            if (name == "." || name == "..") continue;
                            if (subs == null) subs = new List<DirNode>();
                            subs.Add(new DirNode
                            {
                                Name = name,
                                Parent = node,
                                Modified = Native.FileTime(d.ftWriteLow, d.ftWriteHigh),
                                Reparse = (d.dwFileAttributes & Native.ATTR_REPARSE) != 0
                            });
                        }
                        else
                        {
                            long size = Native.Size(ref d);
                            localSize += size;
                            localFiles++;
                            DateTime w = Native.FileTime(d.ftWriteLow, d.ftWriteHigh);
                            if (w > newest) newest = w;
                            if (!hasExe && name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) hasExe = true;
                            int t = FileTypes.Of(name);
                            tSize[t] += size;
                            tCount[t]++;
                            if (size >= BigFileThreshold)
                            {
                                var fe = new FileEntry
                                {
                                    Name = name,
                                    Parent = node,
                                    Size = size,
                                    Modified = Native.FileTime(d.ftWriteLow, d.ftWriteHigh)
                                };
                                if (big == null) big = new List<FileEntry>();
                                big.Add(fe);
                                OfferTop(fe);
                            }
                            else
                            {
                                smallSize += size;
                                smallCount++;
                            }
                        }
                    } while (Native.FindNextFileW(h, out d));
                }
                finally
                {
                    Native.FindClose(h);
                }
            }
            catch
            {
                node.Denied = true;
            }

            Interlocked.Add(ref FilesScanned, localFiles);
            Interlocked.Add(ref BytesScanned, localSize);
            long dc = Interlocked.Increment(ref DirsScanned);
            if ((dc & 127) == 0) CurrentPath = path;
            if (tSize != null)
            {
                for (int i = 0; i < tSize.Length; i++)
                {
                    if (tCount[i] == 0) continue;
                    Interlocked.Add(ref TypeSizes[i], tSize[i]);
                    Interlocked.Add(ref TypeCounts[i], tCount[i]);
                }
            }

            long childSize = 0, childFiles = 0, childDirs = 0;
            if (subs != null)
            {
                var toScan = new List<DirNode>(subs.Count);
                foreach (var c in subs) if (!c.Reparse) toScan.Add(c);

                if (depth < ParallelDepth && toScan.Count > 1)
                {
                    try
                    {
                        Parallel.ForEach(toScan, popts, c => ScanDir(c, Native.Join(path, c.Name), depth + 1));
                    }
                    catch (AggregateException) { }
                }
                else
                {
                    foreach (var c in toScan) ScanDir(c, Native.Join(path, c.Name), depth + 1);
                }

                foreach (var c in subs)
                {
                    childSize += c.Size;
                    childFiles += c.Files;
                    childDirs += c.Dirs + 1;
                    if (c.Newest > newest) newest = c.Newest;
                    if (c.HasExe) hasExe = true;
                }
                subs.Sort((a, b) => b.Size.CompareTo(a.Size));
                node.Children = subs.ToArray();
            }
            if (big != null)
            {
                big.Sort((a, b) => b.Size.CompareTo(a.Size));
                node.BigFiles = big.ToArray();
            }
            node.SmallFilesSize = smallSize;
            node.SmallFilesCount = smallCount;
            node.Newest = newest > node.Modified ? newest : node.Modified;
            node.HasExe = hasExe;
            node.Size = localSize + childSize;
            node.Files = localFiles + childFiles;
            node.Dirs = childDirs;
        }

        // ---- Top N de archivos más pesados (min-heap) ----
        private void OfferTop(FileEntry fe)
        {
            if (fe.Size <= Volatile.Read(ref topThreshold)) return;
            lock (heapLock)
            {
                if (heap.Count < TopCapacity)
                {
                    heap.Add(fe);
                    SiftUp(heap.Count - 1);
                }
                else if (fe.Size > heap[0].Size)
                {
                    heap[0] = fe;
                    SiftDown(0);
                }
                if (heap.Count >= TopCapacity) Volatile.Write(ref topThreshold, heap[0].Size);
            }
        }

        private void SiftUp(int i)
        {
            while (i > 0)
            {
                int p = (i - 1) / 2;
                if (heap[p].Size <= heap[i].Size) break;
                var t = heap[p]; heap[p] = heap[i]; heap[i] = t;
                i = p;
            }
        }

        private void SiftDown(int i)
        {
            int n = heap.Count;
            while (true)
            {
                int l = i * 2 + 1, r = l + 1, m = i;
                if (l < n && heap[l].Size < heap[m].Size) m = l;
                if (r < n && heap[r].Size < heap[m].Size) m = r;
                if (m == i) break;
                var t = heap[m]; heap[m] = heap[i]; heap[i] = t;
                i = m;
            }
        }

        public List<FileEntry> TopFiles()
        {
            List<FileEntry> list;
            lock (heapLock) list = new List<FileEntry>(heap);
            list.Sort((a, b) => b.Size.CompareTo(a.Size));
            return list;
        }

        // ---- Actualiza el modelo cuando el usuario manda algo a la papelera ----
        public static void RemoveDir(DirNode d)
        {
            var p = d.Parent;
            if (p == null) return;
            var list = new List<DirNode>(p.Children);
            list.Remove(d);
            p.Children = list.ToArray();
            Subtract(p, d.Size, d.Files, d.Dirs + 1);
        }

        public static void RemoveFile(FileEntry f)
        {
            var p = f.Parent;
            var list = new List<FileEntry>(p.BigFiles);
            list.Remove(f);
            p.BigFiles = list.ToArray();
            Subtract(p, f.Size, 1, 0);
        }

        private static void Subtract(DirNode n, long size, long files, long dirs)
        {
            for (; n != null; n = n.Parent)
            {
                n.Size -= size;
                n.Files -= files;
                n.Dirs -= dirs;
            }
        }
    }
}
