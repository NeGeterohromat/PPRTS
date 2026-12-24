using Leopotam.EcsProto;
using Leopotam.EcsProto.QoL;
using Leopotam.EcsProto.Unity;
using UnityEngine;

public class ProductionSystem : IProtoInitSystem, IProtoRunSystem
{
    [DI] private GameAspect _aspect;
    [DI] private UnityUpdateAspect _updateAspect;
    [DI] private UIEvents _uiEvents;

    private ProtoIt _producers;
    private ProtoIt _players;
    [DI] private ThisPlayerID playerID;

    public void Init(IProtoSystems systems)
    {
        _producers = new ProtoIt(new[] { typeof(ProductionComponent), typeof(BuildingHealthComponent), typeof(OwnerComponent), typeof(WarehouseComponent) });
        _producers.Init(systems.World());

        _players = new ProtoIt(new[] { typeof(PlayerTagComponent), typeof(PlayerInventoryComponent) });
        _players.Init(systems.World());
    }

    public void Run()
    {
        float dt = Time.deltaTime;

        foreach (ProtoEntity entity in _producers)
        {
            if (_aspect.InBuildingProcessTagPool.Has(entity)) continue;

            ref var prod = ref _aspect.Productions.Get(entity);
            ref var health = ref _aspect.BuildingHealths.Get(entity);
            ref var ware = ref _aspect.WarehousePool.Get(entity);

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
                    ref var p = ref _aspect.Players.Get(player);
                    ref var owner = ref _aspect.OwnerComponents.Get(entity);
                    if (p.ID != owner.OwnerID) continue;

                    ref var inv = ref _aspect.Inventories.Get(player);

                    var isResourseMined = false;

                    switch (prod.OutputResource)
                    {
                        case ResourceType.Wood:
                            if (ware.CurrentAmount + prod.BaseRate <= ware.MaxAmount)
                            {
                                isResourseMined = true;
                                inv.Wood += prod.BaseRate;
                                ware.CurrentAmount += prod.BaseRate;

                                if (p.ID == playerID.ID) _uiEvents.OnUpdateWood.Invoke(inv.Wood);
                            }
                            break;
                        case ResourceType.Coal:
                            if (ware.CurrentAmount + prod.BaseRate <= ware.MaxAmount)
                            {
                                isResourseMined = true;
                                inv.Coal += prod.BaseRate;
                                ware.CurrentAmount += prod.BaseRate;

                                if (p.ID == playerID.ID) _uiEvents.OnUpdateCoal.Invoke(inv.Coal);
                            }
                            break;
                        //case ResourceType.Steel: inv.Steel += prod.BaseRate; break;
                        case ResourceType.Oil:
                            if (ware.CurrentAmount + prod.BaseRate <= ware.MaxAmount)
                            {
                                isResourseMined = true;
                                inv.Oil += prod.BaseRate;
                                ware.CurrentAmount += prod.BaseRate;

                                if (p.ID == playerID.ID) _uiEvents.OnUpdateOil.Invoke(inv.Oil);
                            }
                            break;
                        case ResourceType.Gas:
                            if (ware.CurrentAmount + prod.BaseRate <= ware.MaxAmount)
                            {
                                isResourseMined = true;
                                inv.Gas += prod.BaseRate;
                                ware.CurrentAmount += prod.BaseRate;

                                if (p.ID == playerID.ID) _uiEvents.OnUpdateGas.Invoke(inv.Gas);
                            }
                            break;
                    }
                    if (isResourseMined)
                        Debug.Log($"[Сбор] Здание добыло {prod.BaseRate} {prod.OutputResource}. " +
                              $"В инвентаре: Нефть={inv.Oil}, Газ={inv.Gas}, Уголь={inv.Coal}");
                    else
                        Debug.Log($"У здания {prod.OutputResource} кончилось место во внутреннем хранилище");
                }
            }
        }
    }
}