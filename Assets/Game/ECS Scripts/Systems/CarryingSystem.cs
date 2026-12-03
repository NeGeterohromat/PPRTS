using Leopotam.EcsProto;
using Leopotam.EcsProto.QoL;
using Leopotam.EcsProto.Unity;
using System;
using UnityEngine;

public class CarryingSystem : IProtoRunSystem, IProtoInitSystem
{
    [DI] private MovementAspect _aspect;
    [DI] private UnityUpdateAspect _updateAspect;
    [DI] private GameAspect _gameAspect;
    [DI] private ICommandAdder adder;
    [DI] ThisPlayerID player;
    private float _speed = 0.5f; // настройте под вашу игру
    private ProtoWorld world;

    public void Init(IProtoSystems systems)
    {
        world = systems.World();
    }

    public void Run()
    {
        foreach (var entity in _aspect.InCarryingProcessIterator)
        {
            if (_aspect.MovementGoalPool.Has(entity)) continue; // Unit is going somewhere

            ref var carryComp = ref _aspect.CarryComponentPool.Get(entity);
            ref var carryIntoGoal = ref _aspect.HasCarryIntoGoalPool.Get(entity);
            ref var takeFromGoal = ref _aspect.HasTakeFromGoalPool.Get(entity);
            carryIntoGoal.CarryIntoGoal.TryUnpack(out var _, out var carryIntoEntity);
            takeFromGoal.TakeFromGoal.TryUnpack(out var _, out var takeFromEntity);
            ref var carryIntoWarehouse = ref _gameAspect.WarehousePool.Get(carryIntoEntity);
            ref var takeFromWarehouse = ref _gameAspect.WarehousePool.Get(takeFromEntity);
            if (!carryComp.IsInMovementProcessToTakeFromGoal) // Unit arrived at the destination, directing onward
                TryGoToTakeFromGoal(world.PackEntityWithWorld(entity), ref carryComp, ref takeFromWarehouse,
                    ref carryIntoWarehouse, takeFromGoal.GoalPosition);
            else
                TryGoToCarryIntoGoal(world.PackEntityWithWorld(entity), ref carryComp, ref takeFromWarehouse,
                    ref carryIntoWarehouse, carryIntoGoal.GoalPosition);
        }
    }

    private void TryGoToCarryIntoGoal(ProtoPackedEntityWithWorld unit, ref CarryComponent carry,
        ref WarehouseComponent takeFromGoal, ref WarehouseComponent carryIntoGoal, Vector3 carryIntoPosition)
    {
        if (carry.CurrentResource == ResourceType.None) carry.CurrentResource = takeFromGoal.Resourse;

        if (carry.CurrentResource != takeFromGoal.Resourse) { Debug.LogError("resource type is incorrect!?!?!?"); return; }

        if (carry.CurrentCarryAmount + takeFromGoal.CurrentAmount > carry.MaxAmount)
        {
            takeFromGoal.CurrentAmount -= carry.MaxAmount - carry.CurrentCarryAmount;
            carry.CurrentCarryAmount = carry.MaxAmount;
        }
        else
        {
            carry.CurrentCarryAmount += takeFromGoal.CurrentAmount;
            takeFromGoal.CurrentAmount = 0;
        }

        adder.Add(new MoveEntityCommand(unit, carryIntoPosition, player.ID));
        carry.IsInMovementProcessToTakeFromGoal = false;
    }

    private void TryGoToTakeFromGoal(ProtoPackedEntityWithWorld unit, ref CarryComponent carry, 
        ref WarehouseComponent takeFromGoal, ref WarehouseComponent carryIntoGoal, Vector3 takeFromPosition)
    {
        if (carryIntoGoal.Resourse == ResourceType.None) carryIntoGoal.Resourse = carry.CurrentResource;

        if (carryIntoGoal.Resourse != carry.CurrentResource) { Debug.LogError("resource type is incorrect!?!?!?"); return; }

        if (carryIntoGoal.CurrentAmount + carry.CurrentCarryAmount > carryIntoGoal.MaxAmount)
        {
            carry.CurrentCarryAmount -= carryIntoGoal.MaxAmount - carryIntoGoal.CurrentAmount;
            carryIntoGoal.CurrentAmount = carryIntoGoal.MaxAmount;            
        }
        else
        {
            carryIntoGoal.CurrentAmount += carry.CurrentCarryAmount;
            carry.CurrentCarryAmount = 0;
            carry.CurrentResource = ResourceType.None;
        }
        adder.Add(new MoveEntityCommand(unit,takeFromPosition,player.ID));
        carry.IsInMovementProcessToTakeFromGoal = true;
    }
}

