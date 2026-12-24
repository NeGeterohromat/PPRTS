#nullable enable
using System;
using System.Collections.Generic;
using Leopotam.EcsProto;
using Leopotam.EcsProto.QoL;
using MountainGoap;
using UnityEngine;

public enum AIActionType
{
    GatherWood,
    PlaceBuilding,
    PlaceWorker,
    LetWorkerWorks
}

public sealed class OppositionAISystem : IProtoInitSystem, IProtoRunSystem
{
    [DI] private GameAspect _aspect = null!;
    [DI] private ICommandAdder _commandAdder = null!;
    [DI] private UnityUpdateAspect _updateAspect = null!;
    [DI] private MovementAspect _movementAspect = null!;
    [DI] private BuildingGridManager _buildingGridManager = null!;

    private ProtoPackedEntityWithWorld unit;
    private ProtoPackedEntityWithWorld ware = new ProtoPackedEntityWithWorld() { Gen = -2 };
    private ProtoPackedEntityWithWorld trade;

    private readonly GameObject? _defaultBuildingPrefab;
    private readonly Vector2Int _defaultBuildPos;
    private readonly float _defaultY;

    private ProtoIt _aiEntities = null!;
    private ProtoWorld _world = null!;
    private readonly Dictionary<int, Agent> _agents = new();

    private readonly Dictionary<AIActionType, IGoapCommandAction> _actionRegistry = new();
    private readonly List<IGoapWorldSensor> _sensors = new();

    public OppositionAISystem(
        GameObject? defaultBuildingPrefab = null,
        Vector2Int? defaultBuildPos = null,
        float defaultY = 0f)
    {
        _defaultBuildingPrefab = defaultBuildingPrefab;
        _defaultBuildPos = defaultBuildPos ?? new Vector2Int(2, 2);
        _defaultY = defaultY;
    }

    public void Init(IProtoSystems systems)
    {
        _world = systems.World();
        _aiEntities = new ProtoIt(new[] { typeof(AIAgentComponent), typeof(AIStateComponent) });
        _aiEntities.Init(_world);

        _sensors.Add(new ResourceAndBuildSensor());

        RegisterAction(AIActionType.GatherWood, new GatherWoodGoapAction());
        RegisterAction(AIActionType.PlaceBuilding, new PlaceBuildingGoapAction(_defaultBuildingPrefab, _defaultBuildPos, _defaultY, _buildingGridManager));
        RegisterAction(AIActionType.PlaceWorker, new PlaceWorkerGoapAction());
        RegisterAction(AIActionType.LetWorkerWorks, new LetWorkerWorksGoapAction(new(), new(), new()));
    }

    public void RegisterAction(AIActionType type, IGoapCommandAction action)
    {
        _actionRegistry[type] = action;
    }

    public void Run()
    {
        foreach (var entity in _aiEntities)
        {
            ref var agentComp = ref _aspect.AIAgents.Get(entity);
            ref var progress = ref GetOrAddProgress(entity);

            if (progress.PlanCooldown > 0)
            {
                progress.PlanCooldown -= Time.deltaTime;
            }

            if (progress.Phase == AIExecutionPhase.ExecutingCommand)
            {
                TickCommand(entity, ref progress);
                continue;
            }

            if (!_agents.TryGetValue(agentComp.AgentId, out var agent))
            {
                agent = CreateAgent(agentComp.AgentId, entity);
                _agents[agentComp.AgentId] = agent;
            }

            foreach (var sensor in _sensors)
            {
                sensor.CollectState(entity, _aspect, agent.State);
            }

            
            agent.State.TryGetValue("hasBuilt", out var hasBuiltObj);
            bool hasBuilt = hasBuiltObj is true;
            if (ware.Gen == -2 && hasBuilt)
            {
                foreach (var ent in _updateAspect.TransformDataIterator)
                {
                    if (_movementAspect.CarryComponentPool.Has(ent))
                    {
                        ref var own = ref _aspect.OwnerComponents.Get(ent);
                        if (own.OwnerID == agentComp.AgentId)
                        {
                            unit = _world.PackEntityWithWorld(ent);
                            continue;
                        }
                    }
                    if (_aspect.BuildingTagPool.Has(ent))
                    {
                        ref var own = ref _aspect.OwnerComponents.Get(ent);
                        if (own.OwnerID == agentComp.AgentId)
                        {
                            if (_aspect.TradeBasePool.Has(ent))
                            { trade = _world.PackEntityWithWorld(ent); continue; }
                            else
                            { ware = _world.PackEntityWithWorld(ent); continue; }                      
                        }
                    }
                }

                if (ware.Gen == -2) continue;
                else 
                { 
                    RegisterAction(AIActionType.LetWorkerWorks, new LetWorkerWorksGoapAction(unit, ware, trade));
                    var act = CreateAgent(agentComp.AgentId, entity).Actions;
                    agent.Actions = act;
                }
                
            }



            UpdateGoals(agent, entity);
            
            if (agent.State.TryGetValue("letWorkerWorks", out var builtObj) && builtObj is true)
            {
                agent.ClearPlan();
                agent.IsBusy = false;
                continue;
            }

            if (!agent.IsPlanning && agent.CurrentActionSequences.Count == 0 && progress.Phase != AIExecutionPhase.ExecutingCommand)
            {
                agent.IsBusy = false;
            }

            if (!agent.IsPlanning && !agent.IsBusy && agent.CurrentActionSequences.Count == 0)
            {
                if (progress.PlanCooldown <= 0f)
                {
                    progress.PlanCooldown = 0.5f; 
                    agent.Plan();
                }
            }

            if (!agent.IsPlanning && agent.CurrentActionSequences.Count > 0)
            {
                progress.PlanCooldown = 0f;
                agent.ExecutePlan();
            }
        }
    }

