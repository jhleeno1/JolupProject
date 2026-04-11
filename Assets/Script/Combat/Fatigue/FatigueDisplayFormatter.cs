public static class FatigueDisplayFormatter
{
    public static string FormatTokenValue(int tokenValue)
    {
        if (tokenValue % 2 == 0)
        {
            return (tokenValue / 2).ToString();
        }

        int wholePart = tokenValue / 2;
        return tokenValue < 0 && wholePart == 0
            ? "-0.5"
            : $"{wholePart}.5";
    }
}
