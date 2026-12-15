using Godot;

public partial class MainMenu : Control
{
	private Button _btnPlay;
	private Button _btnQuit;

	public override void _Ready()
	{
		GetTree().Paused = false;
		DialogueManager.Instance?.StopDialogue();

		if (GameManager.Instance != null)
		{
			GameManager.Instance.CanPause = false;
			GameManager.Instance.IsDialogueActive = false;
		}

		AudioManager.Instance?.PlayBgm(BgmTrack.Ambience);

		_btnPlay = GetNode<Button>("BtnPlay");
		_btnQuit = GetNode<Button>("BtnQuit");

		_btnPlay.Pressed += OnPlayPressed;
		_btnQuit.Pressed += OnQuitPressed;
	}

	private void OnPlayPressed()
	{
		AudioManager.Instance?.PlaySfx(SfxType.Interact);
		if (GameManager.Instance != null)
		{
			GameManager.Instance.StartNewGame();
		}
		else
		{
			GetTree().ChangeSceneToFile("res://scenes/Bedroom.tscn");
		}
	}

	private void OnQuitPressed()
	{
		AudioManager.Instance?.PlaySfx(SfxType.Interact, 0.8f);
		GetTree().Quit();
	}
}
