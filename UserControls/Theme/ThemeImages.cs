// Gearhead Mech Pro - based on code Copyright (C) 2016-2026 Matej Borovinšek (GPLv3)
//
// Licensed under the terms defined in the LICENSE file located in the root directory of this source code.
//
// Contributors: Gearhead Mech Pro fork

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.CompilerServices;

namespace UserControls
{
    // The badges drawn in the corner of a ribbon icon, which tell commands of the same item apart
    public enum RibbonBadge
    {
        None,
        Plus,
        Pencil,
        Copy,
        Cross
    }

    // The glyphs drawn for a ribbon command that has no image of its own
    public enum RibbonGlyph
    {
        Generic,
        Cube,
        Mesh,
        Results,
        Gear,
        Play,
        Check,
        Monitor,
        Stop,
        Import,
        Export,
        Swap,
        Merge,
        Folder,
        Document,
        History,
        Panel,
        Eye,
        Palette,
        Help,
        Server,
        Convert,
        Ruler
    }

    // The images of the dark frame. The application icons are 16 pixel images drawn for a light background: their
    // gray and black strokes are lightened so that they stay visible on the dark one, and they are scaled to the
    // 24 pixels of the ribbon. Every result is cached by its source.
    public static class ThemeImages
    {
        // Variables
        private static readonly ConditionalWeakTable<Image, Image> _darkBySource = new ConditionalWeakTable<Image, Image>();
        private static readonly Dictionary<string, Image> _cache = new Dictionary<string, Image>();
        private static readonly ConditionalWeakTable<Image, Image> _disabledBySource = new ConditionalWeakTable<Image, Image>();
        private static Color GlyphColor { get { return GearheadTheme.IsDark ? Color.FromArgb(214, 236, 240) : Color.FromArgb(58, 85, 102); } }
        private static Color GlyphAccent { get { return GearheadTheme.IsDark ? Color.FromArgb(46, 190, 212) : Color.FromArgb(31, 138, 155); } }
        private static string ModeKey { get { return GearheadTheme.IsDark ? "d" : "l"; } }


