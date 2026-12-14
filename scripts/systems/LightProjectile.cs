using Godot;

/// <summary>
/// Proyektil Cahaya Keberanian (milik Lana, Damage 10) dan proyektil gelap (milik Bayangan, Damage 15).
/// Memutar animasi "light" saat terbang dan "explode" saat mengenai target atau dinding arena.
/// </summary>
public partial class LightProjectile : Area2D
{
	[Export] public float Speed = 280f;
	[Export] public int Damage = 10;

	public Vector2 Direction = Vector2.Zero;
	public bool IsPlayerShot = true;

	private double _lifetime = 3.5;
	private bool _sudahMeledak = false;
	private AnimatedSprite2D _animasi;
	private CollisionShape2D _hitbox;

	public override void _Ready()
	{
		_animasi = GetNodeOrNull<AnimatedSprite2D>("AnimatedSprite2D");
		_hitbox = GetNodeOrNull<CollisionShape2D>("CollisionShape2D");

		BodyEntered += OnBodyEntered;
		ZIndex = 10;

		if (_animasi != null)
		{
			_animasi.AnimationFinished += OnAnimationFinished;
			_animasi.Visible = true;

			if (IsPlayerShot)
			{
				// Cahaya asli (emas/putih) untuk tembakan Lana
				_animasi.Modulate = Colors.White;
			}
			else
			{
				// Otomatis menggelapkan sprite cahaya menjadi ungu gelap untuk tembakan Sosok Bayangan
				_animasi.Modulate = new Color(0.45f, 0.12f, 0.75f, 1.0f);
			}

			_animasi.Play("light");
		}
	}

	public override void _PhysicsProcess(double delta)
	{
		if (GameManager.Instance != null && GameManager.Instance.IsDialogueActive)
		{
			return;
		}

		if (_sudahMeledak) return;

		Position += Direction * Speed * (float)delta;

		_lifetime -= delta;
		if (_lifetime <= 0.0)
		{
			QueueFree();
		}
	}

	private void OnBodyEntered(Node2D body)
	{
		if (_sudahMeledak) return;

		if (IsPlayerShot && body is ShadowEnemy enemy)
		{
			enemy.TakeDamage(Damage);
			PicuLedakan();
		}
		else if (!IsPlayerShot && body is BattlePlayer player)
		{
			player.TakeDamage(Damage);
			PicuLedakan();
		}
		else if (body is TileMapLayer || body is StaticBody2D)
		{
			PicuLedakan();
		}
	}

	private void PicuLedakan()
	{
		_sudahMeledak = true;

		if (_hitbox != null)
		{
			_hitbox.SetDeferred("disabled", true);
		}

		if (_animasi != null && _animasi.SpriteFrames != null && _animasi.SpriteFrames.HasAnimation("explode"))
		{
			_animasi.Play("explode");
		}
		else
		{
			QueueFree();
		}
	}

	private void OnAnimationFinished()
	{
		if (_animasi != null && _animasi.Animation == "explode")
		{
			QueueFree();
		}
	}
}
