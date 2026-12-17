using UnityEngine;
using Leopotam.EcsProto;
using Leopotam.EcsProto.QoL;
using Leopotam.EcsProto.Unity;

public class GameAspect : ProtoAspectInject
{
    public ProtoPool<PositionComponent> Positions;
    public ProtoPool<ProductionComponent> Productions;
    public ProtoPool<ConsumptionComponent> Consumptions;
    public ProtoPool<BuildingHealthComponent> BuildingHealths;

    public ProtoPool<PlayerTagComponent> Players;
    public ProtoPool<PlayerInventoryComponent> Inventories;

    public ProtoPool<AIAgentComponent> AIAgents;
    public ProtoPool<AIStateComponent> AIStates;
    public ProtoPool<AICommandProgressComponent> CommandProgresses;
    public ProtoPool<OwnerComponent> OwnerComponents;
}

[ProtoUnityAuthoring]
public struct PositionComponent
{
    public float X;
    public float Y;
}

[ProtoUnityAuthoring]
public struct BuildingHealthComponent
{
    public float Current;
    public float Max;
}

[ProtoUnityAuthoring]
public struct ProductionComponent
{
    public ResourceType OutputResource;
    public float BaseRate;
    public float Progress;
    public float CycleTime;
}

public struct ConsumptionComponent
{
    public ResourceType InputResource;
    public float RatePerSecond;
}

public struct PlayerTagComponent
{
    public int ID;
}

[ProtoUnityAuthoring]
public struct OwnerComponent
{
    public int OwnerID;
}

public struct PlayerInventoryComponent
{
    public float Wood;
    public float Coal;
    public float Food;
    public float Oil; 
    public float Gas;
}

public enum ResourceType
{
    None,
    Wood,
    Coal,
    Steel,
    Food,
    Oil, 
    Gas
}

public struct AIAgentComponent
{
    public int AgentId;
}

public struct AIStateComponent
{
    public bool HasWood;
    public int WoodAmount;
    public bool HasBuilt;
    public float ActionTimer;
    public string CurrentAction;
}

public enum AIExecutionPhase
{
    Idle,
    ExecutingCommand
}

public struct AICommandProgressComponent
{
    public AIExecutionPhase Phase;
    public string ActiveActionName;
    public float Elapsed;
    public float RequiredDuration;
    public float PlanCooldown;
}

public struct MoveUnitCommand
{
    public float TargetX;
    public float TargetY;
}

public struct ConstructBuildingCommand
{
    public ResourceType RequiredResource;
    public float X;
    public float Y;
}