using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;
using DataVault.Core.Models;

namespace DataVault.App.Infrastructure;

/// <summary>Инверсия BooleanToVisibility: true → Collapsed, false → Visible.</summary>
public sealed class DataVaultInverseBooleanToVisibilityConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        return value is true ? Visibility.Collapsed : Visibility.Visible;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}

/// <summary>Непустая строка → Visible, пустая/null → Collapsed.</summary>
public sealed class DataVaultStringToVisibilityConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        return string.IsNullOrWhiteSpace(value as string) ? Visibility.Collapsed : Visibility.Visible;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}

/// <summary>Цвет «пилюли» статуса пакета: ConverterParameter="bg" или "fg".</summary>
public sealed class DataVaultBatchStatusToBrushConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        var status = value is RecognitionBatchStatus batchStatus ? batchStatus : RecognitionBatchStatus.Rejected;
        var background = string.Equals(parameter as string, "bg", StringComparison.OrdinalIgnoreCase);

        return status switch
        {
            RecognitionBatchStatus.Saved => DataVaultBrushCache.Get(background ? "#DCFCE7" : "#166534"),
            RecognitionBatchStatus.PartiallySaved => DataVaultBrushCache.Get(background ? "#FEF3C7" : "#92400E"),
            _ => DataVaultBrushCache.Get(background ? "#FEE2E2" : "#991B1B")
        };
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}

/// <summary>Цвет «пилюли» важности замечания: ConverterParameter="bg" или "fg".</summary>
public sealed class DataVaultSeverityToBrushConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        var severity = value is RecognitionIssueSeverity issueSeverity ? issueSeverity : RecognitionIssueSeverity.Error;
        var background = string.Equals(parameter as string, "bg", StringComparison.OrdinalIgnoreCase);

        return severity switch
        {
            RecognitionIssueSeverity.Warning => DataVaultBrushCache.Get(background ? "#FEF3C7" : "#92400E"),
            _ => DataVaultBrushCache.Get(background ? "#FEE2E2" : "#991B1B")
        };
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}

/// <summary>Цвет уверенности распознавания: ≥ 0,9 — зелёный, ≥ 0,8 — янтарный, ниже — красный.</summary>
public sealed class DataVaultConfidenceToBrushConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        var confidence = value is double number ? number : 0;
        var background = string.Equals(parameter as string, "bg", StringComparison.OrdinalIgnoreCase);

        if (confidence >= 0.9)
        {
            return DataVaultBrushCache.Get(background ? "#DCFCE7" : "#166534");
        }

        return confidence >= 0.8
            ? DataVaultBrushCache.Get(background ? "#FEF3C7" : "#92400E")
            : DataVaultBrushCache.Get(background ? "#FEE2E2" : "#991B1B");
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}

/// <summary>Кэш замороженных кистей по HEX-цвету.</summary>
public static class DataVaultBrushCache
{
    private static readonly Dictionary<string, SolidColorBrush> Cache = new(StringComparer.OrdinalIgnoreCase);

    public static SolidColorBrush Get(string hex)
    {
        if (Cache.TryGetValue(hex, out var brush))
        {
            return brush;
        }

        brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
        brush.Freeze();
        Cache[hex] = brush;
        return brush;
    }
}
