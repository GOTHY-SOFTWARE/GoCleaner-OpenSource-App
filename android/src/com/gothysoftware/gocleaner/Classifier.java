package com.gothysoftware.gocleaner;

import java.util.Locale;

/** Decide si algo es del sistema, borrable, personal, etc. Trabaja con la ruta relativa al almacenamiento. */
final class Classifier {
    private Classifier() {}

    static String tag(Kind k) {
        switch (k) {
            case SISTEMA: return "Protegido";
            case TEMPORAL: return "Temporal";
            case BORRABLE: return "Borrable";
            case REVISAR: return "Revisar";
            case PERSONAL: return "Personal";
            case APPS: return "Datos de apps";
            default: return "Otro";
        }
    }

    static String desc(Kind k) {
        switch (k) {
            case SISTEMA: return "Datos privados de apps y sistema";
            case TEMPORAL: return "Temporales que quedaron";
            case BORRABLE: return "Cachés, APK y archivos basura";
            case REVISAR: return "Descargas, WhatsApp, Telegram";
            case PERSONAL: return "Tus fotos, videos y documentos";
            case APPS: return "Archivos que guardan las apps";
            default: return "Otros archivos";
        }
    }

    static int color(Kind k) {
        switch (k) {
            case SISTEMA: return 0xFFF87171;
            case TEMPORAL: return 0xFF2DD4BF;
            case BORRABLE: return 0xFF4ADE80;
            case REVISAR: return 0xFFFBBF24;
            case PERSONAL: return 0xFF60A5FA;
            case APPS: return 0xFFA78BFA;
            default: return 0xFF64748B;
        }
    }

    /** rel: ruta relativa al almacenamiento en minúsculas, sin barra inicial ("" = raíz). */
    static Verdict forDir(String rel) {
        return common(rel);
    }

    static Verdict forFile(String rel, String name) {
        Verdict v = common(rel);
        if (v.kind == Kind.SISTEMA || v.kind == Kind.TEMPORAL) return v;
        String n = name.toLowerCase(Locale.ROOT);
        if (n.startsWith(".trashed-"))
            return new Verdict(Kind.BORRABLE, "Está en la papelera de la galería. Se borra sola a los 30 días; podés eliminarla ya.");
        if (n.endsWith(".apk") || n.endsWith(".xapk") || n.endsWith(".apks") || n.endsWith(".apkm"))
            return new Verdict(Kind.BORRABLE, "Instalador de una app (APK). Si ya la instalaste, se puede borrar.");
        if (n.endsWith(".tmp") || n.endsWith(".temp"))
            return new Verdict(Kind.BORRABLE, "Archivo temporal. Se puede borrar.");
        if (n.endsWith(".log") || n.endsWith(".bak") || n.endsWith(".old"))
            return new Verdict(Kind.REVISAR, "Registro o respaldo de una app. Normalmente se puede borrar.");
        if (v.kind == Kind.REVISAR && (n.endsWith(".zip") || n.endsWith(".rar") || n.endsWith(".7z")))
            return new Verdict(Kind.REVISAR, "Archivo comprimido descargado. Si ya lo usaste, se puede borrar.");
        return v;
    }

    private static boolean under(String rel, String root) {
        return rel.equals(root) || rel.startsWith(root + "/");
    }

    private static boolean hasSegment(String rel, String seg) {
        return rel.equals(seg) || rel.startsWith(seg + "/") || rel.contains("/" + seg + "/") || rel.endsWith("/" + seg);
    }

    private static Verdict common(String rel) {
        if (rel.isEmpty())
            return new Verdict(Kind.PERSONAL, "Almacenamiento del teléfono. Abajo ves qué ocupa más.");
        if (hasSegment(rel, ".thumbnails"))
            return new Verdict(Kind.TEMPORAL, "Miniaturas de la galería: se borran solas al analizar y se regeneran cuando hagan falta.");
        if (under(rel, "android/data") || under(rel, "android/obb"))
            return new Verdict(Kind.SISTEMA, "Datos privados de las apps. Android no deja que otras apps los toquen: se limpian desde Ajustes › Apps › (la app) › Almacenamiento.");
        if (under(rel, "android/media/com.whatsapp") || under(rel, "android/media/com.whatsapp.w4b"))
            return new Verdict(Kind.REVISAR, "Fotos, videos, audios y documentos de WhatsApp. Revisá los chats y grupos que ya no necesitás.");
        if (under(rel, "android/media/org.telegram.messenger") || hasSegment(rel, "telegram"))
            return new Verdict(Kind.REVISAR, "Archivos descargados por Telegram. Se pueden volver a bajar desde el chat.");
        if (under(rel, "android"))
            return new Verdict(Kind.APPS, "Archivos que guardan las apps. Borrarlos puede hacer que alguna app pierda datos.");
        if (under(rel, "whatsapp"))
            return new Verdict(Kind.REVISAR, "Archivos de WhatsApp (ubicación antigua). Revisá lo que ya no necesitás.");
        if (under(rel, "lost.dir"))
            return new Verdict(Kind.REVISAR, "Archivos recuperados por el sistema tras un error. Si no los reconocés, se pueden borrar.");
        if (hasSegment(rel, "cache") || hasSegment(rel, ".cache") || hasSegment(rel, "caches"))
            return new Verdict(Kind.BORRABLE, "Caché de una app. Se puede borrar: se vuelve a crear sola.");
        if (under(rel, "download") || under(rel, "downloads"))
            return new Verdict(Kind.REVISAR, "Descargas. Suele haber instaladores y archivos que ya no usás.");
        if (under(rel, "dcim") || under(rel, "pictures") || under(rel, "movies") || under(rel, "music")
                || under(rel, "documents") || under(rel, "recordings") || under(rel, "podcasts") || under(rel, "audiobooks")
                || under(rel, "ringtones") || under(rel, "alarms") || under(rel, "notifications"))
            return new Verdict(Kind.PERSONAL, "Tus archivos personales. Vos decidís si se borran.");
        String first = rel.contains("/") ? rel.substring(0, rel.indexOf('/')) : rel;
        if (first.startsWith("."))
            return new Verdict(Kind.APPS, "Carpeta oculta de alguna app. Mejor no borrarla si no sabés de qué app es.");
        return new Verdict(Kind.APPS, "Carpeta creada por una app. Revisá de qué app es antes de borrarla.");
    }
}
