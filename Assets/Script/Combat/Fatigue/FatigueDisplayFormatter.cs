public static class FatigueDisplayFormatter
{
    public static string FormatTokenValue(int tokenValue)
    {
        return tokenValue % 2 == 0
            ? (tokenValue / 2).ToString()
            : $"{tokenValue / 2}.5";
    }
}
