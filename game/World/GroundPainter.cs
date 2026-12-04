using System;
using System.Collections.Generic;
using System.Diagnostics;
using Godot;
using TheLastGate.Assets;
using TheLastGate.Profiling;

namespace TheLastGate.World;

// A tile where two grounds meet is painted here and shown under a key below zero, so the floor layer can keep telling
// tiles apart by number alone.
public sealed class GroundPainter(SpriteLoader sprites)
{
    public const int FirstPaintedKey = -1000;

    private const int SpriteSize = 32;
    private const int BytesPerPixel = 4;
    private const int MostPaintedTiles = 6000;
    private const int PaintsPerRefresh = 6;
    private const float LipDarkening = 0.7f;
    private const float BankShadowDarkening = 0.72f;
    private const int PaintsPerFrame = 64;
    private static readonly TimeSpan PaintTimePerRefresh = TimeSpan.FromMilliseconds(2);
    private static readonly TimeSpan PaintTimePerFrame = TimeSpan.FromMilliseconds(1.5);
    private static readonly Color LiftedTint = new(1.12f, 1.15f, 1.05f);

    private static readonly (byte Red, byte Green, byte Blue)[] BankColours =
        [(124, 100, 68), (98, 78, 54), (80, 63, 44), (64, 50, 36)];

    private static readonly (byte Red, byte Green, byte Blue)[] DeckEdgeColours =
        [(92, 60, 34), (68, 44, 26), (50, 32, 18)];

    private static readonly (byte Red, byte Green, byte Blue)[] CurbColours =
        [(176, 172, 164), (104, 100, 94), (78, 74, 70)];

    private readonly Dictionary<(int MapX, int MapY, long Neighbourhood), int> keysByTile = [];
    private readonly Dictionary<GroundKind, bool> kindHasArt = [];
    private readonly GroundKind?[] neighbourhood = new GroundKind?[GroundBlend.NeighbourhoodSize];
    private readonly Dictionary<int, ImageTexture> paintedTextures = [];
    private readonly Dictionary<int, Image?> pieceImages = [];
    private readonly Dictionary<int, byte[]?> piecePixels = [];
    private TimeSpan budgetSpent;
    private TimeSpan budgetTime = PaintTimePerRefresh;
    private int nextKey = FirstPaintedKey;
    private int paintsLeft = PaintsPerRefresh;

    public bool Enabled { get; set; } = true;

    // Only the time spent painting counts: a refresh does much other work around it.
    public bool HasBudget => paintsLeft > 0 && budgetSpent <= budgetTime;

    public bool LastWasPutOff { get; private set; }

    // Painting is spread over refreshes, so walking into new ground never stalls a frame: a tile over the budget shows
    // its plain ground until a later refresh paints it.
    public void StartRefresh() => StartBudget(PaintsPerRefresh, PaintTimePerRefresh);

    // Tiles put off during a refresh are painted over the following frames, a little in each.
    public void StartFrame() => StartBudget(PaintsPerFrame, PaintTimePerFrame);

    public int ShownFloor(int floorSprite, int mapX, int mapY, ReadOnlySpan<int> neighbourFloors)
    {
        LastWasPutOff = false;
        if (!Enabled || GroundKinds.Of(floorSprite) is not { } kind || !HasArt(kind))
        {
            return floorSprite;
        }

        long signature = 0;
        for (var cell = 0; cell < GroundBlend.NeighbourhoodSize; cell++)
        {
            var neighbour = GroundKinds.Of(neighbourFloors[cell]);
            neighbourhood[cell] = neighbour != null && HasArt(neighbour)
                ? neighbour
                : GroundKinds.Beside(neighbourFloors[cell], kind);
            signature = signature * (GroundKinds.All.Count + 3) + IndexOf(neighbourhood[cell]);
        }

        if (!GroundBlend.NeedsBlend(neighbourhood))
        {
            return GroundKinds.PieceFor(kind, mapX, mapY);
        }

        if (keysByTile.TryGetValue((mapX, mapY, signature), out var key))
        {
            return key;
        }

        if (!HasBudget)
        {
            LastWasPutOff = true;
            return GroundKinds.PieceFor(kind, mapX, mapY);
        }

        paintsLeft--;
        if (paintedTextures.Count >= MostPaintedTiles)
        {
            keysByTile.Clear();
            paintedTextures.Clear();
        }

        key = nextKey--;
        keysByTile[(mapX, mapY, signature)] = key;
        var paintStarted = Stopwatch.GetTimestamp();
        paintedTextures[key] = Paint(mapX, mapY);
        budgetSpent += Stopwatch.GetElapsedTime(paintStarted);
        return key;
    }

