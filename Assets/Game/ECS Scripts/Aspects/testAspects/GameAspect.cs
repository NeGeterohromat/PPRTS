using UnityEngine;
using Leopotam.EcsProto;
using Leopotam.EcsProto.QoL;
using Leopotam.EcsProto.Unity;
using JetBrains.Annotations;
using System.Collections.Generic;

public class GameAspect : ProtoAspectInject
{
    public ProtoPool<PositionComponent> Positions;
    public ProtoPool<ProductionComponent> Productions;
    public ProtoPool<ConsumptionComponent> Consumptions;
    public ProtoPool<BuildingHealthComponent> BuildingHealths;

    public ProtoPool<WarehouseComponent> WarehousePool;
    public ProtoPool<PlacableBuildingComponent> PlacableBuildingPool;
    public ProtoPool<InBuildingProcessTagComponent> InBuildingProcessTagPool;
    public ProtoPool<BuildingTagComponent> BuildingTagPool;
    public ProtoPool<TradeBaseComponent> TradeBasePool;
    public ProtoPool<NeedTradeBaseUpdateEventComponent> NeedTradeBaseUpdateEventPool;
    public ProtoPool<BrokenBuildingTagComponent> BrokenBuildingTagPool;

    public ProtoPool<PlayerTagComponent> Players;
    public ProtoPool<PlayerInventoryComponent> Inventories;

    public ProtoPool<AIAgentComponent> AIAgents;
    public ProtoPool<AIStateComponent> AIStates;
    public ProtoPool<AICommandProgressComponent> CommandProgresses;
    public ProtoPool<OwnerComponent> OwnerComponents;

    public ProtoIt PlayerIterator = new(new[] { typeof(PlayerTagComponent), typeof(PlayerInventoryComponent) });
    public ProtoIt InBuildingProcessIterator = new(new[] { typeof(InBuildingProcessTagComponent) });
    public ProtoIt TradeBaseIterator = new(new[] { typeof(TradeBaseComponent), typeof(NeedTradeBaseUpdateEventComponent) });
    public ProtoIt BrokenIterator = new(new[] { typeof(BrokenBuildingTagComponent) });
    public ProtoItExc ProducersIterator = new ProtoItExc(It.Inc<ProductionComponent, BuildingHealthComponent, OwnerComponent, WarehouseComponent>(), It.Exc<BrokenBuildingTagComponent>());
}

public struct BrokenBuildingTagComponent 
{
    public float TimeToRepair;
}

[ProtoUnityAuthoring]
public struct BuildingTagComponent { }

public struct NeedTradeBaseUpdateEventComponent { }

[ProtoUnityAuthoring]
public struct TradeBaseComponent
{
    public float Wood;
    public float Coal;
    public float Food;
    public float Oil;
    public float Gas;
    public float Steel;
}

[ProtoUnityAuthoring]
public struct PositionComponent
{
    public float X;
    public float Y;
}

[ProtoUnityAuthoring]
public struct InBuildingProcessTagComponent 
{
    public float ProcessTime;
    public float CurrentProgress;
    public float TimeForOneBuilder;
    public bool isBuildersCame;
    public ProtoPackedEntityWithWorld[] Builders;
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

[ProtoUnityAuthoring]
public struct WarehouseComponent
{
    public ResourceType Resourse;
    public float CurrentAmount;
    public float MaxAmount;
}

[ProtoUnityAuthoring]
public struct PlacableBuildingComponent
{
    public float Price;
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

// Этот компонент только для отображения в UI. В нём собираются все ресурсы со всех добытчиков и складов.
public struct PlayerInventoryComponent
{
    public float Money;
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
    public bool HasWorker;
    public bool LetWorkerWorks;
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