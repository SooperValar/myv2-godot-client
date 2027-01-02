using TheLastGate.Hud.SkillTree;
using TheLastGate.Items;
using TheLastGate.Session;
using TheLastGate.State;
using TheLastGate.Stats;
using TheLastGate.Windows;
using TheLastGate.World;

namespace TheLastGate.Game;

public sealed class GameSession
{
    private readonly GameState state;

    public GameSession(GameState state)
    {
        this.state = state;
        TextWindows = new TextWindows(Pause);
        WaypointWindow = new WaypointWindow(Pause);
        UseQueue = new UseQueue(state.Chat);
        state.MessageOfTheDay.LineAdded += MessageOfTheDayLines.Add;
        state.TickEnded += EndTheTick;
        state.TargetChanged += UseQueue.TargetChanged;
        state.HeldItemChanged += () => GiveMore.HeldItemChanged(state.Player);
        state.ShopOpened += _ => CloseTheWindowsAShopReplaces();
        state.ShopClosedByServer += Pause.Start;
        state.WaypointListChanged += () => ShowWaypointList(state.WaypointList);
        state.AltarChanged += () => ShowAltar(state.Altar);
        state.WindowRequested += TextWindows.Show;
    }

    public WindowPause Pause { get; } = new();

    public TextWindows TextWindows { get; }

    public WaypointWindow WaypointWindow { get; }

    public AltarWindow AltarWindow { get; } = new();

    public SkillTreeWindow SkillTreeWindow { get; } = new();

    public OptionsWindow OptionsWindow { get; } = new();

    public WorldMapWindow WorldMapWindow { get; } = new();

    public PlannerWindow PlannerWindow { get; } = new();

    public MessageOfTheDayLines MessageOfTheDayLines { get; } = new();

    public SessionCurrencies SessionCurrencies { get; } = new();

    public bool SessionStatsOpen { get; set; }

    public AutoWalk AutoWalk { get; } = new();

    public MapFrames MapFrames { get; } = new();

    public StatPlan StatPlan { get; } = new();

    public UseQueue UseQueue { get; }

    public GiveMore GiveMore { get; } = new();

    public bool CloseShop()
    {
        if (!state.CloseShop())
        {
            return false;
        }

        Pause.Start();
        return true;
    }

    // Opening the tree quietly shuts the other windows: no pause, and the server isn't told the shop went away.
    public void ToggleSkillTree(MapKeys keys)
    {
        ShutWindowsBesideTheTree();
        SkillTreeWindow.Toggle(keys, state.Player.TreePoints, state.Player.OsirisTree);
    }

    private void ShutWindows()
    {
        ShutWindowsBesideTheTree();
        SkillTreeWindow.Close();
    }

    private void ShutWindowsBesideTheTree()
    {
        TextWindows.CloseAll();
        WaypointWindow.Close();
        AltarWindow.Close();
        state.CloseShop();
    }

    private void CloseTheWindowsAShopReplaces()
    {
        TextWindows.CloseAll();
        WaypointWindow.Close();
        AltarWindow.Close();
        SkillTreeWindow.Close();
    }

    private void EndTheTick()
    {
        if (Pause.Active)
        {
            ShutWindows();
        }

        Pause.EndOfTick();
        MapFrames.EndOfTick(state.Map, state.ServerTick);
        AutoWalk.EndOfTick(state.Map);
    }

    private void ShowWaypointList(WaypointList list)
    {
        if (list.Open)
        {
            WaypointWindow.Show(list.Rows);
        }
        else
        {
            WaypointWindow.Close();
        }
    }

    private void ShowAltar(Altar altar)
    {
        if (altar.Offer is { } offer)
        {
            AltarWindow.Show(offer);
        }
        else
        {
            AltarWindow.Close();
        }
    }
}
