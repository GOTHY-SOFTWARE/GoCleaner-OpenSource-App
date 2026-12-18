package com.gothysoftware.gocleaner;

import android.Manifest;
import android.app.Activity;
import android.app.AlertDialog;
import android.content.Intent;
import android.content.pm.PackageManager;
import android.content.res.ColorStateList;
import android.graphics.Color;
import android.graphics.drawable.ColorDrawable;
import android.graphics.drawable.GradientDrawable;
import android.net.Uri;
import android.os.Build;
import android.os.Bundle;
import android.os.Environment;
import android.os.Handler;
import android.os.Looper;
import android.os.StatFs;
import android.provider.Settings;
import android.text.SpannableString;
import android.text.Spanned;
import android.text.TextUtils;
import android.text.style.ForegroundColorSpan;
import android.view.Gravity;
import android.view.View;
import android.view.ViewGroup;
import android.widget.BaseAdapter;
import android.widget.FrameLayout;
import android.widget.LinearLayout;
import android.widget.ListView;
import android.widget.ProgressBar;
import android.widget.ScrollView;
import android.widget.Switch;
import android.widget.TextView;
import android.widget.Toast;

import java.io.File;
import java.util.ArrayList;
import java.util.Collections;
import java.util.List;

import static com.gothysoftware.gocleaner.Ui.*;

public class MainActivity extends Activity {
    static final String REPO = "https://github.com/GOTHY-SOFTWARE/gocleaner-opensource";
    private static final int MATCH = ViewGroup.LayoutParams.MATCH_PARENT, WRAP = ViewGroup.LayoutParams.WRAP_CONTENT;

    // ---------- modelos de la interfaz ----------
    static final class Vol {
        File root; String name; boolean primary, checked = true; long total, free;
    }

    static final class Row {
        String title, sub, size, tag;
        int tagColor, icon, iconColor, barColor;
        float fraction;
        Object item;
        long bytes;
    }

    private final Handler h = new Handler(Looper.getMainLooper());
    private final List<Vol> vols = new ArrayList<>();
    private List<DirNode> roots = new ArrayList<>();
    private List<FileEntry> top = new ArrayList<>();
    private List<CleanResult> cleanResults = new ArrayList<>();
    private volatile Scanner scanner;
    private volatile String phase = "";
    private long started, elapsed;
    private boolean running;
    private DirNode current;
    private int page;

    // ---------- vistas ----------
    private FrameLayout pageHost;
    private ScrollView homeScroll;
    private View[] pages;
    private LinearLayout[] navItems;
    private LinearLayout permCard, volumesBox, progressCard, resultsBox, distLegend, tipsBox, cleanBox;
    private Switch swClean;
    private FrameLayout btnScan;
    private TextView btnScanText, progPhase, progPath, progCount;
    private IconView btnScanIcon;
    private TextView statFreed, statFreedSub, statScanned, statScannedSub, statFiles, statFilesSub, statTime, distTotal;
    private DistView distView;
    private TextView folderTitle, folderSub;
    private View btnUp;
    private RowAdapter folderAdapter, filesAdapter, typesAdapter;
    private View[] emptyViews = new View[4];
    private View[] listViews = new View[4];

    @Override
    protected void onCreate(Bundle b) {
        super.onCreate(b);
        Ui.density = getResources().getDisplayMetrics().density;
        getWindow().setStatusBarColor(BG);
        getWindow().setNavigationBarColor(NAV);

        LinearLayout root = col(this);
        root.setBackgroundColor(BG);
        root.addView(buildHeader(), lp(MATCH, WRAP));
        pageHost = new FrameLayout(this);
        root.addView(pageHost, new LinearLayout.LayoutParams(MATCH, 0, 1f));
        root.addView(buildNav(), lp(MATCH, WRAP));

        pages = new View[]{buildHome(), buildFolders(), buildFiles(), buildTypes()};
        for (View p : pages) pageHost.addView(p, new FrameLayout.LayoutParams(MATCH, MATCH));
        setContentView(root);

        loadVolumes();
        showPage(0);
    }

    @Override
    protected void onResume() {
        super.onResume();
        refreshPermission();
    }

    @Override
    public void onBackPressed() {
        if (page == 1 && current != null && current.parent != null) { showFolder(current.parent); return; }
        if (page != 0) { showPage(0); return; }
        super.onBackPressed();
    }

    // =====================================================================
    // Cabecera y navegación
    // =====================================================================
    private View buildHeader() {
        LinearLayout r = row(this);
        r.setPadding(dp(20), dp(16), dp(20), dp(10));
        FrameLayout logo = new FrameLayout(this);
        logo.setBackground(accent(13));
        logo.setElevation(dp(6));
        logo.addView(new IconView(this, I_BROOM, Color.WHITE), new FrameLayout.LayoutParams(dp(24), dp(24), Gravity.CENTER));
        r.addView(logo, lp(dp(42), dp(42)));

        LinearLayout t = col(this);
        SpannableString s = new SpannableString("GoCleaner");
        s.setSpan(new ForegroundColorSpan(TEAL_LIGHT), 0, 2, Spanned.SPAN_EXCLUSIVE_EXCLUSIVE);
        s.setSpan(new ForegroundColorSpan(Color.WHITE), 2, 9, Spanned.SPAN_EXCLUSIVE_EXCLUSIVE);
        TextView name = text(this, "", 21, TEXT);
        name.setText(s);
        name.setTypeface(bold());
        t.addView(name);
        TextView by = text(this, "by Gothy Software", 12, 0xFF6B7794);
        t.addView(by, lpm(WRAP, WRAP, 0, 4, 0, 0));
        r.addView(t, lpm(0, WRAP, 12, 0, 0, 0));
        ((LinearLayout.LayoutParams) t.getLayoutParams()).weight = 1;

        TextView os = pill(this, "Open source", TEAL_LIGHT, 11);
        r.addView(os);
        os.setOnClickListener(v -> openRepo());
        return r;
    }

    private View buildNav() {
        LinearLayout nav = row(this);
        GradientDrawable bg = new GradientDrawable();
        bg.setColor(NAV);
        nav.setBackground(bg);
        nav.setPadding(dp(8), dp(8), dp(8), dp(10));
        String[] names = {"Inicio", "Carpetas", "Archivos", "Por tipo"};
        int[] icons = {I_HOME, I_FOLDER, I_FILE, I_PIE};
        navItems = new LinearLayout[4];
        for (int i = 0; i < 4; i++) {
            final int idx = i;
            LinearLayout it = col(this);
            it.setGravity(Gravity.CENTER_HORIZONTAL);
            it.setPadding(0, dp(6), 0, dp(6));
            it.setBackground(ripple(round(Color.TRANSPARENT, 14)));
            IconView iv = new IconView(this, icons[i], FAINT);
            it.addView(iv, lp(dp(24), dp(24)));
            TextView tv = text(this, names[i], 11.5f, FAINT);
            tv.setTypeface(medium());
            it.addView(tv, lpm(WRAP, WRAP, 0, 5, 0, 0));
            it.setOnClickListener(v -> showPage(idx));
            nav.addView(it, weight(1));
            navItems[i] = it;
        }
        return nav;
    }

