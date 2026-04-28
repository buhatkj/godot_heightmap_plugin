using Godot;
using System;
using System.Collections.Generic;

[Tool]
public partial class HTBrush : Resource
{
    public const string SHAPES_DIR = "addons/zylann.hterrain/tools/brush/shapes";
    public const string DEFAULT_BRUSH_TEXTURE_PATH = SHAPES_DIR + "/round2.exr";
    // PascalCase aliases for C# convention
    public const string DefaultBrushTexturePath = DEFAULT_BRUSH_TEXTURE_PATH;

    // Reasonable size for sliders to be usable
    public const int MIN_SIZE_FOR_SLIDERS = 2;
    public const int MAX_SIZE_FOR_SLIDERS = 500;
    public const int MIN_OPACITY_FOR_SLIDERS = 0;
    public const int MAX_OPACITY_FOR_SLIDERS = 100;
    // PascalCase aliases
    public const int MinSizeForSliders = MIN_SIZE_FOR_SLIDERS;
    public const int MaxSizeForSliders = MAX_SIZE_FOR_SLIDERS;
    public const int MinOpacityForSliders = MIN_OPACITY_FOR_SLIDERS;
    public const int MaxOpacityForSliders = MAX_OPACITY_FOR_SLIDERS;
    // Absolute size limit. Terrains can't be larger than that, and it will be very slow to paint
    public const int MAX_SIZE = 4000;

    [Signal]
    public delegate void SizeChangedEventHandler(int newSize);

    [Signal]
    public delegate void OpacityChangedEventHandler(float newOpacity);

    [Signal]
    public delegate void ShapesChangedEventHandler();

    [Signal]
    public delegate void ShapeIndexChangedEventHandler();

    private int _size = 32;
    private float _opacity = 1.0f;
    private bool _randomRotation = false;
    private bool _pressureEnabled = false;
    private float _pressureOverScale = 0.5f;
    private float _pressureOverOpacity = 0.5f;
    private float _frequencyDistance = 0.0f;
    private int _frequencyTimeMs = 0;
    private ImageTexture[] _shapes = new Texture2D[0];

    private int _shapeIndex = 0;
    private bool _shapeCyclingEnabled = false;
    private Vector2 _prevPosition = new Vector2(-999, -999);
    private ulong _prevTimeMs = 0;

    public void SetSize(int size)
    {
        if (size < 1)
        {
            size = 1;
        }
        if (size != _size)
        {
            _size = size;
            EmitSignal(SignalName.SizeChanged, _size);
        }
    }

    public int GetSize()
    {
        return _size;
    }

    public void SetOpacity(float opacity)
    {
        var newOpacity = Mathf.Clamp(opacity, 0.0f, 1.0f);

        if (newOpacity != _opacity)
        {
            _opacity = newOpacity;
            EmitSignal(SignalName.OpacityChanged, _opacity);
        }
    }

    public float GetOpacity()
    {
        return _opacity;
    }

    public void SetRandomRotationEnabled(bool enabled)
    {
        _randomRotation = enabled;
    }

    public bool IsRandomRotationEnabled()
    {
        return _randomRotation;
    }

    public void SetPressureEnabled(bool enabled)
    {
        _pressureEnabled = enabled;
    }

    public bool IsPressureEnabled()
    {
        return _pressureEnabled;
    }

    public void SetPressureOverScale(float amount)
    {
        _pressureOverScale = Mathf.Clamp(amount, 0.0f, 1.0f);
    }

    public float GetPressureOverScale()
    {
        return _pressureOverScale;
    }

    public void SetPressureOverOpacity(float amount)
    {
        _pressureOverOpacity = Mathf.Clamp(amount, 0.0f, 1.0f);
    }

    public float GetPressureOverOpacity()
    {
        return _pressureOverOpacity;
    }

    public void SetFrequencyDistance(float d)
    {
        _frequencyDistance = Mathf.Max(d, 0.0f);
    }

    public float GetFrequencyDistance()
    {
        return _frequencyDistance;
    }

    public void SetFrequencyTimeMs(int t)
    {
        if (t < 0)
        {
            t = 0;
        }
        _frequencyTimeMs = t;
    }

    public int GetFrequencyTimeMs()
    {
        return _frequencyTimeMs;
    }

