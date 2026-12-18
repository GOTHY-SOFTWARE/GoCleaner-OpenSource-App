package com.gothysoftware.gocleaner;

import android.content.Context;
import android.content.res.ColorStateList;
import android.graphics.Canvas;
import android.graphics.Color;
import android.graphics.Outline;
import android.graphics.Paint;
import android.graphics.Path;
import android.graphics.RectF;
import android.graphics.Typeface;
import android.graphics.drawable.GradientDrawable;
import android.graphics.drawable.RippleDrawable;
import android.text.TextUtils;
import android.util.TypedValue;
import android.view.Gravity;
import android.view.View;
import android.view.ViewOutlineProvider;
import android.widget.LinearLayout;
import android.widget.TextView;

/** Paleta, tipografías y helpers para armar la interfaz por código. */
final class Ui {
    private Ui() {}

    // Paleta: cambia entre día y noche con applyTheme()
    static int BG, NAV, SURFACE, SURFACE2, BORDER, TEXT, MUTED, FAINT, TEAL_LIGHT, OVERLAY;
    static boolean dark = true;
    static final int TEAL = 0xFF22D3EE, BLUE = 0xFF6366F1;   // degradé de la marca (cian → índigo)
    static final int AMBER = 0xFFEAB308, RED = 0xFFF43F5E;

    static void applyTheme(boolean isDark) {
        dark = isDark;
        if (isDark) {
            BG = 0xFF0B1020; NAV = 0xFF0B1020; SURFACE = 0xFF141B31; SURFACE2 = 0xFF1C2541; BORDER = 0xFF253054;
            TEXT = 0xFFF1F5FB; MUTED = 0xFF9AA6C2; FAINT = 0xFF5F6B8A; TEAL_LIGHT = 0xFF67E8F9; OVERLAY = 0xB3050816;
        } else {
            BG = 0xFFF3F6FB; NAV = 0xFFF3F6FB; SURFACE = 0xFFFFFFFF; SURFACE2 = 0xFFEAF0F8; BORDER = 0xFFDCE3EF;
            TEXT = 0xFF0F172A; MUTED = 0xFF56627E; FAINT = 0xFF97A2B8; TEAL_LIGHT = 0xFF0891B2; OVERLAY = 0x800F172A;
        }
    }

    static { applyTheme(true); }

    static float density = 3f;

    static int dp(float v) { return Math.round(v * density); }

    static Typeface medium() { return Typeface.create("sans-serif-medium", Typeface.NORMAL); }

    static Typeface bold() { return Typeface.create("sans-serif", Typeface.BOLD); }

    static GradientDrawable round(int color, float radiusDp) {
        GradientDrawable g = new GradientDrawable();
        g.setColor(color);
        g.setCornerRadius(dp(radiusDp));
        return g;
    }

    static GradientDrawable card() {
        GradientDrawable g = round(SURFACE, 28);
        g.setStroke(dp(1), BORDER);
        return g;
    }

    static GradientDrawable accent(float radiusDp) {
        GradientDrawable g = new GradientDrawable(GradientDrawable.Orientation.TL_BR, new int[]{TEAL, BLUE});
        g.setCornerRadius(dp(radiusDp));
        return g;
    }

    static RippleDrawable ripple(GradientDrawable content) {
        return new RippleDrawable(ColorStateList.valueOf(0x33FFFFFF), content, null);
    }

    static TextView text(Context c, String s, float sp, int color) {
        TextView t = new TextView(c);
        t.setText(s);
        t.setTextSize(TypedValue.COMPLEX_UNIT_SP, sp);
        t.setTextColor(color);
        t.setIncludeFontPadding(false);
        return t;
    }

    static TextView label(Context c, String s) {
        TextView t = text(c, s, 11.5f, FAINT);
        t.setTypeface(medium());
        t.setLetterSpacing(0.08f);
        return t;
    }

