using System.Collections.Generic;
using Godot;

public enum BgmTrack
{
	None,
	Ambience,
	Chase,
	Battle
}

public enum SfxType
{
	Footstep,
	Interact,
	Door,
	HorrorStinger,
	Shoot,
	Hit,
	Dodge,
	DialogueBlip,
	LightFlicker,
	LoudBang
}

public partial class AudioManager : Node
{
	public static AudioManager Instance { get; private set; }

	public float MasterVolume { get; private set; } = 0.90f;
	public float BgmVolume { get; private set; } = 0.45f;
	public float SfxVolume { get; private set; } = 1.00f;

	private AudioStreamPlayer _bgmPlayer;
	private readonly List<AudioStreamPlayer> _sfxPool = new();
	private int _nextSfxIndex = 0;

	private BgmTrack _currentBgm = BgmTrack.None;
	private readonly Dictionary<BgmTrack, AudioStream> _bgmStreams = new();
	private readonly Dictionary<SfxType, AudioStream> _sfxStreams = new();
	private bool _hasCustomBangFile = false;
	private bool _connectedToGameManager = false;

	private static readonly string[] SupportedExts = { ".ogg", ".wav", ".mp3" };

	public override void _Ready()
	{
		Instance = this;
		ProcessMode = ProcessModeEnum.Always;

		_bgmPlayer = new AudioStreamPlayer { Name = "BgmPlayer" };
		AddChild(_bgmPlayer);

		for (int i = 0; i < 8; i++)
		{
			var sfx = new AudioStreamPlayer { Name = $"SfxPlayer_{i}" };
			AddChild(sfx);
			_sfxPool.Add(sfx);
		}

		LoadAvailableAudioFiles();
		BuildFallbackProceduralAudio();
		ApplyVolumes();

		CallDeferred(nameof(ConnectGameManagerSignals));
		GD.Print($"[AUDIO] Siap | BGM dimuat: {_bgmStreams.Count}/3 | SFX dimuat: {_sfxStreams.Count}/10");
	}

	private void ConnectGameManagerSignals()
	{
		if (_connectedToGameManager || GameManager.Instance == null) return;
		GameManager.Instance.StorySceneChanged += OnStorySceneChanged;
		_connectedToGameManager = true;
	}

	private void LoadAvailableAudioFiles()
	{
		TryLoadBgm(BgmTrack.Ambience, "bgm_ambience");
		TryLoadBgm(BgmTrack.Chase, "bgm_chase");
		TryLoadBgm(BgmTrack.Battle, "bgm_battle");

		TryLoadSfx(SfxType.Footstep, "sfx_footstep");
		TryLoadSfx(SfxType.Interact, "sfx_interact");
		TryLoadSfx(SfxType.Door, "sfx_door");
		TryLoadSfx(SfxType.HorrorStinger, "sfx_horror");
		TryLoadSfx(SfxType.Shoot, "sfx_shoot");
		TryLoadSfx(SfxType.Hit, "sfx_hit");
		TryLoadSfx(SfxType.Dodge, "sfx_dodge");
		TryLoadSfx(SfxType.DialogueBlip, "sfx_blip");
		TryLoadSfx(SfxType.LightFlicker, "sfx_flicker");

		if (TryLoadSfx(SfxType.LoudBang, "sfx_bang"))
		{
			_hasCustomBangFile = true;
		}
	}

