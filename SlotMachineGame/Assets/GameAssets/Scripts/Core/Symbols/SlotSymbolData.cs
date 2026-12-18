using System;
using UnityEngine;

public enum SlotSymbolType
{
    Seven = 0,
    Cherry = 1,
    Bell = 2,
    TripleBar = 3
}

[Serializable]
public class SlotSymbolData
{
    public SlotSymbolType symbolType;
    public string displayName;
    public Sprite sprite;

    [Min(1)]
    public int weight = 25;

    [Min(0)]
    public int threeOfAKindMultiplier = 5;

    [Min(0)]
    public int twoOfAKindMultiplier = 0;
}
