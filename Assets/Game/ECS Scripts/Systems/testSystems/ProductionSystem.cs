using Leopotam.EcsProto;
using Leopotam.EcsProto.QoL;
using UnityEngine;

public class ProductionSystem : IProtoInitSystem, IProtoRunSystem
{
    [DI] private GameAspect _aspect;
    [DI] private UIEvents _uiEvents;

    private ProtoIt _producers;
    private ProtoIt _players;

    public void Init(IProtoSystems systems)
    {
        _producers = new ProtoIt(new[] { typeof(ProductionComponent), typeof(BuildingHealthComponent) });
        _producers.Init(systems.World());

        _players = new ProtoIt(new[] { typeof(PlayerTagComponent), typeof(PlayerInventoryComponent) });
        _players.Init(systems.World());
    }

    public void Run()
    {
        float dt = Time.deltaTime;

        foreach (ProtoEntity entity in _producers)
        {
            ref var prod = ref _aspect.Productions.Get(entity);
            ref var health = ref _aspect.BuildingHealths.Get(entity);

            if (health.Current <= 0) continue;

            prod.Progress += dt;

            if (prod.Progress >= prod.CycleTime)
            {
                prod.Progress -= prod.CycleTime;

                int ownerId = 1;
                if (_aspect.OwnerComponents.Has(entity))
                {
                    ref var owner = ref _aspect.OwnerComponents.Get(entity);
                    ownerId = owner.OwnerID; 
                }

                foreach (var player in _players)
                {
                    ref var playerTag = ref _aspect.Players.Get(player);

                    if (playerTag.ID == ownerId)
                    {
                        ref var inv = ref _aspect.Inventories.Get(player);

                        switch (prod.OutputResource)
                        {
                            case ResourceType.Wood:
                                inv.Wood += prod.BaseRate;
                                if (ownerId == 1 && _uiEvents != null) _uiEvents.OnUpdateWood.Invoke(inv.Wood);
                                break;
                            case ResourceType.Coal:
                                inv.Coal += prod.BaseRate;
                                if (ownerId == 1 && _uiEvents != null) _uiEvents.OnUpdateCoal.Invoke(inv.Coal);
                                break;
                            case ResourceType.Oil:
                                inv.Oil += prod.BaseRate;
                                if (ownerId == 1 && _uiEvents != null) _uiEvents.OnUpdateOil.Invoke(inv.Oil);
                                break;
                            case ResourceType.Gas:
                                inv.Gas += prod.BaseRate;
                                if (ownerId == 1 && _uiEvents != null) _uiEvents.OnUpdateGas.Invoke(inv.Gas);
                                break;
                        }

                        Debug.Log($"[ProductionSystem] Игрок {ownerId} получил {prod.BaseRate} {prod.OutputResource}.");

                        break; 
                    }
                }
            }
        }
    }
}