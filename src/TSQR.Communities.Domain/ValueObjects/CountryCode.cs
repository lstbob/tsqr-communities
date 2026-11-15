namespace TSQR.Communities.Domain.ValueObjects;

/// <summary>
/// ISO 3166-1 alpha-2 country code. Persisted as two uppercase letters.
/// </summary>
public sealed class CountryCode : ValueObject
{
    public const int Length = 2;

    private CountryCode(string value) => Value = value;

    public string Value { get; }

    public static Result<CountryCode> Create(string? value)
    {
        var normalized = value?.Trim().ToUpperInvariant() ?? string.Empty;

        if (normalized.Length != Length || !normalized.All(char.IsAsciiLetter))
            return new ValidationError(
                nameof(CountryCode),
                "Country code must be exactly two ASCII letters.");

        return new CountryCode(normalized);
    }

    /// <summary>
    /// Derives a two-letter code from a free-text country name for quick
    /// registration, where the caller has not supplied a code.
    /// </summary>
    public static Result<CountryCode> FromName(string? name)
    {
        var letters = new string(
            (name ?? string.Empty)
                .Where(char.IsAsciiLetter)
                .Take(Length)
                .ToArray())
            .ToUpperInvariant();

        if (letters.Length != Length)
            return new ValidationError(
                nameof(CountryCode),
                "Could not derive a two-letter country code from the country name.");

        return new CountryCode(letters);
    }

    /// <summary>
    /// Rehydrates a code that was already validated when it was written.
    /// Throws if persisted data violates the invariant.
    /// </summary>
    public static CountryCode FromPersisted(string? value)
    {
        var result = Create(value);
        if (result.IsFailure)
            throw new InvalidOperationException($"Persisted country code '{value}' is invalid.");

        return result.Value;
    }

    protected override IEnumerable<object> GetEqualityComponents()
    {
        yield return Value;
    }

    public override string ToString() => Value;
}
