using Leopotam.EcsProto;
using Leopotam.EcsProto.QoL;
using Leopotam.EcsProto.Unity;
using System.Collections.Generic;
using UnityEngine;

public class MovementAspect : ProtoAspectInject
{
    public ProtoPool<HasMovementGoalComponent> MovementGoalPool;
    public ProtoPool<NeedCalculatePathEventComponent> NeedCalculatePathPool;

    public ProtoPool<HasCarryIntoGoalComponent> HasCarryIntoGoalPool;
    public ProtoPool<HasTakeFromGoalComponent> HasTakeFromGoalPool;
    public ProtoPool<CarryComponent> CarryComponentPool;

    public ProtoIt InMovementIterator = new(new[]
        {
            typeof(HasMovementGoalComponent),
            typeof(TransformDataComponent),
            typeof(HasCommandTagComponent)
        });
    public ProtoIt NeedCalculatePathIterator = new(new[]
    {
        typeof(NeedCalculatePathEventComponent),
        typeof(HasMovementGoalComponent),
        typeof(TransformDataComponent)
    });
    public ProtoIt InCarryingProcessIterator = new(new[]
    {
        typeof(HasTakeFromGoalComponent),
        typeof(HasCarryIntoGoalComponent),
        typeof(CarryComponent)
    });
}

public struct NeedCalculatePathEventComponent { }

public struct HasMovementGoalComponent
{
    public Vector2 GoalPosition;          // Исходная цель (может быть внутри постройки)
    public Vector2 ResolvedGoalPosition;  // Ближайшая свободная точка снаружи
    public bool IsPathCalculated;
    public List<Vector2> PathPoints;      // Точки пути в мировых координатах (y=0)
    public int CurrentPathIndex;
}

public struct HasTakeFromGoalComponent
{
    public ProtoPackedEntityWithWorld TakeFromGoal;
    public Vector3 GoalPosition;
    public ResourceType GoalType;
}

public struct HasCarryIntoGoalComponent
{
    public ProtoPackedEntityWithWorld CarryIntoGoal;
    public Vector3 GoalPosition;
    public ResourceType GoalType;
}
[ProtoUnityAuthoring]
public struct CarryComponent
{
    public float MaxAmount;
    public float CurrentCarryAmount;
    public ResourceType CurrentResource;
    public bool IsInMovementProcessToTakeFromGoal;
}