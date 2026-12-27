using Mythril.Data;

namespace Mythril.Tests;

public static class SandboxContent
{
    public const string Gold = "Gold";
    public const string Scrap = "Scrap";
    public const string Potion = "Potion";
    public const string Wood = "Wood";
    public const string IronOre = "Iron Ore";
    public const string Iron = "Iron";
    public const string AncientBark = "Ancient Bark";
    public const string BasicGem = "Basic Gem";
    public const string FireI = "Fire I";
    public const string FireII = "Fire II";
    public const string Slime = "Slime";
    public const string Web = "Web";
    public const string Log = "Log";

    public const string Prologue = "Prologue";
    public const string Tutorial = "Tutorial";
    public const string BuyPotion = "Buy Potion";
    public const string ChopWood = "Chop Wood";
    public const string RekindlingTheSpark = "Rekindling the Spark";
    public const string HuntGoblins = "Hunt Goblins";
    public const string HuntBats = "Hunt Bats";
    public const string HuntSpiders = "Hunt Spiders";

    public const string Strength = "Strength";
    public const string Vitality = "Vitality";
    public const string Magic = "Magic";
    public const string Speed = "Speed";

    public const string Recruit = "Recruit";
    public const string Apprentice = "Apprentice";
    public const string Arcanist = "Arcanist";
    public const string Sentinel = "The Sentinel";
    public const string Weaver = "Mythril Weaver";
    public const string Scholar = "Scholar";
    public const string Student = "Student";
    public const string Geologist = "Geologist";
    public const string Slayer = "Slayer";
    public const string TideCaller = "Tide-Caller";

    public const string AutoQuestI = "AutoQuest I";
    public const string AutoQuestII = "AutoQuest II";
    public const string RefineScrap = "Refine Scrap";
    public const string RefineFire = "Refine Fire";
    public const string LogisticsI = "Logistics I";
    public const string LogisticsII = "Logistics II";
    public const string JStr = "J-Str";
    public const string JSpd = "J-Speed";
    public const string JVit = "J-Vit";
    public const string JMag = "J-Magic";
    public const string MagicPocketI = "Magic Pocket I";
    public const string MagicPocketII = "Magic Pocket II";