    static TextView pill(Context c, String s, int color, float sp) {
        TextView t = text(c, s, sp, color);
        t.setTypeface(medium());
        t.setBackground(round(Color.argb(40, Color.red(color), Color.green(color), Color.blue(color)), 10));
        t.setPadding(dp(9), dp(4), dp(9), dp(4));
        t.setSingleLine(true);
        t.setEllipsize(TextUtils.TruncateAt.END);
        return t;
    }

    static LinearLayout row(Context c) {
        LinearLayout l = new LinearLayout(c);
        l.setOrientation(LinearLayout.HORIZONTAL);
        l.setGravity(Gravity.CENTER_VERTICAL);
        return l;
    }

    static LinearLayout col(Context c) {
        LinearLayout l = new LinearLayout(c);
        l.setOrientation(LinearLayout.VERTICAL);
        return l;
    }

    static LinearLayout.LayoutParams lp(int w, int h) { return new LinearLayout.LayoutParams(w, h); }

    static LinearLayout.LayoutParams lpm(int w, int h, int l, int t, int r, int b) {
        LinearLayout.LayoutParams p = new LinearLayout.LayoutParams(w, h);
        p.setMargins(dp(l), dp(t), dp(r), dp(b));
        return p;
    }

    static LinearLayout.LayoutParams weight(float w) {
        return new LinearLayout.LayoutParams(0, LinearLayout.LayoutParams.WRAP_CONTENT, w);
    }

    static void clipRound(View v, final float radiusDp) {
        v.setOutlineProvider(new ViewOutlineProvider() {
            @Override public void getOutline(View view, Outline outline) {
                outline.setRoundRect(0, 0, view.getWidth(), view.getHeight(), dp(radiusDp));
            }
        });
        v.setClipToOutline(true);
    }

    // =====================================================================
    // Íconos vectoriales dibujados a mano (sin librerías)
    // =====================================================================
    static final int I_HOME = 0, I_FOLDER = 1, I_FILE = 2, I_PIE = 3, I_BROOM = 4, I_PHONE = 5, I_SD = 6, I_CHECK = 7,
            I_UP = 8, I_STACK = 9, I_TRASH = 10, I_BOLT = 11, I_CLOCK = 12, I_SEARCH = 13, I_INFO = 14, I_DOWNLOAD = 15, I_CHAT = 16,
            I_GEAR = 17, I_HEART = 18, I_LEFT = 19, I_RIGHT = 20, I_DOWN = 21, I_UPCHEV = 22, I_SUN = 23, I_MOON = 24, I_EXTERNAL = 25, I_AUTO = 26;

    static final class IconView extends View {
        int icon;
        int color;
        boolean filled;
        private final Paint p = new Paint(Paint.ANTI_ALIAS_FLAG);
        private final Path path = new Path();

        IconView(Context c, int icon, int color) {
            super(c);
            this.icon = icon;
            this.color = color;
        }

        void set(int icon, int color) {
            this.icon = icon;
            this.color = color;
            invalidate();
        }

