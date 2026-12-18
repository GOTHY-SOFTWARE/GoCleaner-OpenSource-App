package com.gothysoftware.gocleaner;

import android.Manifest;
import android.app.Activity;
import android.app.Dialog;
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
import android.text.TextUtils;
import android.view.Gravity;
import android.view.View;
import android.view.ViewGroup;
import android.view.Window;
import android.widget.FrameLayout;
import android.widget.LinearLayout;
import android.widget.ProgressBar;
import android.widget.ScrollView;
import android.widget.Switch;
import android.widget.TextView;
import android.widget.Toast;

import java.io.File;
import java.util.ArrayList;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Map;

import static com.gothysoftware.gocleaner.Ui.*;

/**
 * GoCleaner para Android: una visita guiada en una sola pantalla.
 * Bienvenida → Analizando → Limpieza automática → Restos de apps → Basura → Revisar → Lo más grande → Ajustes → Final.
 */
public class MainActivity extends Activity {
    static final String REPO = "https://github.com/GOTHY-SOFTWARE/gocleaner-opensource";
    private static final int MATCH = ViewGroup.LayoutParams.MATCH_PARENT, WRAP = ViewGroup.LayoutParams.WRAP_CONTENT;

    enum StepKind { AUTO, LEFTOVERS, BORRABLE, REVIEW, LARGE, ACTIONS, DONE }

    static final class Step {
        StepKind kind;
        String title, subtitle;
        List<CleanGroup> groups = new ArrayList<>();
        Step(StepKind k, String t, String s) { kind = k; title = t; subtitle = s; }
    }

    static final class Vol {
        File root; String name; boolean primary, checked = true; long total, free;
    }

    private final Handler h = new Handler(Looper.getMainLooper());
    private final List<Vol> vols = new ArrayList<>();
    private final Map<String, Long> freeBefore = new LinkedHashMap<>();
    private List<Step> steps = new ArrayList<>();
    private List<CleanResult> autoResults = new ArrayList<>();
    private int current = -1;            // -1 bienvenida, -2 analizando
    private volatile Scanner scanner;
    private volatile String phase = "";
    private boolean deleting;
    private long freedTotal, started;

    // vistas
    private ScrollView scroll;
    private LinearLayout body, dots;
    private TextView stepPill, titleView, subtitleView, nextText, skipBtn;
    private View stepHeader, backBtn;
    private FrameLayout nextBtn;
    private IconView nextIcon;
    private TextView progPhase, progSize, progFiles, progPath;

    @Override
    protected void onCreate(Bundle b) {
        super.onCreate(b);
        Ui.density = getResources().getDisplayMetrics().density;
        Prefs.load(this);
        loadVolumes();
        buildUi();
        showWelcome();
    }

    @Override
    protected void onResume() {
        super.onResume();
        if (current == -1) showWelcome();
    }

    @Override
    public void onBackPressed() {
        if (current > 0 && current < steps.size() && steps.get(current).kind != StepKind.DONE) { showStep(current - 1); return; }
        super.onBackPressed();
    }

    // =====================================================================
    // Estructura fija: barra superior, contenido y pie con botones
    // =====================================================================
    private void buildUi() {
        Ui.applyTheme(Prefs.isDark(this));
        Window w = getWindow();
        w.setStatusBarColor(BG);
        w.setNavigationBarColor(BG);
        int flags = 0;
        if (!Ui.dark) {
            flags |= View.SYSTEM_UI_FLAG_LIGHT_STATUS_BAR;
            flags |= View.SYSTEM_UI_FLAG_LIGHT_NAVIGATION_BAR;
        }
        w.getDecorView().setSystemUiVisibility(flags);

        LinearLayout root = col(this);
        root.setBackgroundColor(BG);

        // ---- barra superior ----
        LinearLayout top = row(this);
        top.setPadding(dp(18), dp(14), dp(14), dp(6));
        top.addView(new LogoView(this), lp(dp(40), dp(40)));
        TextView name = text(this, "GoCleaner", 21, TEXT);
        name.setTypeface(bold());
        top.addView(name, lpm(0, WRAP, 12, 0, 0, 0));
        ((LinearLayout.LayoutParams) name.getLayoutParams()).weight = 1;
        LinearLayout os = row(this);
        os.setBackground(ripple(round(SURFACE2, 22)));
        os.setPadding(dp(12), dp(9), dp(14), dp(9));
        os.addView(new IconView(this, I_HEART, 0xFFF472B6), lp(dp(16), dp(16)));
        TextView ost = text(this, "Open source", 13, TEXT);
        ost.setTypeface(medium());
        os.addView(ost, lpm(WRAP, WRAP, 7, 0, 0, 0));
        os.setOnClickListener(v -> confirmGitHub());
        top.addView(os);
        FrameLayout gear = roundButton(I_GEAR);
        gear.setOnClickListener(v -> openSettings());
        top.addView(gear, lpm(dp(42), dp(42), 8, 0, 0, 0));
        root.addView(top, lp(MATCH, WRAP));

        // ---- contenido ----
        scroll = new ScrollView(this);
        scroll.setFillViewport(true);
        LinearLayout page = col(this);
        page.setPadding(dp(20), dp(10), dp(20), dp(24));
        scroll.addView(page);

        LinearLayout header = row(this);
        stepPill = text(this, "", 13, TEAL_LIGHT);
        stepPill.setTypeface(medium());
        stepPill.setBackground(round(SURFACE2, 14));
        stepPill.setPadding(dp(12), dp(6), dp(12), dp(6));
        header.addView(stepPill);
        dots = row(this);
        header.addView(dots, lpm(WRAP, WRAP, 12, 0, 0, 0));
        stepHeader = header;
        page.addView(header, lpm(WRAP, WRAP, 0, 0, 0, 14));

        titleView = text(this, "", 30, TEXT);
        titleView.setTypeface(bold());
        titleView.setLineSpacing(0, 1.08f);
        page.addView(titleView);
        subtitleView = text(this, "", 16, MUTED);
        subtitleView.setLineSpacing(0, 1.3f);
        page.addView(subtitleView, lpm(MATCH, WRAP, 0, 10, 0, 22));
        body = col(this);
        page.addView(body, lp(MATCH, WRAP));
        root.addView(scroll, new LinearLayout.LayoutParams(MATCH, 0, 1f));

        // ---- pie ----
        LinearLayout foot = row(this);
        foot.setPadding(dp(16), dp(12), dp(16), dp(16));
        FrameLayout back = roundButton(I_LEFT);
        back.setOnClickListener(v -> onBackPressed());
        backBtn = back;
        foot.addView(back, lp(dp(56), dp(56)));
        View spacer = new View(this);
        foot.addView(spacer, new LinearLayout.LayoutParams(0, 1, 1f));
        skipBtn = text(this, "Saltar", 15, TEXT);
        skipBtn.setTypeface(medium());
        skipBtn.setGravity(Gravity.CENTER);
        skipBtn.setBackground(ripple(round(SURFACE2, 28)));
        skipBtn.setPadding(dp(20), 0, dp(20), 0);
        skipBtn.setOnClickListener(v -> onSkip());
        foot.addView(skipBtn, lpm(WRAP, dp(56), 0, 0, 10, 0));
        nextBtn = new FrameLayout(this);
        nextBtn.setBackground(ripple(accent(28)));
        nextBtn.setElevation(dp(6));
        LinearLayout nb = row(this);
        nb.setGravity(Gravity.CENTER);
        nb.setPadding(dp(24), 0, dp(22), 0);
        nextText = text(this, "Empezar", 16.5f, Color.WHITE);
        nextText.setTypeface(bold());
        nextText.setSingleLine(true);
        nb.addView(nextText);
        nextIcon = new IconView(this, I_RIGHT, Color.WHITE);
        nb.addView(nextIcon, lpm(dp(18), dp(18), 10, 0, 0, 0));
        nextBtn.addView(nb, new FrameLayout.LayoutParams(WRAP, MATCH, Gravity.CENTER));
        nextBtn.setOnClickListener(v -> onNext());
        foot.addView(nextBtn, lp(WRAP, dp(56)));
        root.addView(foot, lp(MATCH, WRAP));

        setContentView(root);
    }