    private void StartBudget(int paints, TimeSpan time)
    {
        paintsLeft = paints;
        budgetTime = time;
        budgetSpent = TimeSpan.Zero;
    }

    public Texture2D? PaintedTexture(int key) => paintedTextures.GetValueOrDefault(key);

    public void Forget()
    {
        keysByTile.Clear();
        paintedTextures.Clear();
        pieceImages.Clear();
        piecePixels.Clear();
        kindHasArt.Clear();
    }

    private static int IndexOf(GroundKind? kind)
    {
        if (kind == GroundKinds.Deck)
        {
            return GroundKinds.All.Count + 1;
        }

        if (kind == GroundKinds.Paved)
        {
            return GroundKinds.All.Count + 2;
        }

        for (var kindIndex = 0; kindIndex < GroundKinds.All.Count; kindIndex++)
        {
            if (GroundKinds.All[kindIndex] == kind)
            {
                return kindIndex + 1;
            }
        }

        return 0;
    }

    private bool HasArt(GroundKind kind)
    {
        if (!kindHasArt.TryGetValue(kind, out var hasArt))
        {
            hasArt = PieceImage(kind.FirstPiece) != null;
            kindHasArt[kind] = hasArt;
        }

        return hasArt;
    }

    private ImageTexture Paint(int mapX, int mapY)
    {
        using var timing = Timings.Measure("world.ground.paint");
        var pixels = new byte[SpriteSize * SpriteSize * BytesPerPixel];
        foreach (var pixel in GroundBlend.Pixels(mapX, mapY, neighbourhood))
        {
            if (PiecePixels(GroundKinds.PieceFor(pixel.Kind, mapX, mapY)) is not { } piece)
            {
                continue;
            }

            var offset = (pixel.PixelY * SpriteSize + pixel.PixelX) * BytesPerPixel;
            if (pixel.Shade is GroundShade.BankWall or GroundShade.DeckEdge or GroundShade.CurbFace)
            {
                var colours = pixel.Shade switch
                {
                    GroundShade.BankWall => BankColours,
                    GroundShade.DeckEdge => DeckEdgeColours,
                    _ => CurbColours,
                };
                var bank = colours[Math.Min(pixel.Depth, colours.Length - 1)];
                (pixels[offset], pixels[offset + 1], pixels[offset + 2], pixels[offset + 3]) =
                    (bank.Red, bank.Green, bank.Blue, piece[offset + 3]);
                continue;
            }

            var (red, green, blue) = pixel.Shade switch
            {
                GroundShade.Plain => (1f, 1f, 1f),
                GroundShade.Lip => (LipDarkening, LipDarkening, LipDarkening),
                GroundShade.Lifted => (LiftedTint.R, LiftedTint.G, LiftedTint.B),
                GroundShade.BankShadow => (BankShadowDarkening, BankShadowDarkening, BankShadowDarkening),
                _ => throw new UnreachableException(),
            };
            pixels[offset] = Shaded(piece[offset], red);
            pixels[offset + 1] = Shaded(piece[offset + 1], green);
            pixels[offset + 2] = Shaded(piece[offset + 2], blue);
            pixels[offset + 3] = piece[offset + 3];
        }

        return ImageTexture.CreateFromImage(
            Image.CreateFromData(SpriteSize, SpriteSize, false, Image.Format.Rgba8, pixels));
    }

    private static byte Shaded(byte channel, float factor) => (byte)Math.Min(byte.MaxValue, channel * factor);

    private byte[]? PiecePixels(int spriteNumber)
    {
        if (!piecePixels.TryGetValue(spriteNumber, out var pixels))
        {
            var image = PieceImage(spriteNumber);
            pixels = image != null && image.GetWidth() == SpriteSize && image.GetHeight() == SpriteSize
                ? image.GetData()
                : null;
            piecePixels[spriteNumber] = pixels;
        }

        return pixels;
    }

    private Image? PieceImage(int spriteNumber)
    {
        if (!pieceImages.TryGetValue(spriteNumber, out var image))
        {
            image = sprites.GetTexture(spriteNumber)?.GetImage();
            if (image != null && image.GetFormat() != Image.Format.Rgba8)
            {
                image.Convert(Image.Format.Rgba8);
            }

            pieceImages[spriteNumber] = image;
        }

        return image;
    }
}
