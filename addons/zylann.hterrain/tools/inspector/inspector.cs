using Godot;
using System;

public partial class ______and_prop_slidable____false____________if_show_slider_______if_editor____null________editor___HBoxContainer_new________var_slider____HSlider_new__________Need_to_give_some_size_because_otherwise_the_slider_is_hard_to_click_________slider_custom_minimum_size___Vector2_32__16________setup_range_control_slider__prop_______slider_size_flags_horizontal___Control_SIZE_EXPAND_FILL______spinbox_share_slider_______editor_add_child_slider_______editor_add_child_spinbox______else_______spinbox_size_flags_horizontal___Control_SIZE_EXPAND_FILL______if_editor____null________editor___spinbox______else________editor_add_child_spinbox________TYPE_STRING_____if_prop_has__usage___and_prop_usage____USAGE_FILE______editor___HBoxContainer_new____________var_line_edit____LineEdit_new_______line_edit_size_flags_horizontal___Control_SIZE_EXPAND_FILL_____editor_add_child_line_edit___________var_exts____PackedStringArray_______if_prop_has__exts_________exts___PackedStringArray_prop_exts___________var_load_button____Button_new_______load_button_text_____________load_button_pressed_connect__on_ask_load_file_bind_key__exts_______editor_add_child_load_button___________line_edit_text_submitted_connect__property_edited_bind_key_______getter___line_edit_get_text_____setter___line_edit_set_text_________else______editor___LineEdit_new_______editor_text_submitted_connect__property_edited_bind_key_______getter___editor_get_text_____setter___editor_set_text______TYPE_COLOR_____editor___ColorPickerButton_new______editor_color_changed_connect__property_edited_bind_key______getter___editor_get_pick_color____setter___editor_set_pick_color_______TYPE_BOOL_____editor___CheckBox_new______editor_toggled_connect__property_edited_bind_key______getter___editor_is_pressed____setter___editor_set_pressed______TYPE_OBJECT_______TODO_How_do_I_even_check_inheritance_if_I_work_on_the_class_themselves__not_instances_____if_prop_object_type____Resource______editor___HBoxContainer_new____________var_label____Label_new_______label_text____null______label_size_flags_horizontal___Control_SIZE_EXPAND_FILL_____label_clip_text___true_____label_horizontal_alignment___HORIZONTAL_ALIGNMENT_RIGHT_____editor_add_child_label___________var_load_button____Button_new_______load_button_text____Load_________load_button_pressed_connect__on_ask_load_texture_bind_key_______editor_add_child_load_button_______var_clear_button____Button_new_______clear_button_text____Clear______clear_button_pressed_connect__on_ask_clear_texture_bind_key_______editor_add_child_clear_button___________ed___HT_InspectorResourceEditor_new_______ed_label___label_____getter___ed_get_value_____setter___ed_set_value______TYPE_VECTOR2_____editor___HBoxContainer_new_______ed___HT_InspectorVectorEditor_new_______var_xlabel____Label_new______xlabel_text____x_____editor_add_child_xlabel_____var_xed____SpinBox_new______xed_size_flags_horizontal___Control_SIZE_EXPAND_FILL____xed_step___0_01____xed_min_value____10000____xed_max_value___10000______TODO_This_will_fire_twice__for_each_coordinate___hmmm_______xed_value_changed_connect_ed__component_changed_bind_0______editor_add_child_xed_________var_ylabel____Label_new______ylabel_text____y_____editor_add_child_ylabel_____var_yed___SpinBox_new______yed_size_flags_horizontal___Control_SIZE_EXPAND_FILL____yed_step___0_01____yed_min_value____10000____yed_max_value___10000____yed_value_changed_connect_ed__component_changed_bind_1______editor_add_child_yed_________ed_xed___xed____ed_yed___yed____ed_value_changed_connect__property_edited_bind_key______getter___ed_get_value____setter___ed_set_value____________editor___Label_new______editor_text_____not_editable______getter____dummy_getter____setter____dummy_setter____if_not_editor_is_CheckButton_____editor_size_flags_horizontal___Control_SIZE_EXPAND_FILL____if_ed____null______Default___ed___HT_InspectorEditor_new____ed_control___editor__ed_getter___getter__ed_setter___setter____return_ed___static_func__setup_range_control_range_control__Range__prop__Dictionary_____void___if_prop_type____TYPE_INT____range_control_step___1___range_control_rounded___true__else____range_control_step___0_1__if_prop_has__range______range_control_min_value___prop_range_min___range_control_max_value___prop_range_max___if_prop_range_has__step_______range_control_step___prop_range_step__else______Where_is_INT_MAX_____range_control_min_value____0x7fffffff___range_control_max_value___0x7fffffff___func__property_edited_value__Variant__key__String_____void___if__edit_signal____property_changed_emit_key__value____func__randomize_property_pressed_key__String_____void___var_prop____prototype_key___var_v___0______TODO_Support_range_step__match_prop_type____TYPE_INT_____if_prop_has__range________v___randi______prop_range_max___prop_range_min____prop_range_min____else______v___randi_____0x7fffffff___TYPE_FLOAT_____if_prop_has__range________v___randf_range_prop_range_min__prop_range_max_____else______v___randf_______editors_key__setter_call_v____func__dummy_getter______void___pass___func__dummy_setter__unused_v__Variant_____void_____TODO_Could_use_extra_data_to_store_the_value_anyways___pass___func__on_ask_load_texture_key__String_____void____open_file_dialog_____png___PNG_files_____on_texture_selected_bind_key______FileDialog_ACCESS_RESOURCES____func__open_file_dialog_filters__Array__callback__Callable__access__int_____void____file_dialog_access___access___file_dialog_clear_filters____for_filter_in_filters_____file_dialog_add_filter_filter______Can_t_just_use_one_shot_signals_because_the_dialog_could_be_closed_without_choosing_a_file______if_not__file_dialog_file_selected_is_connected_callback_______file_dialog_file_selected_connect_callback__Object_CONNECT_ONE_SHOT____file_dialog_file_selected_connect_callback______file_dialog_popup_centered_ratio_0_7____func__on_file_dialog_visibility_changed______void___if__file_dialog_visible____false______Disconnect_listeners_automatically______so_we_can_re_use_the_same_dialog_with_different_listeners___var_cons____file_dialog_get_signal_connection_list__file_selected_____for_con_in_cons______file_dialog_file_selected_disconnect_con_callable____func__on_texture_selected_path__String__key__String_____void___var_tex___load_path___if_tex____null____return__var_ed__HT_InspectorEditor____editors_key___ed_setter_call_tex____property_edited_tex__key____func__on_ask_clear_texture_key__String_____void___var_ed__HT_InspectorEditor____editors_key___ed_setter_call_null____property_edited_null__key____func__on_ask_load_file_key__String__exts__PackedStringArray_____void___var_filters________for_ext_in_exts____filters_append_str_______ext_________ext_to_upper______files______open_file_dialog_filters___on_file_selected_bind_key___FileDialog_ACCESS_FILESYSTEM____func__on_file_selected_path__String__key__String_____void___var_ed__HT_InspectorEditor____editors_key___ed_setter : Node3D
{
    [Signal] public delegate void property_changed();
    [Signal] public delegate void value_changed();
    public void get_value()
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void set_value(v: Resource)
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void get_value()
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void set_value(v: Vector2)
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void _component_changed(v: float, i: int)
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void _ready()
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void clear_prototype()
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void get_value(key: String)
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void get_values()
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void set_value(key: String, value: Variant)
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void set_values(values: Dictionary)
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void set_prototype(proto: Dictionary)
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void trigger_all_modified()
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void set_property_enabled(prop_name: String, enabled: bool)
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void _make_editor(key: String, prop: Dictionary)
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void _property_edited(value: Variant, key: String)
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void _randomize_property_pressed(key: String)
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void _dummy_getter()
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void _dummy_setter(_unused_v: Variant)
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void _on_ask_load_texture(key: String)
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void _open_file_dialog(filters: Array, callback: Callable, access: int)
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void _on_file_dialog_visibility_changed()
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void _on_texture_selected(path: String, key: String)
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void _on_ask_clear_texture(key: String)
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void _on_ask_load_file(key: String, exts: PackedStringArray)
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void _on_file_selected(path: String, key: String)
    {
        /* TODO: Translate logic from GDScript to C# */
    }
}