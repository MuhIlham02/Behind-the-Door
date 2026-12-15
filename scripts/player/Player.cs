using System;
using Godot;

public enum PlayerAnimState
{
	Idle,
	Walk,
	Shoot,
	Dodge,
	Hurt
}

public partial class Player : CharacterBody2D
{
	[Export] public float Speed = 105f;
	[Export] public float WalkEnterThreshold = 0.05f;
	[Export] public float WalkExitThreshold = 0.02f;
	[Export] public float ShootCooldown = 0.6f;
	[Export] public bool CanShootInExploration = false;

	public bool CanMove { get; set; } = true;
	public PlayerAnimState CurrentAnimState { get; private set; } = PlayerAnimState.Idle;
	public Vector2 FacingDirection { get; private set; } = Vector2.Down;

	private AnimatedSprite2D _animasi;
	private PackedScene _projectileScene;
	private double _overrideAnimTimer = 0.0;
	private double _shootCooldownTimer = 0.0;
	private double _footstepTimer = 0.0;
	private readonly RandomNumberGenerator _rng = new();

	public override void _Ready()
	{
		AddToGroup("Player");
		MotionMode = MotionModeEnum.Floating;
		_rng.Randomize();

		_animasi = GetNode<AnimatedSprite2D>("AnimatedSprite2D");
		_projectileScene = GD.Load<PackedScene>("res://scenes/LightProjectile.tscn");

		_animasi.AnimationFinished += OnAnimationFinished;
		CallDeferred(nameof(SetSpawnPosition));
	}

	private void SetSpawnPosition()
	{
		if (!string.IsNullOrEmpty(GameManager.TargetSpawnPoint))
		{
			var spawnPoint = GetParent().GetNodeOrNull<Marker2D>(GameManager.TargetSpawnPoint);
			if (spawnPoint != null)
			{
				GlobalPosition = spawnPoint.GlobalPosition;
			}
		}
	}

	public override void _PhysicsProcess(double delta)
	{
		if (_shootCooldownTimer > 0.0)
			_shootCooldownTimer -= delta;

		bool terkunciDialog = GameManager.Instance != null &&
			(GameManager.Instance.IsDialogueActive || GameManager.Instance.IsTransitioning);

		if (!CanMove || terkunciDialog)
		{
			Velocity = Vector2.Zero;
			_footstepTimer = 0.0;
			UpdateAnimationStateMachine(delta);
			return;
		}

		if (CanShootInExploration && Input.IsMouseButtonPressed(MouseButton.Left) && _shootCooldownTimer <= 0.0 && CurrentAnimState != PlayerAnimState.Shoot)
		{
			MulaiMenembak();
		}

		Vector2 arah = Input.GetVector("MoveLeft", "MoveRight", "MoveUp", "MoveDown");

		if (CurrentAnimState == PlayerAnimState.Shoot && arah.Length() > WalkEnterThreshold)
		{
			CurrentAnimState = PlayerAnimState.Walk;
		}

		Velocity = arah * Speed;
		MoveAndSlide();

		if (arah.Length() > WalkEnterThreshold)
		{
			FacingDirection = arah.Normalized();
			_footstepTimer -= delta;
			if (_footstepTimer <= 0.0)
			{
				_footstepTimer = 0.36;
				AudioManager.Instance?.PlaySfx(SfxType.Footstep, _rng.RandfRange(0.92f, 1.08f));
			}
		}
		else
		{
			_footstepTimer = 0.0;
		}

		UpdateAnimationStateMachine(delta);
	}

	private void MulaiMenembak()
	{
		CurrentAnimState = PlayerAnimState.Shoot;
		_shootCooldownTimer = ShootCooldown;
		AudioManager.Instance?.PlaySfx(SfxType.Shoot);

		if (_projectileScene != null)
		{
			LightProjectile cahaya = _projectileScene.Instantiate<LightProjectile>();
			Vector2 arahTembak = FacingDirection.Normalized();
			if (arahTembak == Vector2.Zero) arahTembak = Vector2.Down;

			cahaya.Direction = arahTembak;
			cahaya.IsPlayerShot = true;
			cahaya.GlobalPosition = GlobalPosition + (arahTembak * 16.0f);
			GetParent().AddChild(cahaya);
		}
	}

	private void OnAnimationFinished()
	{
		if (CurrentAnimState == PlayerAnimState.Shoot)
		{
			CurrentAnimState = PlayerAnimState.Idle;
		}
	}

