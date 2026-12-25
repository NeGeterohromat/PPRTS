using Leopotam.EcsProto;
using Leopotam.EcsProto.QoL;

public class CommandExecuteSystem : IProtoRunSystem
{
    [DI] private ICommandPopper _commandQueue;

    public void Run()
    {
        while (_commandQueue.HasElements())
        {
            _commandQueue.Pop().Execute();
        }
    }
}