using System;
using Godot;

public partial class BattlePlayer : CharacterBody2D
{
	[ExportGroup("Statistik & Gerakan")]
	[Export] public int MaxHp = 100;
	public int CurrentHp;
	[Export] public float Speed = 140f;
	[Export] public float WalkEnterThreshold = 0.05f;
	[Export] public float WalkExitThreshold = 0.02f;

	[ExportGroup("Mekanik Dodge (Space)")]
	[Export] public float DodgeSpeed = 340f;
	[Export] public double DodgeDuration = 0.22;
	[Export] public double DodgeCooldown = 1.2;

	[ExportGroup("Mekanik Serangan Cahaya (Klik Kiri)")]
	[Export] public PackedScene ProjectileScene;
	[Export] public int ProjectileDamage = 10;
	[Export] public float ProjectileSpeed = 360f;
	[Export] public double ShootCooldown = 0.6;
	[Export] public bool CanShoot = false;

	public bool CanAttack
	{
		get => CanShoot;
		set => CanShoot = value;
	}

	public bool IsBattleActive { get; set; } = false;
	public PlayerAnimState CurrentAnimState { get; private set; } = PlayerAnimState.Idle;

	[Signal] public delegate void PlayerDiedEventHandler();
	[Signal] public delegate void HpChangedEventHandler(int currentHp);
	[Signal] public delegate void DodgeCooldownChangedEventHandler(float remaining, float total);
	[Signal] public delegate void ShootCooldownChangedEventHandler(float remaining, float total);
	
	private AnimatedSprite2D _animasi;
	private Vector2 _facingDirection = Vector2.Up;

	private bool _isDodging = false;
	private double _dodgeTimeLeft = 0.0;
	private double _dodgeCooldownLeft = 0.0;
	private Vector2 _dodgeDirection = Vector2.Up;

	private double _shootCooldownLeft = 0.0;
	private double _shootAnimLeft = 0.0;
	private double _hitInvulnLeft = 0.0;
	private double _hurtAnimLeft = 0.0;
	private double _footstepTimer = 0.0;
	private readonly RandomNumberGenerator _rng = new();

	public override void _Ready()
	{
		MaxHp = 100;
		CurrentHp = MaxHp;
		CanShoot = false;
		_rng.Randomize();

		AddToGroup("Player");
		MotionMode = MotionModeEnum.Floating;

		_animasi = GetNode<AnimatedSprite2D>("AnimatedSprite2D");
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
		if (CurrentHp <= 0) return;

		bool sedangDialog = GameManager.Instance != null && GameManager.Instance.IsDialogueActive;
		if (sedangDialog || !IsBattleActive)
		{
			Velocity = Vector2.Zero;
			_footstepTimer = 0.0;
			UpdateAnimation(delta);
			return;
		}

		if (_shootCooldownLeft > 0.0)
		{
			_shootCooldownLeft = Mathf.Max(0.0, _shootCooldownLeft - delta);
			EmitSignal(SignalName.ShootCooldownChanged, (float)_shootCooldownLeft, (float)ShootCooldown);
		}
		if (_shootAnimLeft > 0.0) _shootAnimLeft = Mathf.Max(0.0, _shootAnimLeft - delta);
		if (_hitInvulnLeft > 0.0) _hitInvulnLeft = Mathf.Max(0.0, _hitInvulnLeft - delta);
		if (_hurtAnimLeft > 0.0) _hurtAnimLeft = Mathf.Max(0.0, _hurtAnimLeft - delta);

		if (_dodgeCooldownLeft > 0.0)
		{
			_dodgeCooldownLeft = Mathf.Max(0.0, _dodgeCooldownLeft - delta);
			EmitSignal(SignalName.DodgeCooldownChanged, (float)_dodgeCooldownLeft, (float)DodgeCooldown);
		}

		Vector2 arah = Input.GetVector("MoveLeft", "MoveRight", "MoveUp", "MoveDown");
		if (arah.Length() > WalkEnterThreshold)
		{
			_facingDirection = arah.Normalized();
			_shootAnimLeft = 0.0;
		}

		if (!_isDodging && _dodgeCooldownLeft <= 0.0 && Input.IsActionJustPressed("Dodge"))
		{
			_shootAnimLeft = 0.0;
			StartDodge(arah.Length() > 0.1f ? arah.Normalized() : _facingDirection);
		}

		if (_isDodging)
		{
			_dodgeTimeLeft -= delta;
			Velocity = _dodgeDirection * DodgeSpeed;
			MoveAndSlide();

			if (_dodgeTimeLeft <= 0.0)
			{
				EndDodge();
			}
		}
		else
		{
			Velocity = arah * Speed;
			MoveAndSlide();

			if (arah.Length() > WalkEnterThreshold)
			{
				_footstepTimer -= delta;
				if (_footstepTimer <= 0.0)
				{
					_footstepTimer = 0.30;
					AudioManager.Instance?.PlaySfx(SfxType.Footstep, _rng.RandfRange(0.95f, 1.12f));
				}
			}
			else
			{
				_footstepTimer = 0.0;
			}
		}

		bool tekanSerang = Input.IsActionPressed("Attack") || Input.IsMouseButtonPressed(MouseButton.Left);
		if (CanAttack && _shootCooldownLeft <= 0.0 && tekanSerang)
		{
			ShootTowardCursor();
		}

		UpdateAnimation(delta);
	}

