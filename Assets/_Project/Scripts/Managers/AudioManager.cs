using System.Collections.Generic;
using UnityEngine;

// =============================================================
// AudioManager
// PURPOSE: Plays every sound effect and music track by name, for example
//          AudioManager.Play(Sfx.Hit) or AudioManager.PlayMusic(Music.Boss).
//          Scripts never need their own AudioSource for one-shot sounds.
//          It limits how often the same sound can play (so 10 shots in one
//          frame do not get 10x louder), varies pitch slightly, and
//          cross-fades music. If no AudioManager is in the scene, calls are
//          simply ignored, so prefabs can be tested alone.
// ATTACH TO: Managers > Audio Manager in every scene (MainMenu, EndlessRun,
//            VersusArena).
// NEEDS: two AudioSources on the same object are added automatically
//        (one for effects, one for music).
// =============================================================
public class AudioManager : MonoBehaviour
{
    [System.Serializable]
    public class SoundEntry
    {
        public Sfx id;
        public AudioClip[] clips = new AudioClip[0];
        [Range(0f, 1f)] public float volume = 0.8f;
        [Tooltip("Random pitch change, e.g. 0.08 = plus or minus 8%.")]
        [Range(0f, 0.3f)] public float pitchVariation = 0.05f;
        [Tooltip("Minimum seconds between two plays of this sound.")]
        [Min(0f)] public float minInterval = 0.04f;
    }

    [System.Serializable]
    public class MusicEntry
    {
        public Music id;
        public AudioClip clip;
        [Range(0f, 1f)] public float volume = 0.5f;
    }

    public static AudioManager Instance { get; private set; }

    [SerializeField] private List<SoundEntry> sounds = new List<SoundEntry>();
    [SerializeField] private List<MusicEntry> music = new List<MusicEntry>();
    [SerializeField, Range(0f, 1f)] private float masterVolume = 1f;
    [SerializeField] private float musicFadeTime = 1f;
    [Tooltip("Optional looping engine hum in Endless Run.")]
    [SerializeField] private AudioClip ambienceLoop;
    [SerializeField, Range(0f, 1f)] private float ambienceVolume = 0.25f;

    private readonly Dictionary<Sfx, SoundEntry> soundLookup = new Dictionary<Sfx, SoundEntry>();
    private readonly Dictionary<Sfx, float> lastPlayed = new Dictionary<Sfx, float>();
    private AudioSource[] sfxSources;
    private int nextSource;
    private AudioSource musicSource;
    private MusicEntry currentMusic;
    private MusicEntry pendingMusic;
    private float fade = 1f;
    private bool fadingOut;

    void Awake()
    {
        Instance = this;
        foreach (SoundEntry s in sounds) soundLookup[s.id] = s;

        // A few sources so overlapping sounds with different pitches work.
        sfxSources = new AudioSource[8];
        for (int i = 0; i < sfxSources.Length; i++)
        {
            sfxSources[i] = gameObject.AddComponent<AudioSource>();
            sfxSources[i].playOnAwake = false;
            sfxSources[i].spatialBlend = 0f;
        }
        musicSource = gameObject.AddComponent<AudioSource>();
        musicSource.loop = true;
        musicSource.playOnAwake = false;
        musicSource.ignoreListenerPause = true;

        if (ambienceLoop != null)
        {
            AudioSource amb = gameObject.AddComponent<AudioSource>();
            amb.clip = ambienceLoop;
            amb.loop = true;
            amb.volume = ambienceVolume * masterVolume;
            amb.Play();
        }
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public static void Play(Sfx id)
    {
        if (Instance != null && id != Sfx.None) Instance.PlayInternal(id);
    }

    public static void PlayMusic(Music id)
    {
        if (Instance != null) Instance.SwitchMusic(id);
    }

    void PlayInternal(Sfx id)
    {
        if (!soundLookup.TryGetValue(id, out SoundEntry s) || s.clips.Length == 0) return;
        float now = Time.unscaledTime;
        if (lastPlayed.TryGetValue(id, out float last) && now - last < s.minInterval) return;
        lastPlayed[id] = now;

        AudioClip clip = s.clips[Random.Range(0, s.clips.Length)];
        if (clip == null) return;
        AudioSource src = sfxSources[nextSource];
        nextSource = (nextSource + 1) % sfxSources.Length;
        src.pitch = 1f + Random.Range(-s.pitchVariation, s.pitchVariation);
        src.PlayOneShot(clip, s.volume * masterVolume);
    }

    void SwitchMusic(Music id)
    {
        MusicEntry next = null;
        foreach (MusicEntry m in music) if (m.id == id && m.clip != null) next = m;
        if (next == currentMusic && musicSource.isPlaying) return;
        pendingMusic = next;
        fadingOut = true;
    }

    void Update()
    {
        if (!fadingOut) return;
        fade -= Time.unscaledDeltaTime / Mathf.Max(0.05f, musicFadeTime);
        if (fade > 0f && musicSource.isPlaying)
        {
            musicSource.volume = (currentMusic != null ? currentMusic.volume : 0f) * fade * masterVolume;
            return;
        }

        fadingOut = false;
        fade = 1f;
        currentMusic = pendingMusic;
        musicSource.Stop();
        if (currentMusic == null) return;
        musicSource.clip = currentMusic.clip;
        musicSource.volume = currentMusic.volume * masterVolume;
        musicSource.Play();
    }
}
