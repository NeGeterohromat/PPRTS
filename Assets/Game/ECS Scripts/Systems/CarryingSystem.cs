using Leopotam.EcsProto;
using Leopotam.EcsProto.QoL;
using Leopotam.EcsProto.Unity;
using System;
using UnityEngine;
using UnityEngine.Events;
using static UnityEngine.EventSystems.EventTrigger;

public class CarryingSystem : IProtoRunSystem, IProtoInitSystem
{
    [DI] private MovementAspect _aspect;
    [DI] private GameAspect _gameAspect;
    [DI] private ICommandAdder adder;
    [DI] ThisPlayerID player;
    [DI] UIEvents uiEvents;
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
            ref var ownerComponent = ref _gameAspect.OwnerComponents.Get(entity);
            if (_gameAspect.TradeBasePool.Has(carryIntoEntity))
            {
                ref var tradeBaseComponent = ref _gameAspect.TradeBasePool.Get(carryIntoEntity);
                ToggleUnitCarrying(ref carryComp, entity, ref takeFromWarehouse, ref carryIntoWarehouse, ref takeFromGoal, 
                    ref carryIntoGoal, true, ref tradeBaseComponent, ref carryIntoEntity, ownerComponent.OwnerID);
            }
            else
            {
                var tradeFiction = new TradeBaseComponent();
                ToggleUnitCarrying(ref carryComp, entity, ref takeFromWarehouse, ref carryIntoWarehouse, ref takeFromGoal,
                    ref carryIntoGoal, false, ref tradeFiction, ref carryIntoEntity, ownerComponent.OwnerID);
            }
        }
    }

    private void ToggleUnitCarrying(ref CarryComponent carryComp, ProtoEntity entity, ref WarehouseComponent takeFromWarehouse,
        ref WarehouseComponent carryIntoWarehouse, ref HasTakeFromGoalComponent takeFromGoal, ref HasCarryIntoGoalComponent carryIntoGoal,
        bool isTradeBase, ref TradeBaseComponent tradeBaseComponent, ref ProtoEntity carryIntoEntity, int ownerID)
    {

        if (!carryComp.IsInMovementProcessToTakeFromGoal) // Unit arrived at the destination, directing onward
            TryGoToTakeFromGoal(world.PackEntityWithWorld(entity), ref carryComp, ref takeFromWarehouse,
                ref carryIntoWarehouse, takeFromGoal.GoalPosition, isTradeBase, ref tradeBaseComponent, ref carryIntoEntity, ownerID);
        else
            TryGoToCarryIntoGoal(world.PackEntityWithWorld(entity), ref carryComp, ref takeFromWarehouse,
                ref carryIntoWarehouse, carryIntoGoal.GoalPosition, ownerID);
    }

    private void TryGoToCarryIntoGoal(ProtoPackedEntityWithWorld unit, ref CarryComponent carry,
        ref WarehouseComponent takeFromGoal, ref WarehouseComponent carryIntoGoal, Vector3 carryIntoPosition, int ownerID)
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

        adder.Add(new MoveEntityCommand(unit, carryIntoPosition, ownerID));
        carry.IsInMovementProcessToTakeFromGoal = false;
    }

    private void TryGoToTakeFromGoal(ProtoPackedEntityWithWorld unit, ref CarryComponent carry, 
        ref WarehouseComponent takeFromGoal, ref WarehouseComponent carryIntoGoal, Vector3 takeFromPosition,
        bool isTradeBase, ref TradeBaseComponent tradeBaseComponent, ref ProtoEntity carryIntoEntity, int ownerID)
    {
        if (isTradeBase)
        {
            PutInTradeBase(ref carry, ref tradeBaseComponent, ref carryIntoEntity, ownerID);
        }
        else
        {
            PutInWarehouse(ref carry, ref carryIntoGoal);
        }


        adder.Add(new MoveEntityCommand(unit,takeFromPosition,ownerID));
        carry.IsInMovementProcessToTakeFromGoal = true;
    }

    private void PutInWarehouse(ref CarryComponent carry, ref WarehouseComponent carryIntoGoal)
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
    }

    private void PutInTradeBase(ref CarryComponent carry, ref TradeBaseComponent tradeBaseComponent, ref ProtoEntity carryIntoEntity, int ownerID)
    {
        foreach (var player in _gameAspect.PlayerIterator) 
        {
            ref var pid = ref _gameAspect.Players.Get(player);

            if (pid.ID != ownerID) continue;

            ref var inv = ref _gameAspect.Inventories.Get(player);

            switch (carry.CurrentResource)
            {
                case ResourceType.Coal: tradeBaseComponent.Coal += carry.CurrentCarryAmount; 
                    inv.Coal -= carry.CurrentCarryAmount;
                    if (pid.ID == this.player.ID)
                        uiEvents.OnUpdateCoal.Invoke(inv.Coal); 
                    break;
                case ResourceType.Food: tradeBaseComponent.Food += carry.CurrentCarryAmount;
                    inv.Food -= carry.CurrentCarryAmount;
                    //if (pid.ID == this.player.ID)
                        //uiEvents.OnUpdateFood.Invoke(inv.Food);
                    break;
                case ResourceType.Gas: tradeBaseComponent.Gas += carry.CurrentCarryAmount;
                    inv.Gas -= carry.CurrentCarryAmount;
                    if (pid.ID == this.player.ID)
                        uiEvents.OnUpdateGas.Invoke(inv.Gas);
                    break;
                case ResourceType.Oil: tradeBaseComponent.Oil += carry.CurrentCarryAmount;
                    inv.Oil -= carry.CurrentCarryAmount;
                    if (pid.ID == this.player.ID)
                        uiEvents.OnUpdateOil.Invoke(inv.Oil);
                    break;
                case ResourceType.Wood: tradeBaseComponent.Wood += carry.CurrentCarryAmount;
                    inv.Wood -= carry.CurrentCarryAmount;
                    if (pid.ID == this.player.ID)
                        uiEvents.OnUpdateWood.Invoke(inv.Wood);
                    break;
                case ResourceType.Steel: tradeBaseComponent.Steel += carry.CurrentCarryAmount;
                    //inv.Steel -= carry.CurrentCarryAmount;
                    //if (pid.ID == this.player.ID)
                        //uiEvents.OnUpdateSteel.Invoke(inv.Steel);
                        break;
            }
            if (!_gameAspect.NeedTradeBaseUpdateEventPool.Has(carryIntoEntity))
                _gameAspect.NeedTradeBaseUpdateEventPool.Add(carryIntoEntity);
            carry.CurrentCarryAmount = 0;
            carry.CurrentResource = ResourceType.None;

            break;
        }
    }
}

