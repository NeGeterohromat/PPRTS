#nullable enable
using Leopotam.EcsProto;
using Leopotam.EcsProto.QoL;
using NUnit.Framework;
using System.Collections.Generic;
using System.Resources;
using UnityEngine;

public interface IGoapWorldSensor
{
    void CollectState(ProtoEntity aiEntity, GameAspect aspect, IDictionary<string, object?> state);
}

public interface IGoapCommandAction
{
    string ActionName { get; }
    float Cost { get; }
    Dictionary<string, object?> Preconditions { get; }
    Dictionary<string, object?> Postconditions { get; }

    void EnqueueCommand(
        ProtoEntity aiEntity,
        GameAspect aspect,
        ICommandAdder commandAdder,
        ref AICommandProgressComponent progress
    );

    void CompleteAction(ProtoEntity aiEntity, GameAspect aspect);
}

public sealed class ResourceAndBuildSensor : IGoapWorldSensor
{
    private const int RequiredWood = 10;

    public void CollectState(ProtoEntity aiEntity, GameAspect aspect, IDictionary<string, object?> state)
    {
        ref var aiState = ref aspect.AIStates.Get(aiEntity);

        int wood = aiState.WoodAmount;
        if (aspect.Inventories.Has(aiEntity))
        {
            ref var inv = ref aspect.Inventories.Get(aiEntity);
            wood = Mathf.Max(wood, Mathf.FloorToInt(inv.Wood));
        }

        state["hasWood"] = wood >= RequiredWood;
        state["hasWorker"] = aiState.HasWorker;
        state["letWorkerWorks"] = aiState.LetWorkerWorks;
        state["hasBuilt"] = aiState.HasBuilt;
    }
}

public sealed class GatherWoodGoapAction : IGoapCommandAction
{
    public string ActionName => "GatherWood";
    public float Cost => 1f;

    public Dictionary<string, object?> Preconditions => new()
    {
        { "hasWood", false }
    };

    public Dictionary<string, object?> Postconditions => new()
    {
        { "hasWood", true }
    };

    public void EnqueueCommand(
        ProtoEntity aiEntity,
        GameAspect aspect,
        ICommandAdder commandAdder,
        ref AICommandProgressComponent progress)
    {
        ref var aiState = ref aspect.AIStates.Get(aiEntity);
        aiState.CurrentAction = ActionName;

        progress.Phase = AIExecutionPhase.ExecutingCommand;
        progress.ActiveActionName = ActionName;
        progress.Elapsed = 0f;
        progress.RequiredDuration = 3f;
    }

    public void CompleteAction(ProtoEntity aiEntity, GameAspect aspect)
    {
        ref var aiState = ref aspect.AIStates.Get(aiEntity);
        aiState.WoodAmount += 10;
        aiState.HasWood = aiState.WoodAmount >= 10;
        aiState.CurrentAction = string.Empty;

        if (aspect.Inventories.Has(aiEntity))
        {
            ref var inv = ref aspect.Inventories.Get(aiEntity);
            inv.Wood += 10f;
        }
    }
}

public sealed class PlaceBuildingGoapAction : IGoapCommandAction
{
    private readonly GameObject? _buildingPrefab;
    private readonly Vector2Int _gridPosition;
    private readonly float _yPosition;
    private readonly BuildingGridManager _buildingGridManager;

    public PlaceBuildingGoapAction(GameObject? buildingPrefab, Vector2Int gridPosition, float yPosition, BuildingGridManager gridManager)
    {
        _buildingGridManager = gridManager;
        _buildingPrefab = buildingPrefab;
        _gridPosition = gridPosition;
        _yPosition = yPosition;
    }

    public string ActionName => "PlaceBuilding";
    public float Cost => 2f;

    public Dictionary<string, object?> Preconditions => new()
    {
        { "hasWorker", true },
        { "hasBuilt", false }
    };

    public Dictionary<string, object?> Postconditions => new()
    {
        { "hasBuilt", true }
    };

    public void EnqueueCommand(
        ProtoEntity aiEntity,
        GameAspect aspect,
        ICommandAdder commandAdder,
        ref AICommandProgressComponent progress)
    {
        ref var aiState = ref aspect.AIStates.Get(aiEntity);
        aiState.CurrentAction = ActionName;

        if (_buildingPrefab != null && commandAdder != null)
        {
            commandAdder.Add(new PlaceBuildingCommand(_gridPosition, 1, _buildingPrefab, _yPosition, 2, true));

            ref var aiPlayer = ref aspect.AIAgents.Get(aiEntity);
            foreach (var player in aspect.PlayerIterator)
            {
                ref var pid = ref aspect.Players.Get(player);
                if (pid.ID != aiPlayer.AgentId) continue;

                ref var inv = ref aspect.Inventories.Get(player);
                inv.Money -= 14_000;
            }

            _buildingGridManager.OccupyArea(_gridPosition, 3, 3);
        }

        progress.Phase = AIExecutionPhase.ExecutingCommand;
        progress.ActiveActionName = ActionName;
        progress.Elapsed = 0f;
        progress.RequiredDuration = 2f;
    }