    private FrameLayout roundButton(int icon) {
        FrameLayout f = new FrameLayout(this);
        GradientDrawable g = new GradientDrawable();
        g.setShape(GradientDrawable.OVAL);
        g.setColor(SURFACE2);
        f.setBackground(ripple(g));
        f.addView(new IconView(this, icon, TEXT), new FrameLayout.LayoutParams(dp(20), dp(20), Gravity.CENTER));
        return f;
    }

    private void setHeader(String title, String subtitle, boolean showSteps) {
        titleView.setText(title);
        subtitleView.setText(subtitle);
        stepHeader.setVisibility(showSteps ? View.VISIBLE : View.GONE);
        body.removeAllViews();
    }

    private void setNext(String text, boolean arrow, boolean visible) {
        nextText.setText(text);
        nextIcon.setVisibility(arrow ? View.VISIBLE : View.GONE);
        nextBtn.setVisibility(visible ? View.VISIBLE : View.GONE);
    }

    private void setSkip(String text) {
        skipBtn.setText(text == null ? "" : text);
        skipBtn.setVisibility(text == null ? View.GONE : View.VISIBLE);
    }

    private void buildDots(int cur, int count) {
        dots.removeAllViews();
        for (int k = 0; k < count; k++) {
            View d = new View(this);
            d.setBackground(k == cur ? accent(5) : round(k < cur ? TEAL_LIGHT : BORDER, 5));
            if (k < cur) d.setAlpha(0.6f);
            dots.addView(d, lpm(k == cur ? dp(26) : dp(10), dp(10), 0, 0, 6, 0));
        }
    }

    // =====================================================================
    // Bienvenida
    // =====================================================================
    private void showWelcome() {
        current = -1;
        setHeader("¡Hola! Vamos a hacer lugar en tu celular", "Te guiamos paso a paso. Elegí qué revisar y tocá «Empezar». Funciona sin internet.", false);
        backBtn.setVisibility(View.INVISIBLE);
        setSkip(null);
        setNext("Empezar", true, true);

        if (!hasAccess()) {
            LinearLayout perm = col(this);
            perm.setBackground(round(Ui.dark ? 0xFF2A2108 : 0xFFFFF6DA, 26));
            perm.setPadding(dp(20), dp(18), dp(20), dp(20));
            TextView pt = text(this, "Primero, un permiso", 18, Ui.dark ? 0xFFFCD34D : 0xFF92400E);
            pt.setTypeface(bold());
            perm.addView(pt);
            TextView pd = text(this, "Para ver tus archivos, GoCleaner necesita «Acceso a todos los archivos». Todo se procesa en tu celular: nada se sube a internet.", 14.5f, Ui.dark ? 0xFFD9CCA6 : 0xFF78501A);
            pd.setLineSpacing(0, 1.3f);
            perm.addView(pd, lpm(MATCH, WRAP, 0, 8, 0, 14));
            TextView pb = pillButton("Dar acceso", 0xFFF59E0B, 0xFF1A1204);
            pb.setOnClickListener(v -> requestAccess());
            perm.addView(pb, lp(WRAP, dp(48)));
            body.addView(perm, lpm(MATCH, WRAP, 0, 0, 0, 18));
        }

        for (Vol v : vols) body.addView(volumeCard(v), lpm(MATCH, WRAP, 0, 0, 0, 12));

        LinearLayout opts = col(this);
        opts.setBackground(card());
        opts.setPadding(dp(20), dp(6), dp(16), dp(6));
        opts.addView(switchRow("Borrar temporales sin preguntar", "Miniaturas que se regeneran solas y temporales viejos.", Prefs.autoTemp,
                v -> { Prefs.autoTemp = v; Prefs.save(this); }));
        View div = new View(this);
        div.setBackgroundColor(BORDER);
        opts.addView(div, lp(MATCH, dp(1)));
        opts.addView(switchRow("Borrar restos de apps desinstaladas sin preguntar", "Si lo dejás apagado, te los mostramos para que decidas.", Prefs.autoLeftovers,
                v -> { Prefs.autoLeftovers = v; Prefs.save(this); }));
        body.addView(opts, lpm(MATCH, WRAP, 0, 6, 0, 0));
        scroll.scrollTo(0, 0);
    }

    interface BoolCallback { void set(boolean v); }

