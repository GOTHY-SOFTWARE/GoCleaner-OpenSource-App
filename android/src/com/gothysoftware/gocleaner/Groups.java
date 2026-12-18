package com.gothysoftware.gocleaner;

import java.util.ArrayList;
import java.util.List;

/** Algo que se puede borrar (archivo o carpeta). */
final class CleanItem {
    String title, detail, path;
    long size;
    boolean checked, isDir;
    CleanGroup group;
    DirNode node;
    FileEntry file;
}

/** Un grupo de cosas parecidas que se borran juntas. */
final class CleanGroup {
    String key, title, description;
    int icon;
    Kind kind = Kind.BORRABLE;
    final List<CleanItem> items = new ArrayList<>();
    boolean expanded;

    long totalSize() { long t = 0; for (CleanItem i : items) t += i.size; return t; }

    long selectedSize() { long t = 0; for (CleanItem i : items) if (i.checked) t += i.size; return t; }

    int selectedCount() { int n = 0; for (CleanItem i : items) if (i.checked) n++; return n; }

    /** 1 = todo marcado, 0 = nada, -1 = algunos. */
    int state() {
        int s = selectedCount();
        return s == 0 ? 0 : s == items.size() ? 1 : -1;
    }

    void setAll(boolean v) { for (CleanItem i : items) i.checked = v; }

    String countText() {
        int s = selectedCount();
        String n = items.size() == 1 ? "1 elemento" : Fmt.count(items.size()) + " elementos";
        if (s == items.size()) return n + " · todos marcados";
        if (s == 0) return n + " · ninguno marcado";
        return n + " · " + Fmt.count(s) + " marcados";
    }
}
