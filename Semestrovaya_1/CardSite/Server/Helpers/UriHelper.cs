namespace CardSite.Server.Helpers;

public static class UriHelper
{
    public static string? ResolveSafePath(
        string relativePath,
        string rootDirectory)
    {
        string root = Path.GetFullPath(rootDirectory);

        string candidate = Path.GetFullPath(
            Path.Combine(
                root,
                relativePath.Replace('/', Path.DirectorySeparatorChar)));
        
        string rootWithSeparator =
            root.EndsWith(Path.DirectorySeparatorChar)
                ? root
                : root + Path.DirectorySeparatorChar;

        bool insideRoot =
            candidate.StartsWith(
                rootWithSeparator,
                StringComparison.OrdinalIgnoreCase)
            ||
            string.Equals(
                candidate,
                root,
                StringComparison.OrdinalIgnoreCase);

        return insideRoot ? candidate : null;
    }
}