using System.Globalization;
using Avalonia.Data.Converters;

namespace TB.Converters;

public sealed class DateOnlyConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is DateOnly date)
        {
            return new DateTimeOffset(date.ToDateTime(TimeOnly.MinValue));
        }

        if (value is null)
        {
            return null;
        }

        return value;
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return value switch
        {
            DateTimeOffset dto => DateOnly.FromDateTime(dto.DateTime),
            DateTime dt => DateOnly.FromDateTime(dt),
            null when targetType == typeof(DateOnly?) => null,
            _ => null
        };
    }
}
