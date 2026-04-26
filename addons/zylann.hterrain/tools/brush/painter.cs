using Godot;
using System;

public partial class _cs___1____for_cy_in_range_cmin_y__cmax_y_____for_cx_in_range_cmin_x__cmax_x_______print__Marking_chunk____Vector2_cx__cy_______modified_chunks_Vector2_cx__cy_____true___func__commit_modified_chunks______Dictionary___var_time_before____Time_get_ticks_msec______var_cs____UNDO_CHUNK_SIZE__var_chunks_positions________var_chunks_initial_data________var_chunks_final_data___________logger_debug__About_to_commit____len__modified_chunks_____chunks________TODO_get_data_partial___would_be_nice_____var_final_image_____texture_get_image____for_cpos_in__modified_chunks____var_cx___int___cpos_x___var_cy___int___cpos_y______var_x____cx___cs___var_y____cy___cs___var_w___int___mini_cs___image_get_width_____x____var_h___int___mini_cs___image_get_height_____y_______var_rect____Rect2i_x__y__w__h____var_initial_data_____image_get_region_rect____var_final_data____final_image_get_region_rect_______chunks_positions_append_cpos____chunks_initial_data_append_initial_data____chunks_final_data_append_final_data______image_equals_initial_data__final_data_________TODO_We_could_also_just_replace_the_image_with__final_image_________TODO_Use__final_data__instead_____image_blit_rect_final_image__rect__rect_position______modified_chunks_clear______var_time_spent____Time_get_ticks_msec_____time_before___logger_debug__Spent__0__ms_to_commit_paint_operation__format__time_spent_______return______chunk_positions___chunks_positions_____chunk_initial_datas___chunks_initial_data_____chunk_final_datas___chunks_final_data________DEBUG__func__input_event_____if_event_is_InputEventKey_____if_event_pressed______if_event_control_and_event_scancode____KEY_SPACE_______print__Saving_painter_viewport____name_______var_im____viewport_get_texture___get_data________im_convert_Image_FORMAT_RGBA8_______im_save_png_str__test_painter_viewport____name____png_______static_func__image_equals_im_a__Image__im_b__Image_____bool____if_im_a_get_size______im_b_get_size_______print__Diff_size_____im_a_get_size________im_b_get_size_______return_false___if_im_a_get_format______im_b_get_format_______print__Diff_format_____im_a_get_format__________im_b_get_format_______return_false___im_a_lock_____im_b_lock_____for_y_in_im_a_get_height_______for_x_in_im_a_get_width________var_ca___im_a_get_pixel_x__y______var_cb___im_b_get_pixel_x__y______if_ca____cb_______print__Diff_pixel____x________y_______return_false___im_a_unlock_____im_b : Node3D
{
    [Signal] public delegate void texture_region_changed();
    public void _init()
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void set_debug_display(dd: TextureRect)
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void set_image(image: Image, texture: ImageTexture)
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void set_brush_size(new_size: int)
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void get_brush_size()
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void set_brush_rotation(rotation: float)
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void get_brush_rotation()
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void set_brush_scale(s: float)
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void get_brush_scale()
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void set_brush_opacity(opacity: float)
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void get_brush_opacity()
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void set_brush_texture(texture: Texture)
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void set_brush_shader(shader: Shader)
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void set_brush_shader_param(p: String, v: Variant)
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void clear_brush_shader_params()
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void paint_input(center_pos: Vector2)
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void is_operation_pending()
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void commit()
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void has_modified_chunks()
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void _process(delta: float)
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void _mark_modified_chunks(bx: int, by: int, bw: int, bh: int)
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void _commit_modified_chunks()
    {
        /* TODO: Translate logic from GDScript to C# */
    }
}