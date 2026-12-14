using Godot;

/// <summary>
/// State animasi Lana (Idle, Walk, Shoot, Dodge, Hurt).
/// </summary>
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
	[Export] public float Speed = 150f;
	[Export] public float WalkEnterThreshold = 0.1f;
	[Export] public float WalkExitThreshold = 0.05f;
	[Export] public float ShootCooldown = 0.6f;

	public bool CanMove { get; set; } = true;
	public PlayerAnimState CurrentAnimState { get; private set; } = PlayerAnimState.Idle;
	public Vector2 FacingDirection { get; private set; } = Vector2.Down;

	private AnimatedSprite2D _animasi;
	private PackedScene _projectileScene;
	private double _overrideAnimTimer = 0.0;
	private double _shootCooldownTimer = 0.0;

	public override void _Ready()
	{
		AddToGroup("Player");
		MotionMode = MotionModeEnum.Floating;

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
			UpdateAnimationStateMachine(delta);
			return;
		}

		if (Input.IsMouseButtonPressed(MouseButton.Left) && _shootCooldownTimer <= 0.0 && CurrentAnimState != PlayerAnimState.Shoot)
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
		}

		UpdateAnimationStateMachine(delta);
	}

	private void MulaiMenembak()
	{
		CurrentAnimState = PlayerAnimState.Shoot;
		_shootCooldownTimer = ShootCooldown;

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

		float normalizedSpeed = Speed > 0f ? Velocity.Length() / Speed : 0f;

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
		string targetAnim = CurrentAnimState switch
		{
			PlayerAnimState.Walk => $"walk_{suffixArah}",
			PlayerAnimState.Shoot => $"shoot_{suffixArah}",
			PlayerAnimState.Dodge => $"dodge_{suffixArah}",
			PlayerAnimState.Hurt => $"hurt_{suffixArah}",
			_ => $"idle_{suffixArah}"
		};

		if (_animasi.SpriteFrames.HasAnimation(targetAnim))
		{
			if (_animasi.Animation != targetAnim || !_animasi.IsPlaying())
			{
				_animasi.Play(targetAnim);
			}
		}
		else
		{
			string fallbackIdle = $"idle_{suffixArah}";
			if (_animasi.SpriteFrames.HasAnimation(fallbackIdle))
			{
				if (_animasi.Animation != fallbackIdle || !_animasi.IsPlaying())
				{
					_animasi.Play(fallbackIdle);
				}
			}
		}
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
