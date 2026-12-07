// Vẽ biểu tượng app.ico (16 đến 256 px) cho file exe.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;

static class MakeIcon
{
    // Hình vẽ ở src\Glyph.cs (dùng chung với biểu tượng khay): nét hình học khớp điểm ảnh, không dùng phông chữ.
    static Bitmap Draw(int s) { return HaKey.Glyph.Draw(s, true, true); }

    static byte[] Dib(Bitmap bmp)
    {
        int s = bmp.Width;
        var ms = new MemoryStream(); var w = new BinaryWriter(ms);
        int maskRow = ((s + 31) / 32) * 4;
        w.Write(40); w.Write(s); w.Write(s * 2); w.Write((short)1); w.Write((short)32); w.Write(0);
        w.Write(s * s * 4 + maskRow * s); w.Write(0); w.Write(0); w.Write(0); w.Write(0);
        for (int y = s - 1; y >= 0; y--)
            for (int x = 0; x < s; x++) { Color c = bmp.GetPixel(x, y); w.Write(c.B); w.Write(c.G); w.Write(c.R); w.Write(c.A); }
        w.Write(new byte[maskRow * s]);
        return ms.ToArray();
    }

    static int Main(string[] args)
    {
        // Đủ các cỡ Windows dùng ở độ phóng 100-200% (màn hình nền, thanh tác vụ, Start, Explorer)
        int[] sizes = { 16, 20, 24, 32, 40, 48, 64, 96, 128, 256 };
        var images = new List<byte[]>();
        foreach (int s in sizes)
        {
            using (Bitmap b = Draw(s))
            {
                if (s == 256) { var ms = new MemoryStream(); b.Save(ms, ImageFormat.Png); images.Add(ms.ToArray()); }
                else images.Add(Dib(b));
            }
        }
        using (var w = new BinaryWriter(File.Create(args[0])))
        {
            w.Write((short)0); w.Write((short)1); w.Write((short)sizes.Length);
            int offset = 6 + 16 * sizes.Length;
            for (int i = 0; i < sizes.Length; i++)
            {
                w.Write((byte)(sizes[i] >= 256 ? 0 : sizes[i])); w.Write((byte)(sizes[i] >= 256 ? 0 : sizes[i]));
                w.Write((byte)0); w.Write((byte)0); w.Write((short)1); w.Write((short)32);
                w.Write(images[i].Length); w.Write(offset);
                offset += images[i].Length;
            }
            foreach (byte[] img in images) w.Write(img);
        }
        using (Bitmap b = Draw(256)) b.Save(Path.ChangeExtension(args[0], ".png"), ImageFormat.Png);
        return 0;
    }
}
