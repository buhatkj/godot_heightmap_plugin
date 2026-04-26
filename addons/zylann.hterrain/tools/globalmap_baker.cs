using Godot;
using System;

public partial class _len__sectors______message____Calculating_sector______str_sector_x___________str_sector_y______________func__setup_pass_sector__Vector2_____void_____Note__we_implicitely_take_off_by_one_pixels_into_account__var_origin____sector____viewport_size__var_center____origin___0_5___Vector2__viewport_size______The_heightmap_is_left_empty__so_will_default_to_white__which_is_a_height_of_1_____The_camera_must_be_placed_above_the_terrain_to_see_it____camera_position___Vector3_center_x__2_0__center_y____plane_position___Vector3_origin_x__0_0__origin_y____func__grab_image_sector__Vector2_____void___var_tex_____viewport_get_texture____var_src____tex_get_image______assert__terrain____null___var_data_____terrain_get_data____assert_data____null_____if_data_get_map_count_HTerrainData_CHANNEL_GLOBAL_ALBEDO_____0____data__edit_add_map_HTerrainData_CHANNEL_GLOBAL_ALBEDO_____var_dst____data_get_image_HTerrainData_CHANNEL_GLOBAL_ALBEDO_____src_convert_dst_get_format_____var_origin___sector____viewport_size__dst_blit_rect_src__Rect2i_0__0__src_get_width____src_get_height_____origin____func__finish______void___assert__terrain____null___var_data_____terrain_get_data___as_HTerrainData__assert_data____null___var_dst____data_get_image_HTerrainData_CHANNEL_GLOBAL_ALBEDO_____data_notify_region_change_Rect2_0__0__dst_get_width____dst_get_height________HTerrainData_CHANNEL_GLOBAL_ALBEDO___permanent_change_performed : Node3D
{
    [Signal] public delegate void progress_notified();
    [Signal] public delegate void permanent_change_performed();
    public void _ready()
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void bake(terrain: HTerrain)
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void _setup_scene(terrain_size: int)
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void _cleanup_scene()
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void _process(_unused_delta: float)
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void _report_progress()
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void _setup_pass(sector: Vector2)
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void _grab_image(sector: Vector2)
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void _finish()
    {
        /* TODO: Translate logic from GDScript to C# */
    }
}