    public void CompleteAction(ProtoEntity aiEntity, GameAspect aspect)
    {
        ref var aiState = ref aspect.AIStates.Get(aiEntity);
        aiState.HasBuilt = true;
        aiState.CurrentAction = string.Empty;
    }
}

public sealed class PlaceWorkerGoapAction : IGoapCommandAction
{
    private readonly GameObject? _buildingPrefab;
    private readonly Vector2Int _gridPosition;
    private readonly float _yPosition;

    public PlaceWorkerGoapAction()
    {
        _buildingPrefab = PrefabDatabase.GetPrefab<EntityType>((int)EntityType.Worker);
        _gridPosition = new Vector2Int(105,110);
        _yPosition = 0;
    }

    public string ActionName => "PlaceWorker";
    public float Cost => 2f;

    public Dictionary<string, object?> Preconditions => new()
    {
        { "hasWood", true },
        { "hasWorker", false }
    };

    public Dictionary<string, object?> Postconditions => new()
    {
        { "hasWorker", true }
    };

    public void EnqueueCommand(
        ProtoEntity aiEntity,
        GameAspect aspect,
        ICommandAdder commandAdder,
        ref AICommandProgressComponent progress)
    {
        ref var aiState = ref aspect.AIStates.Get(aiEntity);
        aiState.CurrentAction = ActionName;

        if (_buildingPrefab != null && commandAdder != null)
        {
            commandAdder.Add(new CreateEntityCommand(EntityType.Worker,new Vector3(105,0,110),2));
        }

        progress.Phase = AIExecutionPhase.ExecutingCommand;
        progress.ActiveActionName = ActionName;
        progress.Elapsed = 0f;
        progress.RequiredDuration = 2f;
    }

    public void CompleteAction(ProtoEntity aiEntity, GameAspect aspect)
    {
        ref var aiState = ref aspect.AIStates.Get(aiEntity);
        aiState.HasWorker = true;
        aiState.CurrentAction = string.Empty;
    }
}

public sealed class LetWorkerWorksGoapAction : IGoapCommandAction
{
    private readonly GameObject? _buildingPrefab;
    private readonly Vector2Int _gridPosition;
    private readonly float _yPosition;
    private readonly ProtoPackedEntityWithWorld unit;
    private readonly ProtoPackedEntityWithWorld ware;
    private readonly ProtoPackedEntityWithWorld trade;

    public LetWorkerWorksGoapAction(ProtoPackedEntityWithWorld unit, ProtoPackedEntityWithWorld ware, ProtoPackedEntityWithWorld trade)
    {
        this.unit = unit;
        this.ware = ware;
        this.trade = trade;
        _buildingPrefab = PrefabDatabase.GetPrefab<EntityType>((int)EntityType.Worker);
        _gridPosition = new Vector2Int(105, 110);
        _yPosition = 0;
    }

    public string ActionName => "LetWorkerWorks";
    public float Cost => 2f;

    public Dictionary<string, object?> Preconditions => new()
    {
        { "hasBuilt", true },
        { "letWorkerWorks", false }
    };

    public Dictionary<string, object?> Postconditions => new()
    {
        { "letWorkerWorks", true }
    };

    public void EnqueueCommand(
        ProtoEntity aiEntity,
        GameAspect aspect,
        ICommandAdder commandAdder,
        ref AICommandProgressComponent progress)
    {
        ref var aiState = ref aspect.AIStates.Get(aiEntity);
        aiState.CurrentAction = ActionName;

        if (_buildingPrefab != null && commandAdder != null)
        {
            commandAdder.Add(new SetTakeFromGoalCommand(unit, ware));
            commandAdder.Add(new SetCarryIntoGoalCommand(unit, trade));
        }

        progress.Phase = AIExecutionPhase.ExecutingCommand;
        progress.ActiveActionName = ActionName;
        progress.Elapsed = 0f;
        progress.RequiredDuration = 2f;
    }

    public void CompleteAction(ProtoEntity aiEntity, GameAspect aspect)
    {
        ref var aiState = ref aspect.AIStates.Get(aiEntity);
        aiState.CurrentAction = string.Empty;
        aiState.LetWorkerWorks = true;
    }
}