using System.Linq;
using TheLastGate.Characters;

namespace TheLastGate.State;

// The colours say what a stat is about: orange damage, blue staying alive, pink magic, green healing, regeneration and
// potions, yellow speed. The server's tooltips use the same (tip_colour() in svr_tick.c).
// The MyV2 server sends only the numbers (SV_META); its meta_stats() in svr_do.c uses the same slots.
public static class MyV2MetaStats
{
    public const int FirstOffense = 7;
    public const int FirstDefense = 48;
    public const int LastTopSlot = 47;

    // Never shown: the planner reads them.
    public const int SpeedStepSlot = 86;
    public const int WeaponSkillSlot = 87;

    private const string PerSecond = "/s";
    private const string Percent = "%";
    private const string PassiveHeading = "  Passive Stats:";
    private const string ActiveHeading = "  Active Stats:";

    private static readonly Meta[] Stats =
    [
        new(0, "Spell Capacity", "How strong a Bless, Protection or Enhance Weapon you can hold: your five attributes together, without gear and spells.", LogFont.Pink),
        new(1, "Spell Bonus", "How much stronger your race and the moon make your spells. A good moon adds 0.15, a new moon takes 0.15 off.", LogFont.Pink, "x", true),
        new(2, "Mana Cost Multiplier", "What a spell costs you, after Concentrate.", LogFont.Pink, Percent, true),
        new(3, "Attack Speed", "Melee blows a second: Speed, Agility and Strength, and attack speed bonuses. Fast mode is quicker and costs endurance.", LogFont.Yellow, PerSecond, true),
        new(4, "Weapon Value", "Added to every blow you land, before the target's Armor Value is taken off.", LogFont.Orange),
        new(5, "Hit Score", "Your weapon skill, against the target's Parry Score. Each 4 points ahead hits more often.", LogFont.Orange),
        new(6, "Parry Score", "Your weapon skill, against the attacker's Hit Score. Lower from behind, from the side, or while not fighting back.", LogFont.Blue),
        new(LastTopSlot, "Attunement", "How much stronger Bless, Protection, Enhance Weapon and Magic Shield are on you, whoever casts them. Added after Spell Capacity.", LogFont.Pink, Percent),
        new(7, PassiveHeading, "", LogFont.White),
        new(31, "Hit Chance vs Equal", "How often you hit someone as skilled as you who fights back.", LogFont.Orange, Percent),
        new(32, "Accuracy", "Takes this share off your misses. It helps less when you are outmatched.", LogFont.Orange, Percent),
        new(8, "Est. Melee Hit Dmg", "What an average blow does before armor, with lucky hits, critical hits and Damage Bonus.", LogFont.Orange, "", true),
        new(9, "Est. Melee DPS", "Est. Melee Hit Dmg times Attack Speed, before armor and misses.", LogFont.Orange, PerSecond, true),
        new(10, "Melee Ceiling Damage", "The most a normal blow does before armor: Weapon Value plus 6 plus your Strength Bonus.", LogFont.Orange),
        new(11, "Melee Floor Damage", "The least a normal blow does before armor: Weapon Value plus 1.", LogFont.Orange),
        new(12, "Strength Bonus", "Up to this much extra damage on each blow, before armor, from half your Strength.", LogFont.Orange),
        new(13, "Lucky Hit +1d6", "The chance of a blow doing 1 to 6 extra damage.", LogFont.Orange, Percent, true),
        new(14, "Lucky Hit +2d6", "The chance of a blow doing 2 to 12 extra damage.", LogFont.Orange, Percent, true),
        new(15, "Critical Chance", "The chance of a blow being a critical hit. A greataxe has its own, which grows with Strength.", LogFont.Orange, Percent, true),
        new(16, "Critical Multiplier", "What a critical hit makes of the damage that gets through the armor: 150%, with a greataxe 250%, plus your Crit Damage.", LogFont.Orange, Percent),
        new(36, "Damage Bonus", "Every 10 of it is 1% more damage, after armor. At most 100, which is 10%.", LogFont.Orange),
        new(17, "Surround Hit", "Your Surround Hit skill: hitting the enemies around you at once.", LogFont.Orange),
        new(18, ActiveHeading, "", LogFont.White),
        new(33, "Spell Power", "How much stronger your spells are. Together with the Attunement of whoever gets them, at most 35%.", LogFont.Pink, Percent),
        new(34, "Spell Crit Chance", "The chance of your Blast or Heal doing half as much again.", LogFont.Pink, Percent),
        new(35, "Spell Length", "How much longer your helpful spells last.", LogFont.Pink, Percent),
        new(19, "Bless Effect", "Attributes your Bless gives when cast on yourself.", LogFont.Pink, "Attribs"),
        new(20, "Enhance Effect", "Weapon Value your Enhance Weapon gives when cast on yourself.", LogFont.Pink, "WV"),
        new(21, "Protect Effect", "Armor Value your Protection gives when cast on yourself.", LogFont.Pink, "AV"),
        new(22, "M.Shield Effect", "Armor Value your Magic Shield starts with. It wears down as it lasts.", LogFont.Pink, "AV"),
        new(23, "M.Shield Duration", "How long your Magic Shield lasts.", LogFont.Pink, "Seconds", true),
        new(24, "Heal Effect", "Hit points your Heal gives back.", LogFont.Pink, "HP"),
        new(25, "Curse Effect", "Attributes your Curse takes off, before the target's Immunity.", LogFont.Pink, "Attribs"),
        new(26, "Stun Duration", "How long your Stun holds, before the target's Immunity.", LogFont.Pink, "Seconds", true),
        new(27, "Blast Damage", "What your Blast does, before the target's Immunity and armor. Others nearby take three quarters.", LogFont.Pink),
        new(28, "Blast Mana Cost", "Mana a Blast costs you.", LogFont.Pink),
        new(29, "Ghost Comp Strength", "How strong your Ghost Companion comes out, with your race, the moon, a staff and Intuition.", LogFont.Pink),
        new(30, "Cast Speed", "Spells and skills a second: Speed, Agility and Intuition, and cast speed bonuses.", LogFont.Yellow, PerSecond, true),
        new(48, PassiveHeading, "", LogFont.White),
        new(49, "Armor Value", "Taken off every blow that hits you. A melee blow then does a quarter of what is left, a spell three quarters.", LogFont.Blue),
        new(59, "Armor Mastery", "How much less of a melee blow gets through your armor, from the skill. At most 15%.", LogFont.Blue, Percent, true),
        new(60, "Dodge Chance", "The chance of dodging a blow that would hit you, from any side. From gear at most 20% together with Parry.", LogFont.Blue, Percent),
        new(61, "Parry Chance", "The chance of parrying a blow that would hit you, with a weapon in hand and not from behind. From gear at most 20% together with Dodge; a two-handed sword adds its own, which grows with Agility.", LogFont.Blue, Percent, true),
        new(62, "Block Chance", "The chance of your shield stopping part of a blow that would hit you, not from behind. From the shield itself, plus at most 15% from other gear.", LogFont.Blue, Percent),
        new(63, "Block Amount", "How much of a blow your shield stops when it blocks: 30%, up to 30% more with the Shield skill and up to 20% more from gear.", LogFont.Blue, Percent),
        new(50, "Health Regen Rate", "Hit points back per second while standing still.", LogFont.Green, PerSecond, true),
        new(51, "Endurance Regen Rate", "Endurance back per second while standing still.", LogFont.Green, PerSecond, true),
        new(52, "Mana Regen Rate", "Mana back per second while standing still.", LogFont.Green, PerSecond, true),
        new(64, "Healing Received", "How much more healing spells and healing potions give you.", LogFont.Green, Percent),
        new(65, "Potion Strength", "How much stronger the effects of the potions you drink are.", LogFont.Green, Percent),
        new(66, "Potion Length", "How much longer the effects of the potions you drink last.", LogFont.Green, Percent),
        new(53, "Effective Immunity", "Half your Immunity: taken off the power of every harmful spell cast at you.", LogFont.Blue),
        new(54, "Effective Resistance", "Your Resistance against spells cast at you.", LogFont.Blue),
        new(56, "Thorns Score", "Up to this much damage to whoever lands a melee blow on you.", LogFont.Blue),
        new(57, "Move Speed", "Steps a second (straight; diagonals take longer), also turning, picking up, using and giving: Speed, Agility and the higher of Strength and Willpower, and move speed bonuses.", LogFont.Yellow, PerSecond, true),
        new(58, "Speed", "The speed mode (slow 12, normal 14, fast 16), race and Speed bonuses. Move, attack and cast speed all start from it.", LogFont.Yellow),
        new(SpeedStepSlot, "Speed Step", "", LogFont.White, Listed: false),
        new(WeaponSkillSlot, "Weapon Skill Number", "", LogFont.White, Listed: false),
    ];

    public static int[] OffenseSlots { get; } = Slots(FirstOffense, LastTopSlot);

    public static int[] DefenseSlots { get; } = Slots(FirstDefense, Terminology.MetaStatCount);

    public static void Fill(MetaStat[] stats)
    {
        foreach (var stat in Stats)
        {
            var meta = stats[stat.Number];
            NulTerminatedText.Write(meta.NameField, stat.Name);
            NulTerminatedText.Write(meta.DescriptionField, stat.Description);
            NulTerminatedText.Write(meta.AffixField, stat.Affix);
            meta.Font = (int)stat.Font;
            meta.Flag = stat.Hundredths ? 1 : 0;
        }
    }

    private static int[] Slots(int first, int end) =>
        Stats.Where(stat => stat.Listed && stat.Number >= first && stat.Number < end).Select(stat => stat.Number).ToArray();

    private sealed record Meta(
        int Number,
        string Name,
        string Description,
        LogFont Font,
        string Affix = "",
        bool Hundredths = false,
        bool Listed = true);
}
