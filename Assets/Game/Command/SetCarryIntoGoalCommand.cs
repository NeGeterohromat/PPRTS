using Leopotam.EcsProto.QoL;
using Leopotam.EcsProto.Unity;
using UnityEngine;

public class SetCarryIntoGoalCommand : ICommand
{
    private ProtoPackedEntityWithWorld unit;
    private ProtoPackedEntityWithWorld warehouse;
    public SetCarryIntoGoalCommand(ProtoPackedEntityWithWorld unit, ProtoPackedEntityWithWorld warehouse)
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

        if (!movementAspect.HasTakeFromGoalPool.Has(unitEn))
        {
            Debug.Log("unit has not TakeFromGoal");
            return;
        }

        ref var commandComp = ref updateAspect.HasCommandTagPool.Add(unitEn);
        commandComp.CommandType = CommandType.Carry;

        ref var carryIntoComp = ref movementAspect.HasCarryIntoGoalPool.Add(unitEn);
        ref var takeFromComp = ref movementAspect.HasTakeFromGoalPool.Get(unitEn);
        ref var warehouseComp = ref gameAspect.WarehousePool.Get(warehouseEn);
        ref var transformComp = ref updateAspect.TransformDataPool.Get(warehouseEn);

        if (carryIntoComp.GoalType != ResourceType.None && carryIntoComp.GoalType != takeFromComp.GoalType)
        {
            Debug.Log($"CarryInto Resource {carryIntoComp.GoalType} and TakeFrom Resource {takeFromComp.GoalType} are different");
            return;
        }

        carryIntoComp = new HasCarryIntoGoalComponent()
        {
            CarryIntoGoal = warehouse,
            GoalPosition = transformComp.Position,
            GoalType = warehouseComp.Resourse
        };
    }
}
