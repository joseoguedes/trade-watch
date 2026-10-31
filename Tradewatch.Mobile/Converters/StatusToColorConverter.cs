using System.Globalization;

namespace Tradewatch.Mobile.Converters;

// Same colours as the desktop app's MarketStatusToColorConverter.
public class StatusToColorConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value switch
        {
            MarketStatus.Open => Colors.LimeGreen,
            MarketStatus.PreMarket or MarketStatus.AfterHours => Colors.CornflowerBlue,
            MarketStatus.Holiday => Colors.Orange,
            _ => Colors.Gray,
        };

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotImplementedException();
}
