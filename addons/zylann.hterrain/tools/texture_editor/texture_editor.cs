using Godot;
using System;

public partial class empty_png___signal_texture_selected_index__signal_edit_pressed_index__signal_import_pressed___onready_var__textures_list__HT_TextureList____TextureList__onready_var__buttons_container___HBoxContainer____HBoxContainer__var__terrain___HTerrain___null_var__texture_set___HTerrainTextureSet___null__var__texture_list_need_update____false_var__empty_icon___Texture2D__var__logger___HT_Logger_get_for_self____func__ready______void____empty_icon___load_EMPTY_ICON_TEXTURE_PATH___if__empty_icon____null_____logger_error_str__Failed_to_load_empty_icon____EMPTY_ICON_TEXTURE_PATH________Default_amount__will_be_updated_when_a_terrain_is_assigned___textures_list_clear____for_i_in_range_4______textures_list_add_item_str_i____empty_icon____func_set_terrain_terrain__HTerrain_____void____terrain___terrain___static_func__get_slot_count_terrain__HTerrain_____int___var_texture_set___terrain_get_texture_set____if_texture_set____null____return_0__return_texture_set_get_slots_count_____func__process__unused_delta__float_____void___var_texture_set___null__if__terrain____null____texture_set____terrain_get_texture_set_____if__texture_set____texture_set____if__texture_set____null______texture_set_changed_disconnect__on_texture_set_changed______texture_set___texture_set____if__texture_set____null______texture_set_changed_connect__on_texture_set_changed______update_texture_list_____if__texture_list_need_update_____update_texture_list______texture_list_need_update___false___func__on_texture_set_changed______void____texture_list_need_update___true___func__update_texture_list______void____textures_list_clear_____if__terrain____null_____set_buttons_active_false____return__var_texture_set_____terrain_get_texture_set____if_texture_set____null_____set_buttons_active_false____return___set_buttons_active_true____var_slots_count____texture_set_get_slots_count_____match_texture_set_get_mode______HTerrainTextureSet_MODE_TEXTURES_____for_slot_index_in_slots_count______var_texture____texture_set_get_texture_______slot_index__HTerrainTextureSet_TYPE_ALBEDO_BUMP______var_hint_____get_slot_hint_name_slot_index___terrain_get_shader_type________if_texture____null_______texture____empty_icon______textures_list_add_item_hint__texture_____HTerrainTextureSet_MODE_TEXTURE_ARRAYS_____var_texture_array___texture_set_get_texture_array_HTerrainTextureSet_TYPE_ALBEDO_BUMP_____for_slot_index_in_slots_count______var_hint_____get_slot_hint_name_slot_index___terrain_get_shader_type_________textures_list_add_item_hint__texture_array__slot_index____func__set_buttons_active_active__bool_____void___for_i_in__buttons_container_get_child_count______var_child____buttons_container_get_child_i____if_child_is_Button_____child_disabled___not_active___static_func__get_slot_hint_name_i__int__stype__String_____String___if_i____3_and__stype____HTerrain_SHADER_CLASSIC4_or_stype____HTerrain_SHADER_CLASSIC4_LITE_____return__cliff___return_str_i____func__on_TextureList_item_selected_index__int_____void___texture_selected_emit_index____func__on_TextureList_item_activated_index__int_____void___edit_pressed_emit_index____func__on_EditButton_pressed______void___var_selected_slot_____textures_list_get_selected_item____if_selected_slot_____1____selected_slot___0__edit_pressed_emit_selected_slot____func__on_ImportButton_pressed______void___import_pressed : Node3D
{
    [Signal] public delegate void texture_selected();
    [Signal] public delegate void edit_pressed();
    [Signal] public delegate void import_pressed();
    public void _ready()
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void set_terrain(terrain: HTerrain)
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void _process(_unused_delta: float)
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void _on_texture_set_changed()
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void _update_texture_list()
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void _set_buttons_active(active: bool)
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void _on_TextureList_item_selected(index: int)
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void _on_TextureList_item_activated(index: int)
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void _on_EditButton_pressed()
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void _on_ImportButton_pressed()
    {
        /* TODO: Translate logic from GDScript to C# */
    }
}