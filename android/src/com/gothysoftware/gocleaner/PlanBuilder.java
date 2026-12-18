package com.gothysoftware.gocleaner;

import android.content.pm.PackageManager;

import java.util.ArrayList;
import java.util.Collections;
import java.util.HashMap;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Locale;
import java.util.Map;
import java.util.regex.Pattern;

/**
 * Arma los grupos de cada paso del asistente a partir del árbol analizado.
 * Para agregar una regla nueva de Android, este es el lugar.
 */
final class PlanBuilder {
    static final String G_APK = "Instaladores de apps (APK)";
    static final String G_CACHE = "Cachés de apps";
    static final String G_TRASH = "Papelera de la galería";
    static final String G_TMP = "Archivos temporales";
    static final String G_STATUS = "Estados de WhatsApp que ya viste";
    static final String G_WHATSAPP = "WhatsApp";
    static final String G_TELEGRAM = "Telegram";
    static final String G_DOWNLOADS = "Descargas";
    static final String G_LOST = "Archivos recuperados (LOST.DIR)";
    static final String G_LOGS = "Registros de apps (logs)";
    static final String G_LARGE = "Tus archivos más grandes";

    private static final Pattern PACKAGE = Pattern.compile("^[a-zA-Z][a-zA-Z0-9_]*(\\.[a-zA-Z0-9_]+){2,}$");

    /** Carpetas conocidas que crean algunas apps en la raíz, con el paquete al que pertenecen. */
    private static final String[][] KNOWN_ROOT = {
            {"whatsapp", "com.whatsapp"}, {"telegram", "org.telegram.messenger"}, {"viber", "com.viber.voip"},
            {"snapchat", "com.snapchat.android"}, {"tiktok", "com.zhiliaoapp.musically"}, {"messenger", "com.facebook.orca"},
            {"shareit", "com.lenovo.anyshare.gps"}, {"xender", "cn.xender"}, {"tencent", "com.tencent.mm"}
    };

    static final class Result {
        final List<CleanGroup> leftovers = new ArrayList<>();
        final List<CleanGroup> borrable = new ArrayList<>();
        final List<CleanGroup> review = new ArrayList<>();
        final List<CleanGroup> large = new ArrayList<>();
    }

    private final PackageManager pm;
    private final Map<String, Boolean> installedCache = new HashMap<>();
    private final Map<String, CleanGroup> borrable = new LinkedHashMap<>();
    private final Map<String, CleanGroup> review = new LinkedHashMap<>();
    private final Map<String, CleanGroup> leftovers = new LinkedHashMap<>();
    private final List<CleanItem> large = new ArrayList<>();
    private DirNode root;

    PlanBuilder(PackageManager pm) { this.pm = pm; }

    boolean installed(String pkg) {
        Boolean b = installedCache.get(pkg);
        if (b != null) return b;
        boolean ok;
        try { pm.getPackageInfo(pkg, 0); ok = true; } catch (PackageManager.NameNotFoundException e) { ok = false; }
        installedCache.put(pkg, ok);
        return ok;
    }

    Result build(List<DirNode> roots) {
        for (DirNode r : roots) {
            root = r;
            walk(r, "");
        }
        Result res = new Result();
        finish(leftovers, res.leftovers, Kind.APPS, true);
        finish(borrable, res.borrable, Kind.BORRABLE, true);
        finish(review, res.review, Kind.REVISAR, false);
        if (!large.isEmpty()) {
            CleanGroup g = new CleanGroup();
            g.key = G_LARGE; g.title = G_LARGE; g.kind = Kind.PERSONAL; g.icon = Ui.I_FILE;
            g.description = "Videos, fotos y archivos pesados. No marcamos nada: elegí vos lo que ya no quieras.";
            Collections.sort(large, (a, b) -> Long.compare(b.size, a.size));
            for (int i = 0; i < Math.min(40, large.size()); i++) { CleanItem it = large.get(i); it.group = g; it.checked = false; g.items.add(it); }
            res.large.add(g);
        }
        return res;
    }

    private void finish(Map<String, CleanGroup> map, List<CleanGroup> out, Kind kind, boolean check) {
        for (CleanGroup g : map.values()) {
            if (g.items.isEmpty()) continue;
            g.kind = g.kind == null ? kind : g.kind;
            Collections.sort(g.items, (a, b) -> Long.compare(b.size, a.size));
            out.add(g);
        }
        Collections.sort(out, (a, b) -> Long.compare(b.totalSize(), a.totalSize()));
    }

