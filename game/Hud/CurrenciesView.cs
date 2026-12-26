using System.Globalization;
using Godot;
using TheLastGate.State;

namespace TheLastGate.Hud;

public partial class CurrenciesView : Control
{
    private const string StrongholdName = "Stronghold";
    private const string CasinoName = "Casino";
    private const string ContractName = "Contract";

    public override void _Ready()
    {
        var frame = GetNode<Control>("Frame");
        frame.MinimumSizeChanged += () => Size = Size with { Y = frame.GetCombinedMinimumSize().Y };
    }

    public void Show(PlayerState player)
    {
        GetNode<Label>("%Money").Text = Currencies.MoneyText(player.Gold);
        ShowPoints("Stronghold", StrongholdName, player.BlackStrongholdPoints);
        ShowPoints("Casino", CasinoName, player.Tokens);
        ShowPoints("Contract", ContractName, player.OsirisPoints);
    }

    // The MyV2 server sends none of these points yet, so a row stays hidden until it has some.
    private void ShowPoints(string row, string shownName, int points)
    {
        GetNode<CanvasItem>($"Frame/Rows/{row}Row").Visible = points != 0;
        GetNode<Label>($"%{row}Name").Text = Currencies.RowName(shownName, points);
        GetNode<Label>($"%{row}").Text = points.ToString(CultureInfo.InvariantCulture);
    }
}