        @Override protected void onDraw(Canvas cv) {
            float s = Math.min(getWidth(), getHeight()) / 24f;
            cv.save();
            cv.translate((getWidth() - 24 * s) / 2, (getHeight() - 24 * s) / 2);
            cv.scale(s, s);
            p.setColor(color);
            p.setStyle(Paint.Style.STROKE);
            p.setStrokeWidth(1.8f);
            p.setStrokeCap(Paint.Cap.ROUND);
            p.setStrokeJoin(Paint.Join.ROUND);
            path.reset();
            switch (icon) {
                case I_HOME:
                    path.moveTo(4, 11); path.lineTo(12, 4); path.lineTo(20, 11);
                    path.moveTo(6, 9.5f); path.lineTo(6, 20); path.lineTo(18, 20); path.lineTo(18, 9.5f);
                    path.moveTo(10, 20); path.lineTo(10, 14); path.lineTo(14, 14); path.lineTo(14, 20);
                    cv.drawPath(path, p);
                    break;
                case I_FOLDER:
                    path.moveTo(3, 7); path.lineTo(3, 18.5f); path.quadTo(3, 20, 4.5f, 20); path.lineTo(19.5f, 20);
                    path.quadTo(21, 20, 21, 18.5f); path.lineTo(21, 9.5f); path.quadTo(21, 8, 19.5f, 8); path.lineTo(11.5f, 8);
                    path.lineTo(9.5f, 5.5f); path.lineTo(4.5f, 5.5f); path.quadTo(3, 5.5f, 3, 7); path.close();
                    if (filled) {
                        p.setStyle(Paint.Style.FILL);
                        p.setAlpha(60);
                        cv.drawPath(path, p);
                        p.setStyle(Paint.Style.STROKE);
                        p.setAlpha(255);
                    }
                    cv.drawPath(path, p);
                    break;
                case I_FILE:
                    path.moveTo(6, 3.5f); path.lineTo(14, 3.5f); path.lineTo(19, 8.5f); path.lineTo(19, 20.5f); path.lineTo(6, 20.5f); path.close();
                    path.moveTo(14, 3.5f); path.lineTo(14, 8.5f); path.lineTo(19, 8.5f);
                    path.moveTo(9, 13); path.lineTo(16, 13); path.moveTo(9, 16.5f); path.lineTo(14, 16.5f);
                    cv.drawPath(path, p);
                    break;
                case I_PIE:
                    cv.drawArc(new RectF(3.5f, 4, 19.5f, 20), 0, 270, false, p);
                    path.moveTo(11.5f, 12); path.lineTo(11.5f, 4); path.moveTo(11.5f, 12); path.lineTo(19.5f, 12);
                    path.moveTo(14, 2); path.lineTo(14, 9.5f); path.lineTo(21.5f, 9.5f); path.arcTo(new RectF(6.5f, 2, 21.5f, 17), 0, -90);
                    cv.drawPath(path, p);
                    break;
                case I_BROOM:
                    path.moveTo(19, 3.5f); path.lineTo(12.5f, 10);
                    path.moveTo(10, 9); path.lineTo(15, 14); path.lineTo(11, 21); path.lineTo(3, 13); path.close();
                    path.moveTo(7, 17); path.lineTo(9.5f, 14.5f); path.moveTo(9.5f, 19.5f); path.lineTo(12, 17);
                    cv.drawPath(path, p);
                    break;
                case I_PHONE:
                    cv.drawRoundRect(new RectF(6.5f, 2.5f, 17.5f, 21.5f), 2.5f, 2.5f, p);
                    path.moveTo(10.5f, 18.5f); path.lineTo(13.5f, 18.5f);
                    cv.drawPath(path, p);
                    break;
                case I_SD:
                    path.moveTo(9, 3); path.lineTo(18, 3); path.lineTo(18, 21); path.lineTo(6, 21); path.lineTo(6, 6); path.close();
                    path.moveTo(10, 6.5f); path.lineTo(10, 9); path.moveTo(13, 6.5f); path.lineTo(13, 9); path.moveTo(15.5f, 6.5f); path.lineTo(15.5f, 9);
                    cv.drawPath(path, p);
                    break;
                case I_CHECK:
                    p.setStrokeWidth(2.6f);
                    path.moveTo(5.5f, 12.5f); path.lineTo(10, 17); path.lineTo(18.5f, 7.5f);
                    cv.drawPath(path, p);
                    break;
                case I_UP:
                    path.moveTo(12, 19); path.lineTo(12, 5); path.moveTo(6, 11); path.lineTo(12, 5); path.lineTo(18, 11);
                    cv.drawPath(path, p);
                    break;
                case I_STACK:
                    path.moveTo(12, 3.5f); path.lineTo(21, 8); path.lineTo(12, 12.5f); path.lineTo(3, 8); path.close();
                    path.moveTo(3, 12); path.lineTo(12, 16.5f); path.lineTo(21, 12);
                    path.moveTo(3, 16); path.lineTo(12, 20.5f); path.lineTo(21, 16);
                    cv.drawPath(path, p);
                    break;
                case I_TRASH:
                    path.moveTo(4, 6.5f); path.lineTo(20, 6.5f); path.moveTo(9, 6.5f); path.lineTo(9.5f, 3.5f); path.lineTo(14.5f, 3.5f); path.lineTo(15, 6.5f);
                    path.moveTo(6, 6.5f); path.lineTo(7, 20.5f); path.lineTo(17, 20.5f); path.lineTo(18, 6.5f);
                    path.moveTo(10, 10.5f); path.lineTo(10, 16.5f); path.moveTo(14, 10.5f); path.lineTo(14, 16.5f);
                    cv.drawPath(path, p);
                    break;
                case I_BOLT:
                    path.moveTo(13, 2.5f); path.lineTo(5, 13.5f); path.lineTo(11.5f, 13.5f); path.lineTo(10.5f, 21.5f); path.lineTo(19, 10.5f); path.lineTo(12.5f, 10.5f); path.close();
                    cv.drawPath(path, p);
                    break;
                case I_CLOCK:
                    cv.drawCircle(12, 12, 8.5f, p);
                    path.moveTo(12, 7.5f); path.lineTo(12, 12); path.lineTo(15, 14);
                    cv.drawPath(path, p);
                    break;
                case I_SEARCH:
                    cv.drawCircle(10.5f, 10.5f, 6.5f, p);
                    path.moveTo(15.5f, 15.5f); path.lineTo(20.5f, 20.5f);
                    cv.drawPath(path, p);
                    break;
                case I_INFO:
                    cv.drawCircle(12, 12, 9, p);
                    path.moveTo(12, 11); path.lineTo(12, 16.5f);
                    cv.drawPath(path, p);
                    p.setStyle(Paint.Style.FILL);
                    cv.drawCircle(12, 7.8f, 1.2f, p);
                    break;
                case I_DOWNLOAD:
                    path.moveTo(12, 3.5f); path.lineTo(12, 15); path.moveTo(7, 10); path.lineTo(12, 15); path.lineTo(17, 10);
                    path.moveTo(4.5f, 19.5f); path.lineTo(19.5f, 19.5f);
                    cv.drawPath(path, p);
                    break;
                case I_GEAR:
                    cv.drawCircle(12, 12, 3.2f, p);
                    for (int t = 0; t < 8; t++) {
                        double a = Math.PI * t / 4;
                        path.moveTo((float) (12 + 6.2 * Math.cos(a)), (float) (12 + 6.2 * Math.sin(a)));
                        path.lineTo((float) (12 + 9.2 * Math.cos(a)), (float) (12 + 9.2 * Math.sin(a)));
                    }
                    cv.drawCircle(12, 12, 6.2f, p);
                    cv.drawPath(path, p);
                    break;
                case I_HEART:
                    path.moveTo(12, 20); path.cubicTo(4, 14.5f, 2.5f, 10, 4.5f, 7); path.cubicTo(6.5f, 4, 10.5f, 4.5f, 12, 7.8f);
                    path.cubicTo(13.5f, 4.5f, 17.5f, 4, 19.5f, 7); path.cubicTo(21.5f, 10, 20, 14.5f, 12, 20); path.close();
                    cv.drawPath(path, p);
                    break;
                case I_LEFT:
                    path.moveTo(19, 12); path.lineTo(5, 12); path.moveTo(11, 6); path.lineTo(5, 12); path.lineTo(11, 18);
                    cv.drawPath(path, p);
                    break;
                case I_RIGHT:
                    path.moveTo(5, 12); path.lineTo(19, 12); path.moveTo(13, 6); path.lineTo(19, 12); path.lineTo(13, 18);
                    cv.drawPath(path, p);
                    break;
                case I_DOWN:
                    path.moveTo(6, 9); path.lineTo(12, 15); path.lineTo(18, 9);
                    cv.drawPath(path, p);
                    break;
                case I_UPCHEV:
                    path.moveTo(6, 15); path.lineTo(12, 9); path.lineTo(18, 15);
                    cv.drawPath(path, p);
                    break;
                case I_SUN:
                    cv.drawCircle(12, 12, 4, p);
                    for (int t = 0; t < 8; t++) {
                        double a = Math.PI * t / 4;
                        path.moveTo((float) (12 + 6.5 * Math.cos(a)), (float) (12 + 6.5 * Math.sin(a)));
                        path.lineTo((float) (12 + 8.8 * Math.cos(a)), (float) (12 + 8.8 * Math.sin(a)));
                    }
                    cv.drawPath(path, p);
                    break;
                case I_MOON:
                    path.moveTo(15.5f, 3.5f); path.cubicTo(9, 4.5f, 6.5f, 11, 9.5f, 16); path.cubicTo(12, 20, 17.5f, 21, 20.5f, 17.5f);
                    path.cubicTo(14.5f, 17.5f, 11.5f, 10, 15.5f, 3.5f); path.close();
                    cv.drawPath(path, p);
                    break;
                case I_EXTERNAL:
                    path.moveTo(13, 4); path.lineTo(20, 4); path.lineTo(20, 11); path.moveTo(20, 4); path.lineTo(11, 13);
                    path.moveTo(17, 14); path.lineTo(17, 19); path.lineTo(5, 19); path.lineTo(5, 7); path.lineTo(10, 7);
                    cv.drawPath(path, p);
                    break;
                case I_AUTO:
                    cv.drawRoundRect(new RectF(3.5f, 4.5f, 20.5f, 16), 2, 2, p);
                    path.moveTo(9, 20); path.lineTo(15, 20); path.moveTo(12, 16); path.lineTo(12, 20);
                    cv.drawPath(path, p);
                    break;
                case I_CHAT:
                    path.moveTo(4, 5.5f); path.lineTo(20, 5.5f); path.lineTo(20, 16.5f); path.lineTo(10, 16.5f); path.lineTo(5.5f, 20.5f); path.lineTo(5.5f, 16.5f); path.lineTo(4, 16.5f); path.close();
                    cv.drawPath(path, p);
                    break;
            }
            cv.restore();
        }
    }

