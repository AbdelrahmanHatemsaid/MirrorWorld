namespace MirrorWorld.Core;

public static class AssetLocator
{
    public static string Resolve(string relativePath)
    {
        if (Path.IsPathRooted(relativePath) && File.Exists(relativePath))
        {
            return relativePath;
        }

        string fromBase = Path.Combine(AppContext.BaseDirectory, relativePath);
        if (File.Exists(fromBase))
        {
            return fromBase;
        }

        string fromCwd = Path.Combine(Directory.GetCurrentDirectory(), relativePath);
        if (File.Exists(fromCwd))
        {
            return fromCwd;
        }

        throw new FileNotFoundException($"Asset not found: {relativePath}", fromBase);
    }
}
