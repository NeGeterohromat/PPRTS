#nullable enable
using System.Collections.Generic;
using Leopotam.EcsProto;
using Leopotam.EcsProto.QoL;
using MountainGoap;
using UnityEngine;

public sealed class OppositionAISystem : IProtoInitSystem, IProtoRunSystem
{
    [DI] private GameAspect _aspect = null!;
    [DI] private ICommandAdder _commandAdder = null!;

    private readonly GameObject? _defaultBuildingPrefab;
    private readonly Vector2Int _defaultBuildPos;
    private readonly float _defaultY;

    private ProtoIt _aiEntities = null!;
    private readonly Dictionary<int, Agent> _agents = new();
    private readonly Dictionary<string, IGoapCommandAction> _actionRegistry = new();
    private readonly List<IGoapWorldSensor> _sensors = new();

    private float _planCooldown;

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
        _aiEntities = new ProtoIt(new[] { typeof(AIAgentComponent), typeof(AIStateComponent) });
        _aiEntities.Init(systems.World());

        _sensors.Add(new ResourceAndBuildSensor());

        RegisterAction(new GatherWoodGoapAction());
        RegisterAction(new PlaceBuildingGoapAction(_defaultBuildingPrefab, _defaultBuildPos, _defaultY));
    }

    public void RegisterAction(IGoapCommandAction action)
    {
        _actionRegistry[action.ActionName] = action;
    }

    public void Run()
    {
        foreach (var entity in _aiEntities)
        {
            ref var agentComp = ref _aspect.AIAgents.Get(entity);
            ref var progress = ref GetOrAddProgress(entity);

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

            agent.State.TryGetValue("hasWood", out var hasWoodVal);
            agent.State.TryGetValue("hasBuilt", out var hasBuiltVal);
            //Debug.Log($"Состояние: hasWood={hasWoodVal}, hasBuilt={hasBuiltVal}, IsPlanning={agent.IsPlanning}, IsBusy={agent.IsBusy}, SeqCount={agent.CurrentActionSequences.Count}");

            if (agent.State.TryGetValue("hasBuilt", out var builtObj) && builtObj is true)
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
                _planCooldown -= Time.deltaTime;
                if (_planCooldown <= 0f)
                {
                    _planCooldown = 0.5f;
                    agent.Plan();
                }
            }

            if (!agent.IsPlanning && agent.CurrentActionSequences.Count > 0)
            {
                _planCooldown = 0f;
                agent.ExecutePlan();
            }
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

        if (_actionRegistry.TryGetValue(progress.ActiveActionName, out var action))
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
        var agent = new Agent(name: $"Opponent_{agentId}");

        agent.Goals.Add(new ExtremeGoal(
            name: "WantToBuild",
            desiredState: new Dictionary<string, bool> { { "hasBuilt", true } }
        ));

        foreach (var kvp in _actionRegistry)
        {
            var module = kvp.Value;

            var goapAction = new MountainGoap.Action(
                name: module.ActionName,
                cost: module.Cost,
                executor: (_, __) =>
                {
                    //Debug.Log($"Executor запустил действие: {module.ActionName}");
                    ref var currentProgress = ref GetOrAddProgress(entity);
                    module.EnqueueCommand(entity, _aspect, _commandAdder, ref currentProgress);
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