    private View switchRow(String title, String desc, boolean value, BoolCallback cb) {
        LinearLayout r = row(this);
        r.setPadding(0, dp(14), 0, dp(14));
        LinearLayout t = col(this);
        TextView a = text(this, title, 16, TEXT);
        a.setTypeface(medium());
        t.addView(a);
        TextView d = text(this, desc, 13, MUTED);
        d.setLineSpacing(0, 1.2f);
        t.addView(d, lpm(MATCH, WRAP, 0, 4, 0, 0));
        r.addView(t, weight(1));
        Switch sw = new Switch(this);
        sw.setChecked(value);
        sw.setThumbTintList(new ColorStateList(new int[][]{{android.R.attr.state_checked}, {}}, new int[]{Color.WHITE, Color.WHITE}));
        sw.setTrackTintList(new ColorStateList(new int[][]{{android.R.attr.state_checked}, {}}, new int[]{TEAL, Ui.dark ? 0xFF3A4568 : 0xFFC9D2E3}));
        sw.setOnCheckedChangeListener((x, v) -> cb.set(v));
        r.addView(sw, lpm(WRAP, WRAP, 12, 0, 0, 0));
        return r;
    }

    private TextView pillButton(String label, int bg, int fg) {
        TextView t = text(this, label, 15.5f, fg);
        t.setTypeface(medium());
        t.setGravity(Gravity.CENTER);
        t.setBackground(ripple(round(bg, 24)));
        t.setPadding(dp(22), 0, dp(22), 0);
        return t;
    }

    private View volumeCard(final Vol v) {
        LinearLayout c = col(this);
        c.setPadding(dp(18), dp(16), dp(18), dp(18));
        LinearLayout r = row(this);
        FrameLayout ib = new FrameLayout(this);
        GradientDrawable ov = new GradientDrawable();
        ov.setShape(GradientDrawable.OVAL);
        ov.setColor(SURFACE2);
        ib.setBackground(ov);
        ib.addView(new IconView(this, v.primary ? I_PHONE : I_SD, TEAL_LIGHT), new FrameLayout.LayoutParams(dp(22), dp(22), Gravity.CENTER));
        r.addView(ib, lp(dp(50), dp(50)));
        LinearLayout t = col(this);
        TextView n = text(this, v.name, 18, TEXT);
        n.setTypeface(bold());
        t.addView(n);
        long used = v.total - v.free;
        t.addView(text(this, Fmt.size(used) + " usados de " + Fmt.size(v.total), 13.5f, MUTED), lpm(WRAP, WRAP, 0, 4, 0, 0));
        r.addView(t, lpm(0, WRAP, 14, 0, 0, 0));
        ((LinearLayout.LayoutParams) t.getLayoutParams()).weight = 1;
        final CheckView ck = new CheckView(this);
        ck.set(v.checked ? 1 : 0);
        r.addView(ck, lp(dp(30), dp(30)));
        c.addView(r, lp(MATCH, WRAP));
        BarView bar = new BarView(this);
        float f = v.total > 0 ? (float) used / v.total : 0;
        bar.set(f, f > 0.9f ? RED : f > 0.75f ? AMBER : TEAL);
        c.addView(bar, lpm(MATCH, dp(9), 0, 16, 0, 8));
        c.addView(text(this, Fmt.size(v.free) + " libres", 13, MUTED));
        Runnable paint = () -> {
            GradientDrawable g = round(SURFACE, 28);
            g.setStroke(dp(2), v.checked ? TEAL : BORDER);
            c.setBackground(ripple(g));
            ck.set(v.checked ? 1 : 0);
        };
        paint.run();
        c.setOnClickListener(x -> { v.checked = !v.checked; paint.run(); });
        return c;
    }

    // =====================================================================
    // Permisos y almacenamientos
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
        if (current == -1) showWelcome();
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

    private static long freeOf(File root) {
        try { return new StatFs(root.getAbsolutePath()).getAvailableBytes(); } catch (Exception e) { return 0; }
    }

    // =====================================================================
    // Análisis
    // =====================================================================
    private void startAnalysis() {
        if (!hasAccess()) { requestAccess(); return; }
        final List<Vol> sel = new ArrayList<>();
        for (Vol v : vols) if (v.checked) sel.add(v);
        if (sel.isEmpty()) { bubbleDialog("Elegí al menos uno", "Marcá el almacenamiento que querés revisar.", "Entendido", null, null); return; }
        freeBefore.clear();
        for (Vol v : sel) freeBefore.put(v.name, freeOf(v.root));
        freedTotal = 0;
        current = -2;
        setHeader("Analizando…", "Tarda unos segundos. Mientras tanto, ya borramos lo que siempre se puede borrar.", false);
        backBtn.setVisibility(View.INVISIBLE);
        setNext("", false, false);
        setSkip("Cancelar");
        body.addView(progressCard(), lp(MATCH, WRAP));
        started = System.currentTimeMillis();
        scanner = null;
        phase = "Preparando";
        final boolean autoTemp = Prefs.autoTemp, autoLeft = Prefs.autoLeftovers;
        new Thread(() -> {
            List<CleanResult> auto = new ArrayList<>();
            if (autoTemp) {
                phase = "Borrando temporales";
                List<File> rs = new ArrayList<>();
                for (Vol v : sel) rs.add(v.root);
                auto.addAll(Cleaner.run(MainActivity.this, rs));
            }
            phase = "Revisando tus archivos";
            Scanner sc = new Scanner(autoTemp);
            scanner = sc;
            List<DirNode> nodes = new ArrayList<>();
            for (Vol v : sel) { if (sc.cancel) break; nodes.add(sc.scan(v.root, v.name)); }
            if (sc.tmpClean.deleted > 0) auto.add(sc.tmpClean);
            phase = "Buscando restos de apps";
            PlanBuilder.Result plan = new PlanBuilder(getPackageManager()).build(nodes);
            if (autoLeft && !plan.leftovers.isEmpty()) {
                CleanResult r = new CleanResult("Restos de apps desinstaladas");
                for (CleanGroup g : plan.leftovers) {
                    List<CleanItem> done = new ArrayList<>();
                    for (CleanItem it : g.items) {
                        if (!it.checked) continue; // las que tienen fotos o videos se dejan para revisar
                        if (Scanner.deleteRecursive(new File(it.path))) { r.bytes += it.size; r.deleted++; done.add(it); }
                        else r.skipped++;
                    }
                    g.items.removeAll(done);
                }
                auto.add(r);
            }
            final boolean cancelled = sc.cancel;
            h.post(() -> analysisDone(cancelled, auto, plan));
        }, "analisis").start();
        h.post(tick);
    }

