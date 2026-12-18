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

    static final int BG = 0xFF0A0F1E, NAV = 0xFF0D1426, SURFACE = 0xFF111A30, SURFACE2 = 0xFF17223D, BORDER = 0xFF1E2A47;
    static final int TEXT = 0xFFE8ECF5, MUTED = 0xFF8A95AE, FAINT = 0xFF5B6684, TEAL = 0xFF2DD4BF, TEAL_LIGHT = 0xFF5EEAD4, BLUE = 0xFF3B82F6;
    static final int AMBER = 0xFFFBBF24, RED = 0xFFF87171;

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
        GradientDrawable g = round(SURFACE, 18);
        g.setStroke(dp(1), 0xFF1A2541);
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
            I_UP = 8, I_STACK = 9, I_TRASH = 10, I_BOLT = 11, I_CLOCK = 12, I_SEARCH = 13, I_INFO = 14, I_DOWNLOAD = 15, I_CHAT = 16;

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
                case I_CHAT:
                    path.moveTo(4, 5.5f); path.lineTo(20, 5.5f); path.lineTo(20, 16.5f); path.lineTo(10, 16.5f); path.lineTo(5.5f, 20.5f); path.lineTo(5.5f, 16.5f); path.lineTo(4, 16.5f); path.close();
                    cv.drawPath(path, p);
                    break;
            }
            cv.restore();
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
