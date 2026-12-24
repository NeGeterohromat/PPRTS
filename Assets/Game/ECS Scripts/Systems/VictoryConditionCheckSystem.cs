using Leopotam.EcsProto;
using Leopotam.EcsProto.QoL;
using UnityEngine;

public class VictoryConditionCheckSystem : IProtoRunSystem
{
    [DI] private MovementAspect aspect;
    [DI] private GameAspect gameAspect;
    [DI] private ICommandAdder adder;
    [DI] private ThisPlayerID player;
    [DI] private UIEvents uiEvents;

    public int WinMoneyAmount { get; private set; }

    private bool isSomeOneVictory;

    public VictoryConditionCheckSystem(int winMoneyAmount) => WinMoneyAmount = winMoneyAmount;

    public void Run()
    {
        if (isSomeOneVictory) return;

        foreach (var player in gameAspect.PlayerIterator)
        {
            ref var inv = ref gameAspect.Inventories.Get(player);

            if (inv.Money >= WinMoneyAmount)
            {
                isSomeOneVictory = true;
                ref var p = ref gameAspect.Players.Get(player);
                isSomeOneVictory = true;
                var isThisPlayerWin = p.ID == this.player.ID;
                uiEvents.OnVictory.Invoke(isThisPlayerWin);
            }
        }
    }
}
