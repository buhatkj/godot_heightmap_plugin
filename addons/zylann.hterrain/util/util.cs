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
        x |= x >> 16;
        return x + 1;
    }

    public static int IntegerSquareRoot(int x)
    {
        int r = (int)MathF.Round(MathF.Sqrt(x));
        if (r * r == x)
            return r;
        return -1;
    }

    /// <summary>
    /// Formats integer using a separator between each 3-digit group
    /// </summary>
    public static string FormatInteger(int n, string sep = ",")
    {
        bool negative = n < 0;
        if (negative) n = -n;

        string s = "";
        while (n >= 1000)
        {
            s = sep + (n % 1000).ToString("D3") + s;
            n /= 1000;
        }

        return negative ? $"-{n}{s}" : $"{n}{s}";
    }

    public static bool IsInEditedScene(Node node)
    {
        if (!node.IsInsideTree())
            return false;
        var editedScene = node.GetTree().EditedSceneRoot;
        if (node == editedScene)
            return true;
        return editedScene != null && editedScene.IsAncestorOf(node);
    }

    // CubeMesh doesn't have a wireframe option
    public static Mesh CreateWirecubeMesh(Color color = default)
    {
        if (color == default) color = new Color(1, 1, 1);

        var positions = new Vector3[]
        {
            new(0,0,0), new(1,0,0), new(1,0,1), new(0,0,1),
            new(0,1,0), new(1,1,0), new(1,1,1), new(0,1,1),
        };
        var colors = new Color[] { color, color, color, color, color, color, color, color };
        var indices = new int[]
        {
            0,1, 1,2, 2,3, 3,0,
            4,5, 5,6, 6,7, 7,4,
            0,4, 1,5, 2,6, 3,7
        };

        var arrays = new GodotArray();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex]  = positions;
        arrays[(int)Mesh.ArrayType.Color]   = colors;
        arrays[(int)Mesh.ArrayType.Index]   = indices;

        var mesh = new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Lines, arrays);
        return mesh;
    }

    public struct CroppedImageParams
    {
        public Rect2I SrcRect;
        public Vector2I DstPos;
    }

    public static CroppedImageParams GetCroppedImageParams(
        int srcW, int srcH, int dstW, int dstH, Vector2 anchor)
    {
        var relAnchor = (anchor + Vector2.One) / 2.0f;

        float dstXf = (dstW - srcW) * relAnchor.X;
        float dstYf = (dstH - srcH) * relAnchor.Y;

        int srcX = 0, srcY = 0;
        int dstX = (int)dstXf, dstY = (int)dstYf;

        if (dstX < 0) { srcX -= dstX; srcW -= dstX; dstX = 0; }
        if (dstY < 0) { srcY -= dstY; srcH -= dstY; dstY = 0; }
        if (dstX + srcW >= dstW) srcW = dstW - dstX;
        if (dstY + srcH >= dstH) srcH = dstH - dstY;

        return new CroppedImageParams
        {
            SrcRect = new Rect2I(srcX, srcY, srcW, srcH),
            DstPos  = new Vector2I(dstX, dstY)
        };
    }

    public static Image GetCroppedImage(
        Image src, int width, int height, Color? fillColor = null, Vector2? anchor = null)
    {
        var anch = anchor ?? new Vector2(-1, -1);
        if (width == src.GetWidth() && height == src.GetHeight())
            return src;
        var im = Image.CreateEmpty(width, height, false, src.GetFormat());
        if (fillColor.HasValue)
            im.Fill(fillColor.Value);
        var p = GetCroppedImageParams(src.GetWidth(), src.GetHeight(), width, height, anch);
        im.BlitRect(src, p.SrcRect, p.DstPos);
        return im;
    }

    public static Color GetPixelClamped(Image im, int x, int y)
    {
        x = Mathf.Clamp(x, 0, im.GetWidth() - 1);
        y = Mathf.Clamp(y, 0, im.GetHeight() - 1);
        return im.GetPixel(x, y);
    }

    public static void UpdateConfigurationWarning(Node node, bool recursive)
    {
        if (!Engine.IsEditorHint())
            return;
        node.UpdateConfigurationWarnings();
        if (recursive)
        {
            for (int i = 0; i < node.GetChildCount(); i++)
                UpdateConfigurationWarning(node.GetChild(i), true);
        }
    }

    /// <summary>
    /// Generic way to apply editor scale to a plugin UI scene.
    /// </summary>
    public static void ApplyDpiScale(Node root, float dpiScale)
    {
        if (dpiScale == 1.0f)
            return;
        var toProcess = new System.Collections.Generic.Stack<Node>();
        toProcess.Push(root);
        while (toProcess.Count > 0)
        {
            var node = toProcess.Pop();
            if (node is Window win)
            {
                win.Size = new Vector2I(
                    (int)(win.Size.X * dpiScale),
                    (int)(win.Size.Y * dpiScale));
            }
            else if (node is Viewport || node is SubViewport)
            {
                // skip
            }
            else if (node is Control ctrl)
            {
                if (ctrl.CustomMinimumSize != Vector2.Zero)
                    ctrl.CustomMinimumSize = ctrl.CustomMinimumSize * dpiScale;
                var parent = ctrl.GetParent();
                if (parent != null && parent is not Container)
                {
                    ctrl.OffsetBottom *= dpiScale;
                    ctrl.OffsetLeft   *= dpiScale;
                    ctrl.OffsetTop    *= dpiScale;
                    ctrl.OffsetRight  *= dpiScale;
                }
            }
            for (int i = 0; i < node.GetChildCount(); i++)
                toProcess.Push(node.GetChild(i));
        }
    }

    public static bool WriteImportFile(Dictionary settings, string impFpath, HTLoggerBase logger)
    {
        var f = FileAccess.Open(impFpath, FileAccess.ModeFlags.Write);
        if (f == null)
        {
            var err = FileAccess.GetOpenError();
            logger.Error($"Could not open '{impFpath}' for write, error {HTErrors.GetMessage(err)}");
            return false;
        }

        foreach (var sectionKey in settings.Keys)
        {
            f.StoreLine($"[{sectionKey}]");
            f.StoreLine("");
            var sectionDict = (Dictionary)settings[sectionKey];
            foreach (var key in sectionDict.Keys)
            {
                var v = sectionDict[key];
                string sv;
                if (v.VariantType == Variant.Type.String)
                {
                    string vs = v.As<string>();
                    sv = $"\"{vs.Replace("\"", "\\\"")}\"";
                }
                else if (v.VariantType == Variant.Type.Bool)
                    sv = v.As<bool>() ? "true" : "false";
                else
                    sv = v.ToString();
                f.StoreLine($"{key}={sv}");
            }
            f.StoreLine("");
        }

        return true;
    }

    /// <summary>
    /// Optimize: Godot 4 has lost the ability to update textures partially,
    /// so we blit into the full image and re-upload it.
    /// </summary>
    public static void UpdateTexturePartial(
        ImageTexture tex, Image im, Rect2I srcRect, Vector2I dstPos)
    {
        var full = tex.GetImage();
        full.BlitRect(im, srcRect, dstPos);
        tex.Update(full);
    }

    /// <summary>
    /// Should be used because if set_shader_parameter has never been called,
    /// get_shader_parameter will return null even if the shader has a default value.
    /// </summary>
    public static Variant GetShaderMaterialParameter(ShaderMaterial material, StringName paramName)
    {
        var v = material.GetShaderParameter(paramName);
        if (v.VariantType == Variant.Type.Nil)
        {
            var shader = material.Shader;
            if (shader != null)
                v = RenderingServer.ShaderGetParameterDefault(shader.GetRid(), paramName);
        }
        return v;
    }

    public static Node GetNodeInParents(Node node, Type klass)
    {
        while (node != null)
        {
            node = node.GetParent();
            if (node != null && klass.IsInstanceOfType(node))
                return node;
        }
        return null;
    }

    public static Node FindFirstNode(Node node, Type klass)
    {
        if (klass.IsInstanceOfType(node))
            return node;
        for (int i = 0; i < node.GetChildCount(); i++)
        {
            var found = FindFirstNode(node.GetChild(i), klass);
            if (found != null) return found;
        }
        return null;
    }
}