	private void BuildFallbackProceduralAudio()
	{
		if (!_bgmStreams.ContainsKey(BgmTrack.Ambience))
			_bgmStreams[BgmTrack.Ambience] = CreateDroneWav(55f, 82.41f, 2.0f, 0.14f);
		if (!_bgmStreams.ContainsKey(BgmTrack.Chase))
			_bgmStreams[BgmTrack.Chase] = CreatePulseDroneWav(73.42f, 110f, 1.5f, 0.22f, 5.5f);
		if (!_bgmStreams.ContainsKey(BgmTrack.Battle))
			_bgmStreams[BgmTrack.Battle] = CreatePulseDroneWav(65.41f, 98f, 1.5f, 0.24f, 4.0f);

		if (!_sfxStreams.ContainsKey(SfxType.Footstep))
			_sfxStreams[SfxType.Footstep] = CreateFootstepWav();
		if (!_sfxStreams.ContainsKey(SfxType.Interact))
			_sfxStreams[SfxType.Interact] = CreateChimeWav(520f, 780f, 0.11f, 0.28f);
		if (!_sfxStreams.ContainsKey(SfxType.Door))
			_sfxStreams[SfxType.Door] = CreateDoorWav();
		if (!_sfxStreams.ContainsKey(SfxType.HorrorStinger))
			_sfxStreams[SfxType.HorrorStinger] = CreateHorrorStingerWav();
		if (!_sfxStreams.ContainsKey(SfxType.Shoot))
			_sfxStreams[SfxType.Shoot] = CreateSweepWav(920f, 340f, 0.14f, 0.30f);
		if (!_sfxStreams.ContainsKey(SfxType.Hit))
			_sfxStreams[SfxType.Hit] = CreateHitWav();
		if (!_sfxStreams.ContainsKey(SfxType.Dodge))
			_sfxStreams[SfxType.Dodge] = CreateWhooshWav();
		if (!_sfxStreams.ContainsKey(SfxType.DialogueBlip))
			_sfxStreams[SfxType.DialogueBlip] = CreateChimeWav(420f, 460f, 0.035f, 0.12f);
		if (!_sfxStreams.ContainsKey(SfxType.LightFlicker))
			_sfxStreams[SfxType.LightFlicker] = CreateLightFlickerWav();
		if (!_sfxStreams.ContainsKey(SfxType.LoudBang))
			_sfxStreams[SfxType.LoudBang] = CreateLoudBangWav();
	}

	private void TryLoadBgm(BgmTrack track, string baseName)
	{
		AudioStream stream = FindAudioStream(baseName);
		if (stream == null) return;

		if (stream is AudioStreamMP3 mp3) mp3.Loop = true;
		else if (stream is AudioStreamOggVorbis ogg) ogg.Loop = true;
		else if (stream is AudioStreamWav wav) wav.LoopMode = AudioStreamWav.LoopModeEnum.Forward;

		_bgmStreams[track] = stream;
	}

	private bool TryLoadSfx(SfxType sfx, string baseName)
	{
		AudioStream stream = FindAudioStream(baseName);
		if (stream == null) return false;
		_sfxStreams[sfx] = stream;
		return true;
	}

	private static AudioStream FindAudioStream(string baseName)
	{
		foreach (string ext in SupportedExts)
		{
			string path = $"res://assets/audio/{baseName}{ext}";
			if (ResourceLoader.Exists(path))
			{
				AudioStream loaded = ResourceLoader.Load<AudioStream>(path);
				if (loaded != null)
				{
					GD.Print($"[AUDIO] Loaded: {path}");
					return loaded;
				}
			}
		}
		return null;
	}

	private void OnStorySceneChanged(int newSceneInt, int newPhaseInt)
	{
		var scene = (StoryScene)newSceneInt;
		switch (scene)
		{
			case StoryScene.Scene6_LivingRoomChase:
				PlayBgm(BgmTrack.Chase);
				break;
			case StoryScene.Scene10_BossFight:
				PlayBgm(BgmTrack.Battle);
				break;
			default:
				PlayBgm(BgmTrack.Ambience);
				break;
		}
	}

	public void PlayBgm(BgmTrack track)
	{
		if (!_connectedToGameManager) ConnectGameManagerSignals();

		if (_currentBgm == track && _bgmPlayer.Playing) return;
		_currentBgm = track;

		if (track == BgmTrack.None || !_bgmStreams.TryGetValue(track, out AudioStream stream))
		{
			_bgmPlayer.Stop();
			return;
		}

		_bgmPlayer.Stream = stream;
		_bgmPlayer.Play();
		ApplyVolumes();
	}

