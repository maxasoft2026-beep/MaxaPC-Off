using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using MaxaPCOff.Core;

namespace MaxaPCOff.App;

/// <summary>The warning in the corner. It does not take the keyboard away from what the user is doing.</summary>
public sealed class WarnWindow : Window
{
    private readonly TextBlock _title = Ui.Text("", 19, bold: true), _text = Ui.Text("", 14, dim: true, margin: new(0, 6, 0, 14));

    public WarnWindow()
    {
        var a = App.Current;
        Title = "MaxaPC-Off"; WindowStyle = WindowStyle.None; AllowsTransparency = true; Background = Brushes.Transparent; Topmost = true; ShowInTaskbar = false; ShowActivated = false;
        SizeToContent = SizeToContent.Height; Width = 440;
        Content = new Border
        {
            Background = Ui.Res("Bg"), BorderBrush = Ui.Res("Red"), BorderThickness = new(2), CornerRadius = new(14), Padding = new(20, 16, 12, 10),
            Child = Ui.Stack(_title, _text, Ui.Row(Ui.Button(Loc.F("snooze", a.Settings.SnoozeMinutes), () => a.Do(() => a.Engine.Snooze(DateTime.Now))),
                Ui.Button(Loc.T(a.Engine.IsManual ? "cancel" : "skip"), () => a.Do(a.Engine.SkipNext)), Ui.Button(Loc.T("hide"), Hide)))
        };
        SizeChanged += (_, _) => { var r = SystemParameters.WorkArea; Left = r.Right - ActualWidth - 16; Top = r.Bottom - ActualHeight - 16; };
    }

    public void Refresh()
    {
        var a = App.Current; var at = a.Engine.FinalAt ?? a.Engine.Due; if (at is null) return;
        var left = at.Value - DateTime.Now; if (left < TimeSpan.Zero) left = TimeSpan.Zero;
        _title.Text = Loc.F(a.Settings.Action == PowerAction.ShutDown ? "warn.t" : "warn." + a.Settings.Action, left.ToString(@"m\:ss"));
        _text.Text = (a.Settings.Trial ? Loc.T("trialbar") + "\n" : "") + (a.Active.Count > 0 && a.Engine.FinalAt is null ? Loc.F("warn.busy", App.Names(a.Active)) : Loc.T("warn.save"));
    }
}
