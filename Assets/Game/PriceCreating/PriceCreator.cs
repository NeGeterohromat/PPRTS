using UnityEngine;

public class PriceCreator
{
    public float GetCurrentPrice(ResourceType type)
    {
        // POKA ZAGLUSHKA
        switch (type)
        {
            case ResourceType.Coal: return 60;
            case ResourceType.Food: return 20;
            case ResourceType.Gas: return 300; //90;
            case ResourceType.Oil: return 120;
            case ResourceType.Steel: return 160;
            case ResourceType.Wood: return 40;
        }
        return 0;
    }
}
