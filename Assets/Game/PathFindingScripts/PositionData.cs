using UnityEngine;
using System;

[Serializable]
public struct PositionData
{
    public int X;
    public int Y;

    public bool isBuilding;
    public bool isUpBorder;
    public bool isDownBorder;
    public bool isLeftBorder;
    public bool isRightBorder;

    public PositionData(int x, int y)
    {
        X = x;
        Y = y;
        isBuilding = false;
        isUpBorder = false;
        isDownBorder = false;
        isLeftBorder = false;
        isRightBorder = false;
    }
}