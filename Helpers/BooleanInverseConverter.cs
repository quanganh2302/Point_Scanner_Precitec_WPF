using System;
using System.Globalization;
using System.Windows.Data;

public class BooleanInverseConverter : IValueConverter
{
    public static readonly BooleanInverseConverter Instance = new();
    public object Convert(object value, Type t, object p, CultureInfo c) => value is bool b ? !b : value;
    public object ConvertBack(object value, Type t, object p, CultureInfo c) => value is bool b ? !b : value;
}
