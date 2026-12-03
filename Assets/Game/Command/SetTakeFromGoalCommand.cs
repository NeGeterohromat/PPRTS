using Leopotam.EcsProto.QoL;
using Leopotam.EcsProto.Unity;
using UnityEngine;

public class SetTakeFromGoalCommand : ICommand
{
    private ProtoPackedEntityWithWorld unit;
    private ProtoPackedEntityWithWorld warehouse;
    public SetTakeFromGoalCommand(ProtoPackedEntityWithWorld unit, ProtoPackedEntityWithWorld warehouse)
    {
        this.unit = unit;
        this.warehouse = warehouse;
    }

    public void Execute()
    {
        
        unit.TryUnpack(out var world, out var unitEn);
        warehouse.TryUnpack(out var _, out var warehouseEn);

        var movementAspect = world.Aspect<MovementAspect>();
        var gameAspect = world.Aspect<GameAspect>();
        var updateAspect = world.Aspect<UnityUpdateAspect>();

        // Продумать логику отмены!!!

        ref var takeFromComp = ref movementAspect.HasTakeFromGoalPool.Add(unitEn);
        ref var warehouseComp = ref gameAspect.WarehousePool.Get(warehouseEn);
        ref var transformComp = ref updateAspect.TransformDataPool.Get(warehouseEn);

        takeFromComp = new HasTakeFromGoalComponent()
        {
            TakeFromGoal = warehouse,
            GoalPosition = transformComp.Position,
            GoalType = warehouseComp.Resourse
        };

        ref var carryComp = ref movementAspect.CarryComponentPool.Get(unitEn);
        carryComp = new CarryComponent()
        {
            MaxAmount = carryComp.MaxAmount,
            CurrentCarryAmount = 0,
            CurrentResource = warehouseComp.Resourse
        };
    }
}
