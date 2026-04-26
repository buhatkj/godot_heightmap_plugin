using Godot;
using System;

public partial class _255_0___static_func_convert_heightmap_to_float_src__Image__logger__HT_Logger_HT_LoggerBase_____Image___var_src_format____src_get_format______if_src_format____Image_FORMAT_RH____var_im__Image___src_duplicate_____im_convert_Image_FORMAT_RF____return_im___if_src_format____Image_FORMAT_RF____return_src_duplicate___as_Image____if_src_format____Image_FORMAT_RGB8____var_im____Image_create_src_get_width____src_get_height____false__Image_FORMAT_RF____for_y_in_src_get_height_______for_x_in_src_get_width________var_c____src_get_pixel_x__y______var_h____decode_height_from_rgb8_unorm_c______im_set_pixel_x__y__Color_h__h__h__1_0_____return_im____logger_error__Unknown_source_heightmap_format_____return_null___static_func_convert_float_heightmap_to_rgb8_src__Image__dst__Image____assert_dst_get_format______Image_FORMAT_RGB8___assert_dst_get_size______src_get_size_______for_y_in_src_get_height______for_x_in_src_get_width_______var_h___src_get_pixel_x__y__r____dst : Node3D
{
    [Signal] public delegate void resolution_changed();
    [Signal] public delegate void region_changed();
    [Signal] public delegate void map_added();
    [Signal] public delegate void map_removed();
    [Signal] public delegate void map_changed();
    public void _init(p_id: int)
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void _init()
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void _set_default_maps()
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void _edit_load_default()
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void is_locked()
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void get_resolution()
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void set_resolution(p_res)
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void set_resolution2(p_res, update_normals)
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void resize(p_res: int, stretch := true, anchor := Vector2(-1, -1)
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void get_height_at(x: int, y: int)
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void get_interpolated_height_at(pos: Vector3)
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void get_heights_region(x0: int, y0: int, w: int, h: int)
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void check_images()
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void get_all_heights()
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void notify_full_change()
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void _edit_set_disable_apply_undo(e: bool)
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void _edit_apply_undo(undo_data: Dictionary, image_cache: HT_ImageFileCache)
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void _upload_channel(channel: int, index: int)
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void get_map_count(map_type: int)
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void _edit_add_detail_map()
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void _edit_remove_detail_map(index)
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void _edit_add_map(map_type: int)
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void _edit_remove_map(map_type: int, index: int)
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void _get_free_id(map_type: int)
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void _get_map_by_id(map_type: int, id: int)
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void get_image(map_type: int, index := 0)
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void get_texture(map_type: int, index := 0, writable := false)
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void has_texture(map_type: int, index: int)
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void get_aabb()
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void get_point_aabb(cell_x: int, cell_y: int)
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void _update_all_vertical_bounds()
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void update_vertical_bounds(p_rect: Rect2)
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void save_data(data_dir: String)
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void _is_any_map_modified()
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void _get_total_map_count()
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void _load_metadata(path: String)
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void _save_metadata(path: String)
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void _serialize_metadata()
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void _deserialize_metadata(dict: Dictionary)
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void reload()
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void get_data_dir()
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void _save_map(dir_path: String, map_type: int, index: int)
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void _save_map_image(fpath: String, map_type: int, im: Image)
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void _ensure_map_format(im: Image, map_type: int, index: int)
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void _edit_import_maps(input: Dictionary)
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void _import_map(map_type: int, path: String)
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void _dummy_function()
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void broad_cb(cx: int, cz: int, enter_param: float, exit_param: float)
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void cell_cb(cx: int, cz: int, enter_param: float, exit_param: float)
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void cell_raycast(ray_origin: Vector3, ray_direction: Vector3, max_distance: float)
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void _get_map_filename(map_type: int, index: int)
    {
        /* TODO: Translate logic from GDScript to C# */
    }
}