    public void SetShapes(ImageTexture[] shapes)
    {
        GDCompat.AssertMsg(shapes.Length >= 1, "Must have at least one shape");
        foreach (var s in shapes)
        {
            GDCompat.AssertMsg(s != null, "Shape must not be null");
            GDCompat.AssertMsg(s is ImageTexture, "Shape must be ImageTexture");
        }
        _shapes = new ImageTexture[shapes.Length];
        Array.Copy(shapes, _shapes, shapes.Length);
        if (_shapeIndex >= _shapes.Length)
        {
            _shapeIndex = _shapes.Length - 1;
        }
        EmitSignal(SignalName.ShapesChanged);
    }

    public ImageTexture[] GetShapes()
    {
        var copy = new ImageTexture[_shapes.Length];
        Array.Copy(_shapes, copy, _shapes.Length);
        return copy;
    }

    public ImageTexture GetShape(int i)
    {
        return _shapes[i];
    }

    public int GetShapeIndex()
    {
        return _shapeIndex;
    }

    public void SetShapeIndex(int i)
    {
        GDCompat.AssertMsg(i >= 0, "Shape index must be >= 0");
        GDCompat.AssertMsg(i < _shapes.Length, "Shape index must be < shape count");
        _shapeIndex = i;
        EmitSignal(SignalName.ShapeIndexChanged);
    }

    public void SetShapeCyclingEnabled(bool enable)
    {
        _shapeCyclingEnabled = enable;
    }

    public bool IsShapeCyclingEnabled()
    {
        return _shapeCyclingEnabled;
    }

    public static ImageTexture LoadShapeFromImageFile(string fpath, HTLoggerBase logger, int retries = 1)
    {
        var im = new Image();
        var err = im.Load(ProjectSettings.GlobalizePath(fpath));
        if (err != Error.Ok)
        {
            if (retries > 0)
            {
                // TODO There is a bug with Godot randomly being unable to load images.
                // See https://github.com/Zylann/godot_heightmap_plugin/issues/219
                // Attempting to workaround this by retrying (I suspect it's because of non-initialized
                // variable in Godot's C++ code...)
                logger.Error($"Could not load image at '{fpath}', error {HTErrors.GetMessage((int)err)}. Retrying...");
                return LoadShapeFromImageFile(fpath, logger, retries - 1);
            }
            else
            {
                logger.Error($"Could not load image at '{fpath}', error {HTErrors.GetMessage((int)err)}");
                return null;
            }
        }
        var tex = ImageTexture.CreateFromImage(im);
        return tex;
    }

    // Call this while handling mouse or pen input.
    // If it returns false, painting should not run.
    public bool ConfigurePaintInput(HTPainter[] painters, Vector2 position, float pressure)
    {
        GDCompat.AssertMsg(_shapes.Length != 0, "Must have at least one shape");

        // DEBUG
        //pressure = 0.5f + 0.5f * Mathf.Sin(OS.GetTicksMsec() / 200.0f);

        if (position.DistanceTo(_prevPosition) < _frequencyDistance)
        {
            return false;
        }
        var now = Time.GetTicksMsec();
        if ((now - _prevTimeMs) < (ulong)_frequencyTimeMs)
        {
            return false;
        }
        _prevPosition = position;
        _prevTimeMs = now;

        for (int painterIndex = 0; painterIndex < painters.Length; painterIndex++)
        {
            var painter = painters[painterIndex];

            if (_randomRotation)
            {
                painter.SetBrushRotation(GD.Randf() * Mathf.Tau - Mathf.Pi);
            }
            else
            {
                painter.SetBrushRotation(0.0f);
            }

            painter.SetBrushTexture(_shapes[_shapeIndex]);
            painter.SetBrushSize(_size);

            if (_pressureEnabled)
            {
                painter.SetBrushScale(Mathf.Lerp(1.0f, pressure, _pressureOverScale));
                painter.SetBrushOpacity(_opacity * Mathf.Lerp(1.0f, pressure, _pressureOverOpacity));
            }
            else
            {
                painter.SetBrushScale(1.0f);
                painter.SetBrushOpacity(_opacity);
            }
        }

        if (_shapeCyclingEnabled)
        {
            _shapeIndex += 1;
            if (_shapeIndex >= _shapes.Length)
            {
                _shapeIndex = 0;
            }
        }

        return true;
    }

    // Call this when the user releases the pen or mouse button
    public void OnPaintEnd()
    {
        _prevPosition = new Vector2(-999, -999);
        _prevTimeMs = 0;
    }
}
