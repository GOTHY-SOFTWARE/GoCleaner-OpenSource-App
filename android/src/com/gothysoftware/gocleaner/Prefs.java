package com.gothysoftware.gocleaner;

import android.content.Context;
import android.content.SharedPreferences;
import android.content.res.Configuration;

import java.util.ArrayList;
import java.util.Collections;
import java.util.HashSet;
import java.util.List;
import java.util.Set;

/** Preferencias. Se guardan solo en el celular; no se envían a ningún lado. */
final class Prefs {
    private Prefs() {}

    static String theme = "auto";          // auto | light | dark
    static boolean autoTemp = true;         // borrar miniaturas y temporales sin preguntar
    static boolean autoLeftovers = false;   // borrar restos de apps desinstaladas sin preguntar
    static final Set<String> exclusions = new HashSet<>();

    private static SharedPreferences sp(Context c) { return c.getSharedPreferences("gocleaner", Context.MODE_PRIVATE); }

    static void load(Context c) {
        SharedPreferences p = sp(c);
        theme = p.getString("theme", "auto");
        autoTemp = p.getBoolean("autoTemp", true);
        autoLeftovers = p.getBoolean("autoLeftovers", false);
        exclusions.clear();
        exclusions.addAll(p.getStringSet("exclusions", new HashSet<String>()));
    }

    static void save(Context c) {
        sp(c).edit()
                .putString("theme", theme)
                .putBoolean("autoTemp", autoTemp)
                .putBoolean("autoLeftovers", autoLeftovers)
                .putStringSet("exclusions", new HashSet<>(exclusions))
                .apply();
    }

    static boolean isExcluded(String path) {
        for (String e : exclusions) if (path.equals(e) || path.startsWith(e + "/")) return true;
        return false;
    }

    static List<String> sortedExclusions() {
        List<String> l = new ArrayList<>(exclusions);
        Collections.sort(l);
        return l;
    }

    static boolean isDark(Context c) {
        if ("dark".equals(theme)) return true;
        if ("light".equals(theme)) return false;
        int mode = c.getResources().getConfiguration().uiMode & Configuration.UI_MODE_NIGHT_MASK;
        return mode == Configuration.UI_MODE_NIGHT_YES;
    }
}