    private CleanGroup group(Map<String, CleanGroup> map, String key, Kind kind, int icon, String desc) {
        CleanGroup g = map.get(key);
        if (g == null) {
            g = new CleanGroup();
            g.key = key; g.title = key; g.kind = kind; g.icon = icon; g.description = desc;
            map.put(key, g);
        }
        return g;
    }

    private static String desc(String key) {
        switch (key) {
            case G_APK: return "Instaladores de apps. Si la app ya está instalada, no hacen falta.";
            case G_CACHE: return "Carpetas de caché que dejaron las apps en el almacenamiento. Se vuelven a crear solas.";
            case G_TRASH: return "Fotos y videos que mandaste a la papelera de la galería. Se borran solos a los 30 días: podés hacerlo ya.";
            case G_TMP: return "Archivos temporales que quedaron olvidados.";
            case G_STATUS: return "Estados de otros que WhatsApp guarda escondidos. No los vas a volver a ver.";
            case G_WHATSAPP: return "Fotos, videos, audios y documentos de tus chats. Revisá qué ya no necesitás.";
            case G_TELEGRAM: return "Archivos que bajaste de Telegram. Se pueden volver a descargar desde el chat.";
            case G_DOWNLOADS: return "Lo que bajaste de internet. Suele haber archivos que ya no usás.";
            case G_LOST: return "Archivos que el sistema rescató después de un error. Si no los reconocés, sobran.";
            case G_LOGS: return "Registros que guardan algunas apps. Casi nunca hacen falta.";
            default: return "";
        }
    }

    private CleanItem dirItem(DirNode d, String title) {
        CleanItem it = new CleanItem();
        it.title = title; it.path = d.path; it.size = d.size; it.isDir = true; it.node = d;
        it.detail = Fmt.files(d.files) + " · " + display(d.path);
        return it;
    }

    private CleanItem fileItem(FileEntry f) {
        CleanItem it = new CleanItem();
        it.title = f.name; it.path = f.path(); it.size = f.size; it.file = f;
        it.detail = display(f.parent.path);
        return it;
    }

    private String display(String abs) {
        String r = abs.length() > root.path.length() ? abs.substring(root.path.length()) : "/";
        return root.name + r;
    }

    private void add(Map<String, CleanGroup> map, String key, Kind kind, int icon, CleanItem it, boolean checked) {
        if (Prefs.isExcluded(it.path)) return;
        CleanGroup g = group(map, key, kind, icon, desc(key));
        it.group = g;
        it.checked = checked;
        g.items.add(it);
    }

    private void walk(DirNode d, String rel) {
        if (Prefs.isExcluded(d.path)) return;
        String low = rel.toLowerCase(Locale.ROOT);

        if (low.equals("android")) {
            for (DirNode c : d.children) walk(c, rel + "/" + c.name);
            return;
        }
        if (low.equals("android/data") || low.equals("android/obb")) { leftoversIn(d, rel, "Datos"); return; }
        if (low.equals("android/media")) {
            for (DirNode c : d.children) {
                if (isPackage(c.name) && !installed(c.name)) addLeftover(c, c.name);
                else if (c.name.equals("com.whatsapp") || c.name.equals("com.whatsapp.w4b")) whatsapp(c);
                else if (c.name.equals("org.telegram.messenger")) subfolders(c, G_TELEGRAM, Ui.I_CHAT);
            }
            return;
        }
        if (low.startsWith("android/")) return;

        if (rel.indexOf('/') < 0 && !rel.isEmpty()) {
            // carpetas de la raíz
            if (isPackage(d.name) && !installed(d.name)) { addLeftover(d, d.name); return; }
            for (String[] k : KNOWN_ROOT) {
                if (low.equals(k[0]) && !installed(k[1])) { addLeftover(d, d.name); return; }
            }
            if (low.equals("whatsapp")) { whatsapp(d); return; }
            if (low.equals("telegram")) { subfolders(d, G_TELEGRAM, Ui.I_CHAT); return; }
            if (low.equals("lost.dir")) {
                if (d.size > 0) add(review, G_LOST, Kind.REVISAR, Ui.I_INFO, dirItem(d, "LOST.DIR"), false);
                return;
            }
            if (low.equals("download") || low.equals("downloads")) { downloads(d); return; }
        }

        if (d.parent != null && (low.endsWith("/cache") || low.endsWith("/.cache") || low.equals("cache") || low.equals(".cache") || low.endsWith("/caches"))) {
            if (d.size > 0) add(borrable, G_CACHE, Kind.BORRABLE, Ui.I_STACK, dirItem(d, friendly(d)), true);
            return;
        }

        boolean personal = low.startsWith("dcim") || low.startsWith("pictures") || low.startsWith("movies") || low.startsWith("music")
                || low.startsWith("documents") || low.startsWith("recordings") || rel.isEmpty();
        for (FileEntry f : d.bigFiles) files(f, personal);
        for (DirNode c : d.children) walk(c, rel.isEmpty() ? c.name : rel + "/" + c.name);
    }

