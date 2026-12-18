using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SoundManager : MonoBehaviour
{
	public delegate void EndOfMusicClipDelegate(string clipName);

	public delegate void EndOfSoundClipDelegate(string iClipName, int iIntanceID);

	private static SoundManager sharedInstance;

	public static EndOfMusicClipDelegate endOfMusicClipDelegate;

	public static EndOfSoundClipDelegate endOfSoundClipDelegate;

	protected Dictionary<AudioSource, MusicChannel> allMusic;

	protected Dictionary<AudioSource, SoundChannel> allSounds;

	protected Dictionary<SoundEnum, AudioClip> preloadedSound;

	protected Dictionary<MusicEnum, AudioClip> preloadedMusic;

	protected AudioSource emptyAS;

	public static float soundVolumeAtMic = 0.4f;

	public static float musicVolumeAtMic = 0.7f;

	public static float maxVolumeDistance = 50f;

	public static SoundManager instance => sharedInstance;

	public bool globalMuteMusic { get; private set; }

	public bool globalMuteSounds { get; private set; }

	private void Awake()
	{
		sharedInstance = this;
		allMusic = new Dictionary<AudioSource, MusicChannel>();
		allSounds = new Dictionary<AudioSource, SoundChannel>();
		preloadedSound = new Dictionary<SoundEnum, AudioClip>();
		preloadedMusic = new Dictionary<MusicEnum, AudioClip>();
	}

	private void Start()
	{
		globalMuteSounds = GameModel.gameMuted;
		globalMuteMusic = GameModel.gameMuted;
		emptyAS = base.gameObject.AddComponent<AudioSource>();
	}

	public AudioSource PlaySound(SoundEnum iAudioEnum)
	{
		AudioClip iAudioClip = LoadSoundFromEnum(iAudioEnum);
		return PlaySound(iAudioClip, SoundChannel.None, null, 1f);
	}

	public AudioSource PlaySound(SoundEnum iAudioEnum, GameObject iParent)
	{
		AudioClip iAudioClip = LoadSoundFromEnum(iAudioEnum);
		return PlaySound(iAudioClip, SoundChannel.None, iParent, 1f);
	}

	public AudioSource PlaySound(SoundEnum iAudioEnum, Vector3 iPosition)
	{
		AudioClip iAudioClip = LoadSoundFromEnum(iAudioEnum);
		return PlaySound(iAudioClip, SoundChannel.None, iPosition, 1f);
	}

	public AudioSource PlaySound(SoundEnum iAudioEnum, GameObject iParent, float iVolume)
	{
		AudioClip iAudioClip = LoadSoundFromEnum(iAudioEnum);
		return PlaySound(iAudioClip, SoundChannel.None, iParent, iVolume);
	}

	public AudioSource PlaySound(SoundEnum iAudioEnum, Vector3 iPosition, float iVolume)
	{
		AudioClip iAudioClip = LoadSoundFromEnum(iAudioEnum);
		return PlaySound(iAudioClip, SoundChannel.None, iPosition, iVolume);
	}

	public AudioSource PlaySound(SoundEnum[] iAudioEnum)
	{
		int num = Random.Range(0, iAudioEnum.Length);
		AudioClip iAudioClip = LoadSoundFromEnum(iAudioEnum[num]);
		return PlaySound(iAudioClip, SoundChannel.None, null, 1f);
	}

	public AudioSource PlaySound(SoundEnum[] iAudioEnum, float iVolume)
	{
		int num = Random.Range(0, iAudioEnum.Length);
		AudioClip iAudioClip = LoadSoundFromEnum(iAudioEnum[num]);
		return PlaySound(iAudioClip, SoundChannel.None, null, iVolume);
	}

	public AudioSource PlaySound(SoundEnum[] iAudioEnum, GameObject iParent)
	{
		int num = Random.Range(0, iAudioEnum.Length);
		AudioClip iAudioClip = LoadSoundFromEnum(iAudioEnum[num]);
		return PlaySound(iAudioClip, SoundChannel.None, iParent, 1f);
	}

	public AudioSource PlaySound(SoundEnum[] iAudioEnum, Vector3 iPosition)
	{
		int num = Random.Range(0, iAudioEnum.Length);
		AudioClip iAudioClip = LoadSoundFromEnum(iAudioEnum[num]);
		return PlaySound(iAudioClip, SoundChannel.None, iPosition, 1f);
	}

	public AudioSource PlaySound(SoundEnum[] iAudioEnum, GameObject iParent, float iVolume)
	{
		int num = Random.Range(0, iAudioEnum.Length);
		AudioClip iAudioClip = LoadSoundFromEnum(iAudioEnum[num]);
		return PlaySound(iAudioClip, SoundChannel.None, iParent, iVolume);
	}

	public AudioSource PlaySound(SoundEnum[] iAudioEnum, Vector3 iPosition, float iVolume)
	{
		int num = Random.Range(0, iAudioEnum.Length);
		AudioClip iAudioClip = LoadSoundFromEnum(iAudioEnum[num]);
		return PlaySound(iAudioClip, SoundChannel.None, iPosition, iVolume);
	}

	public AudioSource PlaySound(AudioClip iAudioClip)
	{
		return PlaySound(iAudioClip, SoundChannel.None, null, 1f);
	}

	public AudioSource PlaySound(AudioClip iAudioClip, GameObject iParent)
	{
		return PlaySound(iAudioClip, SoundChannel.None, iParent, 1f);
	}

	public AudioSource PlaySound(AudioClip iAudioClip, Vector3 iPosition)
	{
		return PlaySound(iAudioClip, SoundChannel.None, iPosition, 1f);
	}

	public AudioSource PlaySound(AudioClip iAudioClip, GameObject iParent, float iVolume)
	{
		return PlaySound(iAudioClip, SoundChannel.None, iParent, iVolume);
	}

	public AudioSource PlaySound(AudioClip iAudioClip, Vector3 iPosition, float iVolume)
	{
		return PlaySound(iAudioClip, SoundChannel.None, iPosition, iVolume);
	}

	public AudioSource PlaySound(AudioClip[] iAudioClip)
	{
		return PlaySound(iAudioClip, null, 1f);
	}

	public AudioSource PlaySound(AudioClip[] iAudioClip, float iVolume)
	{
		return PlaySound(iAudioClip, null, iVolume);
	}

	public AudioSource PlaySound(AudioClip[] iAudioClip, GameObject iParent)
	{
		return PlaySound(iAudioClip, iParent, 1f);
	}

	public AudioSource PlaySound(AudioClip[] iAudioClip, Vector3 iPosition)
	{
		return PlaySound(iAudioClip, iPosition, 1f);
	}

	public AudioSource PlaySound(AudioClip[] iAudioClip, GameObject iParent, float iVolume)
	{
		if (iAudioClip.Length == 0)
		{
			return null;
		}
		int num = Random.Range(0, iAudioClip.Length);
		return PlaySound(iAudioClip[num], SoundChannel.None, iParent, iVolume);
	}

	public AudioSource PlaySound(AudioClip[] iAudioClip, Vector3 iPosition, float iVolume)
	{
		if (iAudioClip.Length == 0)
		{
			return null;
		}
		int num = Random.Range(0, iAudioClip.Length);
		return PlaySound(iAudioClip[num], SoundChannel.None, iPosition, iVolume);
	}

	public AudioSource PlaySound(AudioClip iAudioClip, SoundChannel iChannel, Vector3 iPosition, float iVolume)
	{
		GameObject gameObject = new GameObject("Audio Source");
		gameObject.transform.position = iPosition;
		AutoDestroyObject autoDestroyObject = gameObject.AddComponent<AutoDestroyObject>();
		AudioSource audioSource = PlaySound(iAudioClip, iChannel, gameObject, iVolume);
		if (audioSource != null && audioSource.clip != null)
		{
			autoDestroyObject.destroyTime = audioSource.clip.length;
		}
		else
		{
			autoDestroyObject.destroyTime = 10f;
		}
		autoDestroyObject.ResetDestroyTimer();
		return audioSource;
	}

	public AudioSource PlaySound(AudioClip iAudioClip, SoundChannel iChannel, GameObject iParent, float iVolume)
	{
		if (globalMuteSounds)
		{
			return emptyAS;
		}
		if (iAudioClip == null)
		{
			return emptyAS;
		}
		AudioSource audioSource;
		if (iParent == null)
		{
			audioSource = base.gameObject.AddComponent<AudioSource>();
			audioSource.volume = soundVolumeAtMic;
		}
		else
		{
			audioSource = iParent.AddComponent<AudioSource>();
		}
		if (iVolume != 1f)
		{
			audioSource.volume = iVolume;
		}
		audioSource.clip = iAudioClip;
		audioSource.loop = false;
		audioSource.maxDistance = maxVolumeDistance;
		audioSource.rolloffMode = AudioRolloffMode.Linear;
		if (IsSoundMuted())
		{
			audioSource.mute = true;
		}
		audioSource.Play();
		allSounds.Add(audioSource, iChannel);
		StartCoroutine(CleanUpSoundEnum(audioSource));
		return audioSource;
	}

	private AudioClip LoadSoundFromEnum(SoundEnum iAudioEnum)
	{
		AudioClip audioClip = null;
		if (preloadedSound.ContainsKey(iAudioEnum))
		{
			audioClip = preloadedSound[iAudioEnum];
		}
		else
		{
			audioClip = Resources.Load("Audio/Sounds/" + iAudioEnum) as AudioClip;
			preloadedSound.Add(iAudioEnum, audioClip);
		}
		return audioClip;
	}

	private IEnumerator CleanUpSoundEnum(AudioSource iAudioSource)
	{
		do
		{
			yield return null;
		}
		while (iAudioSource != null && (iAudioSource.isPlaying || iAudioSource.time != 0f));
		int intanceID = 0;
		string clipName = string.Empty;
		if (iAudioSource != null)
		{
			clipName = iAudioSource.clip.name;
			intanceID = iAudioSource.gameObject.GetInstanceID();
		}
		if (allSounds.ContainsKey(iAudioSource))
		{
			allSounds.Remove(iAudioSource);
		}
		if (iAudioSource != null)
		{
			Object.Destroy(iAudioSource);
		}
		if (endOfSoundClipDelegate != null)
		{
			endOfSoundClipDelegate(clipName, intanceID);
		}
	}

	public AudioSource PlayMusic(MusicEnum iAudioEnum)
	{
		AudioClip iAudioClip = LoadMusicFromEnum(iAudioEnum);
		return PlayMusic(iAudioClip, MusicChannel.None, 1f, iLoopable: true, null);
	}

	public AudioSource PlayMusic(MusicEnum iAudioEnum, float iVolume)
	{
		AudioClip iAudioClip = LoadMusicFromEnum(iAudioEnum);
		return PlayMusic(iAudioClip, MusicChannel.None, iVolume, iLoopable: true, null);
	}

	public AudioSource PlayMusic(MusicEnum iAudioEnum, GameObject iParent)
	{
		AudioClip iAudioClip = LoadMusicFromEnum(iAudioEnum);
		return PlayMusic(iAudioClip, MusicChannel.None, 1f, iLoopable: true, iParent);
	}

	public AudioSource PlayMusic(MusicEnum iAudioEnum, bool iLoopable)
	{
		AudioClip iAudioClip = LoadMusicFromEnum(iAudioEnum);
		return PlayMusic(iAudioClip, MusicChannel.None, 1f, iLoopable, null);
	}

	public AudioSource PlayMusic(MusicEnum iAudioEnum, float iVolume, GameObject iParent)
	{
		AudioClip iAudioClip = LoadMusicFromEnum(iAudioEnum);
		return PlayMusic(iAudioClip, MusicChannel.None, iVolume, iLoopable: true, iParent);
	}

	public AudioSource PlayMusic(MusicEnum iAudioEnum, float iVolume, bool iLoopable)
	{
		AudioClip iAudioClip = LoadMusicFromEnum(iAudioEnum);
		return PlayMusic(iAudioClip, MusicChannel.None, iVolume, iLoopable, null);
	}

	public AudioSource PlayMusic(MusicEnum iAudioEnum, GameObject iParent, bool iLoopable)
	{
		AudioClip iAudioClip = LoadMusicFromEnum(iAudioEnum);
		return PlayMusic(iAudioClip, MusicChannel.None, 1f, iLoopable, iParent);
	}

	public AudioSource PlayMusic(AudioClip iAudioClip, MusicChannel iChannel, float iVolume, bool iLoopable, GameObject iParent)
	{
		if (iAudioClip == null)
		{
			return null;
		}
		AudioSource audioSource = ((!(iParent == null)) ? iParent.AddComponent<AudioSource>() : base.gameObject.AddComponent<AudioSource>());
		audioSource.clip = iAudioClip;
		audioSource.volume = iVolume;
		audioSource.loop = iLoopable;
		audioSource.maxDistance = maxVolumeDistance;
		audioSource.rolloffMode = AudioRolloffMode.Linear;
		if (globalMuteMusic)
		{
			audioSource.mute = true;
		}
		audioSource.Play();
		allMusic.Add(audioSource, iChannel);
		StartCoroutine(CleanUpMusicEnum(audioSource));
		return audioSource;
	}

	private AudioClip LoadMusicFromEnum(MusicEnum iAudioEnum)
	{
		AudioClip audioClip = null;
		if (preloadedMusic.ContainsKey(iAudioEnum))
		{
			audioClip = preloadedMusic[iAudioEnum];
		}
		else
		{
			audioClip = Resources.Load("Audio/Music/" + iAudioEnum) as AudioClip;
			preloadedMusic.Add(iAudioEnum, audioClip);
		}
		return audioClip;
	}

	protected IEnumerator CleanUpMusicEnum(AudioSource iAudioSource)
	{
		do
		{
			yield return null;
		}
		while (iAudioSource.isPlaying || iAudioSource.time != 0f);
		string clipName = iAudioSource.clip.name;
		if (allMusic.ContainsKey(iAudioSource))
		{
			allMusic.Remove(iAudioSource);
		}
		if (iAudioSource != null)
		{
			Object.Destroy(iAudioSource);
		}
		if (endOfMusicClipDelegate != null)
		{
			endOfMusicClipDelegate(clipName);
		}
	}

	public void SetSoundMute(bool iMuted)
	{
		if (globalMuteSounds == iMuted)
		{
			return;
		}
		globalMuteSounds = iMuted;
		globalMuteMusic = iMuted;
		foreach (KeyValuePair<AudioSource, MusicChannel> item in allMusic)
		{
			item.Key.mute = iMuted;
		}
	}

	public bool IsMusicMuted()
	{
		return globalMuteMusic;
	}

	public bool IsSoundMuted()
	{
		return globalMuteSounds;
	}

	protected void PrintAllMusic()
	{
		foreach (KeyValuePair<AudioSource, MusicChannel> item in allMusic)
		{
			MonoBehaviour.print(string.Concat("Channel: ", item.Value, "     Name: ", item.Key.clip.name));
		}
	}

	protected void PrintAllSound()
	{
		foreach (KeyValuePair<AudioSource, SoundChannel> allSound in allSounds)
		{
			MonoBehaviour.print(string.Concat("Channel: ", allSound.Value, "     Name: ", allSound.Key.clip.name));
		}
	}
}
