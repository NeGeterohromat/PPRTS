using Leopotam.EcsProto;
using Leopotam.EcsProto.QoL;
using System;
using UnityEngine;

public class UpdateAnimationSystem : IProtoRunSystem
{
    [DI] private UnityUpdateAspect _aspect;

    public void Run()
    {
        foreach (var entity in _aspect.NeedUpdateAnimatorEventComponent)
        {
            ref var ev = ref _aspect.NeedUpdateAnimatorEventPool.Get(entity);
            ref var an = ref _aspect.AnimatorPool.Get(entity);

            an.Animator.SetTrigger(Enum.GetName(typeof(Animation), ev.AnimationName));

            _aspect.NeedUpdateAnimatorEventPool.Del(entity);
        }
    }
}