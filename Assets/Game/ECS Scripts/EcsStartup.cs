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
        ProtoWorld world = new ProtoWorld(new BaseAspect());

        CommandQueue fullQueue = new CommandQueue();
        InstanceQueue = fullQueue;
        ICommandAdder adder = fullQueue;
        ICommandPopper popper = fullQueue;
        actions = new();
        actions.Enable();
        float buildY = aiPlatform != null
            ? aiPlatform.position.y + aiPlatform.lossyScale.y * 0.5f
            : aiBuildY;

        _systems = new ProtoSystems(world)
            .AddModule(new AutoInjectModule(true))
            .AddService(adder, typeof(ICommandAdder))
            .AddService(popper, typeof(ICommandPopper))
            .AddService(actions, typeof(InputSystem_Actions))
            .AddService(uiEvents)
            .AddModule(new UnityModule())
            .AddModule(new CameraMovementModule())
            .AddModule(new CubeRotationModule())
            .AddModule(new UnityUpdateModule())

            .AddSystem(new ProductionSystem())
            .AddSystem(new ConsumptionSystem())
   

            .AddSystem(new OppositionAISystem(aiBuildingPrefab, aiBuildGridPos, buildY))
            .AddSystem(new CommandExecuteSystem())
            .AddSystem(mouseSelector);

        CreatePlayer();
        _systems.Init();

        var aspect = _systems.World().Aspect<GameAspect>();

        ref var aiTag = ref aspect.AIAgents.NewEntity(out var aiEntity);
        aiTag = new AIAgentComponent { AgentId = 1 };

        ref var aiState = ref aspect.AIStates.Add(aiEntity);
        aiState = new AIStateComponent
        {
            WoodAmount = 0,
            HasWood = false,
            HasBuilt = false,
            ActionTimer = 0f,
            CurrentAction = ""
        };
    }
    private void CreatePlayer()
    {
        var aspect = _systems.World().Aspect<GameAspect>();
        ref var tag = ref aspect.Players.NewEntity(out var player);
        ref var inv = ref aspect.Inventories.Add(player);
        inv.Wood = 0;
        inv.Coal = 0;
        inv.Food = 0;
        Debug.Log("Игрок создан");
    }

    private void Update() => _systems?.Run();

    private void OnDestroy()
    {
        _systems?.Destroy();
        _systems = null;
    }
}