    private void showPage(int i) {
        page = i;
        for (int p = 0; p < pages.length; p++) pages[p].setVisibility(p == i ? View.VISIBLE : View.GONE);
        for (int p = 0; p < navItems.length; p++) {
            int c = p == i ? TEAL_LIGHT : FAINT;
            ((IconView) navItems[p].getChildAt(0)).set(((IconView) navItems[p].getChildAt(0)).icon, c);
            ((TextView) navItems[p].getChildAt(1)).setTextColor(c);
            navItems[p].setBackground(ripple(round(p == i ? SURFACE2 : Color.TRANSPARENT, 14)));
        }
        boolean has = !roots.isEmpty();
        for (int p = 1; p < 4; p++) {
            emptyViews[p].setVisibility(has ? View.GONE : View.VISIBLE);
            listViews[p].setVisibility(has ? View.VISIBLE : View.GONE);
        }
    }

    // =====================================================================
    // Inicio
    // =====================================================================
    private View buildHome() {
        ScrollView sv = new ScrollView(this);
        homeScroll = sv;
        sv.setFillViewport(true);
        LinearLayout c = col(this);
        c.setPadding(dp(20), dp(6), dp(20), dp(28));
        sv.addView(c);

        // Cartel open source
        LinearLayout os = row(this);
        os.setBackground(ripple(round(0xFF0F2A2A, 12)));
        os.setPadding(dp(12), dp(10), dp(12), dp(10));
        os.addView(new IconView(this, I_INFO, TEAL_LIGHT), lp(dp(18), dp(18)));
        TextView ost = text(this, "Este software es open source, y será gratis de por vida.", 12.5f, 0xFFB4E9E0);
        ost.setLineSpacing(0, 1.15f);
        os.addView(ost, lpm(0, WRAP, 10, 0, 8, 0));
        ((LinearLayout.LayoutParams) ost.getLayoutParams()).weight = 1;
        TextView gh = text(this, "GitHub ›", 12.5f, TEAL_LIGHT);
        gh.setTypeface(medium());
        os.addView(gh);
        os.setOnClickListener(v -> openRepo());
        c.addView(os, lp(MATCH, WRAP));

        TextView title = text(this, "Liberá espacio\nen tu celular", 28, Color.WHITE);
        title.setTypeface(bold());
        title.setLineSpacing(0, 1.1f);
        c.addView(title, lpm(WRAP, WRAP, 0, 22, 0, 0));
        TextView sub = text(this, "Tocá Analizar: GoCleaner borra solo lo que siempre se puede borrar y te muestra todo lo demás de mayor a menor, para que decidas. Funciona sin internet y no envía ningún dato.", 14, MUTED);
        sub.setLineSpacing(0, 1.3f);
        c.addView(sub, lpm(MATCH, WRAP, 0, 10, 0, 0));

        // Permiso
        permCard = col(this);
        permCard.setBackground(round(0xFF2A2108, 16));
        permCard.setPadding(dp(16), dp(14), dp(16), dp(16));
        TextView pt = text(this, "Falta un permiso", 15, 0xFFFCD34D);
        pt.setTypeface(medium());
        permCard.addView(pt);
        TextView pd = text(this, "Para analizar tus archivos, GoCleaner necesita «Acceso a todos los archivos». Todo se procesa en tu celular: nada se sube a internet.", 13, 0xFFD9CCA6);
        pd.setLineSpacing(0, 1.25f);
        permCard.addView(pd, lpm(MATCH, WRAP, 0, 8, 0, 12));
        TextView pb = text(this, "Dar acceso", 14, 0xFF1A1204);
        pb.setTypeface(medium());
        pb.setGravity(Gravity.CENTER);
        pb.setBackground(ripple(round(0xFFF59E0B, 12)));
        pb.setPadding(dp(18), dp(11), dp(18), dp(11));
        pb.setOnClickListener(v -> requestAccess());
        permCard.addView(pb, lp(WRAP, WRAP));
        c.addView(permCard, lpm(MATCH, WRAP, 0, 18, 0, 0));

        c.addView(label(this, "ALMACENAMIENTO"), lpm(WRAP, WRAP, 0, 26, 0, 12));
        volumesBox = col(this);
        c.addView(volumesBox, lp(MATCH, WRAP));

        // Opción de limpieza automática
        LinearLayout opt = row(this);
        opt.setBackground(card());
        opt.setPadding(dp(16), dp(14), dp(12), dp(14));
        LinearLayout ot = col(this);
        TextView o1 = text(this, "Limpieza automática", 15, TEXT);
        o1.setTypeface(medium());
        ot.addView(o1);
        TextView o2 = text(this, "Al analizar, borra miniaturas regenerables y temporales viejos", 12.5f, MUTED);
        o2.setLineSpacing(0, 1.2f);
        ot.addView(o2, lpm(MATCH, WRAP, 0, 4, 0, 0));
        opt.addView(ot, weight(1));
        swClean = new Switch(this);
        swClean.setChecked(true);
        ColorStateList thumb = new ColorStateList(new int[][]{{android.R.attr.state_checked}, {}}, new int[]{Color.WHITE, MUTED});
        ColorStateList track = new ColorStateList(new int[][]{{android.R.attr.state_checked}, {}}, new int[]{TEAL, 0xFF24314F});
        swClean.setThumbTintList(thumb);
        swClean.setTrackTintList(track);
        opt.addView(swClean);
        c.addView(opt, lpm(MATCH, WRAP, 0, 4, 0, 0));

        // Botón principal
        btnScan = new FrameLayout(this);
        btnScan.setBackground(ripple(accent(16)));
        btnScan.setElevation(dp(8));
        LinearLayout bl = row(this);
        bl.setGravity(Gravity.CENTER);
        btnScanIcon = new IconView(this, I_SEARCH, Color.WHITE);
        bl.addView(btnScanIcon, lp(dp(20), dp(20)));
        btnScanText = text(this, "Analizar ahora", 16.5f, Color.WHITE);
        btnScanText.setTypeface(bold());
        bl.addView(btnScanText, lpm(WRAP, WRAP, 10, 0, 0, 0));
        btnScan.addView(bl, new FrameLayout.LayoutParams(MATCH, MATCH));
        btnScan.setOnClickListener(v -> { if (running) cancelScan(); else startScan(); });
        c.addView(btnScan, lpm(MATCH, dp(58), 0, 18, 0, 0));

        // Progreso
        progressCard = col(this);
        progressCard.setBackground(card());
        progressCard.setPadding(dp(16), dp(16), dp(16), dp(16));
        LinearLayout pr = row(this);
        progPhase = text(this, "Analizando…", 15, TEXT);
        progPhase.setTypeface(medium());
        pr.addView(progPhase, weight(1));
        progCount = text(this, "", 12.5f, MUTED);
        pr.addView(progCount);
        progressCard.addView(pr, lp(MATCH, WRAP));
        ProgressBar bar = new ProgressBar(this, null, android.R.attr.progressBarStyleHorizontal);
        bar.setIndeterminate(true);
        bar.setIndeterminateTintList(ColorStateList.valueOf(TEAL));
        progressCard.addView(bar, lpm(MATCH, WRAP, 0, 10, 0, 6));
        progPath = text(this, "", 11.5f, FAINT);
        progPath.setSingleLine(true);
        progPath.setEllipsize(TextUtils.TruncateAt.START);
        progressCard.addView(progPath, lp(MATCH, WRAP));
        progressCard.setVisibility(View.GONE);
        c.addView(progressCard, lpm(MATCH, WRAP, 0, 16, 0, 0));

        // Resultados
        resultsBox = col(this);
        resultsBox.setVisibility(View.GONE);
        resultsBox.addView(label(this, "RESULTADO DEL ANÁLISIS"), lpm(WRAP, WRAP, 0, 26, 0, 12));
        LinearLayout r1 = row(this), r2 = row(this);
        TextView[] a = statCard(r1, I_BROOM, TEAL, "LIBERADO", true);
        statFreed = a[0]; statFreedSub = a[1];
        TextView[] bb = statCard(r1, I_PHONE, 0xFF60A5FA, "ANALIZADO", false);
        statScanned = bb[0]; statScannedSub = bb[1];
        TextView[] cc = statCard(r2, I_FILE, 0xFFA78BFA, "ARCHIVOS", true);
        statFiles = cc[0]; statFilesSub = cc[1];
        TextView[] dd = statCard(r2, I_CLOCK, 0xFFFB923C, "TIEMPO", false);
        statTime = dd[0];
        dd[1].setText("limpieza + análisis");
        resultsBox.addView(r1, lp(MATCH, WRAP));
        resultsBox.addView(r2, lpm(MATCH, WRAP, 0, 10, 0, 0));

        LinearLayout dist = col(this);
        dist.setBackground(card());
        dist.setPadding(dp(18), dp(18), dp(18), dp(8));
        LinearLayout dh = row(this);
        TextView dtt = text(this, "¿En qué se usa tu espacio?", 16, TEXT);
        dtt.setTypeface(medium());
        dh.addView(dtt, weight(1));
        distTotal = text(this, "", 12, MUTED);
        dh.addView(distTotal);
        dist.addView(dh, lp(MATCH, WRAP));
        distView = new DistView(this);
        dist.addView(distView, lpm(MATCH, dp(12), 0, 16, 0, 16));
        distLegend = col(this);
        dist.addView(distLegend, lp(MATCH, WRAP));
        resultsBox.addView(dist, lpm(MATCH, WRAP, 0, 12, 0, 0));

        LinearLayout tips = col(this);
        tips.setBackground(card());
        tips.setPadding(dp(18), dp(18), dp(18), dp(10));
        TextView tt = text(this, "Recomendaciones", 16, TEXT);
        tt.setTypeface(medium());
        tips.addView(tt);
        tips.addView(text(this, "Para liberar todavía más espacio", 12, 0xFF6B7794), lpm(WRAP, WRAP, 0, 4, 0, 12));
        tipsBox = col(this);
        tips.addView(tipsBox, lp(MATCH, WRAP));
        resultsBox.addView(tips, lpm(MATCH, WRAP, 0, 12, 0, 0));

        LinearLayout cl = col(this);
        cl.setBackground(card());
        cl.setPadding(dp(18), dp(18), dp(18), dp(10));
        TextView ct = text(this, "Limpieza automática", 16, TEXT);
        ct.setTypeface(medium());
        cl.addView(ct);
        cleanBox = col(this);
        cl.addView(cleanBox, lpm(MATCH, WRAP, 0, 10, 0, 0));
        resultsBox.addView(cl, lpm(MATCH, WRAP, 0, 12, 0, 0));

        TextView foot = text(this, "GoCleaner · open source y gratis de por vida · Gothy Software", 11.5f, FAINT);
        foot.setGravity(Gravity.CENTER);
        foot.setOnClickListener(v -> openRepo());
        c.addView(resultsBox, lp(MATCH, WRAP));
        c.addView(foot, lpm(MATCH, WRAP, 0, 26, 0, 0));
        return sv;
    }

