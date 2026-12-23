using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace StayAwake
{
    /// <summary>Draws the tray icon: a steaming coffee cup when active, an empty grey cup when paused.</summary>
    public static class CupIcon
    {
        public static Icon Create(int size, bool active)
        {
            using (Bitmap bmp = new Bitmap(size, size))
            {
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.Clear(Color.Transparent);
                    float k = size / 16f;
                    g.ScaleTransform(k, k);

                    Color line = active ? Color.FromArgb(90, 45, 10) : Color.FromArgb(150, 150, 150);
                    Color fill = active ? Color.FromArgb(240, 150, 40) : Color.FromArgb(0, 0, 0, 0);

                    using (GraphicsPath body = new GraphicsPath())
                    using (Pen pen = new Pen(line, 1.3f))
                    using (Brush brush = new SolidBrush(fill))
                    {
                        body.AddLine(1.5f, 6.5f, 11f, 6.5f);
                        body.AddLine(11f, 6.5f, 10f, 13.5f);
                        body.AddLine(10f, 13.5f, 2.5f, 13.5f);
                        body.CloseFigure();
                        g.FillPath(brush, body);
                        g.DrawPath(pen, body);
                        g.DrawArc(pen, 9.2f, 7.6f, 4.8f, 4.2f, -90, 180); // handle
                        g.DrawLine(pen, 0.8f, 15f, 12f, 15f);             // saucer
                    }

                    if (active)
                    {
                        using (Pen steam = new Pen(Color.FromArgb(235, 235, 235), 1.1f))
                        using (Pen shadow = new Pen(Color.FromArgb(120, 60, 60, 60), 2.2f))
                        {
                            foreach (float x in new float[] { 4.5f, 8f })
                            {
                                PointF[] wave = { new PointF(x, 5f), new PointF(x - 1f, 3.6f), new PointF(x + 0.8f, 2.2f), new PointF(x, 0.6f) };
                                g.DrawCurve(shadow, wave);
                                g.DrawCurve(steam, wave);
                            }
                        }
                    }
                }
                IntPtr h = bmp.GetHicon();
                Icon icon = (Icon)Icon.FromHandle(h).Clone();
                Native.DestroyIcon(h);
                return icon;
            }
        }
    }
}
