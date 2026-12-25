using Leopotam.EcsProto;
using Leopotam.EcsProto.QoL;
using Leopotam.EcsProto.Unity;
using UnityEngine;

public sealed class EcsStartup : MonoBehaviour
{
    public static CommandQueue InstanceQueue { get; private set; }

    private IProtoSystems _systems;
    private InputSystem_Actions actions;
    [SerializeField] private MouseSelector mouseSelector;
    [SerializeField] private UIEvents uiEvents;
    [SerializeField] private GameObject aiBuildingPrefab;
    [SerializeField] private Transform aiPlatform;
    [SerializeField] private Vector2Int aiBuildGridPos = new Vector2Int(6, 12);
    [SerializeField] private float aiBuildY = 1.54f;

    private void Awake()
    {
        PrefabDatabase.Init();

        ProtoWorld world = new ProtoWorld(new BaseAspect());

        var playerID = new ThisPlayerID() { ID = 1 };

        CommandQueue fullQueue = new CommandQueue();
        InstanceQueue = fullQueue;
        ICommandAdder adder = fullQueue;
        ICommandPopper popper = fullQueue;
        actions = new();
        actions.Enable();
        var buildingGridManager = new BuildingGridManager();

        float buildY = aiPlatform != null
            ? aiPlatform.position.y
            : aiBuildY;

        _systems = new ProtoSystems(world)
            .AddModule(new AutoInjectModule(true))

            .AddService(playerID)
            .AddService(adder, typeof(ICommandAdder))
            .AddService(popper, typeof(ICommandPopper))
            .AddService(actions, typeof(InputSystem_Actions))
            .AddService(new PriceCreator())

            .AddService(uiEvents)

            .AddService(mouseSelector)
            .InitHere<MouseSelector>()
            .AddService(buildingGridManager)
            .InitHere<BuildingGridManager>()
            .AddService(new SelectionManager())
            .AddService(new MultiSelectionController())
            .AddService(new ObjectSelectionController())
            .AddService(new BuildingPlacementController())
            .InitHere<BuildingPlacementController>()
            .AddService(new BuildingData())
            .AddService(new PathfindingService())
            .AddService(new BuildingEvents())

            .AddModule(new MovementModule()) 
            .AddModule(new UnityModule())
            .AddModule(new CameraMovementModule())
            .AddModule(new CubeRotationModule())
            .AddModule(new UnityUpdateModule())

            .AddSystem(new ProductionSystem())
            .AddSystem(new ConsumptionSystem())

            .AddSystem(new BuildingProcessSystem())
            .AddSystem(new TradeFromBaseSystem())
            .AddSystem(new BrokenBuildingRepairingSystem())

            .AddSystem(new OppositionAISystem(aiBuildingPrefab, aiBuildGridPos, buildY))
            
            .AddSystem(new VictoryConditionCheckSystem(110_000));

        _systems.Init();

        var aspect = _systems.World().Aspect<GameAspect>();

        ref var aiTag = ref aspect.AIAgents.NewEntity(out var aiEntity);
        aiTag = new AIAgentComponent { AgentId = 2 };

        ref var aiState = ref aspect.AIStates.Add(aiEntity);
        aiState = new AIStateComponent
        {
            WoodAmount = 0,
            HasWood = false,
            HasBuilt = false,
            ActionTimer = 0f,
            CurrentAction = ""
        };

        CreatePlayer(1, adder, new Vector2Int(18, 18), mouseSelector.GridSize, 0, buildingGridManager);
        CreatePlayer(2, adder, new Vector2Int(105, 105), mouseSelector.GridSize, 0, buildingGridManager);
    }

    private void CreatePlayer(int id, ICommandAdder adder, Vector2Int basePosition, float cellSize, float yPosition, BuildingGridManager manager)
    {
        var aspect = _systems.World().Aspect<GameAspect>();
        ref var tag = ref aspect.Players.NewEntity(out var player);
        ref var inv = ref aspect.Inventories.Add(player);

        tag.ID = id; 

        inv.Wood = 0;
        inv.Coal = 0;
        inv.Food = 0;
        inv.Money = 100_000;

        var tradeBase = PrefabDatabase.GetPrefab<BuildingType>((int)BuildingType.TradeBase);

        adder.Add(new PlaceBuildingCommand(basePosition, cellSize, tradeBase,
            yPosition, id, true, new ProtoPackedEntityWithWorld[] { }));

        var size = tradeBase.GetComponent<BuildingGridData>();
        manager.OccupyArea(basePosition, size.GridSize.x, size.GridSize.y);

        Debug.Log($"Игрок {id} создан");
    }

    private void Update() => _systems?.Run();

    private void OnDestroy()
    {
        _systems?.Destroy();
        _systems = null;
    }
}

public struct ThisPlayerID
{
    public int ID;
}