    private TextView[] statCard(LinearLayout parent, int icon, int color, String caption, boolean first) {
        LinearLayout k = col(this);
        k.setBackground(card());
        k.setPadding(dp(14), dp(14), dp(14), dp(14));
        LinearLayout hr = row(this);
        FrameLayout ib = new FrameLayout(this);
        ib.setBackground(round(Color.argb(38, Color.red(color), Color.green(color), Color.blue(color)), 9));
        ib.addView(new IconView(this, icon, color), new FrameLayout.LayoutParams(dp(16), dp(16), Gravity.CENTER));
        hr.addView(ib, lp(dp(28), dp(28)));
        TextView cap = label(this, caption);
        hr.addView(cap, lpm(WRAP, WRAP, 9, 0, 0, 0));
        k.addView(hr);
        TextView v = text(this, "—", 22, first && icon == I_BROOM ? TEAL_LIGHT : TEXT);
        v.setTypeface(bold());
        k.addView(v, lpm(WRAP, WRAP, 0, 14, 0, 0));
        TextView s = text(this, "", 11.5f, 0xFF6B7794);
        s.setSingleLine(true);
        s.setEllipsize(TextUtils.TruncateAt.END);
        k.addView(s, lpm(MATCH, WRAP, 0, 6, 0, 0));
        LinearLayout.LayoutParams p = weight(1);
        p.setMargins(first ? 0 : dp(5), 0, first ? dp(5) : 0, 0);
        parent.addView(k, p);
        return new TextView[]{v, s};
    }

