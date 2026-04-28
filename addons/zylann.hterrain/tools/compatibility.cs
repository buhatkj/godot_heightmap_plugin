using Godot;
using System;
using System.Linq;

public static class GDCompat
{
    // Compatibility wrapper for GD.Assert and GD.AssertMsg
    public static void Assert(bool condition, string msg = "")
    {
        if (!condition)
        {
            if (string.IsNullOrEmpty(msg))
                GD.PrintErr("Assertion failed");
            else
                GD.PrintErr($"Assertion failed: {msg}");
        }
    }

    public static void AssertMsg(bool condition, string msg)
    {
        Assert(condition, msg);
    }

    // Compatibility wrapper for GD.GetEditorInterface
    public static EditorInterface GetEditorInterface()
    {
        if (Engine.IsEditorHint())
            return Engine.GetEditorInterface();
        return null;
    }

    // Helper for SubViewport clear modes (Godot 4.6)
    public enum SubViewportClearMode
    {
        None,
        Color,
        Depth,
        All
    }

    // Convert to Godot's SubViewport.ClearMode
    public static SubViewport.ClearMode ToClearMode(SubViewportClearMode mode)
    {
        return mode switch
        {
            SubViewportClearMode.None => SubViewport.ClearMode.None,
            SubViewportClearMode.Color => SubViewport.ClearMode.Color,
            SubViewportClearMode.Depth => SubViewport.ClearMode.Depth,
            SubViewportClearMode.All => SubViewport.ClearMode.All,
            _ => SubViewport.ClearMode.None
        };
    }

    // Conversion for Vector2I division by float
    public static Vector2 Divide(this Vector2I vec, float divisor)
    {
        return new Vector2(vec.x / divisor, vec.y / divisor);
    }

    // Helper to create an empty Image with proper API
    public static Image CreateEmptyImage(int width, int height, bool useAlpha, Image.Format format)
    {
        var img = new Image();
        img.CreateEmpty(width, height, useAlpha, format);
        return img;
    }

    // Extension method to simulate GD.New for Image
    public static Image NewImage(int width, int height, bool useAlpha, Image.Format format)
    {
        var img = new Image();
        img.CreateEmpty(width, height, useAlpha, format);
        return img;
    }
}
