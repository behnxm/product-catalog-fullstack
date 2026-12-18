using System.Text.RegularExpressions;
using ProductCatalog.Domain.Common;
using ProductCatalog.Domain.Exceptions;

namespace ProductCatalog.Domain.ValueObjects;

public sealed partial class Slug : ValueObject
{
    public string Value { get; private set; } = string.Empty;

    private Slug()
    {
    }

    private Slug(string value)
    {
        Value = value;
    }

    public static Slug Create(string input)
    {
        if (string.IsNullOrWhiteSpace(input))
        {
            throw new DomainValidationException("Slug source text cannot be empty.");
        }

        var normalized = input.Trim().ToLowerInvariant();
        normalized = WhitespaceOrUnderscoreRegex().Replace(normalized, "-");
        normalized = InvalidSlugCharsRegex().Replace(normalized, string.Empty);
        normalized = DuplicateHyphenRegex().Replace(normalized, "-").Trim('-');

        if (string.IsNullOrWhiteSpace(normalized))
        {
            throw new DomainValidationException("Generated slug cannot be empty.");
        }

        if (normalized.Length > 200)
        {
            throw new DomainValidationException("Slug cannot exceed 200 characters.");
        }

        return new Slug(normalized);
    }

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Value;
    }

    public override string ToString() => Value;

    [GeneratedRegex(@"[\s_]+")]
    private static partial Regex WhitespaceOrUnderscoreRegex();

    [GeneratedRegex(@"[^a-z0-9\-]")]
    private static partial Regex InvalidSlugCharsRegex();

    [GeneratedRegex(@"-{2,}")]
    private static partial Regex DuplicateHyphenRegex();
}
