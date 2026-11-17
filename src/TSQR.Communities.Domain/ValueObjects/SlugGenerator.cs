using System.Globalization;
using System.Text;

namespace TSQR.Communities.Domain.ValueObjects;

/// <summary>
/// Produces URL-safe slugs. Letters and digits are preserved (including
/// non-ASCII scripts); accents are stripped and every run of punctuation or
/// whitespace collapses to a single hyphen.
/// </summary>
public static class SlugGenerator
{
    public const int MaxLength = 200;

    public static string Generate(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException("A name is required to generate a slug.", nameof(value));

        var normalized = value.Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(normalized.Length);
        var previousWasSeparator = false;

        foreach (var character in normalized)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(character) == UnicodeCategory.NonSpacingMark)
                continue;

            if (char.IsLetterOrDigit(character))
            {
                builder.Append(char.ToLowerInvariant(character));
                previousWasSeparator = false;
            }
            else if (builder.Length > 0 && !previousWasSeparator)
            {
                builder.Append('-');
                previousWasSeparator = true;
            }
        }

        var slug = builder.ToString().Trim('-');
        if (slug.Length == 0)
            throw new ArgumentException(
                "The name does not contain any letters or digits that can form a slug.",
                nameof(value));

        if (slug.Length > MaxLength)
            slug = slug[..MaxLength].TrimEnd('-');

        return slug;
    }
}
