using System;
using Godot;
using TheLastGate.Assets;
using TheLastGate.State;

namespace TheLastGate.World;

// The natural ground of the whole view, drawn on the graphics card (ground_bake.gdshader) into one picture whenever the
// ground in view changes, and shown over the floor sprites with each tile's light (ground_show.gdshader). Tiles that
// are not natural ground stay clear in the picture, so their own floor sprites show.
public sealed class GroundPicture
{
    public const int AtlasSprite = 40400;
    public const int HighlightBit = 8;
    public const int SelectedBit = 16;

    private const string BakeShaderPath = "res://World/ground_bake.gdshader";
    private const string ShowShaderPath = "res://World/ground_show.gdshader";
    private const int BytesPerTile = 4;
    private const int BakedBytesPerTile = 2;
    private const int GroundTableSize = 32;
    private const int LiftsTrait = 1;
    private const int SunkenTrait = 2;
    private const int GroundByte = 2;
    private const int WallByte = 3;
    private const int HalfTile = IsometricProjection.TileSize / 2;
    private readonly ShaderMaterial bakeMaterial;
    private readonly SubViewport bakeViewport;
    private readonly byte[] bakedGrounds = new byte[WorldMap.Size * WorldMap.Size * BakedBytesPerTile];
    private readonly Sprite2D picture;

    private readonly byte[] tileBytes = new byte[WorldMap.Size * WorldMap.Size * BytesPerTile];
    private readonly Image tileImage;
    private readonly ImageTexture tileTexture;
    private bool bakeWanted = true;
    private (int X, int Y) bakedMapOrigin = (int.MinValue, int.MinValue);
    private bool tilesChanged = true;

    public GroundPicture(Node host, Node2D floorLayer, SpriteLoader sprites)
    {
        var (tileOriginX, tileOriginY) = IsometricProjection.TilePosition(0, 0);
        var (_, topRowY) = IsometricProjection.TilePosition(0, WorldMap.Size - 1);
        var origin = new Vector2(tileOriginX - HalfTile, topRowY - HalfTile);
        var size = new Vector2I(
            IsometricProjection.TileSize * WorldMap.Size,
            HalfTile * WorldMap.Size);
        Array.Fill(tileBytes, byte.MaxValue);
        tileImage = Image.CreateFromData(
            WorldMap.Size,
            WorldMap.Size,
            false,
            Image.Format.Rgba8,
            tileBytes);
        tileTexture = ImageTexture.CreateFromImage(tileImage);

        bakeMaterial = new ShaderMaterial { Shader = GD.Load<Shader>(BakeShaderPath) };
        bakeMaterial.SetShaderParameter("tiles", tileTexture);
        if (sprites.GetTexture(AtlasSprite) is { } atlas)
        {
            bakeMaterial.SetShaderParameter("atlas", atlas);
        }

        bakeMaterial.SetShaderParameter("warp", WarpTexture());
        bakeMaterial.SetShaderParameter("ground_priority", GroundTable(kind => kind.Priority));
        bakeMaterial.SetShaderParameter(
            "ground_traits",
            GroundTable(kind => (kind.Lifts ? LiftsTrait : 0) | (kind.Sunken ? SunkenTrait : 0)));
        bakeMaterial.SetShaderParameter("ground_count", GroundKinds.All.Count);
        bakeMaterial.SetShaderParameter("picture_origin", origin);
        bakeMaterial.SetShaderParameter("picture_size", (Vector2)size);
        bakeMaterial.SetShaderParameter("tile_origin", new Vector2(tileOriginX, tileOriginY));
        bakeMaterial.SetShaderParameter("view_size", WorldMap.Size);
        bakeViewport = new SubViewport
        {
            Size = size,
            TransparentBg = true,
            Disable3D = true,
            RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled,
            CanvasItemDefaultTextureFilter = Viewport.DefaultCanvasItemTextureFilter.Nearest,
        };
        bakeViewport.AddChild(new ColorRect { Size = size, Material = bakeMaterial });
        host.AddChild(bakeViewport);

        var showMaterial = new ShaderMaterial { Shader = GD.Load<Shader>(ShowShaderPath) };
        showMaterial.SetShaderParameter("tiles", tileTexture);
        showMaterial.SetShaderParameter("picture_origin", origin);
        showMaterial.SetShaderParameter("tile_origin", new Vector2(tileOriginX, tileOriginY));
        picture = new Sprite2D
        {
            Centered = false,
            Position = origin,
            Texture = bakeViewport.GetTexture(),
            Material = showMaterial,
            TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
        };
        floorLayer.AddChild(picture);
        Available = sprites.GetTexture(AtlasSprite) != null;
        picture.Visible = Available;
    }

