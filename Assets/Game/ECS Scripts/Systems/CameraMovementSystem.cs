using Leopotam.EcsProto;
using Leopotam.EcsProto.QoL;
using System.Linq;
using Unity.VisualScripting.FullSerializer;
using UnityEngine;

public class CameraMovementSystem : IProtoInitSystem, IProtoRunSystem
{
    private const float MoveSpeedScale = 0.03f;
    [DI] private ProtoIt CameraIterator = new(new[] 
    {
        typeof(CameraTagComponent),
        typeof(TransformDataComponent)
    });
    [DI] private InputSystem_Actions actions;
    [DI] private UnityUpdateAspect aspect;
    [DI] private MouseSelector mouseSelector;
    [DI] private BuildingGridManager gridManager;

    private Vector2 leftBottomWorldBorder;
    private Vector2 rightTopWorldBorder;

    public void Init(IProtoSystems systems)
    {
        leftBottomWorldBorder = new Vector2(gridManager.LeftBottomWorldBorder.x,
            gridManager.LeftBottomWorldBorder.y) * mouseSelector.GridSize;
        rightTopWorldBorder = new Vector2(gridManager.RightTopWorldBorder.x,
            gridManager.RightTopWorldBorder.y) * mouseSelector.GridSize;
    }

    public void Run()
    {
        var dir = actions.Player.Move.ReadValue<Vector2>();
        if (dir.Equals(Vector2.zero)) return;

        var worldDir = new Vector3(dir.x, 0, dir.y) * MoveSpeedScale;
        foreach (var entity in CameraIterator)
        {
            ref var transform = ref aspect.TransformDataPool.Get(entity);

            transform.Position += worldDir;
            transform.Position = StayInBorders(transform.Position);


            if (!aspect.VisibleByCameraTagPool.Has(entity))
                aspect.VisibleByCameraTagPool.Add(entity);
            if (!aspect.NeedTransformUpdateEventPool.Has(entity))
                aspect.NeedTransformUpdateEventPool.Add(entity);
        }
    }

    private Vector3 StayInBorders(Vector3 vec)
    {
        var newX = vec.x;
        var newY = vec.z;
        if (newX < leftBottomWorldBorder.x)
            newX = leftBottomWorldBorder.x;
        if (newX > rightTopWorldBorder.x)
            newX = rightTopWorldBorder.x;
        if (newY < leftBottomWorldBorder.y)
            newY = leftBottomWorldBorder.y;
        if (newY > rightTopWorldBorder.y)
            newY = rightTopWorldBorder.y;
        return new Vector3(newX, vec.y, newY);
    }
}