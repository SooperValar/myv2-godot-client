using System;
using Godot;

namespace TheLastGate.World;

// A soft shadow on the ground under each tree, falling a little down and right as the light comes from the top left.
// They are made here once rather than drawn, and shown under keys below zero like painted ground.
public static class TreeShadows
{
    public const int SmallKey = -500;
    public const int LargeKey = -501;

    private const int WideTree = 64;
    private const int TextureHeight = 32;
    private const float Darkest = 0.38f;
    private const float ShadowCentreRow = 25;

    private static ImageTexture? small;
    private static ImageTexture? large;

    public static int KeyFor(int objectSprite, Texture2D? objectTexture) =>
        !MapSpriteRules.IsTree(objectSprite) || objectTexture == null ? 0
        : objectTexture.GetWidth() >= WideTree ? LargeKey
        : SmallKey;

    public static Texture2D? Texture(int key) => key switch
    {
        SmallKey => small ??= Build(32, 11, 5),
        LargeKey => large ??= Build(64, 22, 8),
        _ => null,
    };

    private static ImageTexture Build(int width, float radiusAcross, float radiusDown)
    {
        var image = Image.CreateEmpty(width, TextureHeight, false, Image.Format.Rgba8);
        var centreX = width / 2f + 2;
        for (var pixelY = 0; pixelY < TextureHeight; pixelY++)
        {
            for (var pixelX = 0; pixelX < width; pixelX++)
            {
                var across = (pixelX + 0.5f - centreX) / radiusAcross;
                var down = (pixelY + 0.5f - ShadowCentreRow) / radiusDown;
                var fade = Math.Clamp(1 - (across * across + down * down), 0, 1);
                image.SetPixel(pixelX, pixelY, new Color(0, 0, 0, Darkest * fade * fade));
            }
        }

        return ImageTexture.CreateFromImage(image);
    }
}