    private void files(FileEntry f, boolean personal) {
        String n = f.name.toLowerCase(Locale.ROOT);
        if (n.endsWith(".apk") || n.endsWith(".xapk") || n.endsWith(".apks") || n.endsWith(".apkm"))
            add(borrable, G_APK, Kind.BORRABLE, Ui.I_DOWNLOAD, fileItem(f), true);
        else if (n.startsWith(".trashed-"))
            add(borrable, G_TRASH, Kind.BORRABLE, Ui.I_TRASH, fileItem(f), true);
        else if (n.endsWith(".tmp") || n.endsWith(".temp"))
            add(borrable, G_TMP, Kind.BORRABLE, Ui.I_CLOCK, fileItem(f), true);
        else if (n.endsWith(".log"))
            add(review, G_LOGS, Kind.REVISAR, Ui.I_FILE, fileItem(f), true);
        else if (personal && f.size >= 100L * 1024 * 1024 && !Prefs.isExcluded(f.path()))
            large.add(fileItem(f));
    }

    private void downloads(DirNode d) {
        for (FileEntry f : d.bigFiles) {
            String n = f.name.toLowerCase(Locale.ROOT);
            if (n.endsWith(".apk") || n.endsWith(".xapk") || n.endsWith(".apks")) add(borrable, G_APK, Kind.BORRABLE, Ui.I_DOWNLOAD, fileItem(f), true);
            else add(review, G_DOWNLOADS, Kind.REVISAR, Ui.I_DOWNLOAD, fileItem(f), false);
        }
        for (DirNode c : d.children)
            if (c.size >= 10L * 1024 * 1024) add(review, G_DOWNLOADS, Kind.REVISAR, Ui.I_DOWNLOAD, dirItem(c, c.name), false);
    }

    private void whatsapp(DirNode app) {
        // .../WhatsApp/Media/<WhatsApp Images|Video|Audio|...>
        DirNode media = find(app, "WhatsApp/Media");
        if (media == null) media = find(app, "Media");
        if (media == null) return;
        for (DirNode c : media.children) {
            if (c.size <= 0) continue;
            if (c.name.equals(".Statuses")) add(borrable, G_STATUS, Kind.BORRABLE, Ui.I_CHAT, dirItem(c, "Estados vistos"), true);
            else add(review, G_WHATSAPP, Kind.REVISAR, Ui.I_CHAT, dirItem(c, c.name.replace("WhatsApp ", "")), false);
        }
    }

    private void subfolders(DirNode d, String key, int icon) {
        for (DirNode c : d.children) if (c.size > 0) add(review, key, Kind.REVISAR, icon, dirItem(c, c.name), false);
    }

    private void leftoversIn(DirNode d, String rel, String what) {
        for (DirNode c : d.children) if (isPackage(c.name) && !installed(c.name)) addLeftover(c, c.name);
    }

    private void addLeftover(DirNode d, String name) {
        if (Prefs.isExcluded(d.path)) return;
        CleanGroup g = leftovers.get("restos");
        if (g == null) {
            g = new CleanGroup();
            g.key = "restos"; g.title = "Restos de apps desinstaladas"; g.kind = Kind.APPS; g.icon = Ui.I_TRASH;
            g.description = "Carpetas de apps que ya no están instaladas. Las que tienen fotos o videos quedan sin marcar para que las revises.";
            leftovers.put("restos", g);
        }
        boolean media = hasMedia(d);
        CleanItem it = dirItem(d, name);
        if (media) it.detail = "Tiene " + Fmt.count(d.media) + (d.media == 1 ? " foto o video" : " fotos o videos") + " · revisalo";
        it.checked = !media;
        it.group = g;
        g.items.add(it);
    }

    private static boolean hasMedia(DirNode d) { return d.media > 0; }

    private static boolean isPackage(String name) { return PACKAGE.matcher(name).matches(); }

    private static DirNode find(DirNode d, String rel) {
        DirNode n = d;
        for (String part : rel.split("/")) {
            DirNode next = null;
            for (DirNode c : n.children) if (c.name.equalsIgnoreCase(part)) { next = c; break; }
            if (next == null) return null;
            n = next;
        }
        return n;
    }

    /** ".../com.algo.app/cache" → "com.algo.app · cache". */
    private static String friendly(DirNode d) {
        return d.parent != null && d.parent.parent != null ? d.parent.name + " · " + d.name : d.name;
    }
}
