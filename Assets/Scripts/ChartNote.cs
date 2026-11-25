using UnityEngine;
using System;

[Serializable]
public class ChartNote
{
    public int tick;
    public float timeInSeconds;
    public int lane; // 0-4; G, R, Y, B, O
    public float duration;
    public bool spawned;
}
