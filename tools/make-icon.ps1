# Draws the MaxaPC-Off icon: a round red button, "M" with "off" below; sizes up to 32 px have only "M".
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
      bool small = size <= 32;
      float r = small ? 5 : 9;
      using (var b = new LinearGradientBrush(new RectangleF(0, 0, 100, 100), C(0x8A0F18), C(0x4A0008), 90f)) g.FillEllipse(b, 2, 2, 96, 96);
      using (var b = new LinearGradientBrush(new RectangleF(0, 0, 100, 100), C(0xFF5A50), C(0xC80E1C), 90f)) g.FillEllipse(b, 2 + r, 2 + r, 96 - 2 * r, 96 - 2 * r);
      using (var p = new Pen(Color.White, small ? 11f : 8f)) {
        p.StartCap = p.EndCap = LineCap.Round; p.LineJoin = LineJoin.Round;
        g.DrawLines(p, small ? new[] { P(28, 70), P(28, 32), P(50, 54), P(72, 32), P(72, 70) } : new[] { P(32, 57), P(32, 26), P(50, 44), P(68, 26), P(68, 57) });
      }
      if (!small) using (var path = new GraphicsPath()) using (var f = new FontFamily("Segoe UI")) using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center }) {
        path.AddString("off", f, (int)FontStyle.Bold, 23, new PointF(50, 74), sf); g.FillPath(Brushes.White, path);
      }
      using (var ms = new MemoryStream()) { bmp.Save(ms, ImageFormat.Png); return ms.ToArray(); }
    }
  }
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