    // =====================================================================
    // Páginas de listas
    // =====================================================================
    private LinearLayout pageShell(int idx, String title, String subtitle) {
        LinearLayout p = col(this);
        p.setPadding(0, dp(6), 0, 0);
        LinearLayout hd = col(this);
        hd.setPadding(dp(20), 0, dp(20), dp(12));
        TextView t = text(this, title, 26, Color.WHITE);
        t.setTypeface(bold());
        hd.addView(t);
        TextView s = text(this, subtitle, 13, MUTED);
        s.setLineSpacing(0, 1.2f);
        hd.addView(s, lpm(MATCH, WRAP, 0, 6, 0, 0));
        p.addView(hd, lp(MATCH, WRAP));

        LinearLayout empty = col(this);
        empty.setGravity(Gravity.CENTER);
        empty.setPadding(dp(32), 0, dp(32), dp(60));
        FrameLayout eb = new FrameLayout(this);
        eb.setBackground(round(SURFACE2, 22));
        eb.addView(new IconView(this, I_SEARCH, TEAL_LIGHT), new FrameLayout.LayoutParams(dp(30), dp(30), Gravity.CENTER));
        empty.addView(eb, lp(dp(72), dp(72)));
        TextView e1 = text(this, "Todavía no analizaste nada", 19, TEXT);
        e1.setTypeface(bold());
        empty.addView(e1, lpm(WRAP, WRAP, 0, 18, 0, 0));
        TextView e2 = text(this, "Volvé a Inicio y tocá «Analizar ahora».", 13.5f, MUTED);
        empty.addView(e2, lpm(WRAP, WRAP, 0, 8, 0, 18));
        TextView eg = text(this, "Ir a Inicio", 14.5f, Color.WHITE);
        eg.setTypeface(medium());
        eg.setBackground(ripple(accent(14)));
        eg.setPadding(dp(24), dp(12), dp(24), dp(12));
        eg.setOnClickListener(v -> showPage(0));
        empty.addView(eg);
        p.addView(empty, new LinearLayout.LayoutParams(MATCH, 0, 1f));
        emptyViews[idx] = empty;
        return p;
    }

    private ListView newList(RowAdapter ad) {
        ListView lv = new ListView(this);
        lv.setAdapter(ad);
        lv.setDivider(new ColorDrawable(Color.TRANSPARENT));
        lv.setDividerHeight(dp(8));
        lv.setSelector(new ColorDrawable(Color.TRANSPARENT));
        lv.setPadding(dp(16), 0, dp(16), dp(16));
        lv.setClipToPadding(false);
        lv.setVerticalScrollBarEnabled(false);
        return lv;
    }

    private View buildFolders() {
        LinearLayout p = pageShell(1, "Carpetas", "De mayor a menor. Tocá una carpeta para entrar; mantené apretado para ver opciones.");
        LinearLayout content = col(this);
        LinearLayout bar = row(this);
        bar.setPadding(dp(20), 0, dp(20), dp(12));
        FrameLayout up = new FrameLayout(this);
        up.setBackground(ripple(round(SURFACE2, 12)));
        up.addView(new IconView(this, I_UP, TEXT), new FrameLayout.LayoutParams(dp(18), dp(18), Gravity.CENTER));
        up.setOnClickListener(v -> { if (current != null && current.parent != null) showFolder(current.parent); });
        btnUp = up;
        bar.addView(up, lp(dp(40), dp(40)));
        LinearLayout tt = col(this);
        folderTitle = text(this, "", 15.5f, TEXT);
        folderTitle.setTypeface(medium());
        folderTitle.setSingleLine(true);
        folderTitle.setEllipsize(TextUtils.TruncateAt.START);
        tt.addView(folderTitle);
        folderSub = text(this, "", 12, MUTED);
        tt.addView(folderSub, lpm(WRAP, WRAP, 0, 4, 0, 0));
        bar.addView(tt, lpm(0, WRAP, 12, 0, 0, 0));
        ((LinearLayout.LayoutParams) tt.getLayoutParams()).weight = 1;
        content.addView(bar, lp(MATCH, WRAP));
        folderAdapter = new RowAdapter();
        ListView lv = newList(folderAdapter);
        lv.setOnItemClickListener((a, v, pos, id) -> {
            Row r = folderAdapter.rows.get(pos);
            if (r.item instanceof DirNode) showFolder((DirNode) r.item);
            else if (r.item instanceof FileEntry) showItem(r);
        });
        lv.setOnItemLongClickListener((a, v, pos, id) -> { showItem(folderAdapter.rows.get(pos)); return true; });
        content.addView(lv, new LinearLayout.LayoutParams(MATCH, 0, 1f));
        p.addView(content, new LinearLayout.LayoutParams(MATCH, 0, 1f));
        listViews[1] = content;
        return p;
    }

    private View buildFiles() {
        LinearLayout p = pageShell(2, "Archivos pesados", "Los 500 archivos más grandes. Tocá uno para ver qué es y si conviene borrarlo.");
        filesAdapter = new RowAdapter();
        ListView lv = newList(filesAdapter);
        lv.setOnItemClickListener((a, v, pos, id) -> showItem(filesAdapter.rows.get(pos)));
        p.addView(lv, new LinearLayout.LayoutParams(MATCH, 0, 1f));
        listViews[2] = lv;
        return p;
    }

    private View buildTypes() {
        LinearLayout p = pageShell(3, "Por tipo", "Cuánto ocupa cada tipo de archivo en lo analizado.");
        typesAdapter = new RowAdapter();
        ListView lv = newList(typesAdapter);
        p.addView(lv, new LinearLayout.LayoutParams(MATCH, 0, 1f));
        listViews[3] = lv;
        return p;
    }

    // =====================================================================
    // Permisos y volúmenes
    // =====================================================================
    private boolean hasAccess() {
        if (Build.VERSION.SDK_INT >= 30) return Environment.isExternalStorageManager();
        return checkSelfPermission(Manifest.permission.READ_EXTERNAL_STORAGE) == PackageManager.PERMISSION_GRANTED;
    }

    private void requestAccess() {
        if (Build.VERSION.SDK_INT >= 30) {
            try {
                startActivity(new Intent(Settings.ACTION_MANAGE_APP_ALL_FILES_ACCESS_PERMISSION, Uri.parse("package:" + getPackageName())));
            } catch (Exception e) {
                startActivity(new Intent(Settings.ACTION_MANAGE_ALL_FILES_ACCESS_PERMISSION));
            }
        } else {
            requestPermissions(new String[]{Manifest.permission.READ_EXTERNAL_STORAGE, Manifest.permission.WRITE_EXTERNAL_STORAGE}, 1);
        }
    }

    @Override
    public void onRequestPermissionsResult(int code, String[] perms, int[] res) {
        refreshPermission();
    }

    private void refreshPermission() {
        if (permCard != null) permCard.setVisibility(hasAccess() ? View.GONE : View.VISIBLE);
    }

    private void loadVolumes() {
        vols.clear();
        File primary = Environment.getExternalStorageDirectory();
        addVol(primary, "Almacenamiento interno", true);
        File[] ext = getExternalFilesDirs(null);
        if (ext != null) {
            for (File f : ext) {
                if (f == null) continue;
                String p = f.getAbsolutePath();
                int i = p.indexOf("/Android/data/");
                if (i <= 0) continue;
                File r = new File(p.substring(0, i));
                if (!r.getAbsolutePath().equals(primary.getAbsolutePath())) addVol(r, "Tarjeta SD", false);
            }
        }
        renderVolumes();
    }

