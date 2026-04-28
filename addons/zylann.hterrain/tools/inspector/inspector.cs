using Godot;
using Godot.Collections;
using GodotArray = Godot.Collections.Array;

[Tool]
public partial class HTInspector : Control
{
	private const string USAGE_FILE = "file";
	private const string USAGE_ENUM = "enum";

	[Signal]
	public delegate void PropertyChangedEventHandler(string key, Variant value);

	// Used for most simple types
	public partial class HTInspectorEditor : GodotObject
	{
		public Control control = null;
		public Callable getter;
		public Callable setter;
		public Label key_label = null;
	}

	// Used when the control cannot hold the actual value
	public partial class HTInspectorResourceEditor : HTInspectorEditor
	{
		public Resource value = null;
		public Label label = null;

		public Resource GetValue() => value;

		public void SetValue(Resource v)
		{
			value = v;
			label.Text = v == null ? "null" : v.ResourcePath;
		}
	}

	public partial class HTInspectorVectorEditor : HTInspectorEditor
	{
		[Signal]
		public delegate void ValueChangedEventHandler(Vector2 v);

		public Vector2 value = Vector2.Zero;
		public SpinBox xed = null;
		public SpinBox yed = null;

		public Vector2 GetValue() => value;

		public void SetValue(Vector2 v)
		{
			xed.Value = v.X;
			yed.Value = v.Y;
			value = v;
		}

		public void ComponentChanged(float val, int i)
		{
			if (i == 0) value.X = val;
			else value.Y = val;
			EmitSignal(SignalName.ValueChanged, value);
		}
	}

	private Dictionary _prototype = null;
	private bool _editSignal = true;
	private Dictionary _editors = new Dictionary();

	private GridContainer _gridContainer;
	private FileDialog _fileDialog;

	public override void _Ready()
	{
		_gridContainer = GetNode<GridContainer>("GridContainer");
		_fileDialog = GetNode<FileDialog>("OpenFileDialog");
		_fileDialog.VisibilityChanged += OnFileDialogVisibilityChanged;
	}

	public void ClearPrototype()
	{
		_editors.Clear();
		int i = _gridContainer.GetChildCount() - 1;
		while (i >= 0)
		{
			var child = _gridContainer.GetChild(i);
			_gridContainer.RemoveChild(child);
			child.CallDeferred(GodotObject.MethodName.Free);
			i--;
		}
		_prototype = null;
	}

	public Variant GetValue(string key)
	{
		var editor = (HTInspectorEditor)_editors[key];
		return editor.getter.Call();
	}

	public Dictionary GetValues()
	{
		var values = new Dictionary();
		foreach (var key in _editors.Keys)
		{
			var editor = (HTInspectorEditor)_editors[key];
			values[key] = editor.getter.Call();
		}
		return values;
	}

	public void SetValue(string key, Variant value)
	{
		var editor = (HTInspectorEditor)_editors[key];
		editor.setter.Call(value);
	}

	public void SetValues(Dictionary values)
	{
		foreach (var key in values.Keys)
		{
			if (_editors.ContainsKey(key))
			{
				var editor = (HTInspectorEditor)_editors[key];
				editor.setter.Call(values[key]);
			}
		}
	}

	public void SetPrototype(Dictionary proto)
	{
		ClearPrototype();

		foreach (var key in proto.Keys)
		{
			string keyStr = (string)key;
			var prop = (Dictionary)proto[key];

			var label = new Label();
			label.Text = System.Globalization.CultureInfo.CurrentCulture.TextInfo
				.ToTitleCase(keyStr.Replace("_", " "));
			_gridContainer.AddChild(label);

			var editor = MakeEditor(keyStr, prop);
			editor.key_label = label;

			if (prop.ContainsKey("default_value"))
				editor.setter.Call(prop["default_value"]);

			_editors[key] = editor;

			if (prop.ContainsKey("enabled"))
				SetPropertyEnabled(keyStr, (bool)prop["enabled"]);

			_gridContainer.AddChild(editor.control);
		}

		_prototype = proto;
	}