    public bool Available { get; }

    public Node2D Node => picture;

    public void SetTile(int tileIndex, byte ground, float brightness, byte look, bool wallShade)
    {
        var offset = tileIndex * BytesPerTile;
        var light = (byte)Math.Clamp(Mathf.RoundToInt(brightness * byte.MaxValue), 0, byte.MaxValue);
        var wall = wallShade ? byte.MaxValue : byte.MinValue;
        if (tileBytes[offset] == light
            && tileBytes[offset + 1] == look
            && tileBytes[offset + 2] == ground
            && tileBytes[offset + 3] == wall)
        {
            return;
        }

        tileBytes[offset] = light;
        tileBytes[offset + 1] = look;
        tileBytes[offset + 2] = ground;
        tileBytes[offset + 3] = wall;
        tilesChanged = true;
    }

    // Uploads the tiles if any changed, and bakes the ground again if what lies in view changed.
    public void Commit(int mapOriginX, int mapOriginY)
    {
        if (!Available || !tilesChanged)
        {
            return;
        }

        tilesChanged = false;
        tileImage.SetData(WorldMap.Size, WorldMap.Size, false, Image.Format.Rgba8, tileBytes);
        tileTexture.Update(tileImage);
        var groundsChanged = bakeWanted || bakedMapOrigin != (mapOriginX, mapOriginY);
        for (var tileIndex = 0; tileIndex < WorldMap.Size * WorldMap.Size && !groundsChanged; tileIndex++)
        {
            groundsChanged = bakedGrounds[tileIndex * BakedBytesPerTile]
                != tileBytes[tileIndex * BytesPerTile + GroundByte]
                || bakedGrounds[tileIndex * BakedBytesPerTile + 1] != tileBytes[tileIndex * BytesPerTile + WallByte];
        }

        if (!groundsChanged)
        {
            return;
        }

        for (var tileIndex = 0; tileIndex < WorldMap.Size * WorldMap.Size; tileIndex++)
        {
            bakedGrounds[tileIndex * BakedBytesPerTile] = tileBytes[tileIndex * BytesPerTile + GroundByte];
            bakedGrounds[tileIndex * BakedBytesPerTile + 1] = tileBytes[tileIndex * BytesPerTile + WallByte];
        }

        bakedMapOrigin = (mapOriginX, mapOriginY);
        bakeWanted = false;
        bakeMaterial.SetShaderParameter("map_origin", new Vector2(mapOriginX, mapOriginY));
        bakeViewport.RenderTargetUpdateMode = SubViewport.UpdateMode.Once;
    }

    public void BakeAgain()
    {
        bakeWanted = true;
        tilesChanged = true;
    }

    private static int[] GroundTable(Func<GroundKind, int> valueOf)
    {
        var table = new int[GroundTableSize];
        for (var index = 0; index < GroundKinds.All.Count; index++)
        {
            table[index + 1] = valueOf(GroundKinds.All[index]);
        }

        return table;
    }

    private static ImageTexture WarpTexture()
    {
        var (shiftsU, shiftsV) = GroundWarp.Shifts;
        var side = GroundWarp.Side;
        var bytes = new byte[side * side * 2 * sizeof(float)];
        for (var cell = 0; cell < side * side; cell++)
        {
            BitConverter.TryWriteBytes(bytes.AsSpan(cell * 2 * sizeof(float)), shiftsU[cell]);
            BitConverter.TryWriteBytes(bytes.AsSpan(cell * 2 * sizeof(float) + sizeof(float)), shiftsV[cell]);
        }

        return ImageTexture.CreateFromImage(Image.CreateFromData(side, side, false, Image.Format.Rgf, bytes));
    }
}
