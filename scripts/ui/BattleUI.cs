using Godot;

public partial class BattleUI : Control
{
	private Panel _gameOverPanel;
	private Panel _winPanel;
	private TextureProgressBar _playerHpBar;
	private TextureProgressBar _enemyHpBar;

	private Label _enemyHpLabel;
	private Label _playerHpLabel;
	private Label _dodgeLabel;
	private Label _attackLabel;
	private Label _phaseBannerLabel;

	public override void _Ready()
	{
		_gameOverPanel = GetNodeOrNull<Panel>("GameOverPanel");
		_winPanel = GetNodeOrNull<Panel>("WinPanel");
		_playerHpBar = GetNodeOrNull<TextureProgressBar>("PlayerHpBar");
		_enemyHpBar = GetNodeOrNull<TextureProgressBar>("EnemyHpBar");

		if (_gameOverPanel != null) _gameOverPanel.Visible = false;
		if (_winPanel != null) _winPanel.Visible = false;

		SetupHpBars();
		BuildExtraHudLabels();
		ShowBattleHud(false);
	}

	private void SetupHpBars()
	{
		if (_enemyHpBar != null)
		{
			_enemyHpBar.AnchorLeft = 0.5f;
			_enemyHpBar.AnchorRight = 0.5f;
			_enemyHpBar.AnchorTop = 0.0f;
			_enemyHpBar.AnchorBottom = 0.0f;
			_enemyHpBar.OffsetLeft = -98f;
			_enemyHpBar.OffsetRight = 0f;
			_enemyHpBar.OffsetTop = 36f;
			_enemyHpBar.OffsetBottom = 52f;
			_enemyHpBar.Scale = new Vector2(2f, 2f);
			_enemyHpBar.MinValue = 0;
			_enemyHpBar.MaxValue = 100;
			_enemyHpBar.Step = 1;
			_enemyHpBar.Value = 100;
		}

		if (_playerHpBar != null)
		{
			_playerHpBar.MinValue = 0;
			_playerHpBar.MaxValue = 100;
			_playerHpBar.Step = 1;
			_playerHpBar.Value = 100;
		}
	}

	private void BuildExtraHudLabels()
	{
		FontFile pixelFont = ResourceLoader.Load<FontFile>("res://assets/fonts/boldpixels.ttf");

		_enemyHpLabel = CreateHudLabel(pixelFont, "BISIKAN BATIN LANA  100 / 100", 18, new Color(0.92f, 0.72f, 1.0f, 1f));
		_enemyHpLabel.HorizontalAlignment = HorizontalAlignment.Center;
		_enemyHpLabel.AnchorLeft = 0.5f;
		_enemyHpLabel.AnchorRight = 0.5f;
		_enemyHpLabel.OffsetLeft = -220f;
		_enemyHpLabel.OffsetRight = 220f;
		_enemyHpLabel.OffsetTop = 10f;
		_enemyHpLabel.OffsetBottom = 34f;
		AddChild(_enemyHpLabel);

		_phaseBannerLabel = CreateHudLabel(pixelFont, "", 17, new Color(1.0f, 0.90f, 0.55f, 1f));
		_phaseBannerLabel.HorizontalAlignment = HorizontalAlignment.Center;
		_phaseBannerLabel.AnchorLeft = 0.5f;
		_phaseBannerLabel.AnchorRight = 0.5f;
		_phaseBannerLabel.OffsetLeft = -360f;
		_phaseBannerLabel.OffsetRight = 360f;
		_phaseBannerLabel.OffsetTop = 74f;
		_phaseBannerLabel.OffsetBottom = 100f;
		AddChild(_phaseBannerLabel);

		_playerHpLabel = CreateHudLabel(pixelFont, "LANA  100 / 100", 17, new Color(0.85f, 1.0f, 0.85f, 1f));
		_playerHpLabel.HorizontalAlignment = HorizontalAlignment.Right;
		_playerHpLabel.AnchorLeft = 1.0f;
		_playerHpLabel.AnchorRight = 1.0f;
		_playerHpLabel.AnchorTop = 1.0f;
		_playerHpLabel.AnchorBottom = 1.0f;
		_playerHpLabel.OffsetLeft = -280f;
		_playerHpLabel.OffsetRight = -22f;
		_playerHpLabel.OffsetTop = -86f;
		_playerHpLabel.OffsetBottom = -62f;
		AddChild(_playerHpLabel);

		_attackLabel = CreateHudLabel(pixelFont, "SERANG [KLIK KIRI]: TERKUNCI", 16, new Color(0.75f, 0.75f, 0.80f, 1f));
		_attackLabel.HorizontalAlignment = HorizontalAlignment.Left;
		_attackLabel.AnchorLeft = 0.0f;
		_attackLabel.AnchorRight = 0.0f;
		_attackLabel.AnchorTop = 1.0f;
		_attackLabel.AnchorBottom = 1.0f;
		_attackLabel.OffsetLeft = 22f;
		_attackLabel.OffsetRight = 380f;
		_attackLabel.OffsetTop = -72f;
		_attackLabel.OffsetBottom = -46f;
		AddChild(_attackLabel);

		_dodgeLabel = CreateHudLabel(pixelFont, "DODGE [SPACE]: SIAP", 16, new Color(0.65f, 0.92f, 1.0f, 1f));
		_dodgeLabel.HorizontalAlignment = HorizontalAlignment.Left;
		_dodgeLabel.AnchorLeft = 0.0f;
		_dodgeLabel.AnchorRight = 0.0f;
		_dodgeLabel.AnchorTop = 1.0f;
		_dodgeLabel.AnchorBottom = 1.0f;
		_dodgeLabel.OffsetLeft = 22f;
		_dodgeLabel.OffsetRight = 380f;
		_dodgeLabel.OffsetTop = -44f;
		_dodgeLabel.OffsetBottom = -18f;
		AddChild(_dodgeLabel);
	}

