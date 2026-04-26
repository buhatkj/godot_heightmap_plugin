using Godot;
using System;

public partial class ___max_value____min_value____func__on_LineEdit_gui_input_event__InputEvent_____void___var_key_event____event_as_InputEventKey__if_key_event____null____if_key_event_pressed_____if_key_event_keycode____KEY_ESCAPE_______ignore_line_edit___true______hide_line_edit_______grab_focus________ignore_line_edit___false___func__on_LineEdit_focus_exited______void___if__ignore_line_edit____return___enter_text_____func__on_LineEdit_text_submitted__unused_text__String_____void____enter_text_____func__enter_text______void___var_s____line_edit_text_strip_edges____if_s_is_valid_float______var_v____s_to_float_____if_not__allow_greater_____v___minf_v___max_value____set_value_v__true__false____hide_line_edit_____func__hide_line_edit______void____line_edit_hide_____label_show____queue_redraw_____func__show_line_edit______void____line_edit_show_____line_edit_text___str_get_value______line_edit_select_all_____line_edit_grab_focus_____label_hide____queue_redraw_____func__gui_input_event__InputEvent_____void___var_mb____event_as_InputEventMouseButton__if_mb____null____if_mb_pressed_____if_mb_button_index____MOUSE_BUTTON_LEFT_______press_pos___mb_position______pressing___true___else_____if_mb_button_index____MOUSE_BUTTON_LEFT_______pressing___false_____if__grabbing________grabbing___false_______set_from_pixel_mb_position_x______else________show_line_edit_____return____var_mm____event_as_InputEventMouseMotion__if_mm____null____if__pressing_and__press_pos_distance_to_mm_position____2_0______grabbing___true___if__grabbing______set_from_pixel_mm_position_x____return___func__draw______void___if__line_edit_visible____return_____var_grabber_width____3__var_background_v_margin____0__var_foreground_margin____FG_MARGIN___var_grabber_color____Color_0_8__0_8__0_8___var_interval_color____Color_0_4_0_4_0_4___var_background_color____Color_0_1__0_1__0_1_____var_control_rect____Rect2_Vector2____size_____var_bg_rect____Rect2____control_rect_position_x_____control_rect_position_y___background_v_margin_____control_rect_size_x_____control_rect_size_y___2___background_v_margin___draw_rect_bg_rect__background_color_____var_fg_rect____control_rect_grow__foreground_margin_____Clamping_the_ratio_because_the_value_can_be_allowed_to_exceed_the_slider_s_boundaries__var_ratio____clampf_get_ratio____0_0__1_0___fg_rect_size_x____ratio__draw_rect_fg_rect__interval_color_____var_value_text____str_get_value______var_dot_pos____value_text_find_______if_dot_pos_____1____var_decimal_count____len_value_text____dot_pos___if_decimal_count___MAX_DECIMALS_VISUAL_____value_text___value_text_substr_0__dot_pos___MAX_DECIMALS_VISUAL___1_____if__centered____var_text____value_text___if__prefix___________text___str__prefix_______text____if__suffix___________text___str_text________suffix_____label_text___text____else_____label2_text____prefix___var_text____value_text___if__suffix___________text___str_text________suffix_____label : Node3D
{
    [Export] public float value { get; set; };
    [Export] public float min_value { get; set; };
    [Export] public float max_value { get; set; };
    [Export] public String prefix { get; set; };
    [Export] public String suffix { get; set; };
    [Export] public bool rounded { get; set; };
    [Export] public bool centered { get; set; };
    [Export] public bool allow_greater { get; set; };
    [Export] public float greater_max_value { get; set; };
    [Signal] public delegate void value_changed();
    public void _init()
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void _ready()
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void set_centered(p_centered: bool)
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void is_centered()
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void set_value_no_notify(v: float)
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void set_value(v: float, notify_change: bool, use_slider_maximum: bool = false)
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void get_value()
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void set_min_value(minv: float)
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void get_min_value()
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void set_max_value(maxv: float)
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void get_max_value()
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void set_greater_max_value(gmax: float)
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void get_greater_max_value()
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void set_rounded(b: bool)
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void is_rounded()
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void set_prefix(p_prefix: String)
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void get_prefix()
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void set_suffix(p_suffix: String)
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void get_suffix()
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void set_allow_greater(allow: bool)
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void is_allowing_greater()
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void _set_from_pixel(px: float)
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void get_ratio()
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void _ratio_to_value(r: float)
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void _value_to_ratio(v: float)
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void _on_LineEdit_gui_input(event: InputEvent)
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void _on_LineEdit_focus_exited()
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void _on_LineEdit_text_submitted(_unused_text: String)
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void _enter_text()
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void _hide_line_edit()
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void _show_line_edit()
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void _gui_input(event: InputEvent)
    {
        /* TODO: Translate logic from GDScript to C# */
    }
    public void _draw()
    {
        /* TODO: Translate logic from GDScript to C# */
    }
}