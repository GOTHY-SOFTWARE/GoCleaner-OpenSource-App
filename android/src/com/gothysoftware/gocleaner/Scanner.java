package com.gothysoftware.gocleaner;

import java.io.File;
import java.nio.file.Files;
import java.util.ArrayList;
import java.util.Collections;
import java.util.List;
import java.util.Locale;
import java.util.PriorityQueue;
import java.util.concurrent.ForkJoinPool;
import java.util.concurrent.RecursiveAction;
import java.util.concurrent.atomic.AtomicLong;
import java.util.concurrent.atomic.AtomicLongArray;

/** Recorre el almacenamiento en paralelo. Si autoClean está activo, borra los .tmp viejos que encuentra. */
final class Scanner {
    static final long BIG = 1024 * 1024;
    private static final int TOP = 500;
    private static final int PAR_DEPTH = 4;

    final AtomicLong files = new AtomicLong(), dirs = new AtomicLong(), bytes = new AtomicLong();
    final AtomicLongArray typeSizes = new AtomicLongArray(FileTypes.NAMES.length);
    final AtomicLongArray typeCounts = new AtomicLongArray(FileTypes.NAMES.length);
    final CleanResult tmpClean = new CleanResult("Archivos temporales (.tmp)");
    volatile String current = "";
    volatile boolean cancel;

    private final boolean autoClean;
    private final long cutoff = System.currentTimeMillis() - 24L * 3600 * 1000;
    private final PriorityQueue<FileEntry> heap = new PriorityQueue<>(TOP + 1, (a, b) -> Long.compare(a.size, b.size));
    private String rootPath = "";

    Scanner(boolean autoClean) { this.autoClean = autoClean; }

    DirNode scan(File root, String displayName) {
        DirNode n = new DirNode();
        n.name = displayName;
        n.path = root.getAbsolutePath();
        rootPath = n.path;
        ForkJoinPool pool = new ForkJoinPool(Math.max(4, Runtime.getRuntime().availableProcessors()));
        try {
            pool.invoke(new Task(n, root, 0));
        } finally {
            pool.shutdown();
        }
        return n;
    }

    private final class Task extends RecursiveAction {
        final DirNode node; final File dir; final int depth;
        Task(DirNode node, File dir, int depth) { this.node = node; this.dir = dir; this.depth = depth; }
        @Override protected void compute() { scanDir(node, dir, depth); }
    }

    private void scanDir(DirNode node, File dir, int depth) {
        if (cancel) return;
        File[] list = dir.listFiles();
        if (list == null) { node.denied = true; dirs.incrementAndGet(); return; }
        List<DirNode> subs = new ArrayList<>();
        List<File> subFiles = new ArrayList<>();
        List<FileEntry> big = new ArrayList<>();
        long localSize = 0, localFiles = 0, smallSize = 0;
        int smallCount = 0, localMedia = 0;
        boolean inAndroid = isUnderAndroid(node.path);

        for (File f : list) {
            if (f.isDirectory()) {
                try { if (Files.isSymbolicLink(f.toPath())) continue; } catch (Exception ignored) { }
                DirNode c = new DirNode();
                c.name = f.getName();
                c.parent = node;
                c.path = f.getAbsolutePath();
                c.modified = f.lastModified();
                subs.add(c);
                subFiles.add(f);
                continue;
            }
            long size = f.length();
            long mod = f.lastModified();
            String name = f.getName();
            if (autoClean && !inAndroid && mod > 0 && mod < cutoff && isTemp(name)) {
                if (f.delete()) {
                    synchronized (tmpClean) { tmpClean.bytes += size; tmpClean.deleted++; }
                    continue;
                }
            }
            localSize += size;
            localFiles++;
            int t = FileTypes.of(name);
            if (t == 0 || t == 1) localMedia++;
            typeSizes.addAndGet(t, size);
            typeCounts.incrementAndGet(t);
            if (size >= BIG) {
                FileEntry fe = new FileEntry();
                fe.name = name; fe.parent = node; fe.size = size; fe.modified = mod;
                big.add(fe);
                offer(fe);
            } else {
                smallSize += size;
                smallCount++;
            }
        }
        files.addAndGet(localFiles);
        bytes.addAndGet(localSize);
        if ((dirs.incrementAndGet() & 31) == 0) current = node.path;

        if (subs.size() > 1 && depth < PAR_DEPTH) {
            List<Task> tasks = new ArrayList<>();
            for (int i = 0; i < subs.size(); i++) tasks.add(new Task(subs.get(i), subFiles.get(i), depth + 1));
            RecursiveAction.invokeAll(tasks);
        } else {
            for (int i = 0; i < subs.size(); i++) scanDir(subs.get(i), subFiles.get(i), depth + 1);
        }

        long cs = 0, cf = 0, cd = 0;
        int cm = 0;
        for (DirNode c : subs) { cs += c.size; cf += c.files; cd += c.dirs + 1; cm += c.media; }
        node.media = localMedia + cm;
        Collections.sort(subs, (a, b) -> Long.compare(b.size, a.size));
        Collections.sort(big, (a, b) -> Long.compare(b.size, a.size));
        node.children = subs.toArray(new DirNode[0]);
        node.bigFiles = big.toArray(new FileEntry[0]);
        node.smallSize = smallSize;
        node.smallCount = smallCount;
        node.size = localSize + cs;
        node.files = localFiles + cf;
        node.dirs = cd;
    }

