using TSQR.Communities.Domain.ValueObjects;

namespace TSQR.Communities.Tests;

public class SlugGeneratorTests
{
    [Theory]
    [InlineData("Foo Bar", "foo-bar")]
    [InlineData("  --Hello,   World!! -- ", "hello-world")]
    [InlineData("A--B__C", "a-b-c")]
    [InlineData("100% Café", "100-cafe")]
    [InlineData("München", "munchen")]
    [InlineData("София", "софия")]
    [InlineData("東京", "東京")]
    public void Generate_NormalizesNames(string value, string expected)
    {
        Assert.Equal(expected, SlugGenerator.Generate(value));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("!!!")]
    [InlineData("---")]
    public void Generate_RejectsNamesWithoutLettersOrDigits(string value)
    {
        Assert.Throws<ArgumentException>(() => SlugGenerator.Generate(value));
    }

    [Fact]
    public void Generate_TruncatesToMaximumLength()
    {
        var value = new string('a', SlugGenerator.MaxLength + 50);

        var slug = SlugGenerator.Generate(value);

        Assert.Equal(SlugGenerator.MaxLength, slug.Length);
    }

    [Fact]
    public void Generate_DoesNotLeaveTrailingSeparatorAfterTruncation()
    {
        var value = new string('a', SlugGenerator.MaxLength - 1) + " b";

        var slug = SlugGenerator.Generate(value);

        Assert.Equal(SlugGenerator.MaxLength - 1, slug.Length);
        Assert.False(slug.EndsWith('-'));
    }
}