    private void addVol(File root, String name, boolean primary) {
        Vol v = new Vol();
        v.root = root; v.name = name; v.primary = primary;
        try {
            StatFs st = new StatFs(root.getAbsolutePath());
            v.total = st.getTotalBytes();
            v.free = st.getAvailableBytes();
        } catch (Exception ignored) { }
        vols.add(v);
    }

    private void renderVolumes() {
        volumesBox.removeAllViews();
        for (final Vol v : vols) {
            LinearLayout cardV = col(this);
            cardV.setPadding(dp(16), dp(14), dp(16), dp(16));
            LinearLayout r = row(this);
            FrameLayout ib = new FrameLayout(this);
            ib.setBackground(round(SURFACE2, 12));
            ib.addView(new IconView(this, v.primary ? I_PHONE : I_SD, TEAL_LIGHT), new FrameLayout.LayoutParams(dp(20), dp(20), Gravity.CENTER));
            r.addView(ib, lp(dp(42), dp(42)));
            LinearLayout t = col(this);
            TextView n = text(this, v.name, 15.5f, TEXT);
            n.setTypeface(medium());
            t.addView(n);
            long used = v.total - v.free;
            t.addView(text(this, Fmt.size(used) + " usados de " + Fmt.size(v.total), 12.5f, MUTED), lpm(WRAP, WRAP, 0, 5, 0, 0));
            r.addView(t, lpm(0, WRAP, 12, 0, 0, 0));
            ((LinearLayout.LayoutParams) t.getLayoutParams()).weight = 1;
            final FrameLayout chk = new FrameLayout(this);
            final IconView ci = new IconView(this, I_CHECK, Color.WHITE);
            chk.addView(ci, new FrameLayout.LayoutParams(dp(14), dp(14), Gravity.CENTER));
            r.addView(chk, lp(dp(24), dp(24)));
            cardV.addView(r, lp(MATCH, WRAP));
            BarView bar = new BarView(this);
            float f = v.total > 0 ? (float) used / v.total : 0;
            bar.set(f, f > 0.9f ? RED : f > 0.75f ? AMBER : TEAL);
            cardV.addView(bar, lpm(MATCH, dp(6), 0, 14, 0, 8));
            cardV.addView(text(this, Fmt.size(v.free) + " libres", 12, MUTED));
            final LinearLayout cv = cardV;
            Runnable paint = () -> {
                GradientDrawable g = card();
                g.setStroke(dp(1.5f), v.checked ? TEAL : BORDER);
                cv.setBackground(ripple(g));
                GradientDrawable dot = new GradientDrawable(GradientDrawable.Orientation.TL_BR, new int[]{TEAL, BLUE});
                dot.setShape(GradientDrawable.OVAL);
                if (!v.checked) { dot.setColors(new int[]{Color.TRANSPARENT, Color.TRANSPARENT}); dot.setStroke(dp(1.5f), 0xFF33415F); }
                chk.setBackground(dot);
                ci.setVisibility(v.checked ? View.VISIBLE : View.INVISIBLE);
            };
            paint.run();
            cardV.setOnClickListener(x -> { if (!running) { v.checked = !v.checked; paint.run(); } });
            volumesBox.addView(cardV, lpm(MATCH, WRAP, 0, 0, 0, 10));
        }
    }

    private void openRepo() {
        try {
            startActivity(new Intent(Intent.ACTION_VIEW, Uri.parse(REPO)));
        } catch (Exception e) {
            Toast.makeText(this, REPO, Toast.LENGTH_LONG).show();
        }
    }

    // =====================================================================
    // Análisis
    // =====================================================================
    private void startScan() {
        if (!hasAccess()) { requestAccess(); return; }
        final List<Vol> sel = new ArrayList<>();
        for (Vol v : vols) if (v.checked) sel.add(v);
        if (sel.isEmpty()) { Toast.makeText(this, "Elegí al menos un almacenamiento", Toast.LENGTH_SHORT).show(); return; }
        final boolean clean = swClean.isChecked();
        setRunning(true);
        final Scanner sc = new Scanner(clean);
        scanner = null;
        phase = clean ? "Limpiando" : "Analizando";
        new Thread(() -> {
            List<CleanResult> cr = new ArrayList<>();
            if (clean) {
                List<File> rs = new ArrayList<>();
                for (Vol v : sel) rs.add(v.root);
                cr.addAll(Cleaner.run(MainActivity.this, rs));
            }
            phase = "Analizando";
            scanner = sc;
            final List<DirNode> nodes = new ArrayList<>();
            for (Vol v : sel) {
                if (sc.cancel) break;
                nodes.add(sc.scan(v.root, v.name));
            }
            if (sc.tmpClean.deleted > 0) cr.add(sc.tmpClean);
            final long[] kinds = summarize(nodes, sel);
            final List<CleanResult> fcr = cr;
            h.post(() -> finished(sc, nodes, fcr, kinds));
        }, "scan").start();
        h.post(tick);
    }

    private final Runnable tick = new Runnable() {
        @Override public void run() {
            if (!running) return;
            Scanner sc = scanner;
            long ms = System.currentTimeMillis() - started;
            if (sc == null) {
                progPhase.setText(phase + "…");
                progPath.setText(Cleaner.status);
                progCount.setText(Fmt.duration(ms));
            } else {
                progPhase.setText(phase + "…  " + Fmt.size(sc.bytes.get()));
                progCount.setText(Fmt.count(sc.files.get()) + " archivos · " + Fmt.duration(ms));
                progPath.setText(sc.current);
            }
            h.postDelayed(this, 150);
        }
    };

    private void cancelScan() {
        Scanner sc = scanner;
        if (sc != null) sc.cancel = true;
        phase = "Cancelando";
    }

    private void setRunning(boolean on) {
        running = on;
        btnScanText.setText(on ? "Cancelar" : "Analizar ahora");
        btnScanIcon.setVisibility(on ? View.GONE : View.VISIBLE);
        btnScan.setBackground(ripple(on ? round(0xFFDC2626, 16) : accent(16)));
        swClean.setEnabled(!on);
        progressCard.setVisibility(on ? View.VISIBLE : View.GONE);
        if (on) {
            started = System.currentTimeMillis();
            resultsBox.setVisibility(View.GONE);
            progPhase.setText("Preparando…");
            progPath.setText("");
            progCount.setText("");
        } else {
            elapsed = System.currentTimeMillis() - started;
        }
    }

    private static DirNode rootOf(DirNode d) {
        while (d.parent != null) d = d.parent;
        return d;
    }

    private long[] summarize(List<DirNode> nodes, List<Vol> sel) {
        long[] sums = new long[Kind.values().length];
        for (int i = 0; i < nodes.size(); i++) {
            DirNode n = nodes.get(i);
            accumulate(n, n, sums);
            Vol v = sel.get(i);
            long other = (v.total - v.free) - n.size;
            if (other > 0) sums[Kind.SISTEMA.ordinal()] += other; // apps instaladas, datos privados y Android
        }
        return sums;
    }

