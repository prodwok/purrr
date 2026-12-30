// Self-check. build.cmd runs it; pass a folder to also save the cat as PNGs at several screen sizes.
using System;
using System.Drawing;
using System.IO;

static class Check
{
    static int Main(string[] args)
    {
        var eye = new PointF(34, -64);
        foreach (var m in new[] { new PointF(5000, -64), new PointF(-5000, 3000), new PointF(34, -9000), eye, new PointF(40, -60) })
        {
            PointF p = Cat.Look(eye, m);
            float dx = m.X - eye.X, dy = m.Y - eye.Y;
            if (!(p.X * p.X + p.Y * p.Y <= 9.01f * 9.01f)) return Fail("pupil leaves the eye", m);
            if (p.X * dx < 0 || p.Y * dy < 0 || Math.Abs(p.X * dy - p.Y * dx) > 1) return Fail("pupil looks the wrong way", m);
        }
        if (args.Length > 0)
            foreach (var z in new[] { new Size(1920, 1080), new Size(3440, 1440), new Size(1080, 1920) })
                using (var b = new Bitmap(z.Width, z.Height))
                using (Graphics g = Graphics.FromImage(b))
                {
                    Cat.Draw(g, new Rectangle(Point.Empty, z), new Point(z.Width, 0));
                    b.Save(Path.Combine(args[0], z.Width + "x" + z.Height + ".png"));
                }
        Console.WriteLine("check ok");
        return 0;
    }

    static int Fail(string why, PointF mouse) { Console.WriteLine("FAIL: " + why + " at " + mouse); return 1; }
}
