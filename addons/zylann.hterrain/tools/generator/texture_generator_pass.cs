using Godot;
using Godot.Collections;

/// <summary>
/// Represents a single pass in texture generation.
/// A pass describes a shader operation to be applied to the viewport.
/// </summary>
public partial class HTTextureGeneratorPass : RefCounted
{
	/// <summary>
	/// Name of the pass, for debug purposes
	/// </summary>
	public string DebugName { get; set; } = "";

	/// <summary>
	/// The viewport will be cleared at this pass
	/// </summary>
	public bool Clear { get; set; } = false;

	/// <summary>
	/// Which main texture should be drawn.
	/// If not set, a default texture will be drawn.
	/// Note that it won't matter if the shader disregards it,
	/// and will only serve to provide UVs.
	/// </summary>
	public Texture Texture { get; set; } = null;

	/// <summary>
	/// Which shader to use
	/// </summary>
	public Shader Shader { get; set; } = null;

	/// <summary>
	/// Parameters for the shader
	/// </summary>
	public Dictionary Params { get; set; } = null;

	/// <summary>
	/// How many pixels to pad the viewport on all edges, in case neighboring matters.
	/// Outputs won't have that padding, but can pick part of it in case output padding is used.
	/// </summary>
	public int Padding { get; set; } = 0;

	/// <summary>
	/// How many times this pass must be run
	/// </summary>
	public int Iterations { get; set; } = 1;

	/// <summary>
	/// If true, the viewport will be downloaded as an image before the next pass
	/// </summary>
	public bool Output { get; set; } = false;

	/// <summary>
	/// Sent along the output
	/// </summary>
	public Variant Metadata { get; set; } = default;

	/// <summary>
	/// Used for tiled rendering, where each tile has the base resolution.
	/// In case the viewport cannot be made big enough to cover the final image,
	/// or if you are generating a pseudo-infinite terrain.
	/// </summary>
	public Vector2 TilePos { get; set; } = Vector2.Zero;

	/// <summary>
	/// Creates a duplicate of this pass with all properties copied
	/// </summary>
	public HTTextureGeneratorPass Duplicate()
	{
		var p = new HTTextureGeneratorPass();
		p.DebugName = DebugName;
		p.Clear = Clear;
		p.Texture = Texture;
		p.Shader = Shader;
		p.Params = Params;
		p.Padding = Padding;
		p.Iterations = Iterations;
		p.Output = Output;
		p.Metadata = Metadata;
		p.TilePos = TilePos;
		return p;
	}
}