        // Methods
        // The image of the same size with dark strokes lightened
        public static Image ForDark(Image source)
        {
            if (source == null) return null;
            Image result;
            if (_darkBySource.TryGetValue(source, out result)) return result;
            try
            {
                Bitmap bitmap = new Bitmap(source.Width, source.Height, PixelFormat.Format32bppArgb);
                using (Graphics g = Graphics.FromImage(bitmap)) g.DrawImage(source, 0, 0, source.Width, source.Height);
                Lighten(bitmap);
                result = bitmap;
            }
            catch (Exception)
            {
                result = source;
            }
            _darkBySource.AddOrUpdate(source, result);
            return result;
        }
        // The image as the current mode shows it: lightened in the dark mode, as it is in the light one
        public static Image ForTheme(Image source)
        {
            return GearheadTheme.IsDark ? ForDark(source) : source;
        }
        // Forgets the images made for the previous mode
        public static void ClearCache()
        {
            _cache.Clear();
        }
        // The image scaled to a square of the given size, as the current mode shows it
        public static Image Scaled(Image source, int size)
        {
            return Scaled(source, size, GearheadTheme.IsDark);
        }
        // The image scaled to a square of the given size, lightened when it is shown on a dark background
        public static Image Scaled(Image source, int size, bool onDark)
        {
            if (source == null) return null;
            Image dark = onDark ? ForDark(source) : source;
            if (dark.Width == size && dark.Height == size) return dark;
            string key = "scaled:" + RuntimeHelpers.GetHashCode(dark) + ":" + size;
            Image result;
            if (_cache.TryGetValue(key, out result)) return result;
            Bitmap bitmap = new Bitmap(size, size, PixelFormat.Format32bppArgb);
            using (Graphics g = Graphics.FromImage(bitmap))
            {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.CompositingQuality = CompositingQuality.HighQuality;
                g.DrawImage(dark, new Rectangle(0, 0, size, size));
            }
            _cache[key] = bitmap;
            return bitmap;
        }
        // The image with a badge in its lower right corner; a missing image is replaced by the glyph
        public static Image WithBadge(Image source, RibbonGlyph glyph, RibbonBadge badge, int size)
        {
            string key = "badge:" + (source == null ? "g" + (int)glyph : RuntimeHelpers.GetHashCode(source).ToString()) +
                         ":" + (int)badge + ":" + size + ":" + ModeKey;
            Image result;
            if (_cache.TryGetValue(key, out result)) return result;
            Bitmap bitmap = new Bitmap(size, size, PixelFormat.Format32bppArgb);
            using (Graphics g = Graphics.FromImage(bitmap))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                if (source != null) g.DrawImage(Scaled(source, size), new Rectangle(0, 0, size, size));
                else DrawGlyph(g, glyph, new RectangleF(0, 0, size, size));
                if (badge != RibbonBadge.None) DrawBadge(g, badge, size);
            }
            _cache[key] = bitmap;
            return bitmap;
        }
        // A glyph drawn in the light strokes of the ribbon
        public static Image Glyph(RibbonGlyph glyph, int size)
        {
            return WithBadge(null, glyph, RibbonBadge.None, size);
        }
        // The image drawn as disabled: gray and faint
        public static Image Disabled(Image source)
        {
            if (source == null) return null;
            Image result;
            if (_disabledBySource.TryGetValue(source, out result)) return result;
            Bitmap bitmap = new Bitmap(source.Width, source.Height, PixelFormat.Format32bppArgb);
            using (Graphics g = Graphics.FromImage(bitmap))
            using (ImageAttributes attributes = new ImageAttributes())
            {
                ColorMatrix matrix = new ColorMatrix(new float[][]
                {
                    new float[] { 0.30f, 0.30f, 0.30f, 0, 0 },
                    new float[] { 0.59f, 0.59f, 0.59f, 0, 0 },
                    new float[] { 0.11f, 0.11f, 0.11f, 0, 0 },
                    new float[] { 0, 0, 0, 0.32f, 0 },
                    new float[] { 0, 0, 0, 0, 1 }
                });
                attributes.SetColorMatrix(matrix);
                g.DrawImage(source, new Rectangle(0, 0, source.Width, source.Height), 0, 0, source.Width, source.Height,
                            GraphicsUnit.Pixel, attributes);
            }
            _disabledBySource.AddOrUpdate(source, bitmap);
            return bitmap;
        }
        // Gray pixels darker than the middle are mirrored to light ones; saturated pixels keep their hue and are only
        // lifted when they are nearly black
        private static void Lighten(Bitmap bitmap)
        {
            Rectangle rect = new Rectangle(0, 0, bitmap.Width, bitmap.Height);
            BitmapData data = bitmap.LockBits(rect, ImageLockMode.ReadWrite, PixelFormat.Format32bppArgb);
            try
            {
                int count = data.Stride * data.Height;
                byte[] pixels = new byte[count];
                System.Runtime.InteropServices.Marshal.Copy(data.Scan0, pixels, 0, count);
                for (int i = 0; i + 3 < count; i += 4)
                {
                    if (pixels[i + 3] == 0) continue;
                    float b = pixels[i] / 255f, gr = pixels[i + 1] / 255f, r = pixels[i + 2] / 255f;
                    float max = Math.Max(r, Math.Max(gr, b)), min = Math.Min(r, Math.Min(gr, b));
                    float lightness = (max + min) / 2f;
                    float chroma = max - min;
                    if (chroma < 0.18f)
                    {
                        if (lightness < 0.62f)
                        {
                            float target = 0.93f - lightness * 0.45f;   // black -> 0.93, mid gray -> 0.65
                            float delta = target - lightness;
                            r = Clamp(r + delta); gr = Clamp(gr + delta); b = Clamp(b + delta);
                        }
                    }
                    else if (lightness < 0.30f)
                    {
                        float delta = 0.30f - lightness;
                        r = Clamp(r + delta); gr = Clamp(gr + delta); b = Clamp(b + delta);
                    }
                    pixels[i] = (byte)(b * 255); pixels[i + 1] = (byte)(gr * 255); pixels[i + 2] = (byte)(r * 255);
                }
                System.Runtime.InteropServices.Marshal.Copy(pixels, 0, data.Scan0, count);
            }
            finally
            {
                bitmap.UnlockBits(data);
            }
        }
        private static float Clamp(float value)
        {
            return value < 0 ? 0 : (value > 1 ? 1 : value);
        }
        private static void DrawBadge(Graphics g, RibbonBadge badge, int size)
        {
            float d = size * 0.50f;
            RectangleF circle = new RectangleF(size - d, size - d, d - 0.5f, d - 0.5f);
            Color fill = badge == RibbonBadge.Cross ? Color.FromArgb(200, 64, 56) : GearheadTheme.Accent;
            using (SolidBrush brush = new SolidBrush(fill)) g.FillEllipse(brush, circle);
            using (Pen ring = new Pen(GearheadTheme.DarkPanel, 1.2f)) g.DrawEllipse(ring, circle);
            float cx = circle.X + circle.Width / 2, cy = circle.Y + circle.Height / 2, a = circle.Width * 0.26f;
            using (Pen pen = new Pen(Color.White, Math.Max(1.4f, size / 14f)))
            {
                pen.StartCap = LineCap.Round; pen.EndCap = LineCap.Round;
                switch (badge)
                {
                    case RibbonBadge.Plus:
                        g.DrawLine(pen, cx - a, cy, cx + a, cy);
                        g.DrawLine(pen, cx, cy - a, cx, cy + a);
                        break;
                    case RibbonBadge.Cross:
                        g.DrawLine(pen, cx - a, cy - a, cx + a, cy + a);
                        g.DrawLine(pen, cx - a, cy + a, cx + a, cy - a);
                        break;
                    case RibbonBadge.Pencil:
                        g.DrawLine(pen, cx - a, cy + a, cx + a, cy - a);
                        using (Pen tip = new Pen(Color.White, pen.Width * 0.8f)) g.DrawLine(tip, cx - a, cy + a, cx - a * 0.4f, cy + a);
                        break;
                    case RibbonBadge.Copy:
                        using (Pen thin = new Pen(Color.White, Math.Max(1f, size / 20f)))
                        {
                            g.DrawRectangle(thin, cx - a * 0.9f, cy - a * 0.3f, a * 1.2f, a * 1.2f);
                            g.DrawRectangle(thin, cx - a * 0.3f, cy - a * 0.9f, a * 1.2f, a * 1.2f);
                        }
                        break;
                }
            }
        }
        private static void DrawGlyph(Graphics g, RibbonGlyph glyph, RectangleF r)
        {
            float s = r.Width;
            float w = Math.Max(1.4f, s / 14f);
            using (Pen pen = new Pen(GlyphColor, w))
            using (Pen accent = new Pen(GlyphAccent, w))
            using (SolidBrush fill = new SolidBrush(GlyphColor))
            using (SolidBrush accentFill = new SolidBrush(GlyphAccent))
            {
                pen.LineJoin = LineJoin.Round; pen.StartCap = LineCap.Round; pen.EndCap = LineCap.Round;
                accent.LineJoin = LineJoin.Round; accent.StartCap = LineCap.Round; accent.EndCap = LineCap.Round;
                float x0 = r.X + s * 0.14f, y0 = r.Y + s * 0.14f, x1 = r.X + s * 0.86f, y1 = r.Y + s * 0.86f;
                float cx = r.X + s / 2, cy = r.Y + s / 2;
                switch (glyph)
                {
                    case RibbonGlyph.Cube:
                    case RibbonGlyph.Mesh:
                        {
                            PointF top = new PointF(cx, y0), right = new PointF(x1, r.Y + s * 0.32f),
                                   left = new PointF(x0, r.Y + s * 0.32f), center = new PointF(cx, r.Y + s * 0.50f),
                                   bottom = new PointF(cx, y1), rightBottom = new PointF(x1, r.Y + s * 0.68f),
                                   leftBottom = new PointF(x0, r.Y + s * 0.68f);
                            using (SolidBrush face = new SolidBrush(Color.FromArgb(70, GlyphAccent)))
                                g.FillPolygon(face, new[] { left, top, right, center });
                            g.DrawPolygon(pen, new[] { top, right, rightBottom, bottom, leftBottom, left });
                            g.DrawLines(pen, new[] { left, center, right });
                            g.DrawLine(pen, center, bottom);
                            if (glyph == RibbonGlyph.Mesh)
                            {
                                using (Pen thin = new Pen(GlyphAccent, w * 0.7f))
                                {
                                    g.DrawLine(thin, Mid(left, leftBottom), Mid(center, bottom));
                                    g.DrawLine(thin, Mid(left, center), Mid(leftBottom, bottom));
                                    g.DrawLine(thin, Mid(right, rightBottom), Mid(center, bottom));
                                    g.DrawLine(thin, Mid(right, center), Mid(rightBottom, bottom));
                                }
                            }
                            break;
                        }
                    case RibbonGlyph.Results:
                        {
                            RectangleF bar = new RectangleF(x0 + s * 0.08f, y0, s * 0.24f, y1 - y0);
                            using (LinearGradientBrush gradient = new LinearGradientBrush(bar, Color.Red, Color.Blue, 90f))
                            {
                                ColorBlend blend = new ColorBlend();
                                blend.Colors = new[] { Color.FromArgb(230, 60, 50), Color.FromArgb(250, 210, 60),
                                                       Color.FromArgb(70, 200, 110), Color.FromArgb(50, 120, 230) };
                                blend.Positions = new[] { 0f, 0.35f, 0.65f, 1f };
                                gradient.InterpolationColors = blend;
                                g.FillRectangle(gradient, bar);
                            }
                            for (int i = 0; i < 4; i++)
                            {
                                float y = y0 + (y1 - y0) * (0.12f + i * 0.25f);
                                g.DrawLine(pen, bar.Right + s * 0.12f, y, x1, y);
                            }
                            break;
                        }
                    case RibbonGlyph.Gear:
                        {
                            float ro = s * 0.36f, ri = s * 0.13f;
                            for (int i = 0; i < 8; i++)
                            {
                                double a = i * Math.PI / 4;
                                g.DrawLine(pen, cx + (float)Math.Cos(a) * ro * 0.75f, cy + (float)Math.Sin(a) * ro * 0.75f,
                                           cx + (float)Math.Cos(a) * ro, cy + (float)Math.Sin(a) * ro);
                            }
                            g.DrawEllipse(pen, cx - ro * 0.72f, cy - ro * 0.72f, ro * 1.44f, ro * 1.44f);
                            g.DrawEllipse(accent, cx - ri, cy - ri, ri * 2, ri * 2);
                            break;
                        }
                    case RibbonGlyph.Play:
                        g.FillPolygon(accentFill, new[] { new PointF(x0 + s * 0.1f, y0), new PointF(x1, cy), new PointF(x0 + s * 0.1f, y1) });
                        break;
                    case RibbonGlyph.Check:
                        g.DrawLines(accent, new[] { new PointF(x0, cy), new PointF(cx - s * 0.08f, y1 - s * 0.1f), new PointF(x1, y0 + s * 0.08f) });
                        break;
                    case RibbonGlyph.Monitor:
                        g.DrawRectangle(pen, x0, y0 + s * 0.05f, x1 - x0, (y1 - y0) * 0.62f);
                        g.DrawLines(accent, new[] { new PointF(x0 + s * 0.08f, cy + s * 0.02f), new PointF(cx - s * 0.1f, cy - s * 0.12f),
                                                    new PointF(cx + s * 0.05f, cy + s * 0.02f), new PointF(x1 - s * 0.08f, y0 + s * 0.15f) });
                        g.DrawLine(pen, cx, y1 - s * 0.12f, cx, r.Y + s * 0.62f + s * 0.05f);
                        g.DrawLine(pen, cx - s * 0.18f, y1 - s * 0.05f, cx + s * 0.18f, y1 - s * 0.05f);
                        break;
                    case RibbonGlyph.Stop:
                        using (SolidBrush red = new SolidBrush(Color.FromArgb(214, 76, 64)))
                            g.FillRectangle(red, x0 + s * 0.06f, y0 + s * 0.06f, (x1 - x0) - s * 0.12f, (y1 - y0) - s * 0.12f);
                        break;
                    case RibbonGlyph.Import:
                    case RibbonGlyph.Export:
                        {
                            g.DrawLines(pen, new[] { new PointF(x0, cy), new PointF(x0, y1), new PointF(x1, y1), new PointF(x1, cy) });
                            bool down = glyph == RibbonGlyph.Import;
                            float ya = down ? y0 : r.Y + s * 0.62f, yb = down ? r.Y + s * 0.62f : y0;
                            g.DrawLine(accent, cx, ya, cx, yb);
                            float head = s * 0.16f * (down ? 1 : -1);
                            g.DrawLines(accent, new[] { new PointF(cx - s * 0.16f, yb - head), new PointF(cx, yb), new PointF(cx + s * 0.16f, yb - head) });
                            break;
                        }
                    case RibbonGlyph.Swap:
                        g.DrawLine(pen, x0, cy - s * 0.15f, x1, cy - s * 0.15f);
                        g.DrawLines(pen, new[] { new PointF(x1 - s * 0.15f, cy - s * 0.3f), new PointF(x1, cy - s * 0.15f), new PointF(x1 - s * 0.15f, cy) });
                        g.DrawLine(accent, x1, cy + s * 0.18f, x0, cy + s * 0.18f);
                        g.DrawLines(accent, new[] { new PointF(x0 + s * 0.15f, cy + s * 0.03f), new PointF(x0, cy + s * 0.18f), new PointF(x0 + s * 0.15f, cy + s * 0.33f) });
                        break;
                    case RibbonGlyph.Merge:
                        g.DrawLines(pen, new[] { new PointF(x0, y0), new PointF(cx, cy), new PointF(x0, y1) });
                        g.DrawLine(accent, cx, cy, x1, cy);
                        g.DrawLines(accent, new[] { new PointF(x1 - s * 0.15f, cy - s * 0.15f), new PointF(x1, cy), new PointF(x1 - s * 0.15f, cy + s * 0.15f) });
                        break;
                    case RibbonGlyph.Folder:
                        g.DrawLines(pen, new[] { new PointF(x0, y1), new PointF(x0, y0 + s * 0.08f), new PointF(cx - s * 0.08f, y0 + s * 0.08f),
                                                 new PointF(cx + s * 0.02f, y0 + s * 0.2f), new PointF(x1, y0 + s * 0.2f), new PointF(x1, y1), new PointF(x0, y1) });
                        break;
                    case RibbonGlyph.Document:
                        g.DrawLines(pen, new[] { new PointF(x0 + s * 0.08f, y0), new PointF(cx + s * 0.12f, y0), new PointF(x1 - s * 0.08f, y0 + s * 0.2f),
                                                 new PointF(x1 - s * 0.08f, y1), new PointF(x0 + s * 0.08f, y1), new PointF(x0 + s * 0.08f, y0) });
                        g.DrawLine(accent, x0 + s * 0.22f, cy, x1 - s * 0.22f, cy);
                        g.DrawLine(accent, x0 + s * 0.22f, cy + s * 0.16f, x1 - s * 0.22f, cy + s * 0.16f);
                        break;
                    case RibbonGlyph.History:
                        g.DrawArc(pen, x0, y0, x1 - x0, y1 - y0, 200, 300);
                        g.DrawLines(accent, new[] { new PointF(cx, y0 + s * 0.2f), new PointF(cx, cy), new PointF(cx + s * 0.16f, cy + s * 0.12f) });
                        g.DrawLines(pen, new[] { new PointF(x0 - s * 0.02f, cy - s * 0.18f), new PointF(x0 + s * 0.04f, cy - s * 0.02f), new PointF(x0 + s * 0.2f, cy - s * 0.1f) });
                        break;
                    case RibbonGlyph.Panel:
                        g.DrawRectangle(pen, x0, y0, x1 - x0, y1 - y0);
                        g.FillRectangle(accentFill, x1 - (x1 - x0) * 0.35f, y0, (x1 - x0) * 0.35f, y1 - y0);
                        break;
                    case RibbonGlyph.Eye:
                        g.DrawArc(pen, x0, cy - s * 0.3f, x1 - x0, s * 0.6f, 200, 140);
                        g.DrawArc(pen, x0, cy - s * 0.3f, x1 - x0, s * 0.6f, 20, 140);
                        g.FillEllipse(accentFill, cx - s * 0.12f, cy - s * 0.12f, s * 0.24f, s * 0.24f);
                        break;
                    case RibbonGlyph.Palette:
                        g.DrawEllipse(pen, x0, y0, x1 - x0, y1 - y0);
                        using (SolidBrush c1 = new SolidBrush(Color.FromArgb(230, 80, 70))) g.FillEllipse(c1, cx - s * 0.2f, y0 + s * 0.12f, s * 0.14f, s * 0.14f);
                        using (SolidBrush c2 = new SolidBrush(Color.FromArgb(250, 200, 60))) g.FillEllipse(c2, cx + s * 0.06f, y0 + s * 0.12f, s * 0.14f, s * 0.14f);
                        using (SolidBrush c3 = new SolidBrush(Color.FromArgb(70, 190, 110))) g.FillEllipse(c3, x0 + s * 0.12f, cy, s * 0.14f, s * 0.14f);
                        g.FillEllipse(accentFill, cx + s * 0.1f, cy + s * 0.04f, s * 0.14f, s * 0.14f);
                        break;
                    case RibbonGlyph.Help:
                        g.DrawEllipse(pen, x0, y0, x1 - x0, y1 - y0);
                        using (Font font = new Font("Segoe UI", s * 0.42f, FontStyle.Bold, GraphicsUnit.Pixel))
                        using (StringFormat format = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                            g.DrawString("?", font, accentFill, new RectangleF(r.X, r.Y + s * 0.02f, s, s), format);
                        break;
                    case RibbonGlyph.Server:
                        g.DrawRectangle(pen, x0, y0, x1 - x0, (y1 - y0) * 0.4f);
                        g.DrawRectangle(pen, x0, cy + s * 0.08f, x1 - x0, (y1 - y0) * 0.4f);
                        g.FillEllipse(accentFill, x0 + s * 0.1f, y0 + s * 0.1f, s * 0.1f, s * 0.1f);
                        g.FillEllipse(accentFill, x0 + s * 0.1f, cy + s * 0.18f, s * 0.1f, s * 0.1f);
                        break;
                    case RibbonGlyph.Convert:
                        g.DrawArc(pen, x0, y0, x1 - x0, y1 - y0, 200, 150);
                        g.DrawArc(accent, x0, y0, x1 - x0, y1 - y0, 20, 150);
                        g.DrawLines(pen, new[] { new PointF(x1 - s * 0.05f, y0 + s * 0.08f), new PointF(x1 - s * 0.05f, cy - s * 0.1f), new PointF(x1 - s * 0.24f, cy - s * 0.1f) });
                        g.DrawLines(accent, new[] { new PointF(x0 + s * 0.05f, y1 - s * 0.08f), new PointF(x0 + s * 0.05f, cy + s * 0.1f), new PointF(x0 + s * 0.24f, cy + s * 0.1f) });
                        break;
                    case RibbonGlyph.Ruler:
                        {
                            Matrix saved = g.Transform;
                            g.TranslateTransform(cx, cy); g.RotateTransform(-35);
                            g.DrawRectangle(pen, -s * 0.38f, -s * 0.12f, s * 0.76f, s * 0.24f);
                            for (int i = 1; i < 6; i++)
                            {
                                float x = -s * 0.38f + i * s * 0.127f;
                                g.DrawLine(accent, x, -s * 0.12f, x, i % 2 == 0 ? 0 : -s * 0.04f);
                            }
                            g.Transform = saved;
                            break;
                        }
                    default:
                        {
                            using (GraphicsPath path = GearheadTheme.RoundedRectangle(new RectangleF(x0, y0, x1 - x0, y1 - y0), s * 0.12f))
                                g.DrawPath(pen, path);
                            g.FillEllipse(accentFill, cx - s * 0.1f, cy - s * 0.1f, s * 0.2f, s * 0.2f);
                            break;
                        }
                }
            }
        }
        private static PointF Mid(PointF a, PointF b)
        {
            return new PointF((a.X + b.X) / 2, (a.Y + b.Y) / 2);
        }
    }
}