	public void SetPropertyEnabled(string propName, bool enabled)
	{
		var ed = (HTInspectorEditor)_editors[propName];

		if (ed.control is BaseButton btn)
			btn.Disabled = !enabled;
		else if (ed.control is SpinBox sb)
			sb.Editable = enabled;
		else if (ed.control is LineEdit le)
			le.Editable = enabled;

		var col = ed.key_label.Modulate;
		col.A = enabled ? 1.0f : 0.5f;
		ed.key_label.Modulate = col;
	}

	private HTInspectorEditor MakeEditor(string key, Dictionary prop)
	{
		HTInspectorEditor ed = null;
		Control editor = null;
		Callable getter = default;
		Callable setter = default;

		var propType = (Variant.Type)(int)prop["type"];

		switch (propType)
		{
			case Variant.Type.Int:
			case Variant.Type.Float:
				Control pre = null;
				if (prop.ContainsKey("randomizable") && (bool)prop["randomizable"])
				{
					editor = new HBoxContainer();
					pre = new Button();
					((Button)pre).Pressed += () => RandomizePropertyPressed(key);
					((Button)pre).Text = "Randomize";
					editor.AddChild(pre);
				}

				if (propType == Variant.Type.Int
					&& prop.ContainsKey("usage")
					&& (string)prop["usage"] == USAGE_ENUM)
				{
					var optionButton = new OptionButton();
					var enumItems = (GodotArray)prop["enum_items"];
					for (int i = 0; i < enumItems.Count; i++)
					{
						var item = (GodotArray)enumItems[i];
						var value = (int)item[0];
						var text = (string)item[1];
						optionButton.AddItem(text, value);
					}
					getter = new Callable(optionButton, OptionButton.MethodName.GetSelectedId);
					setter = Callable.From<int>((int id) =>
					{
						int idx = optionButton.GetItemIndex(id);
						if (idx >= 0) optionButton.Select(idx);
					});
					optionButton.ItemSelected += (long _) => PropertyEdited(optionButton.GetSelectedId(), key);
					editor = optionButton;
				}
				else
				{
					var spinbox = new SpinBox();
					spinbox.CustomMinimumSize = new Vector2(120, 16);
					SetupRangeControl(spinbox, prop);
					spinbox.ValueChanged += (double _) => PropertyEdited(spinbox.Value, key);
					getter = new Callable(spinbox, SpinBox.MethodName.GetValue);
					setter = new Callable(spinbox, SpinBox.MethodName.SetValue);

					bool showSlider = prop.ContainsKey("range")
						&& !(prop.ContainsKey("slidable") && !(bool)prop["slidable"]);

					if (showSlider)
					{
						if (editor == null)
							editor = new HBoxContainer();
						var slider = new HSlider();
						slider.CustomMinimumSize = new Vector2(32, 16);
						SetupRangeControl(slider, prop);
						slider.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
						spinbox.Share(slider);
						editor.AddChild(slider);
						editor.AddChild(spinbox);
					}
					else
					{
						spinbox.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
						if (editor == null)
							editor = spinbox;
						else
							editor.AddChild(spinbox);
					}
				}
				break;

			case Variant.Type.String:
				if (prop.ContainsKey("usage") && (string)prop["usage"] == USAGE_FILE)
				{
					editor = new HBoxContainer();
					var lineEdit = new LineEdit();
					lineEdit.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
					editor.AddChild(lineEdit);

					var exts = new string[0];
					if (prop.ContainsKey("exts"))
					{
						var extArr = (GodotArray)prop["exts"];
						exts = new string[extArr.Count];
						for (int i = 0; i < extArr.Count; i++)
							exts[i] = (string)extArr[i];
					}

					var loadButton = new Button();
					loadButton.Text = "...";
					loadButton.Pressed += () => OnAskLoadFile(key, exts);
					editor.AddChild(loadButton);

					lineEdit.TextSubmitted += (string _) => PropertyEdited(lineEdit.Text, key);
					getter = new Callable(lineEdit, LineEdit.MethodName.GetText);
					setter = new Callable(lineEdit, LineEdit.MethodName.SetText);
				}
				else
				{
					var lineEdit = new LineEdit();
					lineEdit.TextSubmitted += (string _) => PropertyEdited(lineEdit.Text, key);
					getter = new Callable(lineEdit, LineEdit.MethodName.GetText);
					setter = new Callable(lineEdit, LineEdit.MethodName.SetText);
					editor = lineEdit;
				}
				break;

			case Variant.Type.Color:
				var cpb = new ColorPickerButton();
				cpb.ColorChanged += (Color _) => PropertyEdited(cpb.Color, key);
				getter = new Callable(cpb, ColorPickerButton.MethodName.GetPickColor);
				setter = new Callable(cpb, ColorPickerButton.MethodName.SetPickColor);
				editor = cpb;
				break;

			case Variant.Type.Bool:
				var checkbox = new CheckBox();
				checkbox.Toggled += (bool _) => PropertyEdited(checkbox.ButtonPressed, key);
				getter = new Callable(checkbox, CheckBox.MethodName.IsPressed);
				setter = new Callable(checkbox, CheckBox.MethodName.SetPressed);
				editor = checkbox;
				break;

			case Variant.Type.Object:
				editor = new HBoxContainer();
				var resLabel = new Label();
				resLabel.Text = "null";
				resLabel.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
				resLabel.ClipText = true;
				resLabel.HorizontalAlignment = HorizontalAlignment.Right;
				editor.AddChild(resLabel);

				var loadButton2 = new Button();
				loadButton2.Text = "Load...";
				loadButton2.Pressed += () => OnAskLoadTexture(key);
				editor.AddChild(loadButton2);

				var clearButton = new Button();
				clearButton.Text = "Clear";
				clearButton.Pressed += () => OnAskClearTexture(key);
				editor.AddChild(clearButton);

				ed = new HTInspectorResourceEditor();
				((HTInspectorResourceEditor)ed).label = resLabel;
				getter = new Callable(ed, nameof(HTInspectorResourceEditor.GetValue));
				setter = new Callable(ed, nameof(HTInspectorResourceEditor.SetValue));
				break;

			case Variant.Type.Vector2:
				editor = new HBoxContainer();
				ed = new HTInspectorVectorEditor();

				var xlabel = new Label();
				xlabel.Text = "x";
				editor.AddChild(xlabel);
				var xed = new SpinBox();
				xed.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
				xed.Step = 0.01;
				xed.MinValue = -10000;
				xed.MaxValue = 10000;
				var vecEditor = (HTInspectorVectorEditor)ed;
				xed.ValueChanged += (double v) => vecEditor.ComponentChanged((float)v, 0);
				editor.AddChild(xed);

				var ylabel = new Label();
				ylabel.Text = "y";
				editor.AddChild(ylabel);
				var yed = new SpinBox();
				yed.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
				yed.Step = 0.01;
				yed.MinValue = -10000;
				yed.MaxValue = 10000;
				yed.ValueChanged += (double v) => vecEditor.ComponentChanged((float)v, 1);
				editor.AddChild(yed);

				vecEditor.xed = xed;
				vecEditor.yed = yed;
				vecEditor.ValueChanged += (Vector2 v) => PropertyEdited(v, key);
				getter = new Callable(ed, nameof(HTInspectorVectorEditor.GetValue));
				setter = new Callable(ed, nameof(HTInspectorVectorEditor.SetValue));
				break;

			default:
				editor = new Label();
				((Label)editor).Text = "<not editable>";
				getter = new Callable(this, MethodName.DummyGetter);
				setter = new Callable(this, MethodName.DummySetter);
				break;
		}

		if (!(editor is CheckButton))
		{
			editor.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
		}

		if (ed == null)
		{
			ed = new HTInspectorEditor();
		}
		ed.control = editor;
		ed.getter = getter;
		ed.setter = setter;

		return ed;
	}