	private void UpdateAnimationStateMachine(double delta)
	{
		if (CurrentAnimState == PlayerAnimState.Shoot)
		{
			PlayCurrentStateAnimation();
			return;
		}

		if (_overrideAnimTimer > 0.0)
		{
			_overrideAnimTimer -= delta;
			if (_overrideAnimTimer > 0.0)
			{
				PlayCurrentStateAnimation();
				return;
			}
		}

		float inputMag = Input.GetVector("MoveLeft", "MoveRight", "MoveUp", "MoveDown").Length();
		float normalizedSpeed = Speed > 0f ? Mathf.Max(Velocity.Length() / Speed, inputMag) : inputMag;

		if (CurrentAnimState == PlayerAnimState.Idle || CurrentAnimState == PlayerAnimState.Dodge || CurrentAnimState == PlayerAnimState.Hurt)
		{
			CurrentAnimState = normalizedSpeed > WalkEnterThreshold ? PlayerAnimState.Walk : PlayerAnimState.Idle;
		}
		else if (CurrentAnimState == PlayerAnimState.Walk)
		{
			if (normalizedSpeed < WalkExitThreshold)
			{
				CurrentAnimState = PlayerAnimState.Idle;
			}
		}

		PlayCurrentStateAnimation();
	}

	private void PlayCurrentStateAnimation()
	{
		if (_animasi == null || _animasi.SpriteFrames == null) return;

		string suffixArah = GetDirectionSuffix(FacingDirection);
		string statePrefix = CurrentAnimState switch
		{
			PlayerAnimState.Walk => "walk",
			PlayerAnimState.Shoot => "shoot",
			PlayerAnimState.Dodge => "dodge",
			PlayerAnimState.Hurt => "hurt",
			_ => "idle"
		};

		_animasi.SpeedScale = CurrentAnimState == PlayerAnimState.Walk ? 1.35f : 1.0f;

		string resolvedAnim = ResolveAnimationName(_animasi.SpriteFrames, statePrefix, suffixArah);
		if (!string.IsNullOrEmpty(resolvedAnim))
		{
			if (_animasi.Animation != resolvedAnim || !_animasi.IsPlaying())
			{
				_animasi.Play(resolvedAnim);
			}
		}
	}

	private static string ResolveAnimationName(SpriteFrames frames, string state, string dirId)
	{
		string dirEng = dirId switch
		{
			"atas" => "up",
			"bawah" => "down",
			"kiri" => "left",
			"kanan" => "right",
			_ => dirId
		};

		string[] candidates =
		{
			$"{state}_{dirId}",
			$"{state}_{dirEng}",
			$"idle_{dirId}",
			$"idle_{dirEng}"
		};

		foreach (string candidate in candidates)
		{
			if (frames.HasAnimation(candidate)) return candidate;
		}

		string[] allNames = frames.GetAnimationNames();
		foreach (string name in allNames)
		{
			if (name.Equals($"{state}_{dirId}", StringComparison.OrdinalIgnoreCase) ||
				name.Equals($"{state}_{dirEng}", StringComparison.OrdinalIgnoreCase))
			{
				return name;
			}
		}

		foreach (string name in allNames)
		{
			if (name.Equals($"idle_{dirId}", StringComparison.OrdinalIgnoreCase) ||
				name.Equals($"idle_{dirEng}", StringComparison.OrdinalIgnoreCase))
			{
				return name;
			}
		}

		return "";
	}

	private static string GetDirectionSuffix(Vector2 dir)
	{
		if (Mathf.Abs(dir.X) > Mathf.Abs(dir.Y))
		{
			return dir.X > 0 ? "kanan" : "kiri";
		}

		return dir.Y < 0 ? "atas" : "bawah";
	}

	public void PlayHurtFeedback(double duration = 0.25)
	{
		CurrentAnimState = PlayerAnimState.Hurt;
		_overrideAnimTimer = duration;
		AudioManager.Instance?.PlaySfx(SfxType.Hit);

		if (_animasi != null)
		{
			_animasi.Modulate = new Color(1f, 0.3f, 0.3f, 1f);
			GetTree().CreateTimer(duration).Timeout += () =>
			{
				if (GodotObject.IsInstanceValid(_animasi))
				{
					_animasi.Modulate = Colors.White;
				}
			};
		}
	}
}
