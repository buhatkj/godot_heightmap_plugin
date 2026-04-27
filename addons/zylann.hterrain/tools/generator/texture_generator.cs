using Godot;
using System;
using System.Collections.Generic;


/// <summary>
/// Holds a viewport on which several passes may run to generate a final image.
/// Passes can have different shaders and re-use what was drawn by a previous pass.
/// </summary>
[Tool]
public partial class HTTextureGenerator : Node
{
	private class TextureGeneratorViewport
	{
		public SubViewport Viewport { get; set; }
		public TextureRect TextureRect { get; set; }
	}

	[Signal]
	public delegate void ProgressReportedEventHandler(Godot.Collections.Dictionary info);

	[Signal]
	public delegate void OutputGeneratedEventHandler(Image image, Variant metadata);

	[Signal]
	public delegate void CompletedEventHandler();

	private const string DummyTexturePath = "res://addons/zylann.hterrain/tools/icons/empty.png";

	private Godot.Collections.Array _passes = new();
	private Vector2I _resolution = new(512, 512);
	private Godot.Collections.Array _outputPadding = new() { 0, 0, 0, 0 };

	private TextureGeneratorViewport[] _viewports = new TextureGeneratorViewport[2];
	private int _viewportIndex = 0;

	private Texture2D _dummyTexture;
	private bool _running = false;
	private bool _rerun = false;

	private Godot.Collections.Array _runningPasses = new();
	private int _runningPassIndex = 0;
	private int _runningIteration = 0;
	private ShaderMaterial _shaderMaterial;

	private HTLoggerBase _logger;

	public override void _Ready()
	{
		_logger = HTLogger.GetFor(this);
		_dummyTexture = GD.Load<Texture2D>(DummyTexturePath);
		if (_dummyTexture == null)
		{
			_logger.Error($"Failed to load dummy texture {DummyTexturePath}");
		}

		for (int viewportIndex = 0; viewportIndex < _viewports.Length; viewportIndex++)
		{
			var viewport = new SubViewport();
			viewport.OwnWorld3D = true;
			viewport.World3D = new World3D();
			viewport.RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled;
			viewport.TransparentBg = true;
			AddChild(viewport