	private static void SetupRangeControl(Godot.Range rangeControl, Dictionary prop)
	{
		var propType = (Variant.Type)(int)prop["type"];

		if (propType == Variant.Type.Int)
		{
			rangeControl.Step = 1;
			rangeControl.Rounded = true;
		}
		else
		{
			rangeControl.Step = 0.1;
		}

		if (prop.ContainsKey("range"))
		{
			var rangeDict = (Dictionary)prop["range"];
			rangeControl.MinValue = (double)rangeDict["min"];
			rangeControl.MaxValue = (double)rangeDict["max"];
			if (rangeDict.ContainsKey("step"))
				rangeControl.Step = (double)rangeDict["step"];
		}
		else
		{
			rangeControl.MinValue = -0x7fffffff;
			rangeControl.MaxValue = 0x7fffffff;
		}
	}

	private void PropertyEdited(Variant value, string key)
	{
		if (_editSignal)
		{
			EmitSignal(SignalName.PropertyChanged, key, value);
		}
	}

	private void RandomizePropertyPressed(string key)
	{
		var prop = (Dictionary)_prototype[key];
		Variant v = new Variant();

		var propType = (Variant.Type)(int)prop["type"];

		switch (propType)
		{
			case Variant.Type.Int:
				if (prop.ContainsKey("range"))
				{
					var rangeDict = (Dictionary)prop["range"];
					int min = (int)rangeDict["min"];
					int max = (int)rangeDict["max"];
					v = (int)(GD.Randi() % (uint)(max - min)) + min;
				}
				else
				{
					v = (int)(GD.Randi() - 0x7fffffff);
				}
				break;
			case Variant.Type.Float:
				if (prop.ContainsKey("range"))
				{
					var rangeDict = (Dictionary)prop["range"];
					float min = (float)rangeDict["min"];
					float max = (float)rangeDict["max"];
					v = GD.RandRange(min, max);
				}
				else
				{
					v = GD.Randf();
				}
				break;
		}

		((HTInspectorEditor)_editors[key]).setter.Call(v);
	}

