using UnityEngine;
using System;

[Serializable]
public class ChartNote
{
    public int tick;
    public float timeInSeconds;
    public int measureIndex;
    public int lane;
    public float duration;
    public bool spawned;
}
