package com.gothysoftware.gocleaner;

import java.text.NumberFormat;
import java.text.SimpleDateFormat;
import java.util.Date;
import java.util.HashMap;
import java.util.Locale;
import java.util.Map;

enum Kind { SISTEMA, TEMPORAL, BORRABLE, REVISAR, PERSONAL, APPS, OTRO }

final class Verdict {
    final Kind kind;
    final String advice;

    Verdict(Kind kind, String advice) {
        this.kind = kind;
        this.advice = advice;
    }
}

final class DirNode {
    static final DirNode[] NO_DIRS = new DirNode[0];
    static final FileEntry[] NO_FILES = new FileEntry[0];

    String name;
    DirNode parent;
    String path;          // ruta absoluta
    long size, files, dirs, modified, smallSize;
    int smallCount;
    int media;            // fotos y videos en todo el subárbol (de cualquier tamaño)
    boolean denied;
    DirNode[] children = NO_DIRS;
    FileEntry[] bigFiles = NO_FILES;
}

final class FileEntry {
    String name;
    DirNode parent;
    long size, modified;

    String path() { return parent.path + "/" + name; }
}

final class CleanResult {
    final String label;
    long bytes;
    int deleted, skipped;

    CleanResult(String label) { this.label = label; }
}

final class FileTypes {
    static final String[] NAMES = {
        "Videos", "Fotos e imágenes", "Música y audio", "Documentos", "Comprimidos",
        "Instaladores de apps (APK)", "Mensajes de voz y notas", "Temporales y logs", "Otros"
    };
    static final String[] EXAMPLES = {
        "mp4, mkv, 3gp, mov…", "jpg, png, heic, webp, gif…", "mp3, m4a, flac, ogg…", "pdf, docx, xlsx, txt…",
        "zip, rar, 7z…", "apk, xapk, apks…", "opus, amr, aac…", "tmp, log, bak…", "otros archivos"
    };
    static final int OTHER = 8;
    private static final Map<String, Integer> MAP = new HashMap<>();

    static {
        add(0, "mp4 mkv avi mov wmv flv webm m4v mpg mpeg 3gp ts");
        add(1, "jpg jpeg png gif bmp webp heic heif dng raw svg");
        add(2, "mp3 wav flac ogg wma m4a aiff mid");
        add(3, "pdf doc docx xls xlsx ppt pptx odt ods txt rtf csv epub");
        add(4, "zip rar 7z tar gz bz2 xz");
        add(5, "apk xapk apks apkm obb");
        add(6, "opus amr aac awb");
        add(7, "tmp temp log bak old chk");
    }

    private static void add(int idx, String exts) {
        for (String e : exts.split(" ")) MAP.put(e, idx);
    }

    static int of(String name) {
        int dot = name.lastIndexOf('.');
        if (dot <= 0) return OTHER;
        Integer i = MAP.get(name.substring(dot + 1).toLowerCase(Locale.ROOT));
        return i == null ? OTHER : i;
    }
}

final class Fmt {
    private static final Locale ES = new Locale("es", "AR");

    static String size(long b) {
        if (b < 0) b = 0;
        String[] u = {"B", "KB", "MB", "GB", "TB"};
        double v = b;
        int i = 0;
        while (v >= 1024 && i < u.length - 1) { v /= 1024; i++; }
        String pattern = i == 0 ? "%.0f" : v >= 100 ? "%.0f" : v >= 10 ? "%.1f" : "%.2f";
        return String.format(ES, pattern, v) + " " + u[i];
    }

    static String count(long n) { return NumberFormat.getIntegerInstance(ES).format(n); }

    static String files(long n) { return count(n) + (n == 1 ? " archivo" : " archivos"); }

    static String pct(double f) {
        if (f <= 0) return "0%";
        if (f < 0.001) return "<0,1%";
        return String.format(ES, f >= 0.1 ? "%.0f%%" : "%.1f%%", f * 100);
    }

    static String date(long ms) {
        return ms <= 0 ? "" : new SimpleDateFormat("dd/MM/yyyy", ES).format(new Date(ms));
    }

    static String duration(long ms) {
        double s = ms / 1000.0;
        return s >= 60 ? ((int) (s / 60)) + " min " + ((int) s % 60) + " s" : String.format(ES, "%.1f s", s);
    }
}
