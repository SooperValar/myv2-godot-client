using System;
using Godot;
using TheLastGate.Assets;

namespace TheLastGate.Hud;

// An attribute's, skill's or stat's name: resting the mouse on it shows what it does and gives, in the item tooltips' look.
[Tool]
public partial class StatNameArea : ClickArea, IHudContextUser
{
    private IFontSet? fonts;

    public StatNameArea() => AddToGroup(HudContext.Group);

    public Func<ItemTooltipRequest?>? TooltipRequest { get; set; }

    public void ShowContext(HudContext context) => fonts = context.Fonts;

    public override void _Ready() => Theme ??= ItemTooltipView.OwnerTheme;

    public override string _GetTooltip(Vector2 atPosition) => TooltipRequest?.Invoke() != null ? "stat" : "";

    public override GodotObject? _MakeCustomTooltip(string forText) =>
        TooltipRequest != null && fonts != null ? ItemTooltipView.Create(TooltipRequest, fonts, GetViewport()) : null;
}
