using Godot;
using System;

public partial class brush_size_factor____func__get_mouse_distance______float___var_global_mouse_pos__Vector2___get_global_mouse_position______var_distance__float___position_distance_to_global_mouse_pos___if_position_x___global_mouse_pos : Node3D
{
    [Export] public float brush_size_factor { get; set; } = 2.5;
    [Export] public float min_value { get; set; } = -1;
    [Export] public float max_value { get; set; } = -1;
    [Signal] public delegate void on_value_selected();
    [Signal] public delegate void on_cancel();
    public void _physics_process(delta: float)
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void _input(event: InputEvent)
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void set_brush_preview_color(brush_color: Color)
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void _update_brush_preview_color()
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void set_overlay_name(overlay_label_name: String)
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void _update_size(value: float)
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void apply_dpi_scale(dpi_scale: float)
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void setup_start_position(start_pos: Vector2, initial_value: float)
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void _get_mouse_distance()
    {
        /* TODO: Translate logic from GDScript to C# */
    }
}