    private View progressCard() {
        LinearLayout c = col(this);
        c.setBackground(card());
        c.setPadding(dp(22), dp(22), dp(22), dp(22));
        progPhase = text(this, "Preparando…", 13.5f, TEAL_LIGHT);
        progPhase.setTypeface(medium());
        progPhase.setBackground(round(SURFACE2, 14));
        progPhase.setPadding(dp(12), dp(6), dp(12), dp(6));
        c.addView(progPhase, lp(WRAP, WRAP));
        ProgressBar bar = new ProgressBar(this, null, android.R.attr.progressBarStyleHorizontal);
        bar.setIndeterminate(true);
        bar.setIndeterminateTintList(ColorStateList.valueOf(TEAL));
        c.addView(bar, lpm(MATCH, WRAP, 0, 16, 0, 12));
        LinearLayout nums = row(this);
        LinearLayout a = col(this);
        progSize = text(this, "0 B", 28, TEXT);
        progSize.setTypeface(bold());
        a.addView(progSize);
        a.addView(text(this, "revisados", 13, MUTED));
        nums.addView(a, weight(1));
        LinearLayout bb = col(this);
        progFiles = text(this, "0", 28, TEXT);
        progFiles.setTypeface(bold());
        bb.addView(progFiles);
        bb.addView(text(this, "archivos", 13, MUTED));
        nums.addView(bb, weight(1));
        c.addView(nums, lp(MATCH, WRAP));
        progPath = text(this, "", 12, FAINT);
        progPath.setSingleLine(true);
        progPath.setEllipsize(TextUtils.TruncateAt.START);
        c.addView(progPath, lpm(MATCH, WRAP, 0, 14, 0, 0));
        return c;
    }

    private final Runnable tick = new Runnable() {
        @Override public void run() {
            if (current != -2 || progPhase == null) return;
            progPhase.setText(phase + "…");
            Scanner sc = scanner;
            if (sc != null) {
                progSize.setText(Fmt.size(sc.bytes.get()));
                progFiles.setText(Fmt.count(sc.files.get()));
                progPath.setText(sc.current);
            } else progPath.setText(Cleaner.status);
            h.postDelayed(this, 150);
        }
    };

    private void analysisDone(boolean cancelled, List<CleanResult> auto, PlanBuilder.Result plan) {
        if (cancelled) { showWelcome(); toast("Análisis cancelado"); return; }
        autoResults = auto;
        for (CleanResult r : auto) freedTotal += r.bytes;
        steps = new ArrayList<>();
        steps.add(new Step(StepKind.AUTO, "", ""));
        if (!nonEmpty(plan.leftovers).isEmpty()) {
            Step s = new Step(StepKind.LEFTOVERS, "Restos de apps que ya no tenés", "Apps que desinstalaste dejaron carpetas. Ya está marcado lo seguro: tocá «Borrar» y listo.");
            s.groups = nonEmpty(plan.leftovers);
            steps.add(s);
        }
        if (!plan.borrable.isEmpty()) {
            Step s = new Step(StepKind.BORRABLE, "Basura que podés borrar tranquilo", "Instaladores viejos, cachés y archivos temporales. Si una app los necesita, los vuelve a crear.");
            s.groups = plan.borrable;
            steps.add(s);
        }
        if (!plan.review.isEmpty()) {
            Step s = new Step(StepKind.REVIEW, "Revisá esto antes de borrarlo", "WhatsApp, descargas y más. Puede que te sirva o no: marcá solo lo que ya no necesites.");
            s.groups = plan.review;
            steps.add(s);
        }
        if (!plan.large.isEmpty()) {
            Step s = new Step(StepKind.LARGE, "Lo que más lugar ocupa", "Tus archivos más pesados. No marcamos nada: elegí vos.");
            s.groups = plan.large;
            steps.add(s);
        }
        steps.add(new Step(StepKind.ACTIONS, "Últimos ajustes", "Dos atajos a Ajustes de Android para liberar todavía más."));
        steps.add(new Step(StepKind.DONE, "¡Terminamos!", "Tu celular tiene más lugar libre. Podés volver a pasar GoCleaner cuando quieras: es gratis y lo va a seguir siendo."));
        showStep(0);
    }

    private static List<CleanGroup> nonEmpty(List<CleanGroup> l) {
        List<CleanGroup> out = new ArrayList<>();
        for (CleanGroup g : l) if (!g.items.isEmpty()) out.add(g);
        return out;
    }

    // =====================================================================
    // Pasos
    // =====================================================================
    private void showStep(int i) {
        current = i;
        Step st = steps.get(i);
        int counted = steps.size() - 1;
        boolean done = st.kind == StepKind.DONE;
        setHeader(st.title, st.subtitle, !done);
        stepPill.setText("Paso " + (i + 1) + " de " + counted);
        buildDots(i, counted);
        backBtn.setVisibility(i > 0 && !done ? View.VISIBLE : View.INVISIBLE);
        setSkip(null);
        switch (st.kind) {
            case AUTO: renderAuto(); break;
            case ACTIONS: renderActions(); break;
            case DONE: renderDone(); break;
            default: renderGroups(st); break;
        }
        scroll.scrollTo(0, 0);
    }

