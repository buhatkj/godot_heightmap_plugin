using Godot;
using System;

public partial class ____info_sector____viewport_resolution______notify_progress_______progress___info_progress______message____Calculating_sector___________str_info_sector_x___________str_info_sector_y_________________if_info_maptype____HTerrainData_CHANNEL_NORMAL______image_save_png_str__normal_sector____info_sector_x_______info_sector_y____png______func__on_TextureGenerator_completed______void____progress_bar_hide_____if_not__applying____return___applying___false____assert__terrain____null___var_data___HTerrainData____terrain_get_data____var_resolution____data_get_resolution____data_notify_region_change_Rect2_0__0__resolution__resolution___HTerrainData_CHANNEL_HEIGHT____var_redo_map_ids________for_map_type_in__undo_map_ids____redo_map_ids_map_type_____image_cache_save_image_data_get_image_map_type_____var_undo_redo_____undo_redo_manager_get_history_undo_redo_____undo_redo_manager_get_object_history_id_data_____data__edit_set_disable_apply_undo_true___undo_redo_create_action__Generate_terrain____undo_redo_add_do_method_data__edit_apply_maps_from_file_cache_bind__image_cache__redo_map_ids____undo_redo_add_undo_method____data__edit_apply_maps_from_file_cache_bind__image_cache___undo_map_ids____undo_redo_commit_action____data__edit_set_disable_apply_undo_false_____notify_progress____finished___true______logger_debug__Done______hide_____func__notify_progress_info__Dictionary_____void____progress_window_handle_progress_info____func__process__unused_delta__float_____void___if__applying______HACK_to_workaround_a_peculiar_behavior_of_Viewports_in_Godot_4______Apparently_Godot_4_will_not_update_Viewports_set_to_UPDATE_ALWAYS_when_the_editor_decides_____it_doesn_t_need_to_redraw___low_processor_mode___what_makes_the_editor_redraw_only_with_____changes___That_wasn_t_the_case_in_Godot_3__but_I_guess_it_is_now______That_means_when_we_click_Apply__the_viewport_will_not_update_in_particular_when_doing_____erosion_passes__because_the_action_of_clicking_Apply_doesn_t_lead_to_as_many_redraws_as_____changing_preview_parameters_in_the_UI__those_cause_redraws_for_different_reasons_______So_let_s_poke_the_renderer_by_redrawing_something____________This_also_piles_on_top_of_the_workaround_in_which_we_keep_the_window_visible_when_____applying__So_the_window_has_one_more_reason_to_stay_visible___________preview : Node3D
{
    public void _init()
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void _ready()
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void apply_dpi_scale(dpi_scale: float)
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void set_terrain(terrain: HTerrain)
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void _adjust_viewport_resolution()
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void set_image_cache(image_cache: HT_ImageFileCache)
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void set_undo_redo(ur: EditorUndoRedoManager)
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void _notification(what: int)
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void _update_generator(preview: bool)
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void _on_CancelButton_pressed()
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void _on_ApplyButton_pressed()
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void _on_Inspector_property_changed(key: String, value: Variant)
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void _on_TerrainPreview_dragged(relative: Vector2, button_mask: int)
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void _apply()
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void _on_TextureGenerator_progress_reported(info: Dictionary)
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void _on_TextureGenerator_output_generated(image: Image, info: Dictionary)
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void _on_TextureGenerator_completed()
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void _notify_progress(info: Dictionary)
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void _process(_unused_delta: float)
    {
        /* TODO: Translate logic from GDScript to C# */
    }
}