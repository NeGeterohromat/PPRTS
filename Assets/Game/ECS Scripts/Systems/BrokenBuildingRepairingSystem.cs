using Leopotam.EcsProto;
using Leopotam.EcsProto.QoL;
using UnityEngine;

public class BrokenBuildingRepairingSystem : IProtoRunSystem
{
    [DI] private GameAspect aspect;

    public void Run()
    {
        foreach (var building in aspect.BrokenIterator)
        {
            ref var tag = ref aspect.BrokenBuildingTagPool.Get(building);

            tag.TimeToRepair -= Time.deltaTime;

            if (tag.TimeToRepair <= 0)
                aspect.BrokenBuildingTagPool.Del(building);
        }
    }
}