    private void renderAuto() {
        long freed = 0;
        int files = 0;
        for (CleanResult r : autoResults) { freed += r.bytes; files += r.deleted; }
        titleView.setText(freed > 0 ? "¡Primer paso listo!" : "Todo estaba limpio");
        subtitleView.setText(freed > 0 ? "Ya borramos solo lo que siempre se puede borrar. Acá no tenés que hacer nada."
                : Prefs.autoTemp ? "No había temporales para borrar. Sigamos." : "La limpieza automática está apagada (la podés prender en Configuración).");
        LinearLayout hero = row(this);
        hero.setBackground(accent(30));
        hero.setPadding(dp(22), dp(22), dp(22), dp(22));
        FrameLayout ck = new FrameLayout(this);
        GradientDrawable ov = new GradientDrawable();
        ov.setShape(GradientDrawable.OVAL);
        ov.setColor(0x33FFFFFF);
        ck.setBackground(ov);
        ck.addView(new IconView(this, I_CHECK, Color.WHITE), new FrameLayout.LayoutParams(dp(24), dp(24), Gravity.CENTER));
        hero.addView(ck, lp(dp(56), dp(56)));
        LinearLayout t = col(this);
        TextView big = text(this, Fmt.size(freed), 34, Color.WHITE);
        big.setTypeface(bold());
        t.addView(big);
        t.addView(text(this, "liberados · " + Fmt.files(files), 14, 0xE6FFFFFF), lpm(WRAP, WRAP, 0, 4, 0, 0));
        hero.addView(t, lpm(0, WRAP, 16, 0, 0, 0));
        ((LinearLayout.LayoutParams) t.getLayoutParams()).weight = 1;
        body.addView(hero, lpm(MATCH, WRAP, 0, 0, 0, 14));
        if (!autoResults.isEmpty()) {
            LinearLayout list = col(this);
            list.setBackground(card());
            list.setPadding(dp(20), dp(8), dp(20), dp(8));
            for (CleanResult r : autoResults) {
                LinearLayout rr = row(this);
                rr.setPadding(0, dp(12), 0, dp(12));
                rr.addView(new IconView(this, I_CHECK, TEAL_LIGHT), lp(dp(18), dp(18)));
                LinearLayout m = col(this);
                TextView a = text(this, r.label, 15.5f, TEXT);
                a.setTypeface(medium());
                m.addView(a);
                m.addView(text(this, Fmt.files(r.deleted) + (r.deleted == 1 ? " borrado" : " borrados"), 12.5f, MUTED), lpm(WRAP, WRAP, 0, 3, 0, 0));
                rr.addView(m, lpm(0, WRAP, 12, 0, 8, 0));
                ((LinearLayout.LayoutParams) m.getLayoutParams()).weight = 1;
                TextView s = text(this, Fmt.size(r.bytes), 15.5f, TEXT);
                s.setTypeface(bold());
                rr.addView(s);
                list.addView(rr);
            }
            body.addView(list, lp(MATCH, WRAP));
        }
        setNext("Siguiente", true, true);
    }

    private void renderGroups(Step st) {
        body.removeAllViews();
        long size = 0;
        int count = 0;
        for (CleanGroup g : st.groups) { size += g.selectedSize(); count += g.selectedCount(); }

        LinearLayout sum = row(this);
        LinearLayout st1 = col(this);
        TextView a = text(this, count == 0 ? "No marcaste nada" : "Vas a liberar " + Fmt.size(size), 18, TEXT);
        a.setTypeface(bold());
        st1.addView(a);
        TextView b = text(this, count == 0 ? "Tocá «Siguiente» o marcá lo que quieras borrar." : "Se borra definitivamente (Android no tiene papelera para esto).", 12.5f, MUTED);
        b.setLineSpacing(0, 1.2f);
        st1.addView(b, lpm(MATCH, WRAP, 0, 3, 0, 0));
        sum.addView(st1, weight(1));
        TextView all = pillButton(count == 0 ? "Marcar todo" : "Desmarcar", SURFACE2, TEXT);
        final boolean target = count == 0;
        all.setOnClickListener(v -> { for (CleanGroup g : st.groups) g.setAll(target); renderGroups(st); });
        sum.addView(all, lpm(WRAP, dp(42), 10, 0, 0, 0));
        body.addView(sum, lpm(MATCH, WRAP, 0, 0, 0, 14));

        for (CleanGroup g : st.groups) body.addView(groupCard(st, g), lpm(MATCH, WRAP, 0, 0, 0, 12));

        if (count > 0) {
            setNext("Borrar · " + Fmt.size(size), false, true);
            setSkip("Saltar");
        } else {
            setNext("Siguiente", true, true);
            setSkip(null);
        }
    }

    private View groupCard(final Step st, final CleanGroup g) {
        LinearLayout c = col(this);
        c.setBackground(card());
        c.setPadding(dp(16), dp(16), dp(14), dp(16));
        LinearLayout hr = row(this);
        CheckView ck = new CheckView(this);
        ck.set(g.state());
        ck.setOnClickListener(v -> { g.setAll(g.state() != 1); renderGroups(st); });
        hr.addView(ck, lp(dp(30), dp(30)));
        FrameLayout ib = new FrameLayout(this);
        int col = Classifier.color(g.kind);
        ib.setBackground(round(Color.argb(40, Color.red(col), Color.green(col), Color.blue(col)), 16));
        ib.addView(new IconView(this, g.icon, col), new FrameLayout.LayoutParams(dp(22), dp(22), Gravity.CENTER));
        hr.addView(ib, lpm(dp(48), dp(48), 12, 0, 12, 0));
        LinearLayout m = col(this);
        TextView t = text(this, g.title, 16.5f, TEXT);
        t.setTypeface(bold());
        m.addView(t);
        TextView sz = text(this, Fmt.size(g.totalSize()) + " · " + g.countText(), 12.5f, MUTED);
        m.addView(sz, lpm(WRAP, WRAP, 0, 3, 0, 0));
        hr.addView(m, weight(1));
        FrameLayout chev = roundButton(g.expanded ? I_UPCHEV : I_DOWN);
        chev.setOnClickListener(v -> { g.expanded = !g.expanded; renderGroups(st); });
        hr.addView(chev, lpm(dp(40), dp(40), 8, 0, 0, 0));
        c.addView(hr, lp(MATCH, WRAP));
        TextView d = text(this, g.description, 13.5f, MUTED);
        d.setLineSpacing(0, 1.25f);
        c.addView(d, lpm(MATCH, WRAP, 0, 10, 0, 0));
        hr.setOnLongClickListener(v -> { groupMenu(st, g); return true; });
        c.setOnLongClickListener(v -> { groupMenu(st, g); return true; });

        if (g.expanded) {
            LinearLayout box = col(this);
            box.setBackground(round(SURFACE2, 20));
            box.setPadding(dp(12), dp(10), dp(12), dp(10));
            box.addView(text(this, "Desmarcá lo que quieras conservar. Mantené apretado para excluirlo siempre.", 12, MUTED), lpm(MATCH, WRAP, 0, 0, 0, 6));
            int shown = 0;
            for (final CleanItem it : g.items) {
                if (shown++ >= 150) {
                    box.addView(text(this, "… y " + Fmt.count(g.items.size() - 150) + " más (también se incluyen)", 12.5f, MUTED), lpm(MATCH, WRAP, 0, 6, 0, 0));
                    break;
                }
                LinearLayout ir = row(this);
                ir.setPadding(0, dp(8), 0, dp(8));
                CheckView ic = new CheckView(this);
                ic.set(it.checked ? 1 : 0);
                ir.addView(ic, lp(dp(24), dp(24)));
                LinearLayout im = col(this);
                TextView it1 = text(this, it.title, 14.5f, TEXT);
                it1.setSingleLine(true);
                it1.setEllipsize(TextUtils.TruncateAt.MIDDLE);
                im.addView(it1);
                TextView it2 = text(this, it.detail, 11.5f, MUTED);
                it2.setSingleLine(true);
                it2.setEllipsize(TextUtils.TruncateAt.START);
                im.addView(it2, lpm(MATCH, WRAP, 0, 2, 0, 0));
                ir.addView(im, lpm(0, WRAP, 10, 0, 8, 0));
                ((LinearLayout.LayoutParams) im.getLayoutParams()).weight = 1;
                TextView is = text(this, Fmt.size(it.size), 13.5f, TEXT);
                is.setTypeface(medium());
                ir.addView(is);
                ir.setOnClickListener(v -> { it.checked = !it.checked; renderGroups(st); });
                ir.setOnLongClickListener(v -> { itemMenu(st, it); return true; });
                box.addView(ir, lp(MATCH, WRAP));
            }
            c.addView(box, lpm(MATCH, WRAP, 0, 12, 0, 0));
        }
        return c;
    }

