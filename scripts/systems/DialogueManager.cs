using System;
using System.Collections.Generic;
using System.Text.Json;
using Godot;

public class DialogueLine
{
	public string Speaker { get; set; } = "";
	public string Text { get; set; } = "";
}

public partial class DialogueManager : CanvasLayer
{
	public static DialogueManager Instance { get; private set; }

	[Export] public float CharsPerSecond = 48f;

	[Signal] public delegate void DialogueStartedEventHandler(string dialogueId);
	[Signal] public delegate void DialogueFinishedEventHandler(string dialogueId);

	public bool IsPlaying { get; private set; } = false;

	private Dictionary<string, List<DialogueLine>> _dialogues = new();
	private List<DialogueLine> _currentLines = new();
	private int _currentIndex = 0;
	private string _currentDialogueId = "";
	private Action _onFinishedCallback;

	private PanelContainer _panel;
	private Label _speakerLabel;
	private Label _textLabel;
	private Label _hintLabel;

	private float _visibleCharFloat = 0f;
	private int _lastBlipChar = 0;
	private bool _isTyping = false;
	private double _inputCooldown = 0.0;
	private double _blinkTimer = 0.0;

	public override void _Ready()
	{
		Instance = this;
		Layer = 8;

		LoadDialoguesFromJson("res://dialogues/story_dialogues.json");
		BuildDialogueUI();
		Visible = false;
	}

	private void LoadDialoguesFromJson(string path)
	{
		if (!FileAccess.FileExists(path))
		{
			GD.PrintErr($"[DIALOGUE] File JSON tidak ditemukan: {path}");
			return;
		}

		using var file = FileAccess.Open(path, FileAccess.ModeFlags.Read);
		string jsonText = file.GetAsText();

		try
		{
			var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
			_dialogues = JsonSerializer.Deserialize<Dictionary<string, List<DialogueLine>>>(jsonText, options)
						 ?? new Dictionary<string, List<DialogueLine>>();
		}
		catch (Exception ex)
		{
			GD.PrintErr($"[DIALOGUE] Gagal membaca JSON: {ex.Message}");
		}
	}

	private void BuildDialogueUI()
	{
		FontFile pixelFont = ResourceLoader.Load<FontFile>("res://assets/fonts/boldpixels.ttf");

		var root = new Control();
		root.SetAnchorsPreset(Control.LayoutPreset.FullRect);
		root.MouseFilter = Control.MouseFilterEnum.Ignore;
		AddChild(root);

		_panel = new PanelContainer();
		_panel.AnchorLeft = 0.06f;
		_panel.AnchorRight = 0.94f;
		_panel.AnchorTop = 0.67f;
		_panel.AnchorBottom = 0.96f;
		_panel.OffsetLeft = 0;
		_panel.OffsetRight = 0;
		_panel.OffsetTop = 0;
		_panel.OffsetBottom = 0;

		var panelStyle = new StyleBoxFlat
		{
			BgColor = new Color(0.05f, 0.04f, 0.07f, 0.94f),
			BorderColor = new Color(0.86f, 0.84f, 0.92f, 0.95f),
			BorderWidthLeft = 3,
			BorderWidthRight = 3,
			BorderWidthTop = 3,
			BorderWidthBottom = 3,
			CornerRadiusTopLeft = 6,
			CornerRadiusTopRight = 6,
			CornerRadiusBottomLeft = 6,
			CornerRadiusBottomRight = 6
		};
		_panel.AddThemeStyleboxOverride("panel", panelStyle);
		root.AddChild(_panel);

		var margin = new MarginContainer();
		margin.AddThemeConstantOverride("margin_left", 28);
		margin.AddThemeConstantOverride("margin_right", 28);
		margin.AddThemeConstantOverride("margin_top", 18);
		margin.AddThemeConstantOverride("margin_bottom", 14);
		_panel.AddChild(margin);

		var vbox = new VBoxContainer();
		vbox.AddThemeConstantOverride("separation", 10);
		margin.AddChild(vbox);

		_speakerLabel = new Label();
		if (pixelFont != null) _speakerLabel.AddThemeFontOverride("font", pixelFont);
		_speakerLabel.AddThemeFontSizeOverride("font_size", 28);
		_speakerLabel.AddThemeColorOverride("font_outline_color", Colors.Black);
		_speakerLabel.AddThemeConstantOverride("outline_size", 4);
		vbox.AddChild(_speakerLabel);

		_textLabel = new Label();
		if (pixelFont != null) _textLabel.AddThemeFontOverride("font", pixelFont);
		_textLabel.AddThemeFontSizeOverride("font_size", 25);
		_textLabel.AddThemeConstantOverride("line_spacing", 5);
		_textLabel.AutowrapMode = TextServer.AutowrapMode.WordSmart;
		_textLabel.SizeFlagsVertical = Control.SizeFlags.ExpandFill;
		_textLabel.AddThemeColorOverride("font_color", new Color(0.97f, 0.97f, 0.97f, 1f));
		_textLabel.AddThemeColorOverride("font_outline_color", Colors.Black);
		_textLabel.AddThemeConstantOverride("outline_size", 3);
		vbox.AddChild(_textLabel);

		_hintLabel = new Label
		{
			Text = "[E / Space / Klik] Lanjut",
			HorizontalAlignment = HorizontalAlignment.Right
		};
		if (pixelFont != null) _hintLabel.AddThemeFontOverride("font", pixelFont);
		_hintLabel.AddThemeFontSizeOverride("font_size", 16);
		_hintLabel.AddThemeColorOverride("font_color", new Color(0.78f, 0.78f, 0.86f, 0.95f));
		vbox.AddChild(_hintLabel);
	}