	private void StartDodge(Vector2 dir)
	{
		_isDodging = true;
		_dodgeTimeLeft = DodgeDuration;
		_dodgeCooldownLeft = DodgeCooldown;
		_dodgeDirection = dir;
		CurrentAnimState = PlayerAnimState.Dodge;

		AudioManager.Instance?.PlaySfx(SfxType.Dodge);
		EmitSignal(SignalName.DodgeCooldownChanged, (float)_dodgeCooldownLeft, (float)DodgeCooldown);

		if (_animasi != null)
		{
			_animasi.Modulate = new Color(0.70f, 0.92f, 1.0f, 0.55f);
		}
	}

	private void EndDodge()
	{
		_isDodging = false;
		if (_animasi != null && _hurtAnimLeft <= 0.0)
		{
			_animasi.Modulate = Colors.White;
		}
	}

	private void ShootTowardCursor()
	{
		if (ProjectileScene == null) return;

		Vector2 mousePos = GetGlobalMousePosition();
		Vector2 aimDir = (mousePos - GlobalPosition).Normalized();
		if (aimDir == Vector2.Zero) aimDir = _facingDirection;

		var shot = ProjectileScene.Instantiate<LightProjectile>();
		shot.GlobalPosition = GlobalPosition + aimDir * 14f;
		shot.Direction = aimDir;
		shot.Speed = ProjectileSpeed;
		shot.Damage = ProjectileDamage;
		shot.IsPlayerShot = true;

		GetParent().AddChild(shot);
		AudioManager.Instance?.PlaySfx(SfxType.Shoot, _rng.RandfRange(0.96f, 1.08f));

		_shootCooldownLeft = ShootCooldown;
			EmitSignal(SignalName.ShootCooldownChanged, (float)_shootCooldownLeft, (float)ShootCooldown);
		_shootAnimLeft = 0.16;
		_facingDirection = aimDir;
	}

	private void UpdateAnimation(double delta)
	{
		if (_animasi == null || _animasi.SpriteFrames == null) return;

		if (_isDodging)
		{
			CurrentAnimState = PlayerAnimState.Dodge;
		}
		else if (_hurtAnimLeft > 0.0)
		{
			CurrentAnimState = PlayerAnimState.Hurt;
		}
		else if (_shootAnimLeft > 0.0)
		{
			CurrentAnimState = PlayerAnimState.Shoot;
		}
		else
		{
			float inputMag = Input.GetVector("MoveLeft", "MoveRight", "MoveUp", "MoveDown").Length();
			float normSpeed = Speed > 0f ? Mathf.Max(Velocity.Length() / Speed, inputMag) : inputMag;

			if (CurrentAnimState != PlayerAnimState.Walk && normSpeed > WalkEnterThreshold)
			{
				CurrentAnimState = PlayerAnimState.Walk;
			}
			else if (CurrentAnimState == PlayerAnimState.Walk && normSpeed < WalkExitThreshold)
			{
				CurrentAnimState = PlayerAnimState.Idle;
			}
			else if (CurrentAnimState == PlayerAnimState.Shoot)
			{
				CurrentAnimState = normSpeed > WalkEnterThreshold ? PlayerAnimState.Walk : PlayerAnimState.Idle;
			}
		}

		string suffix = GetDirectionSuffix(_facingDirection);
		string statePrefix = CurrentAnimState switch
		{
			PlayerAnimState.Walk => "walk",
			PlayerAnimState.Shoot => "shoot",
			PlayerAnimState.Dodge => "dodge",
			PlayerAnimState.Hurt => "hurt",
			_ => "idle"
		};

		_animasi.SpeedScale = CurrentAnimState == PlayerAnimState.Walk ? 1.35f : 1.0f;

		string resolvedAnim = ResolveAnimationName(_animasi.SpriteFrames, statePrefix, suffix);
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
		if (Mathf.Abs(dir.X) > Mathf.Abs(dir.Y)) return dir.X > 0 ? "kanan" : "kiri";
		return dir.Y < 0 ? "atas" : "bawah";
	}

	public void TakeDamage(int damage)
	{
		if (_isDodging || _hitInvulnLeft > 0.0 || CurrentHp <= 0) return;

		CurrentHp = Mathf.Max(0, CurrentHp - damage);
		_hitInvulnLeft = 0.30;
		_hurtAnimLeft = 0.25;

		AudioManager.Instance?.PlaySfx(SfxType.Hit);
		CameraShake.Instance?.Shake(4.5f, 7.0f);
		if (_animasi != null)
		{
			_animasi.Modulate = new Color(1.0f, 0.2f, 0.2f, 1.0f);
			GetTree().CreateTimer(0.22).Timeout += () =>
			{
				if (GodotObject.IsInstanceValid(_animasi) && !_isDodging)
				{
					_animasi.Modulate = Colors.White;
				}
			};
		}

		EmitSignal(SignalName.HpChanged, CurrentHp);

		if (CurrentHp <= 0)
		{
			IsBattleActive = false;
			EmitSignal(SignalName.PlayerDied);
		}
	}
}
