namespace Mythril.Data;

public class SaveData
{
    public Dictionary<string, int> Inventory { get; set; } = [];
    public int MagicCapacity { get; set; } = 30;
    public List<string> PinnedItems { get; set; } = [];
    public List<string> UnlockedCadences { get; set; } = [];
    public List<string> UnlockedAbilities { get; set; } = [];
    public List<string> CompletedQuests { get; set; } = [];
    public List<QuestProgressDTO> ActiveQuests { get; set; } = [];
    public List<JunctionDTO> Junctions { get; set; } = [];
    public List<AssignedCadenceDTO> AssignedCadences { get; set; } = [];
    public Dictionary<string, bool> AutoQuestEnabled { get; set; } = [];
    public List<string> UnlockedLocations { get; set; } = [];
    public List<string> StarredRecipes { get; set; } = [];
    public List<string> SeenContent { get; set; } = [];
    public bool HasUnseenCadence { get; set; }
    public bool HasUnseenWorkshop { get; set; }
    public double CurrentTime { get; set; }
    public bool IsTestMode { get; set; }
    public bool HasSeenPaceNote { get; set; }
    public bool HasSeenSpellNote { get; set; }
    public string ActiveTab { get; set; } = "hand";
    public DateTime LastSaveTime { get; set; }
    public Dictionary<string, Dictionary<string, int>> CharacterStatBoosts { get; set; } = [];
    public Dictionary<string, string?> LastFinishedActivities { get; set; } = [];
    public Dictionary<string, string> CharacterLocations { get; set; } = [];
    public Dictionary<string, string> HeroNames { get; set; } = [];
    public List<string> StoryOrder { get; set; } = [];
    public Dictionary<string, double> SurgeRecharge { get; set; } = [];
    public List<string> PinnedGoals { get; set; } = [];
}

public class AssignedCadenceDTO
{
    public string CadenceName { get; set; } = "";
    public string CharacterName { get; set; } = "";
}

public record Junction(Character Character, Stat Stat, Item Magic);

public class JunctionDTO
{
    public string CharacterName { get; set; } = "";
    public string StatName { get; set; } = "";
    public string MagicName { get; set; } = "";
}

public class QuestProgressDTO
{
    public string ItemName { get; set; } = string.Empty;
    public string AbilityName { get; set; } = string.Empty;
    public string InputItemName { get; set; } = string.Empty;
    public string ItemType { get; set; } = string.Empty;
    public string CharacterName { get; set; } = string.Empty;
    public double SecondsElapsed { get; set; }
    public DateTime StartTime { get; set; }
    public int SlotIndex { get; set; }
    public bool IsRepeat { get; set; }
    public bool KeepsRequirement { get; set; }
    public bool IsGathering { get; set; }
    public string Description { get; set; } = string.Empty;
    public int DurationSeconds { get; set; }
    public string OriginLocation { get; set; } = string.Empty;
    public string DestinationLocation { get; set; } = string.Empty;
    public string PendingQuestName { get; set; } = string.Empty;
    public int? PendingQuestSeconds { get; set; }
}
