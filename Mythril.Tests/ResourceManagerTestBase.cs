using Mythril.Data;

namespace Mythril.Tests;

public abstract class ResourceManagerTestBase
{
    protected GameContent _content = null!;
    protected ResourceManager? _resourceManager;
    protected Items? _items;
    protected Quests? _quests;
    protected QuestDetails? _questDetails;
    protected Cadences? _cadences;
    protected GameStore? _gameStore;

    [TestInitialize]
    public void Setup()
    {
        var engine = TestEngineFactory.Create();
        _content = engine.Content;
        _items = _content.Items;
        _quests = _content.Quests;
        _questDetails = _content.QuestDetails;
        _cadences = _content.Cadences;
        _gameStore = engine.Store;
        _resourceManager = engine.Resources;
    }
}
