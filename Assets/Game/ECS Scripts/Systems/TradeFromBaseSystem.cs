using Leopotam.EcsProto;
using Leopotam.EcsProto.QoL;
using UnityEngine;

public class TradeFromBaseSystem : IProtoRunSystem
{
    [DI] private GameAspect _aspect;
    [DI] private UIEvents uiEvents;
    [DI] private PriceCreator priceCreator;
    [DI] private ThisPlayerID playerID;

    public void Run()
    {
        foreach (ProtoEntity entity in _aspect.TradeBaseIterator)
        {
            if (_aspect.InBuildingProcessTagPool.Has(entity)) continue;

            ref var trade = ref _aspect.TradeBasePool.Get(entity);

            foreach (var player in _aspect.PlayerIterator)
            {
                ref var p = ref _aspect.Players.Get(player);
                ref var owner = ref _aspect.OwnerComponents.Get(entity);
                if (p.ID != owner.OwnerID) continue;

                ref var inv = ref _aspect.Inventories.Get(player);

                inv.Money += priceCreator.GetCurrentPrice(ResourceType.Coal) * trade.Coal;
                inv.Money += priceCreator.GetCurrentPrice(ResourceType.Food) * trade.Food;
                inv.Money += priceCreator.GetCurrentPrice(ResourceType.Gas) * trade.Gas;
                inv.Money += priceCreator.GetCurrentPrice(ResourceType.Oil) * trade.Oil;
                inv.Money += priceCreator.GetCurrentPrice(ResourceType.Steel) * trade.Steel;
                inv.Money += priceCreator.GetCurrentPrice(ResourceType.Wood) * trade.Wood;


                if (p.ID == playerID.ID)
                    uiEvents.OnUpdateMoney.Invoke(inv.Money);

                _aspect.NeedTradeBaseUpdateEventPool.Del(entity);

                Debug.Log($"current money: {inv.Money}");
            }
        }
    }
    
}
