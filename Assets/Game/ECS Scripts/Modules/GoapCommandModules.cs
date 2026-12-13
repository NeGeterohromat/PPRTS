#nullable enable
using System.Collections.Generic;
using Leopotam.EcsProto;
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

    public PlaceBuildingGoapAction(GameObject? buildingPrefab, Vector2Int gridPosition, float yPosition = 0f)
    {
        _buildingPrefab = buildingPrefab;
        _gridPosition = gridPosition;
        _yPosition = yPosition;
    }

    public string ActionName => "PlaceBuilding";
    public float Cost => 2f;

    public Dictionary<string, object?> Preconditions => new()
    {
        { "hasWood", true },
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
            commandAdder.Add(new PlaceBuildingCommand(_gridPosition, _buildingPrefab, _yPosition, 2));
        }

        progress.Phase = AIExecutionPhase.ExecutingCommand;
        progress.ActiveActionName = ActionName;
        progress.Elapsed = 0f;
        progress.RequiredDuration = 2f;
    }

    public void CompleteAction(ProtoEntity aiEntity, GameAspect aspect)
    {
        ref var aiState = ref aspect.AIStates.Get(aiEntity);
        aiState.WoodAmount = Mathf.Max(0, aiState.WoodAmount - 10);
        aiState.HasWood = aiState.WoodAmount >= 10;
        aiState.HasBuilt = true;
        aiState.CurrentAction = string.Empty;

        if (aspect.Inventories.Has(aiEntity))
        {
            ref var inv = ref aspect.Inventories.Get(aiEntity);
            inv.Wood = Mathf.Max(0f, inv.Wood - 10f);
        }
    }
}