    private void groupMenu(final Step st, final CleanGroup g) {
        optionsDialog(g.title, new String[]{"Borrar todo este grupo", "Excluir todo el grupo siempre"}, new Runnable[]{
                () -> confirmDelete(st, new ArrayList<>(g.items), false),
                () -> exclude(st, new ArrayList<>(g.items))
        });
    }

    private void itemMenu(final Step st, final CleanItem it) {
        List<CleanItem> one = new ArrayList<>();
        one.add(it);
        optionsDialog(it.title, new String[]{"Borrar solo esto", "Excluir siempre"}, new Runnable[]{
                () -> confirmDelete(st, one, false),
                () -> exclude(st, one)
        });
    }

    private void exclude(Step st, List<CleanItem> items) {
        for (CleanItem it : items) {
            Prefs.exclusions.add(it.path);
            if (it.group != null) it.group.items.remove(it);
        }
        Prefs.save(this);
        st.groups = nonEmpty(st.groups);
        renderGroups(st);
        toast(items.size() == 1 ? "Excluido: no va a volver a aparecer" : Fmt.count(items.size()) + " elementos excluidos");
    }

    private void onNext() {
        if (deleting) return;
        if (current == -1) { startAnalysis(); return; }
        if (current < 0 || current >= steps.size()) return;
        Step st = steps.get(current);
        if (st.kind == StepKind.DONE) { loadVolumes(); showWelcome(); return; }
        List<CleanItem> sel = new ArrayList<>();
        for (CleanGroup g : st.groups) for (CleanItem it : g.items) if (it.checked) sel.add(it);
        if (!sel.isEmpty()) { confirmDelete(st, sel, true); return; }
        advance();
    }

    private void onSkip() {
        if (current == -2) { Scanner sc = scanner; if (sc != null) sc.cancel = true; phase = "Cancelando"; return; }
        if (current >= 0 && current < steps.size() && steps.get(current).kind == StepKind.DONE) { finish(); return; }
        advance();
    }

    private void advance() {
        if (current + 1 < steps.size()) showStep(current + 1);
    }

    private void confirmDelete(final Step st, final List<CleanItem> items, final boolean advanceAfter) {
        long size = 0;
        for (CleanItem it : items) size += it.size;
        boolean personal = st.kind == StepKind.REVIEW || st.kind == StepKind.LARGE || st.kind == StepKind.LEFTOVERS;
        String what = Fmt.count(items.size()) + (items.size() == 1 ? " elemento" : " elementos") + " (" + Fmt.size(size) + ")";
        bubbleDialog("¿Borrar " + Fmt.size(size) + "?",
                "Vas a borrar " + what + " definitivamente. No se puede deshacer." + (personal ? " Fijate que no haya nada que quieras conservar." : ""),
                "Sí, borrar", "Cancelar", () -> runDelete(st, items, advanceAfter));
    }

    private void runDelete(final Step st, final List<CleanItem> items, final boolean advanceAfter) {
        deleting = true;
        final Dialog busy = busyDialog();
        new Thread(() -> {
            long freed = 0;
            int failed = 0;
            final List<CleanItem> done = new ArrayList<>();
            for (CleanItem it : items) {
                File f = new File(it.path);
                boolean ok = it.isDir ? Scanner.deleteRecursive(f) : (f.delete() || !f.exists());
                if (ok) { freed += it.size; done.add(it); } else failed++;
            }
            final long fFreed = freed;
            final int fFailed = failed;
            h.post(() -> {
                busy.dismiss();
                deleting = false;
                freedTotal += fFreed;
                for (CleanItem it : done) if (it.group != null) it.group.items.remove(it);
                st.groups = nonEmpty(st.groups);
                toast("Liberaste " + Fmt.size(fFreed) + (fFailed > 0 ? " · " + fFailed + " no se pudieron" : ""));
                if (advanceAfter) advance();
                else renderGroups(st);
            });
        }, "borrado").start();
    }

    private void renderActions() {
        body.addView(actionCard(I_BOLT, 0xFF3B82F6, "Borrar la caché de las apps",
                "Android no deja que una app borre la caché de otras. Desde Ajustes lo hacés en un toque por app.",
                "Abrir", () -> openSettings(Settings.ACTION_INTERNAL_STORAGE_SETTINGS)), lpm(MATCH, WRAP, 0, 0, 0, 12));
        body.addView(actionCard(I_TRASH, 0xFFF97316, "Desinstalar apps que no usás",
                "Las apps instaladas suelen ser lo que más ocupa. Ordenalas por tamaño y sacá las que no uses.",
                "Abrir", () -> openSettings(Settings.ACTION_MANAGE_APPLICATIONS_SETTINGS)), lp(MATCH, WRAP));
        setNext("Siguiente", true, true);
    }

