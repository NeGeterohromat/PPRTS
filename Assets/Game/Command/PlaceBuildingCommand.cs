using Leopotam.EcsProto.Unity;
using UnityEngine;
using UnityEngine.UIElements;
using System.Linq;
using Leopotam.EcsProto.QoL;

public class PlaceBuildingCommand : ICommand
{
    private readonly Vector2Int _gridPosition;
    private readonly float _cellSize;
    private readonly GameObject _buildingPrefab;
    private readonly float _yPosition;
    private readonly int _ownerID;
    private readonly ProtoPackedEntityWithWorld[] _builders;
    private readonly bool _isPrePlacement;

    public PlaceBuildingCommand(Vector2Int gridPosition, float cellSize, GameObject buildingPrefab, float yPosition, int ownerID, bool isPrePlacement,
        params ProtoPackedEntityWithWorld[] builders)
    {
        _isPrePlacement = isPrePlacement;
        _cellSize = cellSize;
        _gridPosition = gridPosition;
        _buildingPrefab = buildingPrefab;
        _yPosition = yPosition;
        _ownerID = ownerID;
        _builders = builders;
    }

    public void Execute()
    {
        // ����� ������ ������ �� �������, ��� � � MouseSelector
        BuildingGridData gridData = _buildingPrefab.GetComponent<BuildingGridData>();
        int sizeX = gridData != null ? gridData.GridSize.x : 1;
        int sizeZ = gridData != null ? gridData.GridSize.y : 1;

        // ���������� ������ (����� ��� ��, ��� �������)
        float offsetX = (sizeX * _cellSize) / 2f;
        float offsetZ = (sizeZ * _cellSize) / 2f;

        Vector3 worldPosition = new Vector3(
            _gridPosition.x * _cellSize + offsetX,
            _yPosition,
            _gridPosition.y * _cellSize + offsetZ
        );

        var obj = Object.Instantiate(_buildingPrefab, worldPosition, Quaternion.identity);

        var comps = obj.GetComponent<ProtoUnityAuthoring>().Components;
        var ownerComp = comps.Where(c => c.GetType() == typeof(OwnerComponent)).First();
        var processComp = comps.Where(c => c.GetType() == typeof(InBuildingProcessTagComponent)).First();
        var W = ((InBuildingProcessTagComponent)processComp).TimeForOneBuilder;
        comps.Remove(ownerComp);
        comps.Remove(processComp);

        var processTime = _isPrePlacement ? 0 : W / (1f + 0.75f * (_builders.Length - 1));
        var owner = new OwnerComponent() { OwnerID = _ownerID };
        var process = new InBuildingProcessTagComponent() 
        { 
            CurrentProgress = 0, 
            ProcessTime = processTime, 
            Builders = _builders,
            isBuildersCame = false
        };

        Debug.Log(string.Join(' ', _builders));

        comps.Add(owner);
        comps.Add(process);

        Debug.Log($"��������� ������ �� {_gridPosition}");
    }
}