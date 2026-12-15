using Godot;

public partial class ObjectiveHUD : CanvasLayer
{
	public static ObjectiveHUD Instance { get; private set; }

	private PanelContainer _panel;
	private Label _titleLabel;
	private Label _objectiveLabel;

	public override void _Ready()
	{
		Instance = this;
		Layer = 5;

		BuildUI();

		if (GameManager.Instance != null)
		{
			GameManager.Instance.ObjectiveChanged += OnObjectiveChanged;
			OnObjectiveChanged(GameManager.Instance.CurrentObjective);
		}
	}

	private void BuildUI()
	{
		FontFile pixelFont = ResourceLoader.Load<FontFile>("res://assets/fonts/boldpixels.ttf");

		var root = new Control();
		root.SetAnchorsPreset(Control.LayoutPreset.FullRect);
		root.MouseFilter = Control.MouseFilterEnum.Ignore;
		AddChild(root);

		_panel = new PanelContainer
		{
			Position = new Vector2(24, 22),
			CustomMinimumSize = new Vector2(430, 88),
			MouseFilter = Control.MouseFilterEnum.Ignore
		};

		var style = new StyleBoxFlat
		{
			BgColor = new Color(0.05f, 0.04f, 0.08f, 0.88f),
			BorderColor = new Color(0.95f, 0.82f, 0.45f, 0.90f),
			BorderWidthLeft = 3,
			BorderWidthRight = 3,
			BorderWidthTop = 3,
			BorderWidthBottom = 3,
			CornerRadiusTopLeft = 6,
			CornerRadiusTopRight = 6,
			CornerRadiusBottomLeft = 6,
			CornerRadiusBottomRight = 6
		};
		_panel.AddThemeStyleboxOverride("panel", style);
		root.AddChild(_panel);

		var margin = new MarginContainer();
		margin.AddThemeConstantOverride("margin_left", 20);
		margin.AddThemeConstantOverride("margin_right", 20);
		margin.AddThemeConstantOverride("margin_top", 14);
		margin.AddThemeConstantOverride("margin_bottom", 14);
		_panel.AddChild(margin);

		var vbox = new VBoxContainer();
		vbox.AddThemeConstantOverride("separation", 6);
		margin.AddChild(vbox);

		_titleLabel = new Label
		{
			Text = "DAFTAR TUGAS"
		};
		if (pixelFont != null) _titleLabel.AddThemeFontOverride("font", pixelFont);
		_titleLabel.AddThemeFontSizeOverride("font_size", 18);
		_titleLabel.AddThemeColorOverride("font_color", new Color(1.0f, 0.86f, 0.45f, 1f));
		_titleLabel.AddThemeColorOverride("font_outline_color", Colors.Black);
		_titleLabel.AddThemeConstantOverride("outline_size", 3);
		vbox.AddChild(_titleLabel);

		_objectiveLabel = new Label
		{
			Text = "",
			AutowrapMode = TextServer.AutowrapMode.WordSmart,
			CustomMinimumSize = new Vector2(390, 0)
		};
		if (pixelFont != null) _objectiveLabel.AddThemeFontOverride("font", pixelFont);
		_objectiveLabel.AddThemeFontSizeOverride("font_size", 21);
		_objectiveLabel.AddThemeConstantOverride("line_spacing", 3);
		_objectiveLabel.AddThemeColorOverride("font_color", new Color(0.97f, 0.97f, 0.97f, 1f));
		_objectiveLabel.AddThemeColorOverride("font_outline_color", Colors.Black);
		_objectiveLabel.AddThemeConstantOverride("outline_size", 3);
		vbox.AddChild(_objectiveLabel);
	}

	private void OnObjectiveChanged(string newObjective)
	{
		if (_objectiveLabel != null)
		{
			_objectiveLabel.Text = newObjective ?? "";
		}
	}

	public override void _Process(double delta)
	{
		Node currentScene = GetTree().CurrentScene;
		if (currentScene == null)
		{
			Visible = false;
			return;
		}

		string sceneName = currentScene.Name;
		bool sembunyiDiSceneIni = sceneName == "MainMenu" || sceneName == "BossFight";
		bool adaTeks = _objectiveLabel != null && !string.IsNullOrWhiteSpace(_objectiveLabel.Text);

		Visible = !sembunyiDiSceneIni && adaTeks;
	}
}
