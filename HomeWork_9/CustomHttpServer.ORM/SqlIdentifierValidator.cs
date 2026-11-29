using System.Text.RegularExpressions;

namespace CustomHttpServer.ORM;

public static class SqlIdentifierValidator
{
    private static readonly Regex IdentifierRegex =
        new(@"^[a-zA-Z_][a-zA-Z0-9_]*$", RegexOptions.Compiled);

    public static bool IsValid(string? identifier)
    {
        return !string.IsNullOrWhiteSpace(identifier)
               && IdentifierRegex.IsMatch(identifier);
    }

    public static string Validate(string identifier)
    {
        if (!IsValid(identifier))
        {
            throw new ArgumentException(
                $"Invalid SQL identifier: {identifier}",
                nameof(identifier));
        }

        return $"\"{identifier}\"";
    }
}