	private Variant DummyGetter() => default;
	private void DummySetter(Variant _unused) { }

	private void OnAskLoadTexture(string key)
	{
		var filters = new GodotArray { "*.png ; PNG files" };
		OpenFileDialog(filters, new Callable(this, MethodName.OnTextureSelected), FileDialog.AccessEnum.Resources, key);
	}

	private void OpenFileDialog(GodotArray filters, Callable callback, FileDialog.AccessEnum access, string key = "")
	{
		_fileDialog.Access = access;
		_fileDialog.ClearFilters();
		foreach (var filter in filters)
		{
			_fileDialog.AddFilter((string)filter);
		}
		_fileDialog.FileSelected += (string path) => callback.Call(path, key);
		_fileDialog.PopupCenteredRatio(0.7f);
	}

	private void OnFileDialogVisibilityChanged()
	{
		if (!_fileDialog.Visible)
		{
			var cons = _fileDialog.GetSignalConnectionList("file_selected");
			foreach (var con in cons)
			{
				var conDict = (Dictionary)con;
				_fileDialog.Disconnect("file_selected", (Callable)conDict["callable"]);
			}
		}
	}

	private void OnTextureSelected(string path, string key)
	{
		var tex = GD.Load<ImageTexture>(path);
		if (tex == null)
			return;
		var ed = (HTInspectorEditor)_editors[key];
		ed.setter.Call(tex);
		PropertyEdited(tex, key);
	}

	private void OnAskClearTexture(string key)
	{
		var ed = (HTInspectorEditor)_editors[key];
		ed.setter.Call(default(Variant));
		PropertyEdited(default, key);
	}

	private void OnAskLoadFile(string key, string[] exts)
	{
		var filters = new GodotArray();
		foreach (var ext in exts)
		{
			filters.Add($"*.{ext} ; {ext.ToUpper()} files");
		}
		OpenFileDialog(filters, new Callable(this, MethodName.OnFileSelected), FileDialog.AccessEnum.Filesystem, key);
	}

	private void OnFileSelected(string path, string key)
	{
		var ed = (HTInspectorEditor)_editors[key];
		ed.setter.Call(path);
		PropertyEdited(path, key);
	}
}