    private void accumulate(DirNode root, DirNode d, long[] sums) {
        String rel = Scanner.rel(root, d.path);
        sums[Classifier.forDir(rel).kind.ordinal()] += d.smallSize;
        for (FileEntry f : d.bigFiles)
            sums[Classifier.forFile(rel.isEmpty() ? f.name.toLowerCase() : rel + "/" + f.name.toLowerCase(), f.name).kind.ordinal()] += f.size;
        for (DirNode c : d.children) accumulate(root, c, sums);
    }

    private void finished(Scanner sc, List<DirNode> nodes, List<CleanResult> cr, long[] kinds) {
        setRunning(false);
        roots = nodes;
        top = sc.topFiles();
        cleanResults = cr;
        long freed = 0, deleted = 0, total = 0;
        for (CleanResult r : cr) { freed += r.bytes; deleted += r.deleted; }
        for (DirNode n : nodes) total += n.size;

        statFreed.setText(Fmt.size(freed));
        statFreedSub.setText(swClean.isChecked() ? Fmt.files(deleted) + (deleted == 1 ? " borrado" : " borrados") : "limpieza desactivada");
        statScanned.setText(Fmt.size(total));
        statScannedSub.setText(nodes.size() == 1 ? nodes.get(0).name : nodes.size() + " almacenamientos");
        statFiles.setText(Fmt.count(sc.files.get()));
        statFilesSub.setText("en " + Fmt.count(sc.dirs.get()) + " carpetas");
        statTime.setText(Fmt.duration(elapsed));

        buildDistribution(kinds);
        buildTips(kinds);
        buildClean();
        buildFilesList();
        buildTypesList(sc);
        if (!nodes.isEmpty()) showFolder(nodes.get(0));
        resultsBox.setVisibility(View.VISIBLE);
        showPage(page);
        homeScroll.post(() -> homeScroll.smoothScrollTo(0, Math.max(0, resultsBox.getTop() - dp(8))));
        if (sc.cancel) Toast.makeText(this, "Análisis cancelado: resultados parciales", Toast.LENGTH_SHORT).show();
    }

    private void buildDistribution(long[] kinds) {
        Kind[] order = {Kind.SISTEMA, Kind.PERSONAL, Kind.REVISAR, Kind.APPS, Kind.BORRABLE, Kind.TEMPORAL, Kind.OTRO};
        long[] vals = new long[order.length];
        int[] cols = new int[order.length];
        long t = 0;
        for (long k : kinds) t += k;
        distLegend.removeAllViews();
        for (int i = 0; i < order.length; i++) {
            long v = kinds[order[i].ordinal()];
            vals[i] = v;
            cols[i] = Classifier.color(order[i]);
            if (v <= 0) continue;
            LinearLayout r = row(this);
            View dot = new View(this);
            GradientDrawable g = new GradientDrawable();
            g.setShape(GradientDrawable.OVAL);
            g.setColor(cols[i]);
            dot.setBackground(g);
            r.addView(dot, lp(dp(10), dp(10)));
            LinearLayout m = col(this);
            String name = order[i] == Kind.SISTEMA ? "Apps y sistema" : Classifier.tag(order[i]);
            String desc = order[i] == Kind.SISTEMA ? "Apps instaladas, sus datos y Android" : Classifier.desc(order[i]);
            TextView nt = text(this, name, 14, TEXT);
            nt.setTypeface(medium());
            m.addView(nt);
            m.addView(text(this, desc, 11.5f, 0xFF6B7794), lpm(WRAP, WRAP, 0, 3, 0, 0));
            r.addView(m, lpm(0, WRAP, 12, 0, 0, 0));
            ((LinearLayout.LayoutParams) m.getLayoutParams()).weight = 1;
            LinearLayout rr = col(this);
            rr.setGravity(Gravity.END);
            TextView st = text(this, Fmt.size(v), 14, TEXT);
            st.setTypeface(medium());
            rr.addView(st, lp(WRAP, WRAP));
            rr.addView(text(this, Fmt.pct(v / (double) Math.max(1, t)), 11.5f, FAINT), lpm(WRAP, WRAP, 0, 3, 0, 0));
            r.addView(rr);
            distLegend.addView(r, lpm(MATCH, WRAP, 0, 0, 0, 14));
        }
        distView.set(vals, cols);
        distTotal.setText(Fmt.size(t) + " usados");
    }

    private void addTip(int icon, int color, String title, String detail, String size, Runnable action) {
        LinearLayout r = row(this);
        r.setGravity(Gravity.TOP);
        r.setBackground(action != null ? ripple(round(0xFF141E36, 14)) : round(0xFF141E36, 14));
        r.setPadding(dp(12), dp(12), dp(12), dp(12));
        FrameLayout ib = new FrameLayout(this);
        ib.setBackground(round(Color.argb(38, Color.red(color), Color.green(color), Color.blue(color)), 10));
        ib.addView(new IconView(this, icon, color), new FrameLayout.LayoutParams(dp(18), dp(18), Gravity.CENTER));
        r.addView(ib, lp(dp(34), dp(34)));
        LinearLayout m = col(this);
        TextView t = text(this, title, 14, TEXT);
        t.setTypeface(medium());
        m.addView(t);
        TextView d = text(this, detail, 12, MUTED);
        d.setLineSpacing(0, 1.25f);
        m.addView(d, lpm(MATCH, WRAP, 0, 4, 0, 0));
        r.addView(m, lpm(0, WRAP, 12, 0, 8, 0));
        ((LinearLayout.LayoutParams) m.getLayoutParams()).weight = 1;
        if (size != null) {
            TextView s = text(this, size, 13.5f, color);
            s.setTypeface(medium());
            r.addView(s);
        }
        if (action != null) r.setOnClickListener(v -> action.run());
        tipsBox.addView(r, lpm(MATCH, WRAP, 0, 0, 0, 8));
    }

    private void buildTips(long[] kinds) {
        tipsBox.removeAllViews();
        long borrable = kinds[Kind.BORRABLE.ordinal()];
        if (borrable > 20L * 1024 * 1024)
            addTip(I_TRASH, Classifier.color(Kind.BORRABLE), "Cachés, APK y archivos basura", "Buscalos con la etiqueta «Borrable» en Carpetas o Archivos pesados.", Fmt.size(borrable), () -> showPage(2));
        long wa = 0, dl = 0, tg = 0;
        for (DirNode root : roots) {
            wa += sizeOf(root, "Android/media/com.whatsapp") + sizeOf(root, "WhatsApp");
            dl += sizeOf(root, "Download");
            tg += sizeOf(root, "Android/media/org.telegram.messenger") + sizeOf(root, "Telegram");
        }
        if (wa > 200L * 1024 * 1024)
            addTip(I_CHAT, AMBER, "Revisá WhatsApp", "Fotos, videos y audios de chats. En WhatsApp: Ajustes › Almacenamiento y datos › Administrar almacenamiento.", Fmt.size(wa), null);
        if (tg > 200L * 1024 * 1024)
            addTip(I_CHAT, AMBER, "Revisá Telegram", "Archivos descargados de chats. Se pueden volver a bajar.", Fmt.size(tg), null);
        if (dl > 200L * 1024 * 1024)
            addTip(I_DOWNLOAD, AMBER, "Revisá tus Descargas", "Suele haber instaladores y archivos que ya no usás.", Fmt.size(dl), () -> {
                for (DirNode root : roots) {
                    DirNode d = find(root, "Download");
                    if (d != null) { showFolder(d); showPage(1); return; }
                }
            });
        addTip(I_BOLT, 0xFF60A5FA, "Borrar la caché de las apps", "Android no deja que una app borre la caché de otras. Hacelo desde Ajustes › Almacenamiento › Apps.", null, () -> {
            try { startActivity(new Intent(Settings.ACTION_INTERNAL_STORAGE_SETTINGS)); } catch (Exception ignored) { }
        });
    }