    private View actionCard(int icon, int color, String title, String desc, String button, Runnable action) {
        LinearLayout c = col(this);
        c.setBackground(card());
        c.setPadding(dp(18), dp(18), dp(18), dp(18));
        LinearLayout r = row(this);
        FrameLayout ib = new FrameLayout(this);
        ib.setBackground(round(Color.argb(40, Color.red(color), Color.green(color), Color.blue(color)), 16));
        ib.addView(new IconView(this, icon, color), new FrameLayout.LayoutParams(dp(22), dp(22), Gravity.CENTER));
        r.addView(ib, lp(dp(48), dp(48)));
        TextView t = text(this, title, 17, TEXT);
        t.setTypeface(bold());
        r.addView(t, lpm(0, WRAP, 14, 0, 0, 0));
        ((LinearLayout.LayoutParams) t.getLayoutParams()).weight = 1;
        c.addView(r, lp(MATCH, WRAP));
        TextView d = text(this, desc, 14, MUTED);
        d.setLineSpacing(0, 1.25f);
        c.addView(d, lpm(MATCH, WRAP, 0, 10, 0, 14));
        TextView b = text(this, button, 15.5f, Color.WHITE);
        b.setTypeface(bold());
        b.setGravity(Gravity.CENTER);
        b.setBackground(ripple(accent(24)));
        b.setPadding(dp(26), 0, dp(26), 0);
        b.setOnClickListener(v -> action.run());
        c.addView(b, lp(WRAP, dp(48)));
        return c;
    }

    private void openSettings(String action) {
        try { startActivity(new Intent(action)); } catch (Exception e) { toast("No se pudo abrir Ajustes"); }
    }

    private void renderDone() {
        LinearLayout hero = col(this);
        hero.setBackground(accent(32));
        hero.setPadding(dp(24), dp(24), dp(24), dp(26));
        hero.addView(text(this, "En total liberaste", 16, 0xE6FFFFFF));
        TextView big = text(this, Fmt.size(freedTotal), 46, Color.WHITE);
        big.setTypeface(bold());
        hero.addView(big, lpm(WRAP, WRAP, 0, 6, 0, 0));
        body.addView(hero, lpm(MATCH, WRAP, 0, 0, 0, 14));
        for (Vol v : vols) {
            Long before = freeBefore.get(v.name);
            if (before == null) continue;
            long now = freeOf(v.root), gain = now - before;
            LinearLayout r = row(this);
            r.setBackground(card());
            r.setPadding(dp(18), dp(16), dp(18), dp(16));
            r.addView(new IconView(this, v.primary ? I_PHONE : I_SD, TEAL_LIGHT), lp(dp(24), dp(24)));
            LinearLayout m = col(this);
            TextView a = text(this, v.name, 16, TEXT);
            a.setTypeface(medium());
            m.addView(a);
            m.addView(text(this, "Tenías " + Fmt.size(before) + " libres · ahora " + Fmt.size(now), 13, MUTED), lpm(WRAP, WRAP, 0, 3, 0, 0));
            r.addView(m, lpm(0, WRAP, 14, 0, 8, 0));
            ((LinearLayout.LayoutParams) m.getLayoutParams()).weight = 1;
            if (gain > 0) {
                TextView g = text(this, "+" + Fmt.size(gain), 17, TEAL_LIGHT);
                g.setTypeface(bold());
                r.addView(g);
            }
            body.addView(r, lpm(MATCH, WRAP, 0, 0, 0, 10));
        }
        setNext("Analizar de nuevo", false, true);
        setSkip("Cerrar");
    }

    // =====================================================================
    // Ventanas emergentes estilo burbuja
    // =====================================================================
    private Dialog baseDialog(View content) {
        Dialog d = new Dialog(this);
        d.requestWindowFeature(Window.FEATURE_NO_TITLE);
        d.setContentView(content);
        Window w = d.getWindow();
        if (w != null) {
            w.setBackgroundDrawable(new ColorDrawable(Color.TRANSPARENT));
            w.setLayout((int) (getResources().getDisplayMetrics().widthPixels * 0.9f), WRAP);
            w.setDimAmount(Ui.dark ? 0.7f : 0.5f);
        }
        return d;
    }

    private LinearLayout dialogCard() {
        LinearLayout c = col(this);
        c.setBackground(card());
        c.setPadding(dp(24), dp(24), dp(24), dp(20));
        return c;
    }

    private void bubbleDialog(String title, String text, String ok, String cancel, Runnable onOk) {
        LinearLayout c = dialogCard();
        TextView t = text(this, title, 22, TEXT);
        t.setTypeface(bold());
        c.addView(t);
        TextView m = text(this, text, 15, MUTED);
        m.setLineSpacing(0, 1.3f);
        c.addView(m, lpm(MATCH, WRAP, 0, 10, 0, 20));
        LinearLayout btns = row(this);
        btns.setGravity(Gravity.END);
        final Dialog d = baseDialog(c);
        if (cancel != null) {
            TextView cb = pillButton(cancel, SURFACE2, TEXT);
            cb.setOnClickListener(v -> d.dismiss());
            btns.addView(cb, lpm(WRAP, dp(48), 0, 0, 10, 0));
        }
        TextView ob = text(this, ok, 15.5f, Color.WHITE);
        ob.setTypeface(bold());
        ob.setGravity(Gravity.CENTER);
        ob.setBackground(ripple(accent(24)));
        ob.setPadding(dp(22), 0, dp(22), 0);
        ob.setOnClickListener(v -> { d.dismiss(); if (onOk != null) onOk.run(); });
        btns.addView(ob, lp(WRAP, dp(48)));
        c.addView(btns, lp(MATCH, WRAP));
        d.show();
    }

    private void optionsDialog(String title, String[] labels, Runnable[] actions) {
        LinearLayout c = dialogCard();
        TextView t = text(this, title, 19, TEXT);
        t.setTypeface(bold());
        t.setSingleLine(true);
        t.setEllipsize(TextUtils.TruncateAt.MIDDLE);
        c.addView(t, lpm(MATCH, WRAP, 0, 0, 0, 14));
        final Dialog d = baseDialog(c);
        for (int i = 0; i < labels.length; i++) {
            final Runnable a = actions[i];
            TextView b = pillButton(labels[i], SURFACE2, TEXT);
            b.setGravity(Gravity.CENTER_VERTICAL);
            b.setOnClickListener(v -> { d.dismiss(); a.run(); });
            c.addView(b, lpm(MATCH, dp(52), 0, 0, 0, 10));
        }
        TextView cancel = text(this, "Cancelar", 15, MUTED);
        cancel.setGravity(Gravity.CENTER);
        cancel.setPadding(0, dp(10), 0, dp(6));
        cancel.setOnClickListener(v -> d.dismiss());
        c.addView(cancel, lp(MATCH, WRAP));
        d.show();
    }

