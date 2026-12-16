using System;
using Godot;

public partial class BathroomController : Node2D
{
	[ExportGroup("Posisi Objek & Event (Bisa diatur di Inspector)")]
	[Export] public Vector2 SinkPos = new Vector2(36, 120);
	[Export] public Vector2 MirrorShadowPos = new Vector2(16, 107);

	[ExportGroup("Slot Aset Orisinal Aseprite (Opsional)")]
	[Export] public Texture2D MirrorHorrorTexture;

	private InteractableObject _objSink;
	private PassiveShadow _mirrorShadow;

	public override void _Ready()
	{
		SetupInteractables();
		SetupMirrorShadow();

		CallDeferred(nameof(OnEnterRoom));
	}

	private void SetupInteractables()
	{
		_objSink = new InteractableObject
		{
			Name = "ObjSink",
			ObjectId = "bathroom_sink",
			PromptText = "[E] Wastafel",
			Position = SinkPos,
			IsEnabled = false,
			CustomInteractHandler = HandleSinkInteract
		};

		var col = new CollisionShape2D
		{
			Name = "CollisionShape2D",
			Shape = new RectangleShape2D { Size = new Vector2(44, 28) }
		};
		_objSink.AddChild(col);
		AddChild(_objSink);
	}

	private void SetupMirrorShadow()
	{
		_mirrorShadow = new PassiveShadow
		{
			Name = "MirrorShadow",
			Position = MirrorShadowPos,
			ShadowTexture = MirrorHorrorTexture,
			VanishOnApproach = false,
			FadeDuration = 0.35f,
			Visible = false
		};
		AddChild(_mirrorShadow);
	}

	private void OnEnterRoom()
	{
		var gm = GameManager.Instance;
		if (gm == null) return;

		gm.CanPause = true;

		if (gm.CurrentScene == StoryScene.Ending1_GoodEnding)
		{
			LightingController.Instance?.SetLightingMode(LightingMode.BrightEnding, 4f, true);
		}
		else if (gm.CurrentScene == StoryScene.Ending2_BadEnding)
		{
			LightingController.Instance?.SetLightingMode(LightingMode.Dim, 4f, true);
		}
		else
		{
			LightingController.Instance?.SetLightingMode(LightingMode.Normal, 4f, true);
		}

		RefreshInteractableStates();
	}

	private void RefreshInteractableStates()
	{
		_objSink.IsEnabled = false;

		var gm = GameManager.Instance;
		if (gm == null) return;

		if (gm.CurrentScene == StoryScene.Scene1_WakeUpAndBathroom && !gm.HasFlag("s1_washed_face"))
		{
			_objSink.IsEnabled = true;
		}
		else if (gm.CurrentScene == StoryScene.Scene5_BathroomMirrorShadow && !gm.HasFlag("s5_mirror_done"))
		{
			_objSink.IsEnabled = true;
		}
	}

	private bool HandleSinkInteract()
	{
		var gm = GameManager.Instance;
		if (gm == null) return false;

		if (gm.CurrentScene == StoryScene.Scene1_WakeUpAndBathroom && !gm.HasFlag("s1_washed_face"))
		{
			gm.SetFlag("s1_washed_face");
			RefreshInteractableStates();

			DialogueManager.Instance?.StartDialogue("s1_wash_face", () =>
			{
				gm.SetObjective("Kembali ke kamar tidur.");
			});
			return true;
		}

		if (gm.CurrentScene == StoryScene.Scene5_BathroomMirrorShadow && !gm.HasFlag("s5_mirror_done"))
		{
			gm.SetFlag("s5_mirror_done");
			RefreshInteractableStates();
			TriggerScene5MirrorScare();
			return true;
		}

		return false;
	}

	private void TriggerScene5MirrorScare()
	{
		var gm = GameManager.Instance;
		if (gm == null) return;

		gm.IsDialogueActive = true;
		AudioManager.Instance?.PlaySfx(SfxType.HorrorStinger, 0.90f);

		LightingController.Instance?.TriggerFlicker(0.9f, LightingMode.Dim, () =>
		{
			AudioManager.Instance?.PlaySfx(SfxType.HorrorStinger, 1.25f);
			CameraShake.Instance?.Shake(4.2f, 6.5f);
			LightingController.Instance?.FlashScreen(new Color(0.25f, 0.0f, 0.32f, 0.55f), 0.35f);

						_mirrorShadow.Appear(false);
			_mirrorShadow.Scale = new Vector2(0.95f, 0.95f);

			GetTree().CreateTimer(0.25).Timeout += () =>
			{
				_mirrorShadow.Scale = new Vector2(0.85f, 0.85f);
			};

			GetTree().CreateTimer(1.7).Timeout += () =>
			{
				LightingController.Instance?.SetLightingMode(LightingMode.Normal, 4.0f);
				_mirrorShadow.Disappear(() =>
				{
					gm.IsDialogueActive = false;

					DialogueManager.Instance?.StartDialogue("s5_mirror_shadow", () =>
					{
						AudioManager.Instance?.PlaySfx(SfxType.HorrorStinger, 0.62f);
						AudioManager.Instance?.PlaySfx(SfxType.Hit, 0.55f);
						CameraShake.Instance?.Shake(7.5f, 4.2f);
						LightingController.Instance?.FlashScreen(new Color(0.45f, 0.0f, 0.08f, 0.72f), 0.45f);

						DialogueManager.Instance?.StartDialogue("s5_loud_bang", () =>
						{
							gm.SetStoryScene(
								StoryScene.Scene6_LivingRoomChase,
								"Keluar ke ruang tengah untuk memeriksa suara keras."
							);
						});
					});
				});
			};
		});
	}
}