    private void UpdateGoals(Agent agent, ProtoEntity entity)
    {
        agent.Goals.Clear(); 

        agent.State.TryGetValue("hasWood", out var hasWoodObj);
        agent.State.TryGetValue("hasBuilt", out var hasBuiltObj);
        agent.State.TryGetValue("hasWorker", out var hasWorkerObj);
        agent.State.TryGetValue("letWorkerWorks", out var isWorkerWorksObj);

        bool hasWood = hasWoodObj is true;
        bool hasBuilt = hasBuiltObj is true;
        bool isWorkerWorks = isWorkerWorksObj is true;
        bool hasWorker = hasWorkerObj is true;

        if (!hasWood)
        {
            agent.Goals.Add(new ExtremeGoal(
                name: "GetWoodGoal",
                desiredState: new Dictionary<string, bool> { { "hasWood", true } }
            ));
        }
        else if (hasWood && !hasWorker)
        {
            agent.Goals.Add(new ExtremeGoal(
                name: "PlaceWorker",
                desiredState: new Dictionary<string, bool> { { "hasWorker", true } }
            ));
        }
        else if (hasWorker && !hasBuilt)
        {
            agent.Goals.Add(new ExtremeGoal(
                name: "BuildGoal",
                desiredState: new Dictionary<string, bool> { { "hasBuilt", true } }
            ));
        }
        else if (hasBuilt && !isWorkerWorks)
        {
            agent.Goals.Add(new ExtremeGoal(
                name: "LetWorkerWorks",
                desiredState: new Dictionary<string, bool> { { "letWorkerWorks", true } }
            ));
        }
    }

    private ref AICommandProgressComponent GetOrAddProgress(ProtoEntity entity)
    {
        if (!_aspect.CommandProgresses.Has(entity))
        {
            return ref _aspect.CommandProgresses.Add(entity);
        }
        return ref _aspect.CommandProgresses.Get(entity);
    }

    private void TickCommand(ProtoEntity entity, ref AICommandProgressComponent progress)
    {
        progress.Elapsed += Time.deltaTime;
        if (progress.Elapsed < progress.RequiredDuration)
            return;

        
        if (Enum.TryParse<AIActionType>(progress.ActiveActionName, out var actionType) && _actionRegistry.TryGetValue(actionType, out var action))
        {
            action.CompleteAction(entity, _aspect);
        }

        progress.Phase = AIExecutionPhase.Idle;
        progress.ActiveActionName = string.Empty;
        progress.Elapsed = 0f;
        progress.RequiredDuration = 0f;
    }

    private Agent CreateAgent(int agentId, ProtoEntity entity)
    {
        var packedEntity = _world.PackEntityWithWorld(entity);
        var agent = new Agent(name: $"Opponent_{agentId}");

        foreach (var kvp in _actionRegistry)
        {
            var module = kvp.Value;

            var actionNameStr = Enum.GetName(typeof(AIActionType), kvp.Key) ?? kvp.Key.ToString();

            var goapAction = new MountainGoap.Action(
                name: actionNameStr,
                cost: module.Cost,
                executor: (_, __) =>
                {
                    if (!packedEntity.TryUnpack(out var unpackedWorld, out var unpackedEntity))
                        return ExecutionStatus.Failed;

                    ref var currentProgress = ref GetOrAddProgress(unpackedEntity);

                    module.EnqueueCommand(unpackedEntity, _aspect, _commandAdder, ref currentProgress);

                    return ExecutionStatus.Succeeded;
                },
                preconditions: new Dictionary<string, object?>(module.Preconditions),
                postconditions: new Dictionary<string, object?>(module.Postconditions)
            );

            agent.Actions.Add(goapAction);
        }

        return agent;
    }
}