	public void PlaySfx(SfxType sfx, float pitchScale = 1.0f, float volumeBoostDb = 0.0f)
	{
		if (!_sfxStreams.TryGetValue(sfx, out AudioStream stream) || _sfxPool.Count == 0) return;

		AudioStreamPlayer player = _sfxPool[_nextSfxIndex];
		_nextSfxIndex = (_nextSfxIndex + 1) % _sfxPool.Count;

		player.Stream = stream;
		player.PitchScale = pitchScale;
		player.VolumeDb = GetEffectiveSfxDb() + volumeBoostDb;
		player.Play();
	}

	public void PlayLoudBang()
	{
		PlaySfx(SfxType.LoudBang, 1.0f, 7.5f);
		if (!_hasCustomBangFile)
		{
			PlaySfx(SfxType.Door, 0.55f, 6.0f);
		}
	}

	public void PlayThudSequence(int count = 3, float interval = 0.32f)
	{
		PlaySfx(SfxType.Hit, 0.68f, 3.0f);
		for (int i = 1; i < count; i++)
		{
			float pitch = 0.65f + (i * 0.03f);
			GetTree().CreateTimer(interval * i).Timeout += () =>
			{
				if (GodotObject.IsInstanceValid(this))
				{
					PlaySfx(SfxType.Hit, pitch, 3.0f);
				}
			};
		}
	}

	public void SetMasterVolume(float value)
	{
		MasterVolume = Mathf.Clamp(value, 0f, 1f);
		ApplyVolumes();
	}

	public void SetBgmVolume(float value)
	{
		BgmVolume = Mathf.Clamp(value, 0f, 1f);
		ApplyVolumes();
	}

	public void SetSfxVolume(float value)
	{
		SfxVolume = Mathf.Clamp(value, 0f, 1f);
		ApplyVolumes();
	}

	private float GetEffectiveSfxDb()
	{
		float linear = MasterVolume * SfxVolume;
		if (linear <= 0.001f) return -80f;
		return Mathf.LinearToDb(linear) + 4.0f;
	}

	private void ApplyVolumes()
	{
		if (_bgmPlayer != null)
		{
			_bgmPlayer.VolumeDb = LinearToDbSafe(MasterVolume * BgmVolume);
		}

		float sfxDb = GetEffectiveSfxDb();
		foreach (var sfx in _sfxPool)
		{
			sfx.VolumeDb = sfxDb;
		}
	}

	private static float LinearToDbSafe(float linear)
	{
		if (linear <= 0.001f) return -80f;
		return Mathf.LinearToDb(linear);
	}

	private static AudioStreamWav BuildWav(float[] samples, int mixRate, bool loop)
	{
		byte[] bytes = new byte[samples.Length * 2];
		for (int i = 0; i < samples.Length; i++)
		{
			short pcm = (short)(Mathf.Clamp(samples[i], -1f, 1f) * 32767f);
			bytes[i * 2] = (byte)(pcm & 0xFF);
			bytes[i * 2 + 1] = (byte)((pcm >> 8) & 0xFF);
		}

		return new AudioStreamWav
		{
			Format = AudioStreamWav.FormatEnum.Format16Bits,
			MixRate = mixRate,
			Stereo = false,
			LoopMode = loop ? AudioStreamWav.LoopModeEnum.Forward : AudioStreamWav.LoopModeEnum.Disabled,
			LoopBegin = 0,
			LoopEnd = samples.Length,
			Data = bytes
		};
	}

	private static AudioStreamWav CreateDroneWav(float f1, float f2, float duration, float amp)
	{
		int rate = 22050;
		int count = (int)(rate * duration);
		float[] data = new float[count];
		for (int i = 0; i < count; i++)
		{
			float t = (float)i / rate;
			float lfo = 0.75f + 0.25f * Mathf.Sin(Mathf.Tau * 0.5f * t);
			float s = Mathf.Sin(Mathf.Tau * f1 * t) * 0.65f + Mathf.Sin(Mathf.Tau * f2 * t) * 0.35f;
			data[i] = s * amp * lfo;
		}
		return BuildWav(data, rate, true);
	}

