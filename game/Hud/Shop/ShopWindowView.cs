using System.Linq;
using Godot;
using TheLastGate.Assets;
using TheLastGate.Items;
using TheLastGate.Procedural;
using TheLastGate.State;
using TheLastGate.Windows;

namespace TheLastGate.Hud.Shop;

// A merchant's or a reward shop's 62 items, a grave's loot in two pages, or what waits in the trash window.
// The scene is saved visible so it can be laid out in the editor; the game hides it until a shop opens.
[Tool]
public partial class ShopWindowView : Control
{
    private const string TrashCaption = "Trash";
    private const string ArmedTrashCaption = "Click again";

    private static readonly Color ArmedTint = new(3f, 1f, 1f);

    private static readonly int[] PreviewSprites =
        [5000, 5001, 5002, 5003, 5004, 5005, 5006, 5007, 5008, 5009, 5010, 5011, 16971, 16972, 16973];

    public ClickArea CloseButton => GetNode<ClickArea>("%CloseButton");

    public ClickArea TrashButton => GetNode<ClickArea>("%TrashButton/Click");

    public ClickArea PageButton => GetNode<ClickArea>("%PageButton/Click");

    private HudLabel Balance => GetNode<HudLabel>("%Balance");

    private HudLabel Price => GetNode<HudLabel>("%Price");

    public static bool Shows(ShopKind? kind) =>
        kind is ShopKind.Merchant or ShopKind.BlackStronghold or ShopKind.Casino or ShopKind.Contract
            or ShopKind.Experience or ShopKind.Trash or ShopKind.Bank or ShopKind.Grave;

    public static int SlotFor(ShopKind? kind, int gravePage, int cell) =>
        kind == ShopKind.Grave ? GravePages.SlotFor(gravePage, cell) : ShopClicks.SlotFor(cell);

    public ItemSlotView Cell(int cell) => GetNode<ItemSlotView>($"%Grid/Cell{cell}/Slot");

    public override void _Ready()
    {
        if (Engine.IsEditorHint())
        {
            PreviewInEditor();
            return;
        }

        Visible = false;
    }

    public void ShowItems(GameState state, int gravePage)
    {
        Visible = Shows(state.OpenShop);
        if (!Visible)
        {
            return;
        }

        GetNode<CanvasItem>("%TrashButton").Visible = state.OpenShop == ShopKind.Trash;
        var items = state.Shop.ShopItems;
        ShowPageButton(state.OpenShop == ShopKind.Grave, gravePage, GravePages.SecondPageCount(items));
        for (var cell = 0; cell < ShopClicks.Cells; cell++)
        {
            var slot = SlotFor(state.OpenShop, gravePage, cell);
            var item = slot < items.Length ? items[slot] : default;
            Cell(cell).Show(new ItemSlot(item.Sprite, 0, 0, 0), [], false, ItemMark.Shop(state.ItemTiers, slot));
        }
    }

    // The price follows the mouse and the held keys, so it is updated every frame.
    public void ShowText(GameState state, int? hoveredCell, int gravePage, bool buyingTen, bool trashArmed)
    {
        if (!Visible || state.OpenShop is not { } kind)
        {
            return;
        }

        if (kind == ShopKind.Trash)
        {
            ShowTrashText(state.Shop.ShopItems.Count(item => item.Sprite != 0), trashArmed);
            return;
        }

        Balance.Colour = TextColour.Yellow;
        Price.Colour = TextColour.Yellow;

        var items = state.Shop.ShopItems;
        var player = state.Player;
        string? price = null;
        if (player.HeldItem.Sprite != 0)
        {
            price = ShopText.Sell(kind, state.Shop.HeldItemPrice);
        }
        else if (hoveredCell is { } cell && SlotFor(kind, gravePage, cell) is var slot && slot < items.Length)
        {
            price = ShopText.Price(kind, items[slot].Price, buyingTen);
        }

        var balances = new ShopBalances(
            player.Gold,
            player.BlackStrongholdPoints,
            player.Tokens,
            player.OsirisPoints,
            player.Points);
        Price.Text = price ?? "";
        Balance.Text = ShopText.Balance(kind, items, balances) ?? "";
    }

    // On the backpack page the button is lit only when the second page holds something.
    private void ShowPageButton(bool shown, int page, int secondPageCount)
    {
        var button = GetNode<ProceduralButton>("%PageButton");
        button.Visible = shown;
        if (!shown)
        {
            return;
        }

        var text = button.GetNode<HudLabel>("Label");
        text.Text = GravePages.ButtonText(page, secondPageCount);
        text.Colour = page == 0 && secondPageCount == 0 ? TextColour.Dim : TextColour.Yellow;
    }

    private void ShowTrashText(int itemCount, bool armed)
    {
        var plural = itemCount == 1 ? "" : "s";
        Balance.Text = armed ? "This can't be undone!" : "Shift+click backpack items";
        Price.Text = armed ? $"Click again: destroy {itemCount} item{plural}" : $"to put them here ({itemCount})";
        Balance.Colour = armed ? TextColour.Red : TextColour.Yellow;
        Price.Colour = Balance.Colour;
        var button = GetNode<ProceduralButton>("%TrashButton");
        var caption = button.GetNode<HudLabel>("Label");
        caption.Text = armed ? ArmedTrashCaption : TrashCaption;
        caption.Colour = armed ? TextColour.Red : TextColour.Yellow;
        button.SelfModulate = armed ? ArmedTint : Colors.White;
    }

    // The slots belong to the item cell scene, so the editor would not save sample sprites set on them anyway.
    private void PreviewInEditor()
    {
        for (var cell = 0; cell < PreviewSprites.Length; cell++)
        {
            Cell(cell).PreviewSprite = PreviewSprites[cell];
        }
    }
}