    private Dialog busyDialog() {
        LinearLayout c = dialogCard();
        TextView t = text(this, "Borrando…", 20, TEXT);
        t.setTypeface(bold());
        c.addView(t);
        ProgressBar bar = new ProgressBar(this, null, android.R.attr.progressBarStyleHorizontal);
        bar.setIndeterminate(true);
        bar.setIndeterminateTintList(ColorStateList.valueOf(TEAL));
        c.addView(bar, lpm(MATCH, WRAP, 0, 14, 0, 4));
        Dialog d = baseDialog(c);
        d.setCancelable(false);
        d.show();
        return d;
    }

    private void confirmGitHub() {
        bubbleDialog("Vas a salir de GoCleaner",
                "Se va a abrir tu navegador en el repositorio del proyecto en GitHub:\ngithub.com/GOTHY-SOFTWARE/gocleaner-opensource\n\nAhí está el código y las descargas. Hace falta internet. GoCleaner no envía ningún dato tuyo.",
                "Abrir GitHub", "Quedarme", () -> {
                    try { startActivity(new Intent(Intent.ACTION_VIEW, Uri.parse(REPO))); } catch (Exception e) { toast(REPO); }
                });
    }

    private void openSettings() {
        LinearLayout c = dialogCard();
        TextView t = text(this, "Configuración", 24, TEXT);
        t.setTypeface(bold());
        c.addView(t, lpm(MATCH, WRAP, 0, 0, 0, 16));
        TextView ap = text(this, "Apariencia", 15.5f, TEXT);
        ap.setTypeface(medium());
        c.addView(ap, lpm(MATCH, WRAP, 0, 0, 0, 10));
        final Dialog d = baseDialog(wrapScroll(c));
        LinearLayout seg = row(this);
        String[] keys = {"auto", "light", "dark"};
        String[] names = {"Auto", "Día", "Noche"};
        int[] icons = {I_AUTO, I_SUN, I_MOON};
        for (int i = 0; i < 3; i++) {
            final String k = keys[i];
            boolean on = k.equals(Prefs.theme);
            LinearLayout b = row(this);
            b.setGravity(Gravity.CENTER);
            b.setBackground(ripple(on ? accent(22) : round(SURFACE2, 22)));
            b.addView(new IconView(this, icons[i], on ? Color.WHITE : TEXT), lp(dp(16), dp(16)));
            TextView bt = text(this, names[i], 14, on ? Color.WHITE : TEXT);
            bt.setTypeface(medium());
            b.addView(bt, lpm(WRAP, WRAP, 6, 0, 0, 0));
            b.setOnClickListener(v -> {
                Prefs.theme = k;
                Prefs.save(this);
                d.dismiss();
                rebuildKeepingStep();
                openSettings();
            });
            LinearLayout.LayoutParams p = new LinearLayout.LayoutParams(0, dp(44), 1f);
            p.setMargins(0, 0, i < 2 ? dp(8) : 0, 0);
            seg.addView(b, p);
        }
        c.addView(seg, lpm(MATCH, WRAP, 0, 0, 0, 14));
        c.addView(switchRow("Borrar temporales sin preguntar", "Miniaturas y temporales viejos.", Prefs.autoTemp, v -> { Prefs.autoTemp = v; Prefs.save(this); }));
        c.addView(switchRow("Borrar restos de apps desinstaladas sin preguntar", "Las carpetas con fotos o videos siempre se dejan para revisar.", Prefs.autoLeftovers, v -> { Prefs.autoLeftovers = v; Prefs.save(this); }));
        TextView ex = text(this, "Exclusiones", 15.5f, TEXT);
        ex.setTypeface(medium());
        c.addView(ex, lpm(MATCH, WRAP, 0, 10, 0, 4));
        TextView exd = text(this, "Lo que excluyas nunca se propone para borrar. Para agregar: mantené apretado un elemento › «Excluir siempre».", 12.5f, MUTED);
        exd.setLineSpacing(0, 1.2f);
        c.addView(exd, lpm(MATCH, WRAP, 0, 0, 0, 8));
        List<String> excl = Prefs.sortedExclusions();
        if (excl.isEmpty()) c.addView(text(this, "Todavía no excluiste nada.", 13, FAINT), lpm(MATCH, WRAP, 0, 0, 0, 8));
        for (final String e : excl) {
            LinearLayout r = row(this);
            r.setBackground(round(SURFACE2, 18));
            r.setPadding(dp(14), dp(6), dp(6), dp(6));
            TextView et = text(this, e, 12.5f, TEXT);
            et.setSingleLine(true);
            et.setEllipsize(TextUtils.TruncateAt.START);
            r.addView(et, weight(1));
            TextView rm = pillButton("Quitar", SURFACE, TEXT);
            rm.setOnClickListener(v -> { Prefs.exclusions.remove(e); Prefs.save(this); d.dismiss(); openSettings(); });
            r.addView(rm, lpm(WRAP, dp(36), 8, 0, 0, 0));
            c.addView(r, lpm(MATCH, WRAP, 0, 0, 0, 8));
        }
        TextView priv = text(this, "GoCleaner funciona sin internet y no envía ningún dato. Tus preferencias se guardan solo en este celular.", 12, FAINT);
        priv.setLineSpacing(0, 1.2f);
        c.addView(priv, lpm(MATCH, WRAP, 0, 14, 0, 12));
        TextView close = pillButton("Listo", SURFACE2, TEXT);
        close.setOnClickListener(v -> d.dismiss());
        c.addView(close, lp(MATCH, dp(48)));
        d.show();
    }

    private View wrapScroll(View v) {
        ScrollView s = new ScrollView(this);
        s.addView(v);
        return s;
    }

    /** Cambia el tema sin perder el paso en el que estás. */
    private void rebuildKeepingStep() {
        int keep = current;
        buildUi();
        if (keep == -1 || keep == -2 || steps.isEmpty()) showWelcome();
        else showStep(keep);
    }

    private void toast(String s) { Toast.makeText(this, s, Toast.LENGTH_SHORT).show(); }
}
