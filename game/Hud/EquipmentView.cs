using Godot;
using TheLastGate.State;

namespace TheLastGate.Hud;

public partial class EquipmentView : Control
{
    public ClickArea SwapSetButton => GetNode<ClickArea>("%SwapSetButton");

    public ItemSlotView Slot(WornSlot slot) => GetNode<ItemSlotView>("%" + slot);
}
