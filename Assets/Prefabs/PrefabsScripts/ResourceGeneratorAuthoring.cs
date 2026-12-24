using Leopotam.EcsProto.QoL;
using Leopotam.EcsProto.Unity;
using UnityEngine;

public class ResourceGeneratorAuthoring : WarehouseAuthoring
{
    [Header("Настройки здания")]
    public int OwnerId = 1;
    public ResourceType ResourceToProduce = ResourceType.Wood;
    public float BaseRate = 5f;
    public float CycleTime = 2f;

    protected override void Start()
    {
        base.Start();

        Entity().TryUnpack(out var world, out var entity);

        var aspect = world.Aspect<GameAspect>();

        ref var prod = ref aspect.Productions.Get(entity);
        prod = new ProductionComponent
        {
            OutputResource = ResourceToProduce,
            BaseRate = BaseRate,
            CycleTime = CycleTime,
            Progress = 0
        };
        ref var ware = ref aspect.WarehousePool.Get(entity);
        ware.Resourse = ResourceToProduce;
    }
}