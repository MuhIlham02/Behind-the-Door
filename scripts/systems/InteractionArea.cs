using Godot;

public partial class InteractionArea : Area2D
{
	[Export] public string TargetScenePath = "";
	[Export] public string TargetSpawnPoint = "";
	[Export] public string PromptText = "[E] Pintu";
	[Export] public Vector2 PromptOffset = new Vector2(0, -18);

	private bool _isPlayerNear = false;
	private Node2D _promptHolder;
	private PanelContainer _promptBox;
	private Label _promptLabel;
	private double _floatTimer = 0.0;
	private Vector2 _basePromptPos = Vector2.Zero;

	public override void _Ready()
	{
		Monitoring = true;
		Monitorable = true;
		BodyEntered += OnBodyEntered;
		BodyExited += OnBodyExited;

		BuildPromptUI();
	}

	private void BuildPromptUI()
	{
		var col = GetNodeOrNull<CollisionShape2D>("CollisionShape2D");
		_basePromptPos = (col != null ? col.Position : Vector2.Zero) + PromptOffset;

		_promptHolder = new Node2D
		{
			Position = _basePromptPos,
			ZIndex = 100,
			Scale = new Vector2(0.32f, 0.32f),
			Visible = false
		};
		AddChild(_promptHolder);

		FontFile pixelFont = ResourceLoader.Load<FontFile>("res://assets/fonts/boldpixels.ttf");
		var unshadedMat = new CanvasItemMaterial
		{
			LightMode = CanvasItemMaterial.LightModeEnum.Unshaded
		};

		_promptBox = new PanelContainer
		{
			Material = unshadedMat,
			MouseFilter = Control.MouseFilterEnum.Ignore
		};

		var boxStyle = new StyleBoxFlat
		{
			BgColor = new Color(0.06f, 0.05f, 0.09f, 0.88f),
			BorderColor = new Color(1.0f, 0.92f, 0.58f, 0.95f),
			BorderWidthLeft = 2,
			BorderWidthRight = 2,
			BorderWidthTop = 2,
			BorderWidthBottom = 2,
			CornerRadiusTopLeft = 4,
			CornerRadiusTopRight = 4,
			CornerRadiusBottomLeft = 4,
			CornerRadiusBottomRight = 4,
			ContentMarginLeft = 10,
			ContentMarginRight = 10,
			ContentMarginTop = 4,
			ContentMarginBottom = 4
		};
		_promptBox.AddThemeStyleboxOverride("panel", boxStyle);
		_promptHolder.AddChild(_promptBox);

		_promptLabel = new Label
		{
			Text = PromptText,
			HorizontalAlignment = HorizontalAlignment.Center,
			VerticalAlignment = VerticalAlignment.Center,
			Material = unshadedMat
		};

		if (pixelFont != null) _promptLabel.AddThemeFontOverride("font", pixelFont);
		_promptLabel.AddThemeFontSizeOverride("font_size", 18);
		_promptLabel.AddThemeColorOverride("font_color", new Color(1.0f, 0.95f, 0.68f, 1f));
		_promptLabel.AddThemeColorOverride("font_outline_color", Colors.Black);
		_promptLabel.AddThemeConstantOverride("outline_size", 4);

		_promptBox.AddChild(_promptLabel);
		CallDeferred(nameof(CenterPromptBox));
	}

	private void CenterPromptBox()
	{
		if (_promptBox == null) return;
		Vector2 size = _promptBox.GetCombinedMinimumSize();
		_promptBox.Position = new Vector2(-size.X * 0.5f, -size.Y);
	}

	public override void _Process(double delta)
	{
		if (_promptHolder == null) return;

		if (_promptLabel != null && _promptLabel.Text != PromptText)
		{
			_promptLabel.Text = PromptText;
			CenterPromptBox();
		}

		bool sedangDialog = GameManager.Instance != null && GameManager.Instance.IsDialogueActive;
		bool tampil = _isPlayerNear && !sedangDialog && !GetTree().Paused;
		_promptHolder.Visible = tampil;

		if (tampil)
		{
			_floatTimer += delta * 4.5;
			float offsetY = Mathf.Sin((float)_floatTimer) * 1.4f;
			_promptHolder.Position = _basePromptPos + new Vector2(0, offsetY);
		}
	}

	private void OnBodyEntered(Node2D body)
	{
		if (body.IsInGroup("Player") || body.Name == "Player")
		{
			_isPlayerNear = true;
		}
	}

	private void OnBodyExited(Node2D body)
	{
		if (body.IsInGroup("Player") || body.Name == "Player")
		{
			_isPlayerNear = false;
		}
	}

	public override void _Input(InputEvent @event)
	{
		if (!_isPlayerNear || GetTree().Paused) return;
		if (GameManager.Instance != null && (GameManager.Instance.IsDialogueActive || GameManager.Instance.IsTransitioning)) return;

		if (@event.IsActionPressed("Interact"))
		{
			if (string.IsNullOrEmpty(TargetScenePath)) return;

			GetViewport().SetInputAsHandled();

			if (GameManager.Instance != null && !GameManager.Instance.IsDoorAllowed(TargetScenePath, out string lockedReason))
			{
				AudioManager.Instance?.PlaySfx(SfxType.Door, 0.72f);
				DialogueManager.Instance?.StartCustomDialogue("Lana", lockedReason);
				return;
			}

			AudioManager.Instance?.PlaySfx(SfxType.Door, 1.0f);

			if (GameManager.Instance != null)
			{
				GameManager.Instance.ChangeScene(TargetScenePath, TargetSpawnPoint);
			}
			else
			{
				GameManager.TargetSpawnPoint = TargetSpawnPoint;
				GetTree().ChangeSceneToFile(TargetScenePath);
			}
		}
	}
}
