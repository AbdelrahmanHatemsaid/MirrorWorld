using MirrorWorld.Core;
using MirrorWorld.Game;
using MirrorWorld.Rendering;

namespace MirrorWorld.Tests;

public class GameStateAndHudTests
{
    [Fact]
    public void BitmapFont_GetGlyphRegion_MapsSpaceZeroAndLettersOn16x6Grid()
    {
        // font.png is 256x96 (16 cols x 6 rows of 16x16 glyphs)
        SpriteRegion space = BitmapFont.GetGlyphRegion(' ', 256, 96);
        Assert.Equal(SpriteRegion.FromGrid(256, 96, 0, 0, 16), space);

        // '0' = ASCII 48 -> index 16 -> col 0, row 1
        SpriteRegion zero = BitmapFont.GetGlyphRegion('0', 256, 96);
        Assert.Equal(SpriteRegion.FromGrid(256, 96, 0, 1, 16), zero);

        // 'A' = ASCII 65 -> index 33 -> col 1, row 2
        SpriteRegion letterA = BitmapFont.GetGlyphRegion('A', 256, 96);
        Assert.Equal(SpriteRegion.FromGrid(256, 96, 1, 2, 16), letterA);
    }

    [Fact]
    public void BitmapFont_MeasureWidth_ScalesLinearlyWithTextAndScale()
    {
        float single = BitmapFont.MeasureWidth("ABCD", 1.0f);
        float doubled = BitmapFont.MeasureWidth("ABCD", 2.0f);

        Assert.Equal(4 * 16f * BitmapFont.AdvanceRatio, single, 3);
        Assert.Equal(single * 2f, doubled, 3);
        Assert.Equal(0f, BitmapFont.MeasureWidth(string.Empty));
    }

    [Fact]
    public void HudRenderer_FormatStatusText_MatchesPlanFormat()
    {
        Assert.Equal("Level 3 - key 0/1", HudRenderer.FormatStatusText(3, keyCollected: false));
        Assert.Equal("Level 3 - key 1/1", HudRenderer.FormatStatusText(3, keyCollected: true));
    }

    [Fact]
    public void GameStateManager_TransitionsBetweenScreensAndDisposesScreensCleanly()
    {
        var context = new GameContext();
        var menu = new StubScreen();
        var playing = new StubScreen();
        var outcome = new StubScreen();

        menu.Next = playing;
        playing.Next = outcome;

        using var manager = new GameStateManager(_ => menu);
        manager.Init(context);
        Assert.Same(menu, manager.CurrentScreen);

        manager.Update(0.016f, context);
        Assert.Same(playing, manager.CurrentScreen);
        Assert.True(menu.Disposed);
        Assert.False(playing.Disposed);

        manager.Update(0.016f, context);
        Assert.Same(outcome, manager.CurrentScreen);
        Assert.True(playing.Disposed);

        manager.Render(context);
        Assert.Equal(1, outcome.RenderCount);

        manager.Dispose();
        Assert.True(outcome.Disposed);
    }

    private sealed class StubScreen : IGameScreen, IDisposable
    {
        public IGameScreen? Next { get; set; }
        public bool Disposed { get; private set; }
        public int RenderCount { get; private set; }

        public IGameScreen Update(float dt, GameContext c) => Next ?? this;
        public void Render(GameContext c) => RenderCount++;
        public void Dispose() => Disposed = true;
    }
}
