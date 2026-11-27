using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

internal enum BattleSound
{
    TowerBuildStart,
    ArrowLaunch,
    MagicLaunch,
    BombLaunch,
    AllyAttack,
    AllyDeath,
    MonsterDeath,
    HeroSelected,
    HeroMoveOrdered,
    MeteorCast,
    ReinforcementsCast,
    BombImpact,
}

public sealed class GameAudio : MonoBehaviour
{
    private const string MusicPreference = "Audio.MusicEnabled";
    private const string SfxPreference = "Audio.SfxEnabled";
    private const int BattleVoiceCount = 12;
    private const int MaxVoicesPerSound = 2;

    private static GameAudio instance;

    private struct BattleVoice
    {
        public AudioSource source;
        public BattleSound sound;
    }

    private GameAudioSettings settings;
    private AudioSource musicSource;
    private AudioSource uiSource;
    private AudioSource transitionSource;
    private readonly BattleVoice[] battleVoices = new BattleVoice[BattleVoiceCount];
    private Camera battleCamera;
    private Scene configuredScene;
    private bool inBattle;
    private bool soundEnabled;

    internal static bool MusicEnabled => PlayerPrefs.GetInt(MusicPreference, 1) != 0;
    internal static bool SoundEnabled => PlayerPrefs.GetInt(SfxPreference, 1) != 0;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Initialize()
    {
        GameAudioSettings audioSettings = Resources.Load<GameAudioSettings>("GameAudioSettings");
        if (audioSettings == null) return;

        var host = new GameObject("Game Audio");
        DontDestroyOnLoad(host);
        instance = host.AddComponent<GameAudio>();
        instance.Configure(audioSettings);
    }

    private void Configure(GameAudioSettings audioSettings)
    {
        settings = audioSettings;
        musicSource = CreateSource(settings.musicVolume);
        musicSource.loop = true;
        musicSource.mute = !MusicEnabled;
        uiSource = CreateSource(settings.uiSfxVolume);
        transitionSource = CreateSource(settings.transitionVolume);
        transitionSource.clip = settings.gateImpact;
        soundEnabled = SoundEnabled;

        for (int i = 0; i < battleVoices.Length; i++)
            battleVoices[i].source = CreateSource(settings.battleSfxVolume);

        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private AudioSource CreateSource(float volume)
    {
        AudioSource source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0f;
        source.volume = volume;
        return source;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode == LoadSceneMode.Single)
            ConfigureScene(scene);
    }

    private void Start()
    {
        // Play Mode can start in an already open scene without a load notification.
        Scene scene = SceneManager.GetActiveScene();
        if (scene.IsValid() && scene.isLoaded && scene != configuredScene)
            ConfigureScene(scene);
    }

    private void ConfigureScene(Scene scene)
    {
        configuredScene = scene;
        StopSceneSoundEffects();
        inBattle = scene.name == "BattleFieldScene" || scene.name == "BattleFieldScene_Spell";
        battleCamera = inBattle ? Camera.main : null;
        bool inMenu = scene.name == "LobbyScene" || scene.name == "StageScene";
        AudioClip music = inBattle ? settings.battleMusic : inMenu ? settings.menuMusic : null;
        if (musicSource.clip != music)
        {
            musicSource.Stop();
            musicSource.clip = music;
        }
        if (music != null && !musicSource.isPlaying)
            musicSource.Play();

        if (!inBattle && !inMenu) return;

        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (Button button in root.GetComponentsInChildren<Button>(true))
            {
                if (!button.TryGetComponent<ButtonHoverSound>(out _))
                    button.gameObject.AddComponent<ButtonHoverSound>();
            }
        }
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        if (instance == this) instance = null;
    }

    internal static void SetMusicEnabled(bool enabled)
    {
        PlayerPrefs.SetInt(MusicPreference, enabled ? 1 : 0);
        PlayerPrefs.Save();
        if (instance != null) instance.musicSource.mute = !enabled;
    }

    internal static void SetSoundEnabled(bool enabled)
    {
        PlayerPrefs.SetInt(SfxPreference, enabled ? 1 : 0);
        PlayerPrefs.Save();
        if (instance == null) return;

        instance.soundEnabled = enabled;
        if (!enabled)
        {
            instance.StopSceneSoundEffects();
            instance.transitionSource.Stop();
        }
    }

    private void StopSceneSoundEffects()
    {
        uiSource.Stop();
        foreach (BattleVoice voice in battleVoices)
            voice.source.Stop();
    }

    internal static void PlayTransitionImpact()
    {
        if (instance != null && instance.soundEnabled && instance.transitionSource.clip != null)
            instance.transitionSource.Play();
    }

    internal static void PlayHover(bool battleOnly = false)
    {
        if (instance == null || (battleOnly && !instance.inBattle) ||
            !instance.soundEnabled || instance.settings.buttonHover == null)
            return;

        AudioSource source = instance.uiSource;
        if (source.isPlaying) return;

        source.clip = instance.settings.buttonHover;
        source.Play();
    }

    internal static void PlayBattle(BattleSound sound, Vector3 position)
    {
        if (instance != null && instance.inBattle && instance.soundEnabled)
            instance.PlayBattleSound(sound, position);
    }

    private void PlayBattleSound(BattleSound sound, Vector3 position)
    {
        AudioClip clip = settings.GetBattleClip(sound);
        if (clip == null) return;

        int freeVoice = -1;
        int matchingVoices = 0;
        for (int i = 0; i < battleVoices.Length; i++)
        {
            BattleVoice voice = battleVoices[i];
            if (!voice.source.isPlaying)
            {
                if (freeVoice < 0) freeVoice = i;
            }
            else if (voice.sound == sound && ++matchingVoices >= MaxVoicesPerSound)
            {
                return;
            }
        }

        if (freeVoice < 0) return;

        ref BattleVoice selected = ref battleVoices[freeVoice];
        selected.sound = sound;
        selected.source.clip = clip;
        selected.source.panStereo = battleCamera == null ? 0f :
            (Mathf.Clamp01(battleCamera.WorldToViewportPoint(position).x) * 2f - 1f) * 0.45f;
        selected.source.Play();
    }
}