    private static DirNode find(DirNode root, String rel) {
        DirNode n = root;
        for (String part : rel.split("/")) {
            DirNode next = null;
            for (DirNode c : n.children) if (c.name.equalsIgnoreCase(part)) { next = c; break; }
            if (next == null) return null;
            n = next;
        }
        return n;
    }

    private static long sizeOf(DirNode root, String rel) {
        DirNode d = find(root, rel);
        return d == null ? 0 : d.size;
    }

    private void buildClean() {
        cleanBox.removeAllViews();
        if (cleanResults.isEmpty()) {
            TextView t = text(this, swClean.isChecked() ? "No había nada para limpiar: ya estaba todo limpio." : "La limpieza automática estaba desactivada.", 13, MUTED);
            cleanBox.addView(t, lpm(MATCH, WRAP, 0, 0, 0, 10));
            return;
        }
        for (CleanResult r : cleanResults) {
            LinearLayout row = row(this);
            row.addView(new IconView(this, I_CHECK, TEAL), lp(dp(16), dp(16)));
            LinearLayout m = col(this);
            m.addView(text(this, r.label, 14, TEXT));
            m.addView(text(this, Fmt.files(r.deleted) + (r.skipped > 0 ? " · " + r.skipped + " en uso" : ""), 11.5f, FAINT), lpm(WRAP, WRAP, 0, 3, 0, 0));
            row.addView(m, lpm(0, WRAP, 12, 0, 0, 0));
            ((LinearLayout.LayoutParams) m.getLayoutParams()).weight = 1;
            TextView s = text(this, Fmt.size(r.bytes), 14, TEAL_LIGHT);
            s.setTypeface(medium());
            row.addView(s);
            cleanBox.addView(row, lpm(MATCH, WRAP, 0, 0, 0, 12));
        }
    }

    // =====================================================================
    // Listas
    // =====================================================================
    private Row makeRow(String title, String sub, long size, double total, Verdict v, int icon, Object item) {
        Row r = new Row();
        r.title = title;
        r.sub = sub;
        r.size = Fmt.size(size);
        r.bytes = size;
        r.tag = Classifier.tag(v.kind);
        r.tagColor = Classifier.color(v.kind);
        r.barColor = r.tagColor;
        r.icon = icon;
        r.iconColor = icon == I_FOLDER ? 0xFFFACC15 : icon == I_STACK ? 0xFF94A3B8 : MUTED;
        r.fraction = (float) (size / Math.max(1, total));
        r.item = item;
        return r;
    }

    private void showFolder(DirNode d) {
        current = d;
        DirNode root = rootOf(d);
        String rel = Scanner.rel(root, d.path);
        double total = Math.max(1, d.size);
        List<Row> rows = new ArrayList<>();
        for (DirNode c : d.children) {
            String cr = rel.isEmpty() ? c.name.toLowerCase() : rel + "/" + c.name.toLowerCase();
            Verdict v = Classifier.forDir(cr);
            String sub = c.denied ? "Sin acceso · protegido por Android" : Fmt.files(c.files) + " · " + Fmt.pct(c.size / total);
            rows.add(makeRow(c.name, sub, c.size, total, v, I_FOLDER, c));
        }
        for (FileEntry f : d.bigFiles) {
            String fr = rel.isEmpty() ? f.name.toLowerCase() : rel + "/" + f.name.toLowerCase();
            Verdict v = Classifier.forFile(fr, f.name);
            rows.add(makeRow(f.name, Fmt.date(f.modified) + " · " + Fmt.pct(f.size / total), f.size, total, v, I_FILE, f));
        }
        if (d.smallCount > 0) {
            Verdict v = Classifier.forDir(rel);
            rows.add(makeRow(Fmt.files(d.smallCount) + (d.smallCount == 1 ? " chico" : " chicos"), "Archivos de menos de 1 MB", d.smallSize, total, v, I_STACK, null));
        }
        Collections.sort(rows, (a, b) -> Long.compare(b.bytes, a.bytes));
        folderAdapter.set(rows);
        folderTitle.setText(displayPath(d));
        folderSub.setText(Fmt.size(d.size) + " · " + Fmt.files(d.files));
        btnUp.setAlpha(d.parent == null ? 0.35f : 1f);
    }

    private static String displayPath(DirNode d) {
        DirNode root = rootOf(d);
        return root.name + d.path.substring(root.path.length());
    }

    private void buildFilesList() {
        List<Row> rows = new ArrayList<>();
        double max = top.isEmpty() ? 1 : Math.max(1, top.get(0).size);
        for (FileEntry f : top) {
            DirNode root = rootOf(f.parent);
            String rel = Scanner.rel(root, f.path());
            Verdict v = Classifier.forFile(rel, f.name);
            String folder = f.parent.path.length() > root.path.length() ? f.parent.path.substring(root.path.length()) : "/";
            rows.add(makeRow(f.name, folder, f.size, max, v, I_FILE, f));
        }
        filesAdapter.set(rows);
    }

    private static final int[] TYPE_COLORS = {0xFFF472B6, 0xFFC084FC, 0xFF818CF8, 0xFF60A5FA, 0xFF22D3EE, 0xFF4ADE80, 0xFFFB923C, 0xFFFACC15, 0xFF64748B};

    private void buildTypesList(Scanner sc) {
        List<Row> rows = new ArrayList<>();
        long total = 0, max = 1;
        for (int i = 0; i < FileTypes.NAMES.length; i++) { total += sc.typeSizes.get(i); max = Math.max(max, sc.typeSizes.get(i)); }
        for (int i = 0; i < FileTypes.NAMES.length; i++) {
            long s = sc.typeSizes.get(i);
            if (sc.typeCounts.get(i) == 0) continue;
            Row r = new Row();
            r.title = FileTypes.NAMES[i];
            r.sub = Fmt.files(sc.typeCounts.get(i)) + " · " + FileTypes.EXAMPLES[i];
            r.size = Fmt.size(s);
            r.bytes = s;
            r.tag = Fmt.pct(s / (double) Math.max(1, total));
            r.tagColor = TYPE_COLORS[i];
            r.barColor = TYPE_COLORS[i];
            r.icon = I_PIE;
            r.iconColor = TYPE_COLORS[i];
            r.fraction = s / (float) max;
            rows.add(r);
        }
        Collections.sort(rows, (a, b) -> Long.compare(b.bytes, a.bytes));
        typesAdapter.set(rows);
    }

