using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.IO;

namespace MaxaPCOff.App;

internal static class Ui
{
    public static Brush Res(string n) => (Brush)Application.Current.Resources[n];
    public static TextBlock Text(string s, double size = 14, bool dim = false, bool bold = false, Thickness margin = default) =>
        new() { Text = s, FontSize = size, Margin = margin, Foreground = Res(dim ? "Dim" : "Text"), FontWeight = bold ? FontWeights.SemiBold : FontWeights.Normal, VerticalAlignment = VerticalAlignment.Center };
    public static Button Button(string s, Action a) { var b = new Button { Content = s }; b.Click += (_, _) => a(); return b; }
    public static CheckBox Switch(string s, bool on, Action<bool> set) { var c = new CheckBox { Content = Text(s), IsChecked = on, Margin = new(0, 6, 0, 6) }; c.Click += (_, _) => set(c.IsChecked == true); return c; }
    public static Border Card(UIElement x) => new() { Child = x, Background = Res("Panel"), CornerRadius = new(12), Padding = new(16, 12, 16, 12), Margin = new(0, 0, 0, 12) };
    public static StackPanel Stack(params UIElement[] xs) { var p = new StackPanel(); foreach (var x in xs) p.Children.Add(x); return p; }
    public static WrapPanel Row(params UIElement[] xs) { var p = new WrapPanel(); foreach (var x in xs) p.Children.Add(x); return p; }

    public static WrapPanel Choice<T>(IEnumerable<(T Value, string Text)> items, T current, Action<T> set)
    {
        var p = new WrapPanel(); var group = Guid.NewGuid().ToString();
        foreach (var (v, t) in items) { var r = new RadioButton { Content = t, GroupName = group, IsChecked = Equals(v, current) }; r.Click += (_, _) => set(v); p.Children.Add(r); }
        return p;
    }

    public static ComboBox Menu<T>(IEnumerable<(T Value, string Text)> items, T current, Action<T> set)
    {
        var list = items.ToList(); var c = new ComboBox { Width = 260, HorizontalAlignment = HorizontalAlignment.Left };
        foreach (var x in list) c.Items.Add(x.Text);
        c.SelectedIndex = list.FindIndex(x => Equals(x.Value, current));
        c.SelectionChanged += (_, _) => { if (c.SelectedIndex >= 0) set(list[c.SelectedIndex].Value); };
        return c;
    }

    public static TextBox Number(int value, int min, int max, Action<int> set)
    {
        var b = new TextBox { Text = value.ToString(), Width = 70 };
        void Take() { if (int.TryParse(b.Text, out var n) && n >= min && n <= max) { if (n != value) { value = n; set(n); } } else b.Text = value.ToString(); }
        b.LostKeyboardFocus += (_, _) => Take(); b.KeyDown += (_, k) => { if (k.Key == System.Windows.Input.Key.Enter) Take(); };
        return b;
    }

    public static void Save(this Window w, string file)
    {
        var x = (FrameworkElement)w.Content; const double z = 1.5;
        var bmp = new RenderTargetBitmap((int)(x.ActualWidth * z), (int)(x.ActualHeight * z), 96 * z, 96 * z, PixelFormats.Pbgra32);
        bmp.Render(x); var e = new PngBitmapEncoder(); e.Frames.Add(BitmapFrame.Create(bmp)); using var f = File.Create(file); e.Save(f);
    }
}