	private static AudioStreamWav CreatePulseDroneWav(float f1, float f2, float duration, float amp, float pulseHz)
	{
		int rate = 22050;
		int count = (int)(rate * duration);
		float[] data = new float[count];
		for (int i = 0; i < count; i++)
		{
			float t = (float)i / rate;
			float pulse = 0.45f + 0.55f * Mathf.Abs(Mathf.Sin(Mathf.Pi * pulseHz * t));
			float s = Mathf.Sin(Mathf.Tau * f1 * t) * 0.6f + Mathf.Sin(Mathf.Tau * f2 * t) * 0.4f;
			data[i] = s * amp * pulse;
		}
		return BuildWav(data, rate, true);
	}

	private static AudioStreamWav CreateFootstepWav()
	{
		int rate = 22050;
		int count = (int)(rate * 0.085f);
		float[] data = new float[count];
		var rng = new RandomNumberGenerator();
		rng.Seed = 101;
		for (int i = 0; i < count; i++)
		{
			float t = (float)i / rate;
			float env = Mathf.Exp(-t * 48f);
			float thud = Mathf.Sin(Mathf.Tau * 105f * t) * 0.65f;
			float grit = rng.RandfRange(-1f, 1f) * 0.25f;
			data[i] = (thud + grit) * env * 0.32f;
		}
		return BuildWav(data, rate, false);
	}

	private static AudioStreamWav CreateChimeWav(float fStart, float fEnd, float duration, float amp)
	{
		int rate = 22050;
		int count = (int)(rate * duration);
		float[] data = new float[count];
		for (int i = 0; i < count; i++)
		{
			float p = (float)i / count;
			float t = (float)i / rate;
			float freq = Mathf.Lerp(fStart, fEnd, p);
			float env = Mathf.Sin(Mathf.Pi * Mathf.Min(1f, p * 4f)) * (1f - p);
			data[i] = Mathf.Sin(Mathf.Tau * freq * t) * env * amp;
		}
		return BuildWav(data, rate, false);
	}

	private static AudioStreamWav CreateDoorWav()
	{
		int rate = 22050;
		int count = (int)(rate * 0.22f);
		float[] data = new float[count];
		var rng = new RandomNumberGenerator();
		rng.Seed = 202;
		for (int i = 0; i < count; i++)
		{
			float t = (float)i / rate;
			float env = Mathf.Exp(-t * 16f);
			float creak = Mathf.Sin(Mathf.Tau * (180f + 90f * Mathf.Sin(t * 28f)) * t) * 0.5f;
			float latch = rng.RandfRange(-1f, 1f) * Mathf.Exp(-t * 45f) * 0.5f;
			data[i] = (creak + latch) * env * 0.36f;
		}
		return BuildWav(data, rate, false);
	}

	private static AudioStreamWav CreateHorrorStingerWav()
	{
		int rate = 22050;
		int count = (int)(rate * 0.75f);
		float[] data = new float[count];
		var rng = new RandomNumberGenerator();
		rng.Seed = 666;
		for (int i = 0; i < count; i++)
		{
			float t = (float)i / rate;
			float env = Mathf.Min(1f, t * 40f) * Mathf.Exp(-t * 3.8f);
			float sub = Mathf.Sin(Mathf.Tau * 52f * t) * 0.55f;
			float dissonant1 = Mathf.Sin(Mathf.Tau * 233f * t) * 0.25f;
			float dissonant2 = Mathf.Sin(Mathf.Tau * 247f * t) * 0.25f;
			float screech = Mathf.Sin(Mathf.Tau * (620f - 280f * t) * t) * 0.22f;
			float noise = rng.RandfRange(-1f, 1f) * 0.18f * Mathf.Exp(-t * 8f);
			data[i] = (sub + dissonant1 + dissonant2 + screech + noise) * env * 0.65f;
		}
		return BuildWav(data, rate, false);
	}

