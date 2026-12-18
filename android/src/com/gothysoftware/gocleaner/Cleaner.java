package com.gothysoftware.gocleaner;

import android.content.Context;

import java.io.File;
import java.nio.file.Files;
import java.util.ArrayList;
import java.util.List;

/**
 * Limpieza automática de lo que en Android SIEMPRE se puede borrar sin root:
 * miniaturas de la galería (se regeneran) y la caché de la propia app.
 * Los .tmp viejos los borra el Scanner mientras recorre.
 */
final class Cleaner {
    private Cleaner() {}

    static volatile String status = "";

    static List<CleanResult> run(Context ctx, List<File> roots) {
        List<CleanResult> out = new ArrayList<>();
        CleanResult thumbs = new CleanResult("Miniaturas de la galería");
        for (File root : roots) {
            for (String d : new String[]{"DCIM/.thumbnails", "Pictures/.thumbnails", "Movies/.thumbnails", "Music/.thumbnails"}) {
                File t = new File(root, d);
                if (t.isDirectory()) {
                    status = t.getAbsolutePath();
                    wipeContents(t, thumbs);
                }
            }
        }
        if (thumbs.deleted > 0 || thumbs.skipped > 0) out.add(thumbs);

        CleanResult own = new CleanResult("Caché de GoCleaner");
        wipeContents(ctx.getCacheDir(), own);
        if (ctx.getExternalCacheDir() != null) wipeContents(ctx.getExternalCacheDir(), own);
        if (own.deleted > 0) out.add(own);
        status = "";
        return out;
    }

    private static void wipeContents(File dir, CleanResult r) {
        File[] kids = dir.listFiles();
        if (kids == null) return;
        for (File k : kids) {
            try {
                if (Files.isSymbolicLink(k.toPath())) continue;
            } catch (Exception ignored) { }
            if (k.isDirectory()) {
                wipeContents(k, r);
                k.delete();
            } else {
                long size = k.length();
                if (k.delete()) { r.bytes += size; r.deleted++; }
                else r.skipped++;
            }
        }
    }
}