    // =====================================================================
    // Detalle y borrado
    // =====================================================================
    private void showItem(final Row r) {
        if (r == null || r.item == null) return;
        final boolean isDir = r.item instanceof DirNode;
        final String path = isDir ? ((DirNode) r.item).path : ((FileEntry) r.item).path();
        DirNode root = rootOf(isDir ? (DirNode) r.item : ((FileEntry) r.item).parent);
        String rel = Scanner.rel(root, path);
        final Verdict v = isDir ? Classifier.forDir(rel) : Classifier.forFile(rel, ((FileEntry) r.item).name);
        boolean isRoot = isDir && ((DirNode) r.item).parent == null;

        AlertDialog.Builder b = new AlertDialog.Builder(this, android.R.style.Theme_Material_Dialog_Alert);
        b.setTitle(r.title);
        b.setMessage(r.size + "  ·  " + Classifier.tag(v.kind) + "\n\n" + v.advice + "\n\n" + displayPath(isDir ? (DirNode) r.item : ((FileEntry) r.item).parent) + (isDir ? "" : "/" + r.title));
        if (v.kind != Kind.SISTEMA && !isRoot) b.setPositiveButton("Borrar", (d, w) -> confirmDelete(r, path, v));
        if (isDir) b.setNeutralButton("Abrir", (d, w) -> { showFolder((DirNode) r.item); showPage(1); });
        b.setNegativeButton("Cerrar", null);
        b.show();
    }

    private void confirmDelete(final Row r, final String path, Verdict v) {
        String warn = v.kind == Kind.PERSONAL ? "\n\nSon archivos personales: asegurate de tener copia si los querés conservar."
                : v.kind == Kind.APPS ? "\n\nPertenece a una app: borrarlo puede hacer que esa app pierda datos." : "";
        new AlertDialog.Builder(this, android.R.style.Theme_Material_Dialog_Alert)
                .setTitle("¿Borrar definitivamente?")
                .setMessage("Se van a eliminar " + r.size + ". Esta acción no se puede deshacer." + warn)
                .setPositiveButton("Borrar", (d, w) -> {
                    final File f = new File(path);
                    new Thread(() -> {
                        final boolean ok = Scanner.deleteRecursive(f);
                        h.post(() -> {
                            if (r.item instanceof DirNode) Scanner.removeDir((DirNode) r.item);
                            else Scanner.removeFile((FileEntry) r.item);
                            if (r.item instanceof FileEntry) top.remove(r.item);
                            else {
                                List<FileEntry> keep = new ArrayList<>();
                                for (FileEntry fe : top) if (!fe.path().startsWith(path + "/")) keep.add(fe);
                                top = keep;
                            }
                            buildFilesList();
                            if (current != null) showFolder(current);
                            Toast.makeText(this, ok ? "Borrado: " + r.size : "No se pudo borrar todo (puede estar protegido)", Toast.LENGTH_SHORT).show();
                        });
                    }).start();
                })
                .setNegativeButton("Cancelar", null)
                .show();
    }

    // =====================================================================
    // Adaptador de filas
    // =====================================================================
    private final class RowAdapter extends BaseAdapter {
        List<Row> rows = new ArrayList<>();

        void set(List<Row> r) { rows = r; notifyDataSetChanged(); }

        @Override public int getCount() { return rows.size(); }
        @Override public Object getItem(int i) { return rows.get(i); }
        @Override public long getItemId(int i) { return i; }

        @Override
        public View getView(int pos, View convert, ViewGroup parent) {
            Holder hd;
            if (convert == null) {
                LinearLayout r = row(MainActivity.this);
                r.setBackground(ripple(round(SURFACE, 16)));
                r.setPadding(dp(12), dp(12), dp(14), dp(12));
                hd = new Holder();
                FrameLayout ib = new FrameLayout(MainActivity.this);
                ib.setBackground(round(SURFACE2, 12));
                hd.icon = new IconView(MainActivity.this, I_FILE, MUTED);
                ib.addView(hd.icon, new FrameLayout.LayoutParams(dp(20), dp(20), Gravity.CENTER));
                r.addView(ib, lp(dp(42), dp(42)));
                LinearLayout m = col(MainActivity.this);
                hd.title = text(MainActivity.this, "", 14.5f, TEXT);
                hd.title.setTypeface(medium());
                hd.title.setSingleLine(true);
                hd.title.setEllipsize(TextUtils.TruncateAt.MIDDLE);
                m.addView(hd.title);
                hd.sub = text(MainActivity.this, "", 11.5f, MUTED);
                hd.sub.setSingleLine(true);
                hd.sub.setEllipsize(TextUtils.TruncateAt.START);
                m.addView(hd.sub, lpm(MATCH, WRAP, 0, 4, 0, 0));
                hd.bar = new BarView(MainActivity.this);
                m.addView(hd.bar, lpm(MATCH, dp(4), 0, 9, 0, 0));
                r.addView(m, lpm(0, WRAP, 12, 0, 10, 0));
                ((LinearLayout.LayoutParams) m.getLayoutParams()).weight = 1;
                LinearLayout rr = col(MainActivity.this);
                rr.setGravity(Gravity.END);
                rr.setMinimumWidth(dp(96));
                hd.size = text(MainActivity.this, "", 14, TEXT);
                hd.size.setTypeface(bold());
                rr.addView(hd.size, lp(WRAP, WRAP));
                hd.tag = pill(MainActivity.this, "", TEXT, 10.5f);
                rr.addView(hd.tag, lpm(WRAP, WRAP, 0, 7, 0, 0));
                r.addView(rr);
                r.setTag(hd);
                convert = r;
            } else {
                hd = (Holder) convert.getTag();
            }
            Row r = rows.get(pos);
            hd.icon.set(r.icon, r.iconColor);
            hd.title.setText(r.title);
            hd.sub.setText(r.sub);
            hd.size.setText(r.size);
            hd.tag.setText(r.tag);
            hd.tag.setTextColor(r.tagColor);
            hd.tag.setBackground(round(Color.argb(40, Color.red(r.tagColor), Color.green(r.tagColor), Color.blue(r.tagColor)), 10));
            hd.bar.set(Math.max(r.fraction, 0.004f), r.barColor);
            return convert;
        }
    }

    private static final class Holder {
        IconView icon;
        TextView title, sub, size, tag;
        BarView bar;
    }
}
