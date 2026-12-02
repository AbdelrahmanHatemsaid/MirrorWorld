using MirrorWorld.Core;
using MirrorWorld.Rendering;
using OpenTK.Mathematics;

namespace MirrorWorld.Player;

public sealed class CharacterRenderer
{
    private const float WalkFrameRate = 8f;
    private const float IdleFrameRate = 2f;
    private const float MoveThreshold = 5f;
    private const float AirThreshold = 15f;

    public void Draw(SpriteBatch batch, Texture2D charactersTexture, Character character)
    {
        ArgumentNullException.ThrowIfNull(batch);
        ArgumentNullException.ThrowIfNull(charactersTexture);
        ArgumentNullException.ThrowIfNull(character);

        int row = character.World == WorldId.Real ? 0 : 1;
        int col = SelectAnimationColumn(character);
        SpriteRegion region = charactersTexture.GetGridRegion(col, row);
        if (!character.FacingRight)
        {
            region = new SpriteRegion(region.U1, region.VBottom, region.U0, region.VTop);
        }

        float size = GameConstants.TileSize;
        Box2 bounds = character.Bounds;
        float drawX = bounds.Center.X - size * 0.5f;
        float drawY = character.World == WorldId.Real ? bounds.Min.Y : -bounds.Max.Y;

        batch.Draw(charactersTexture, new Vector2(drawX, drawY), new Vector2(size, size), region, Color4.White);
    }

    private static int SelectAnimationColumn(Character character)
    {
        float signedVelY = character.Velocity.Y * character.GravitySign;
        if (!character.IsGrounded)
        {
            return signedVelY >= -AirThreshold ? 4 : 5;
        }

        if (MathF.Abs(character.Velocity.X) > MoveThreshold)
        {
            int walkFrame = (int)(character.AnimationTime * WalkFrameRate) % 2;
            return 2 + walkFrame;
        }

        return (int)(character.AnimationTime * IdleFrameRate) % 2;
    }
}
