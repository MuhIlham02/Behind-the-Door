using System;
using Godot;

public partial class KitchenController : Node2D
{
	[ExportGroup("Posisi Objek & Event (Bisa diatur di Inspector)")]
	[Export] public Vector2 WaterPos = new Vector2(364, 110);
	[Export] public Vector2 FridgePos = new Vector2(280, 108);
	[Export] public Vector2 DiningTablePos = new Vector2(328, 132);
	[Export] public Vector2 KitchenShadowPos = new Vector2(388, 148);

	[ExportGroup("Slot Aset Orisinal Aseprite (Opsional)")]
	[Export] public Texture2D ShadowTexture;

	private InteractableObject _objWater;
	private InteractableObject _objFridge;
	private InteractableObject _objDiningTable;
	private PassiveShadow _kitchenShadow;

	public override void _Ready()
	{
		SetupInteractables();
		SetupKitchenShadow();

		CallDeferred(nameof(OnEnterRoom));
	}

	private void SetupInteractables()
	{
		_objWater = CreateInteractable("ObjWater", "kitchen_water", "[E] Minum", WaterPos, new Vector2(36, 26), HandleWaterInteract);
		_objFridge = CreateInteractable("ObjFridge", "kitchen_fridge", "[E] Kulkas", FridgePos, new Vector2(30, 26), HandleFridgeInteract);
		_objDiningTable = CreateInteractable("ObjDiningTable", "kitchen_table", "[E] Makan", DiningTablePos, new Vector2(64, 34), HandleDiningTableInteract);
	}

	private InteractableObject CreateInteractable(
		string nodeName,
		string objectId,
		string promptText,
		Vector2 pos,
		Vector2 boxSize,
		Func<bool> handler)
	{
		var obj = new InteractableObject
		{
			Name = nodeName,
			ObjectId = objectId,
			PromptText = promptText,
			Position = pos,
			IsEnabled = false,
			CustomInteractHandler = handler
		};

		var col = new CollisionShape2D
		{
			Name = "CollisionShape2D",
			Shape = new RectangleShape2D { Size = boxSize }
		};
		obj.AddChild(col);
		AddChild(obj);
		return obj;
	}

	private void SetupKitchenShadow()
	{
		_kitchenShadow = new PassiveShadow
		{
			Name = "KitchenShadow",
			Position = KitchenShadowPos,
			ShadowTexture = ShadowTexture,
			VanishOnApproach = false,
			FadeDuration = 0.40f,
			Visible = false
		};
		AddChild(_kitchenShadow);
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
		_objWater.IsEnabled = false;
		_objFridge.IsEnabled = false;
		_objDiningTable.IsEnabled = false;

		var gm = GameManager.Instance;
		if (gm == null) return;

		if (gm.CurrentScene == StoryScene.Scene3_KitchenOrderFood)
		{
			if (!gm.HasFlag("s3_drank_water"))
			{
				_objWater.IsEnabled = true;
			}
			else if (!gm.HasFlag("s3_ordered_food"))
			{
				_objFridge.IsEnabled = true;
			}
		}
		else if (gm.CurrentScene == StoryScene.Scene4_KitchenEatAndShadow)
		{
			if (!gm.HasFlag("s4_ate_food"))
			{
				_objDiningTable.IsEnabled = true;
			}
		}
	}

	private bool HandleWaterInteract()
	{
		var gm = GameManager.Instance;
		if (gm == null || gm.CurrentScene != StoryScene.Scene3_KitchenOrderFood || gm.HasFlag("s3_drank_water"))
		{
			return false;
		}

		gm.SetFlag("s3_drank_water");
		RefreshInteractableStates();

		DialogueManager.Instance?.StartDialogue("s3_drink_water", () =>
		{
			gm.SetObjective("Periksa kulkas untuk mencari makanan.");
			RefreshInteractableStates();
		});
		return true;
	}

	private bool HandleFridgeInteract()
	{
		var gm = GameManager.Instance;
		if (gm == null || gm.CurrentScene != StoryScene.Scene3_KitchenOrderFood || gm.HasFlag("s3_ordered_food"))
		{
			return false;
		}

		gm.SetFlag("s3_ordered_food");
		RefreshInteractableStates();

		DialogueManager.Instance?.StartDialogue("s3_fridge_empty", () =>
		{
			gm.SetObjective("Tunggu pesanan makanan tiba...");
			gm.IsDialogueActive = true;

			GetTree().CreateTimer(1.4).Timeout += () =>
			{
				gm.IsDialogueActive = false;
				gm.SetFlag("s3_food_arrived");

				AudioManager.Instance?.PlaySfx(SfxType.Hit, 0.65f);
				AudioManager.Instance?.PlaySfx(SfxType.HorrorStinger, 1.15f);
				CameraShake.Instance?.Shake(4.8f, 6.5f);
				LightingController.Instance?.FlashScreen(new Color(0.10f, 0.0f, 0.16f, 0.45f), 0.3f);

				_kitchenShadow.GlobalPosition = KitchenShadowPos;
				_kitchenShadow.Appear(false);
				GetTree().CreateTimer(0.28).Timeout += () =>
				{
					_kitchenShadow.Visible = false;
				};

				DialogueManager.Instance?.StartDialogue("s3_door_knock", () =>
				{
					gm.SetObjective("Ambil makanan di pintu utama (ruang tengah).");
				});
			};
		});
		return true;
	}

	private bool HandleDiningTableInteract()
	{
		var gm = GameManager.Instance;
		if (gm == null || gm.CurrentScene != StoryScene.Scene4_KitchenEatAndShadow || gm.HasFlag("s4_ate_food"))
		{
			return false;
		}

		gm.SetFlag("s4_ate_food");
		RefreshInteractableStates();

		DialogueManager.Instance?.StartDialogue("s4_eat_and_notif", TriggerScene4KitchenShadow);
		return true;
	}

	private void TriggerScene4KitchenShadow()
	{
		var gm = GameManager.Instance;
		if (gm == null) return;

		gm.IsDialogueActive = true;
		AudioManager.Instance?.PlaySfx(SfxType.HorrorStinger, 0.88f);

		LightingController.Instance?.TriggerFlicker(1.0f, LightingMode.Dim, () =>
		{
			CameraShake.Instance?.Shake(2.8f, 7.0f);
			_kitchenShadow.GlobalPosition = KitchenShadowPos;
			_kitchenShadow.Appear(true);

			GetTree().CreateTimer(1.3).Timeout += () =>
			{
				AudioManager.Instance?.PlaySfx(SfxType.HorrorStinger, 1.25f);
				CameraShake.Instance?.Shake(5.5f, 5.5f);
				LightingController.Instance?.FlashScreen(new Color(0.35f, 0.0f, 0.45f, 0.55f), 0.35f);
				_kitchenShadow.GlobalPosition = KitchenShadowPos + new Vector2(-28, -6);

				GetTree().CreateTimer(0.45).Timeout += () =>
				{
					_kitchenShadow.Disappear(() =>
					{
						LightingController.Instance?.SetLightingMode(LightingMode.Normal, 3.5f);
						gm.IsDialogueActive = false;

						DialogueManager.Instance?.StartDialogue("s4_kitchen_shadow", () =>
						{
							gm.SetStoryScene(StoryScene.Scene5_BathroomMirrorShadow);
						});
					});
				};
			};
		});
	}
}
