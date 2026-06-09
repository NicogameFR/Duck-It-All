using System.Globalization;

// Met en forme les grands nombres de canards avec les unites du GDD :
// K = 10^3, M = 10^6, Md = 10^9, Bd = 10^12, Td = 10^15.
public static class NumberFormatter
{
    private static readonly (double value, string suffix)[] Scales =
    {
        (1e15, "Td"),
        (1e12, "Bd"),
        (1e9,  "Md"),
        (1e6,  "M"),
        (1e3,  "K"),
    };

    public static string Format(long n)
    {
        if (n < 0) return "-" + Format(-n);
        if (n < 1000) return n.ToString(CultureInfo.InvariantCulture);

        foreach (var s in Scales)
        {
            if (n >= s.value)
            {
                double v = n / s.value;
                return v.ToString("0.##", CultureInfo.InvariantCulture) + " " + s.suffix;
            }
        }
        return n.ToString(CultureInfo.InvariantCulture);
    }
}
