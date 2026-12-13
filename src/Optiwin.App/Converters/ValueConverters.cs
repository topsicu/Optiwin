using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;
using Optiwin.Core.Engine;
using Optiwin.Core.Models;
using Wpf.Ui.Controls;

namespace Optiwin.App.Converters;

public sealed class BoolToVisibilityConverter : IValueConverter
{
    public bool Invert { get; set; }

    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        var flag = value switch
        {
            bool b => b,
            int i => i > 0,
            long l => l > 0,
            _ => false
        };
        if (Invert) flag = !flag;
        return flag ? Visibility.Visible : Visibility.Collapsed;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        value is Visibility v && (Invert ? v != Visibility.Visible : v == Visibility.Visible);
}

public sealed class InverseBoolConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
        value is bool b ? !b : false;

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        value is bool b ? !b : false;
}

public sealed class RiskToBrushConverter : IValueConverter
{
    private static readonly SolidColorBrush SafeBrush = new(Color.FromRgb(0x16, 0xA3, 0x4A));
    private static readonly SolidColorBrush ModerateBrush = new(Color.FromRgb(0xD9, 0x77, 0x06));
    private static readonly SolidColorBrush AdvancedBrush = new(Color.FromRgb(0xDC, 0x26, 0x26));

    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        return value is RiskLevel risk
            ? risk switch
            {
                RiskLevel.Safe => SafeBrush,
                RiskLevel.Moderate => ModerateBrush,
                RiskLevel.Advanced => AdvancedBrush,
                _ => SafeBrush
            }
            : SafeBrush;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        Binding.DoNothing;
}

public sealed class LogSeverityToBrushConverter : IValueConverter
{
    private static readonly SolidColorBrush InfoBrush = new(Color.FromRgb(0x93, 0xC5, 0xFD));
    private static readonly SolidColorBrush SuccessBrush = new(Color.FromRgb(0x4A, 0xDE, 0x80));
    private static readonly SolidColorBrush WarningBrush = new(Color.FromRgb(0xFB, 0xBF, 0x24));
    private static readonly SolidColorBrush ErrorBrush = new(Color.FromRgb(0xF8, 0x71, 0x71));

    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        return value is LogSeverity sev
            ? sev switch
            {
                LogSeverity.Success => SuccessBrush,
                LogSeverity.Warning => WarningBrush,
                LogSeverity.Error => ErrorBrush,
                _ => InfoBrush
            }
            : InfoBrush;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        Binding.DoNothing;
}

public sealed class BytesToReadableConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is long bytes)
        {
            return CleanupEngine.FormatBytes(bytes);
        }
        return "0 B";
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        Binding.DoNothing;
}

public sealed class ReversibilityNoteConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        return value is Reversibility rev
            ? rev switch
            {
                Reversibility.FullBackup => "Fully reversible (auto-backed up to JSON before applying)",
                Reversibility.ReinstallViaStore => "Non-reversible via JSON (reinstallable from Microsoft Store)",
                Reversibility.DestructiveCleanup => "One-shot / non-reversible action",
                _ => string.Empty
            }
            : string.Empty;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        Binding.DoNothing;
}

public sealed class BoolToAppearanceConverter : IValueConverter
{
    public ControlAppearance TrueAppearance { get; set; } = ControlAppearance.Primary;
    public ControlAppearance FalseAppearance { get; set; } = ControlAppearance.Secondary;

    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
        value is bool b && b ? TrueAppearance : FalseAppearance;

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        Binding.DoNothing;
}