    /** Casilla redonda tipo burbuja: vacía, marcada (✓) o parcial (–). */
    static final class CheckView extends View {
        int state; // 0 nada, 1 todo, -1 parcial
        private final Paint p = new Paint(Paint.ANTI_ALIAS_FLAG);
        private final Path path = new Path();

        CheckView(Context c) { super(c); }

        void set(int s) { state = s; invalidate(); }

        @Override protected void onDraw(Canvas cv) {
            float w = getWidth(), h = getHeight(), r = Math.min(w, h) / 2f;
            float cx = w / 2f, cy = h / 2f;
            if (state == 0) {
                p.setShader(null);
                p.setStyle(Paint.Style.STROKE);
                p.setStrokeWidth(r * 0.16f);
                p.setColor(FAINT);
                cv.drawCircle(cx, cy, r - r * 0.1f, p);
                return;
            }
            p.setStyle(Paint.Style.FILL);
            p.setShader(new android.graphics.LinearGradient(0, 0, w, h, TEAL, BLUE, android.graphics.Shader.TileMode.CLAMP));
            cv.drawCircle(cx, cy, r, p);
            p.setShader(null);
            p.setColor(Color.WHITE);
            p.setStyle(Paint.Style.STROKE);
            p.setStrokeWidth(r * 0.2f);
            p.setStrokeCap(Paint.Cap.ROUND);
            p.setStrokeJoin(Paint.Join.ROUND);
            path.reset();
            if (state == 1) {
                path.moveTo(cx - r * 0.42f, cy + r * 0.02f);
                path.lineTo(cx - r * 0.1f, cy + r * 0.34f);
                path.lineTo(cx + r * 0.44f, cy - r * 0.3f);
            } else {
                path.moveTo(cx - r * 0.4f, cy);
                path.lineTo(cx + r * 0.4f, cy);
            }
            cv.drawPath(path, p);
        }
    }

