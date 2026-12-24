using Leopotam.EcsProto.QoL;
using Leopotam.EcsProto.Unity;
using UnityEngine;

public class WarehouseAuthoring : ProtoUnityAuthoring
{
    [Header("Настройки склада")]
    public float MaxResourceAmount = 400f;

    protected override void Start()
    {
        base.Start();

        Entity().TryUnpack(out var world, out var entity);

        var aspect = world.Aspect<GameAspect>();
        var updateAspect = world.Aspect<UnityUpdateAspect>();

        ref var pos = ref aspect.Positions.Get(entity);
        pos = new PositionComponent { X = transform.position.x, Y = transform.position.z };

        ref var transformComp = ref updateAspect.TransformDataPool.Get(entity);
        transformComp = new TransformDataComponent()
        {
            Position = transform.position,
            Rotation = transform.rotation
        };

        ref var health = ref aspect.BuildingHealths.Get(entity);
        health = new BuildingHealthComponent { Current = 100, Max = 100 };

        ref var ware = ref aspect.WarehousePool.Get(entity);
        ware = new WarehouseComponent
        {
            Resourse = ResourceType.None,
            CurrentAmount = 0,
            MaxAmount = MaxResourceAmount
        };
    }
}