    private boolean isUnderAndroid(String path) {
        if (path.length() <= rootPath.length()) return false;
        String rel = path.substring(rootPath.length() + 1).toLowerCase(Locale.ROOT);
        return rel.equals("android") || rel.startsWith("android/");
    }

    private static boolean isTemp(String name) {
        String n = name.toLowerCase(Locale.ROOT);
        return n.endsWith(".tmp") || n.endsWith(".temp");
    }

    private void offer(FileEntry fe) {
        synchronized (heap) {
            if (heap.size() < TOP) heap.add(fe);
            else if (fe.size > heap.peek().size) { heap.poll(); heap.add(fe); }
        }
    }

    List<FileEntry> topFiles() {
        List<FileEntry> l;
        synchronized (heap) { l = new ArrayList<>(heap); }
        Collections.sort(l, (a, b) -> Long.compare(b.size, a.size));
        return l;
    }

    /** Ruta relativa (minúsculas) de una ruta absoluta dentro de la raíz analizada. */
    static String rel(DirNode root, String abs) {
        if (abs.length() <= root.path.length()) return "";
        return abs.substring(root.path.length() + 1).toLowerCase(Locale.ROOT);
    }

    // ---- Actualiza el modelo cuando el usuario borra algo ----
    static void removeDir(DirNode d) {
        DirNode p = d.parent;
        if (p == null) return;
        List<DirNode> l = new ArrayList<>();
        for (DirNode c : p.children) if (c != d) l.add(c);
        p.children = l.toArray(new DirNode[0]);
        subtract(p, d.size, d.files, d.dirs + 1);
    }

    static void removeFile(FileEntry f) {
        DirNode p = f.parent;
        List<FileEntry> l = new ArrayList<>();
        for (FileEntry c : p.bigFiles) if (c != f) l.add(c);
        p.bigFiles = l.toArray(new FileEntry[0]);
        subtract(p, f.size, 1, 0);
    }

    private static void subtract(DirNode n, long size, long files, long dirs) {
        for (; n != null; n = n.parent) { n.size -= size; n.files -= files; n.dirs -= dirs; }
    }

    static boolean deleteRecursive(File f) {
        try {
            if (f.isDirectory() && !Files.isSymbolicLink(f.toPath())) {
                File[] kids = f.listFiles();
                if (kids != null) for (File k : kids) deleteRecursive(k);
            }
        } catch (Exception ignored) { }
        return f.delete();
    }
}
