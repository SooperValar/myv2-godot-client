using GdUnit4;
using TheLastGate.World;
using static GdUnit4.Assertions;

namespace TheLastGate.GodotTests.World;

[TestSuite]
public class GroundKindsTests
{
    [TestCase(551, 1)]
    [TestCase(35004, 1)]
    [TestCase(35720, 1)]
    [TestCase(35702, 2)]
    [TestCase(35960, 2)]
    [TestCase(35001, 3)]
    [TestCase(35752, 4)]
    [TestCase(35803, 5)]
    [TestCase(546, GroundKinds.PavedFloor)]
    [TestCase(37061, GroundKinds.PavedFloor)]
    [TestCase(37001, GroundKinds.OtherFloor)]
    [TestCase(35102, 6)]
    [TestCase(35401, 11)]
    [TestCase(35420, 1)]
    [TestCase(36200, 15)]
    [TestCase(37150, 16)]
    [TestCase(1118, 18)]
    [TestCase(1006, 19)]
    [TestCase(16673, 29)]
    [TestCase(1008, GroundKinds.OtherFloor)]
    [TestCase(0, GroundKinds.NoFloor)]
    public void IdOf_GivesTheShaderIdOfAFloor(int floorSprite, int id)
    {
        AssertThat((int)GroundKinds.IdOf(floorSprite)).IsEqual(id);
    }

    [TestCase(1, true)]
    [TestCase(5, true)]
    [TestCase(29, true)]
    [TestCase(30, false)]
    [TestCase(GroundKinds.NoFloor, false)]
    [TestCase(GroundKinds.OtherFloor, false)]
    [TestCase(GroundKinds.PavedFloor, false)]
    public void IsNatural_OnlyForTheGroundsTheShaderDraws(int id, bool natural)
    {
        AssertThat(GroundKinds.IsNatural((byte)id)).IsEqual(natural);
    }

    [TestCase(GroundKinds.PavedFloor, false, GroundKinds.LoosePaving)]
    [TestCase(GroundKinds.PavedFloor, true, GroundKinds.PavedFloor)]
    [TestCase(GroundKinds.OtherFloor, false, GroundKinds.OtherFloor)]
    [TestCase(GroundKinds.NoFloor, false, GroundKinds.NoFloor)]
    public void Settle_LaysPavingOutsideAnyPaved2x2BlockFlat(byte ground, bool inPavedBlock, byte settled) =>
        AssertThat(GroundKinds.Settle(ground, inPavedBlock)).IsEqual(settled);

    [TestCase]
    public void All_FitsTheShadersTablesBelowTheBuiltFloors()
    {
        AssertThat(GroundKinds.All.Count).IsLess(GroundPicture.GroundTableSize);
        AssertThat(GroundKinds.All.Select(kind => kind.Priority).Distinct().Count()).IsEqual(GroundKinds.All.Count);
    }

    [TestCase]
    public void Warp_RepeatsWithoutASeamAndStaysSmall()
    {
        var (shiftsU, shiftsV) = GroundWarp.Shifts;

        AssertThat(shiftsU.Length).IsEqual(GroundWarp.Side * GroundWarp.Side);
        AssertThat(shiftsU.Concat(shiftsV).Max(Math.Abs)).IsLess(0.2f);
        AssertThat(Math.Abs(shiftsU[0] - shiftsU[GroundWarp.Side - 1])).IsLess(0.01f);
    }
}
