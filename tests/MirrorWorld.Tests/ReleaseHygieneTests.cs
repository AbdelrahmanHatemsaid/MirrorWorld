using MirrorWorld.Core;
using MirrorWorld.Game;
using MirrorWorld.World;

namespace MirrorWorld.Tests;

public class ReleaseHygieneTests
{
    [Fact]
    public void GameResources_LevelPaths_AllLoadCleanly()
    {
        Assert.Equal(4, GameResources.LevelPaths.Length);
        for (int i = 1; i <= GameResources.LevelPaths.Length; i++)
        {
            LevelData level = LevelLoader.LoadFromFile(GameResources.GetLevelPath(i));
            Assert.Equal(i, level.Id);
        }
    }

    [Fact]
    public void GameContext_DisposeResources_IsIdempotentAndHandlesMultipleCalls()
    {
        var context = new GameContext();
        int disposeCalls = 0;
        var resource = new CountingDisposable(() => disposeCalls++);

        context.RegisterDisposable(resource);
        context.DisposeResources();
        context.DisposeResources();

        Assert.Equal(1, disposeCalls);
    }

    [Fact]
    public void AllSourceFiles_StayStrictlyUnder200Lines()
    {
        string? repoRoot = FindRepoRoot();
        Assert.NotNull(repoRoot);

        string srcDir = Path.Combine(repoRoot, "src");
        string[] csFiles = Directory.GetFiles(srcDir, "*.cs", SearchOption.AllDirectories)
            .Where(p => !p.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase))
            .Where(p => !p.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase))
            .ToArray();

        Assert.NotEmpty(csFiles);
        foreach (string file in csFiles)
        {
            int lineCount = File.ReadAllLines(file).Length;
            Assert.True(lineCount < 200, $"{Path.GetFileName(file)} has {lineCount} lines (limit < 200).");
        }
    }

    private static string? FindRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            if (File.Exists(Path.Combine(dir.FullName, "MirrorWorld.sln")))
            {
                return dir.FullName;
            }
            dir = dir.Parent;
        }
        return null;
    }

    private sealed class CountingDisposable : IDisposable
    {
        private readonly Action _onDispose;
        public CountingDisposable(Action onDispose) => _onDispose = onDispose;
        public void Dispose() => _onDispose();
    }
}