	public void StartDialogue(string dialogueId, Action onFinished = null)
	{
		if (GetTree().CurrentScene?.Name == "MainMenu")
		{
			StopDialogue();
			return;
		}

		if (!_dialogues.TryGetValue(dialogueId, out var lines) || lines == null || lines.Count == 0)
		{
			GD.PrintErr($"[DIALOGUE] ID dialog '{dialogueId}' tidak ditemukan di JSON.");
			onFinished?.Invoke();
			return;
		}

		BeginLines(dialogueId, lines, onFinished);
	}

	public void StartCustomDialogue(string speaker, string text, Action onFinished = null)
	{
		if (GetTree().CurrentScene?.Name == "MainMenu")
		{
			StopDialogue();
			return;
		}

		var lines = new List<DialogueLine>
		{
			new DialogueLine { Speaker = speaker, Text = text }
		};
		BeginLines("custom", lines, onFinished);
	}

	public void StopDialogue()
	{
		IsPlaying = false;
		Visible = false;
		_isTyping = false;
		_currentLines = new List<DialogueLine>();
		_currentIndex = 0;
		_currentDialogueId = "";
		_onFinishedCallback = null;

		if (GameManager.Instance != null)
		{
			GameManager.Instance.IsDialogueActive = false;
		}
	}

	private void BeginLines(string dialogueId, List<DialogueLine> lines, Action onFinished)
	{
		_currentDialogueId = dialogueId;
		_currentLines = lines;
		_currentIndex = 0;
		_onFinishedCallback = onFinished;
		_inputCooldown = 0.15;

		IsPlaying = true;
		Visible = true;

		if (GameManager.Instance != null)
		{
			GameManager.Instance.IsDialogueActive = true;
		}

		EmitSignal(SignalName.DialogueStarted, dialogueId);
		ShowCurrentLine();
	}

	private void ShowCurrentLine()
	{
		DialogueLine line = _currentLines[_currentIndex];
		_speakerLabel.Text = line.Speaker;
		_speakerLabel.AddThemeColorOverride("font_color", GetSpeakerColor(line.Speaker));

		_textLabel.Text = line.Text;
		_textLabel.VisibleCharacters = 0;
		_visibleCharFloat = 0f;
		_lastBlipChar = 0;
		_isTyping = true;
		_hintLabel.Visible = false;
	}

	private static Color GetSpeakerColor(string speaker)
	{
		if (string.IsNullOrEmpty(speaker)) return Colors.White;
		if (speaker.Contains("Bayangan")) return new Color(0.85f, 0.42f, 1.0f, 1f);
		if (speaker.Contains("Diana") || speaker.Contains("Teman")) return new Color(0.50f, 0.85f, 1.0f, 1f);
		if (speaker.Contains("Narasi")) return new Color(0.75f, 0.78f, 0.84f, 1f);
		return new Color(1.0f, 0.94f, 0.78f, 1f);
	}

	public override void _Process(double delta)
	{
		if (GetTree().CurrentScene?.Name == "MainMenu")
		{
			if (IsPlaying || Visible)
			{
				StopDialogue();
			}
			return;
		}

		if (!IsPlaying || GetTree().Paused) return;

		if (_inputCooldown > 0.0)
		{
			_inputCooldown -= delta;
		}

		if (_isTyping)
		{
			_visibleCharFloat += CharsPerSecond * (float)delta;
			int charCount = Mathf.FloorToInt(_visibleCharFloat);

			if (charCount - _lastBlipChar >= 3 && charCount < _textLabel.Text.Length)
			{
				_lastBlipChar = charCount;
				float pitch = _speakerLabel.Text.Contains("Bayangan") ? 0.72f : 1.05f;
				AudioManager.Instance?.PlaySfx(SfxType.DialogueBlip, pitch);
			}

			if (charCount >= _textLabel.Text.Length)
			{
				_textLabel.VisibleCharacters = -1;
				_isTyping = false;
				_hintLabel.Visible = true;
			}
			else
			{
				_textLabel.VisibleCharacters = charCount;
			}
		}
		else
		{
			_blinkTimer += delta * 4.0;
			float alpha = 0.5f + 0.5f * Mathf.Sin((float)_blinkTimer);
			_hintLabel.Modulate = new Color(1f, 1f, 1f, alpha);
		}
	}

	public override void _Input(InputEvent @event)
	{
		if (!IsPlaying || GetTree().Paused || _inputCooldown > 0.0) return;

		bool advancePressed =
			@event.IsActionPressed("Interact") ||
			@event.IsActionPressed("Dodge") ||
			@event.IsActionPressed("Attack") ||
			@event.IsActionPressed("ui_accept");

		if (!advancePressed) return;

		GetViewport().SetInputAsHandled();

		if (_isTyping)
		{
			_textLabel.VisibleCharacters = -1;
			_isTyping = false;
			_hintLabel.Visible = true;
		}
		else
		{
			_currentIndex++;
			if (_currentIndex < _currentLines.Count)
			{
				ShowCurrentLine();
			}
			else
			{
				FinishDialogue();
			}
		}
	}

	private void FinishDialogue()
	{
		string finishedId = _currentDialogueId;
		Action callback = _onFinishedCallback;

		IsPlaying = false;
		Visible = false;
		_currentLines = new List<DialogueLine>();
		_onFinishedCallback = null;

		if (GameManager.Instance != null)
		{
			GameManager.Instance.IsDialogueActive = false;
		}

		EmitSignal(SignalName.DialogueFinished, finishedId);
		callback?.Invoke();
	}
}