    /** Logo de GoCleaner: burbujas sobre fondo con degradé (igual que el ícono). */
    static final class LogoView extends View {
        private final Paint p = new Paint(Paint.ANTI_ALIAS_FLAG);
        private final RectF r = new RectF();

        LogoView(Context c) { super(c); }

        @Override protected void onDraw(Canvas cv) {
            float s = Math.min(getWidth(), getHeight());
            float u = s / 256f;
            p.setStyle(Paint.Style.FILL);
            p.setShader(new android.graphics.LinearGradient(0, 0, s, s, TEAL, BLUE, android.graphics.Shader.TileMode.CLAMP));
            r.set(0, 0, s, s);
            cv.drawRoundRect(r, s * 0.32f, s * 0.32f, p);
            p.setShader(null);
            p.setColor(Color.WHITE);
            cv.drawCircle(106 * u, 150 * u, 64 * u, p);
            p.setAlpha(240); cv.drawCircle(186 * u, 84 * u, 32 * u, p);
            p.setAlpha(210); cv.drawCircle(200 * u, 168 * u, 17 * u, p);
            p.setAlpha(255);
            p.setStyle(Paint.Style.STROKE);
            p.setStrokeWidth(11 * u);
            p.setStrokeCap(Paint.Cap.ROUND);
            p.setColor(Color.argb(150, 34, 211, 238));
            r.set(64 * u, 108 * u, 148 * u, 192 * u);
            cv.drawArc(r, 195, 70, false, p);
            p.setStyle(Paint.Style.FILL);
            p.setColor(Color.WHITE);
            Path star = new Path();
            float cx = 66 * u, cy = 58 * u, R = 26 * u, k = 6 * u;
            star.moveTo(cx, cy - R); star.lineTo(cx + k, cy - k); star.lineTo(cx + R, cy); star.lineTo(cx + k, cy + k);
            star.lineTo(cx, cy + R); star.lineTo(cx - k, cy + k); star.lineTo(cx - R, cy); star.lineTo(cx - k, cy - k); star.close();
            cv.drawPath(star, p);
        }
    }

