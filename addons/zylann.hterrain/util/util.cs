using Godot;
using Godot.Collections;
using System;
using System.Collections.Generic;
using GodotArray = Godot.Collections.Array;

[Tool]
public static class HTUtil
{
    /// <summary>
    /// Godot has this internally but doesn't expose it
    /// </summary>
    public static int NextPowerOfTwo(int x)
    {
        x -= 1;
        x |= x >> 1;
        x |= x >> 2;
        x |= x >> 4;
        x |= x >> 8;
        return x + 1;
    }
