# Draws the MaxaPC-Off icon (variant 2, chosen on 26.12.2026): red tile, power sign with "M" inside; up to 20 px only the power sign.
# Run: powershell -ExecutionPolicy Bypass -File tools\make-icon.ps1
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
Add-Type -ReferencedAssemblies System.Drawing -TypeDefinition @'
using System; using System.Drawing; using System.Drawing.Drawing2D; using System.Drawing.Imaging; using System.IO;
public static class OffIcon {
  static Color C(int v) { return Color.FromArgb(255, (v >> 16) & 255, (v >> 8) & 255, v & 255); }
  static byte[] Png(int size) {
    using (var bmp = new Bitmap(size, size, PixelFormat.Format32bppArgb)) using (var g = Graphics.FromImage(bmp)) {
      g.SmoothingMode = SmoothingMode.AntiAlias; g.PixelOffsetMode = PixelOffsetMode.HighQuality; g.Clear(Color.Transparent);
      g.ScaleTransform(size / 100f, size / 100f);
      bool tiny = size <= 20, small = size <= 32; float m = small ? 5 : 7, t = small ? 1.3f : 1f; var box = new RectangleF(0, 0, 100, 100);
      using (var b = new LinearGradientBrush(box, C(0x8A0F18), C(0x4A0008), 90f)) using (var o = Round(3, 94, 22)) g.FillPath(b, o);
      using (var b = new LinearGradientBrush(box, C(0xFF5A50), C(0xC80E1C), 90f)) using (var o = Round(m, 100 - 2 * m, 19)) g.FillPath(b, o);
      using (var p = new Pen(Color.White, tiny ? 12f : 7f * t)) {
        p.StartCap = p.EndCap = LineCap.Round; p.LineJoin = LineJoin.Round;
        if (tiny) { g.DrawArc(p, 24, 28, 52, 52, -52, 284); g.DrawLine(p, 50, 20, 50, 50); }
        else { g.DrawArc(p, 18, 18, 64, 64, -62, 304); g.DrawLine(p, 50, 12, 50, 30); g.DrawLines(p, new[] { P(37, 63), P(37, 42), P(50, 54), P(63, 42), P(63, 63) }); }
      }
      using (var ms = new MemoryStream()) { bmp.Save(ms, ImageFormat.Png); return ms.ToArray(); }
    }
  }
  static GraphicsPath Round(float a, float w, float r) { var p = new GraphicsPath(); float d = 2 * r, e = a + w - d; p.AddArc(a, a, d, d, 180, 90); p.AddArc(e, a, d, d, 270, 90); p.AddArc(e, e, d, d, 0, 90); p.AddArc(a, e, d, d, 90, 90); p.CloseFigure(); return p; }
  static PointF P(float x, float y) { return new PointF(x, y); }
  public static void Ico(string path, int[] sizes) {
    using (var w = new BinaryWriter(File.Create(path))) {
      w.Write((short)0); w.Write((short)1); w.Write((short)sizes.Length); int off = 6 + 16 * sizes.Length; var im = new byte[sizes.Length][];
      for (int i = 0; i < sizes.Length; i++) { im[i] = Png(sizes[i]); byte s = (byte)(sizes[i] >= 256 ? 0 : sizes[i]); w.Write(s); w.Write(s); w.Write((short)0); w.Write((short)1); w.Write((short)32); w.Write(im[i].Length); w.Write(off); off += im[i].Length; }
      foreach (var b in im) w.Write(b);
    }
  }
}
'@
[OffIcon]::Ico((Join-Path $PSScriptRoot '..\src\MaxaPCOff.App\app.ico'), @(16, 20, 24, 32, 40, 48, 64, 128, 256))