    /** Barra de progreso fina con esquinas redondeadas. */
    static final class BarView extends View {
        float fraction;
        int color;
        private final Paint p = new Paint(Paint.ANTI_ALIAS_FLAG);
        private final RectF r = new RectF();

        BarView(Context c) { super(c); }

        void set(float fraction, int color) {
            this.fraction = fraction;
            this.color = color;
            invalidate();
        }

        @Override protected void onDraw(Canvas cv) {
            float h = getHeight(), rad = h / 2;
            p.setColor(BORDER);
            r.set(0, 0, getWidth(), h);
            cv.drawRoundRect(r, rad, rad, p);
            if (fraction > 0) {
                p.setColor(color);
                r.set(0, 0, Math.max(h, getWidth() * Math.min(1f, fraction)), h);
                cv.drawRoundRect(r, rad, rad, p);
            }
        }
    }

    /** Barra apilada de distribución del espacio por categoría. */
    static final class DistView extends View {
        long[] values = new long[0];
        int[] colors = new int[0];
        private final Paint p = new Paint(Paint.ANTI_ALIAS_FLAG);
        private final Path clip = new Path();

        DistView(Context c) { super(c); }

        void set(long[] values, int[] colors) {
            this.values = values;
            this.colors = colors;
            invalidate();
        }

        @Override protected void onDraw(Canvas cv) {
            float w = getWidth(), h = getHeight();
            clip.reset();
            clip.addRoundRect(new RectF(0, 0, w, h), h / 2, h / 2, Path.Direction.CW);
            cv.save();
            cv.clipPath(clip);
            p.setColor(BORDER);
            cv.drawRect(0, 0, w, h, p);
            long total = 0;
            for (long v : values) total += v;
            if (total > 0) {
                float x = 0, gap = dp(2);
                for (int i = 0; i < values.length; i++) {
                    if (values[i] <= 0) continue;
                    float seg = Math.max(dp(3), w * values[i] / (float) total);
                    p.setColor(colors[i]);
                    cv.drawRect(x, 0, Math.min(w, x + seg - gap), h, p);
                    x += seg;
                }
            }
            cv.restore();
        }
    }
}
