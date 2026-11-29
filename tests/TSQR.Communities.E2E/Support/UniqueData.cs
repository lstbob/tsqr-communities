namespace TSQR.Communities.E2E.Support;

public static class UniqueData
{
    private const string ReservedCode = "BG";
    private static int _codeCounter = Random.Shared.Next(0, 676);

    public static string Name(string prefix) => $"{prefix} {Guid.NewGuid():N}"[..(prefix.Length + 13)];

    public static string CountryCode()
    {
        while (true)
        {
            var n = (int)((uint)Interlocked.Increment(ref _codeCounter) % 676);
            var code = $"{(char)('A' + n / 26)}{(char)('A' + n % 26)}";
            if (code != ReservedCode)
            {
                return code;
            }
        }
    }
}