    public static GameContent Create()
    {
        var content = new GameContent();
        var items = new List<Item>
        {
            new(Gold, "Currency", ItemType.Currency),
            new(Scrap, "Material", ItemType.Material),
            new(Potion, "Consumable", ItemType.Consumable),
            new(Wood, "Material", ItemType.Material),
            new(IronOre, "Material", ItemType.Material),
            new(Iron, "Material", ItemType.Material),
            new(AncientBark, "Material", ItemType.Material),
            new(BasicGem, "Material", ItemType.Material),
            new(FireI, "Fire Spell", ItemType.Spell),
            new(FireII, "Strong Fire Spell", ItemType.Spell),
            new(Slime, "Material", ItemType.Material),
            new(Web, "Material", ItemType.Material),
            new(Log, "Material", ItemType.Material)
        };
        content.Items.Load(items);

        var stats = new List<Stat>
        {
            new(Strength, "Physical power"),
            new(Vitality, "Health and defense"),
            new(Magic, "Mystical power"),
            new(Speed, "Agility")
        };
        content.Stats.Load(stats);

        var abilities = new List<CadenceAbility>
        {
            new(AutoQuestI, "Unlocks Auto-Questing") { Effects = [new EffectDefinition(EffectType.AutoQuest, 1)] },
            new(AutoQuestII, "Advanced Auto-Questing") { Effects = [new EffectDefinition(EffectType.AutoQuest, 2)] },
            new(RefineScrap, "Can refine scrap into gold") { Effects = [] },
            new(RefineFire, "Can refine gems into fire") { Effects = [] },
            new(LogisticsI, "Increased task limit") { Effects = [new EffectDefinition(EffectType.Logistics, 1)] },
            new(LogisticsII, "Further increased task limit") { Effects = [new EffectDefinition(EffectType.Logistics, 2)] },
            new(JStr, "Strength Junction") { Effects = [new EffectDefinition(EffectType.StatBoost, 1, Strength)] },
            new(JSpd, "Speed Junction") { Effects = [new EffectDefinition(EffectType.StatBoost, 1, Speed)] },
            new(JVit, "Vitality Junction") { Effects = [new EffectDefinition(EffectType.StatBoost, 1, Vitality)] },
            new(JMag, "Magic Junction") { Effects = [new EffectDefinition(EffectType.StatBoost, 1, Magic)] },
            new(MagicPocketI, "Bag space") { Effects = [new EffectDefinition(EffectType.MagicCapacity, 60)] },
            new(MagicPocketII, "More bag space") { Effects = [new EffectDefinition(EffectType.MagicCapacity, 100)] }
        };
        content.Abilities.Load(abilities);

        CadenceAbility Ab(string n) => abilities.First(a => a.Name == n);
        var cadences = new List<Cadence>
        {
            new(Recruit, "Entry level cadence", [new(Recruit, Ab(AutoQuestI), [], Magic), new(Recruit, Ab(RefineScrap), [], Strength), new(Recruit, Ab(JStr), [], Strength)]),
            new(Apprentice, "Apprentice level cadence", [new(Apprentice, Ab(AutoQuestI), [], Magic), new(Apprentice, Ab(RefineFire), [], Magic)]),
            new(Arcanist, "Magic user", [new(Arcanist, Ab(JStr), [], Magic), new(Arcanist, Ab(JMag), [], Magic), new(Arcanist, Ab(MagicPocketI), [], Magic)]),
            new(Sentinel, "Defender", [new(Sentinel, Ab(JStr), [], Vitality), new(Sentinel, Ab(JVit), [], Vitality), new(Sentinel, Ab(MagicPocketII), [], Vitality)]),
            new(Weaver, "Advanced craft cadence", [new(Weaver, Ab(LogisticsI), [], Vitality), new(Weaver, Ab(JVit), [], Vitality)]),
            new(Scholar, "Master of systems", [new(Scholar, Ab(LogisticsII), [], Magic), new(Scholar, Ab(AutoQuestII), [], Magic)]),
            new(Student, "Eager learner", [new(Student, Ab(AutoQuestI), [], Magic), new(Student, Ab(RefineFire), [], Magic), new(Student, Ab(JSpd), [], Speed)]),
            new(Geologist, "Rock expert", []),
            new(Slayer, "Monster hunter", []),
            new(TideCaller, "Ocean mage", [])
        };
        content.Cadences.Load(cadences);

        var qs = new List<Quest>
        {
            new(Prologue, "The beginning"),
            new(Tutorial, "Learning the ropes"),
            new(BuyPotion, "Need a drink"),
            new(ChopWood, "Need wood"),
            new(RekindlingTheSpark, "Fix the forge"),
            new(HuntGoblins, "Clear out goblins"),
            new(HuntBats, "Clear mine entrance"),
            new(HuntSpiders, "Clear deeper webs")
        };
        content.Quests.Load(qs);

        var qMap = qs.ToDictionary(q => q.Name);
        var iMap = items.ToDictionary(i => i.Name);

        content.QuestDetails.Load(new Dictionary<Quest, QuestDetail>
        {
            [qMap[Prologue]] = new(5, [], [], QuestType.Single, Vitality),
            [qMap[Tutorial]] = new(10, [], [new(iMap[Scrap], 5)], QuestType.Single, Vitality),
            [qMap[BuyPotion]] = new(1, [new(iMap[Gold], 100)], [new(iMap[Potion], 1)], QuestType.Recurring, Magic),
            [qMap[ChopWood]] = new(20, [], [new(iMap[Wood], 2)], QuestType.Recurring, Strength, new Dictionary<string, int> { { Strength, 10 } }),
            [qMap[RekindlingTheSpark]] = new(60, [new(iMap[IronOre], 10)], [], QuestType.Single, Magic),
            [qMap[HuntGoblins]] = new(60, [], [new(iMap[Slime], 1)], QuestType.Recurring, Strength),
            [qMap[HuntBats]] = new(45, [], [], QuestType.Recurring, Speed),
            [qMap[HuntSpiders]] = new(75, [], [], QuestType.Recurring, Vitality)
        });

        content.QuestUnlocks.Load(new Dictionary<Quest, Quest[]>
        {
            [qMap[Tutorial]] = [qMap[Prologue]],
            [qMap[BuyPotion]] = [qMap[Tutorial]]
        });

        content.Locations.Load([
            new("Starting Area", [qMap[Prologue], qMap[Tutorial], qMap[BuyPotion]]),
            new("Forest", [qMap[ChopWood]], Tutorial, "Forest")
        ]);

        content.HiddenCadences.Load([
            new(Geologist, [new(Strength, 60)]),
            new(TideCaller, [new(Speed, 60)]),
            new(Sentinel, [new(Vitality, 60)]),
            new(Scholar, [new(Magic, 100)]),
            new(Slayer, [new(Strength, 100), new(Speed, 100)])
        ]);

        content.QuestToCadenceUnlocks.Load(new Dictionary<Quest, Cadence[]>
        {
            [qMap[Prologue]] = [cadences.First(c => c.Name == Recruit)]
        });

        content.Refinements.Load(new Dictionary<CadenceAbility, (string PrimaryStat, Dictionary<Item, Recipe> Recipes)>
        {
            [Ab(RefineScrap)] = (Strength, new Dictionary<Item, Recipe> { [iMap[Scrap]] = new(5, iMap[Gold], 10) }),
            [Ab(RefineFire)] = (Magic, new Dictionary<Item, Recipe> { [iMap[BasicGem]] = new(1, iMap[FireI], 10) })
        });

        content.StatAugments.Load([]);
        content.AbilityAugments.Load(new Dictionary<CadenceAbility, Stat>
        {
            [Ab(AutoQuestI)] = stats.First(s => s.Name == Magic),
            [Ab(RefineScrap)] = stats.First(s => s.Name == Strength)
        });

        return content;
    }
}