	private static AudioStreamWav CreateSweepWav(float fStart, float fEnd, float duration, float amp)
	{
		int rate = 22050;
		int count = (int)(rate * duration);
		float[] data = new float[count];
		for (int i = 0; i < count; i++)
		{
			float p = (float)i / count;
			float t = (float)i / rate;
			float freq = Mathf.Lerp(fStart, fEnd, p);
			float env = 1f - p;
			data[i] = Mathf.Sin(Mathf.Tau * freq * t) * env * amp;
		}
		return BuildWav(data, rate, false);
	}

	private static AudioStreamWav CreateHitWav()
	{
		int rate = 22050;
		int count = (int)(rate * 0.18f);
		float[] data = new float[count];
		var rng = new RandomNumberGenerator();
		rng.Seed = 303;
		for (int i = 0; i < count; i++)
		{
			float t = (float)i / rate;
			float env = Mathf.Exp(-t * 24f);
			float impact = Mathf.Sin(Mathf.Tau * (140f - 85f * t * 4f) * t) * 0.65f;
			float crunch = rng.RandfRange(-1f, 1f) * 0.45f;
			data[i] = (impact + crunch) * env * 0.48f;
		}
		return BuildWav(data, rate, false);
	}

	private static AudioStreamWav CreateWhooshWav()
	{
		int rate = 22050;
		int count = (int)(rate * 0.20f);
		float[] data = new float[count];
		var rng = new RandomNumberGenerator();
		rng.Seed = 404;
		for (int i = 0; i < count; i++)
		{
			float p = (float)i / count;
			float env = Mathf.Sin(Mathf.Pi * p);
			data[i] = rng.RandfRange(-1f, 1f) * env * 0.30f;
		}
		return BuildWav(data, rate, false);
	}

	private static AudioStreamWav CreateLightFlickerWav()
	{
		int rate = 22050;
		int count = (int)(rate * 0.45f);
		float[] data = new float[count];
		var rng = new RandomNumberGenerator();
		rng.Seed = 505;
		for (int i = 0; i < count; i++)
		{
			float t = (float)i / rate;
			float p = (float)i / count;
			float pulse = Mathf.Sin(Mathf.Tau * 19f * t) > 0.15f ? 1.0f : 0.15f;
			float buzz = Mathf.Sin(Mathf.Tau * 120f * t) * 0.45f + Mathf.Sin(Mathf.Tau * 240f * t) * 0.25f;
			float crackle = rng.RandfRange(-1f, 1f) * 0.35f;
			float env = (1f - p) * pulse;
			data[i] = (buzz + crackle) * env * 0.36f;
		}
		return BuildWav(data, rate, false);
	}

	private static AudioStreamWav CreateLoudBangWav()
	{
		int rate = 22050;
		int count = (int)(rate * 1.1f);
		float[] data = new float[count];
		var rng = new RandomNumberGenerator();
		rng.Seed = 777;
		for (int i = 0; i < count; i++)
		{
			float t = (float)i / rate;
			float attack = Mathf.Min(1f, t * 180f);
			float punchEnv = attack * Mathf.Exp(-t * 9.5f);
			float rumbleEnv = attack * Mathf.Exp(-t * 3.2f);
			float subBoom = Mathf.Sin(Mathf.Tau * (95f * Mathf.Exp(-t * 8f) + 34f) * t) * 0.85f * punchEnv;
			float slamCrack = rng.RandfRange(-1f, 1f) * 0.80f * Mathf.Exp(-t * 22f);
			float echoRumble = (Mathf.Sin(Mathf.Tau * 48f * t) * 0.4f + rng.RandfRange(-1f, 1f) * 0.25f) * rumbleEnv;
			data[i] = Mathf.Clamp((subBoom + slamCrack + echoRumble) * 0.98f, -1f, 1f);
		}
		return BuildWav(data, rate, false);
	}
}