	private static Label CreateHudLabel(FontFile font, string text, int fontSize, Color color)
	{
		var label = new Label { Text = text };
		if (font != null) label.AddThemeFontOverride("font", font);
		label.AddThemeFontSizeOverride("font_size", fontSize);
		label.AddThemeColorOverride("font_color", color);
		label.AddThemeColorOverride("font_outline_color", Colors.Black);
		label.AddThemeConstantOverride("outline_size", 4);
		return label;
	}

	public void ShowBattleHud(bool show)
	{
		if (_enemyHpBar != null) _enemyHpBar.Visible = show;
		if (_playerHpBar != null) _playerHpBar.Visible = show;
		if (_enemyHpLabel != null) _enemyHpLabel.Visible = show;
		if (_playerHpLabel != null) _playerHpLabel.Visible = show;
		if (_attackLabel != null) _attackLabel.Visible = show;
		if (_dodgeLabel != null) _dodgeLabel.Visible = show;
		if (_phaseBannerLabel != null) _phaseBannerLabel.Visible = show;
	}

	public void SetAttackUnlocked(bool unlocked)
	{
		if (_attackLabel == null) return;
		if (unlocked)
		{
			_attackLabel.Text = "SERANG [KLIK KIRI]: SIAP";
			_attackLabel.AddThemeColorOverride("font_color", new Color(1.0f, 0.92f, 0.45f, 1f));
		}
		else
		{
			_attackLabel.Text = "SERANG [KLIK KIRI]: TERKUNCI";
			_attackLabel.AddThemeColorOverride("font_color", new Color(0.75f, 0.75f, 0.80f, 1f));
		}
	}

	public void UpdateEnemyHp(int currentHp, int maxHp)
	{
		if (_enemyHpBar != null)
		{
			_enemyHpBar.MaxValue = maxHp;
			_enemyHpBar.Value = currentHp;
		}
		if (_enemyHpLabel != null)
		{
			_enemyHpLabel.Text = $"Bisikan Batin Lana  {currentHp} / {maxHp}";
		}
	}

	public void UpdatePlayerHp(int currentHp, int maxHp)
	{
		if (_playerHpBar != null)
		{
			_playerHpBar.MaxValue = maxHp;
			_playerHpBar.Value = currentHp;
		}
		if (_playerHpLabel != null)
		{
			_playerHpLabel.Text = $"LANA  {currentHp} / {maxHp}";
		}
	}

	public void UpdateDodgeCooldown(float remaining, float total)
	{
		if (_dodgeLabel == null) return;

		if (remaining <= 0.01f)
		{
			_dodgeLabel.Text = "DODGE [SPACE]: SIAP";
			_dodgeLabel.AddThemeColorOverride("font_color", new Color(0.65f, 0.95f, 1.0f, 1f));
		}
		else
		{
			_dodgeLabel.Text = $"DODGE [SPACE]: {remaining:0.0} dtk";
			_dodgeLabel.AddThemeColorOverride("font_color", new Color(0.70f, 0.70f, 0.75f, 1f));
		}
	}
	
		public void UpdateAttackCooldown(float remaining, float total)
	{
		if (_attackLabel == null) return;

		if (remaining <= 0.01f)
		{
			_attackLabel.Text = "SERANG [KLIK KIRI]: SIAP";
			_attackLabel.AddThemeColorOverride("font_color", new Color(1.0f, 0.92f, 0.45f, 1f));
		}
		else
		{
			_attackLabel.Text = $"SERANG [KLIK KIRI]: {remaining:0.0} dtk";
			_attackLabel.AddThemeColorOverride("font_color", new Color(0.70f, 0.70f, 0.75f, 1f));
		}
	}

	public void SetPhaseBanner(string text, Color color)
	{
		if (_phaseBannerLabel == null) return;
		_phaseBannerLabel.Text = text;
		_phaseBannerLabel.AddThemeColorOverride("font_color", color);
	}
}
