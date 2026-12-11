using System;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Audio;

public enum GameInitializationState { None, Initializing, Ready, Failed }

public sealed class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }
    [SerializeField] private PlatformMode m_platformMode = PlatformMode.LocalDevelopment;
    [SerializeField] private uint[] m_testDlcIDs = Array.Empty<uint>();
    [SerializeField] private AudioMixer m_audioMixer;
    [SerializeField] private string m_bgmParameter = "BGMVolume";
    [SerializeField] private string m_sfxParameter = "SFXVolume";
    [SerializeField] private string m_voiceParameter = "VoiceVolume";
    [SerializeField] private DataBaseManager m_dataBaseManager;
    [SerializeField] private ResourceManager m_resourceManager;

    public PlatformService PlatformService { get; private set; }
    public SaveManager SaveManager { get; private set; }
    [SerializeField]
    public ResourceManager ResourceManager
    {
        get { return m_resourceManager; }
    }
    [SerializeField]
    public DataBaseManager DataBaseManager
    {
        get { return m_dataBaseManager; }
    }
    public PlayData PlayData { get; private set; }
    public RogueLikeRunData RogueLikeRunData { get; private set; }
    /*
    public StoryRoguelikeRunData StoryRoguelikeRunData { get; private set; }
    public StoryProgressData StoryProgressData { get; private set; }
    */
    public GameInitializationState State { get; private set; }
    public bool IsReady => State == GameInitializationState.Ready;
    public float Progress { get; private set; }
    public string Stage { get; private set; } = "";
    public string InitializationError { get; private set; }
    public event Action<float, string> OnInitializationProgress;
    public event Action OnInitialized;
    public event Action<string> OnInitializationFailed;
    private bool m_destroyed;

    [SerializeField]
    private BootUI m_bootUI;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject); // Place this GameObject at scene root.
    }

    private async void Start()
    {
        if (Instance != this) return;
        await InitializeAsync();
    }

    [SerializeField, Min(0)]
    private int m_initDelay = 300;

    private async Task InitializeAsync()
    {
        if (State != GameInitializationState.None) return;
        State = GameInitializationState.Initializing;
        long loginTime = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        try
        {
            Report(0f, "Platform initialization");
            await Task.Delay(m_initDelay);
            PlatformService = CreatePlatform();
            PlatformService.Init();
            string root = Path.Combine(Application.persistentDataPath, "Saves",
                m_platformMode == PlatformMode.Steam ? "Steam" : "Local", PlatformService.UserID);
            SaveManager = new SaveManager(root, Application.version);
            RegisterMigrations();

            Report(0.15f, "Loading settings");
            await Task.Delay(m_initDelay);
            var play = await Task.Run(() => SaveManager.Load<PlayData>());
            if (m_destroyed) return;
            PlayData = play ?? new PlayData();
            ApplySettings();
            if (m_destroyed) return;

            Report(0.35f, "Loading and migrating progress");
            await Task.Delay(m_initDelay);
            var normal = await Task.Run(() => SaveManager.Load<RogueLikeRunData>());
            if (m_destroyed) return;
            RogueLikeRunData = normal;

            /*var progress = await Task.Run(() => SaveManager.Load<StoryProgressData>());
            if (m_destroyed) return;
            var story = await Task.Run(() => SaveManager.Load<StoryRoguelikeRunData>());
            if (m_destroyed) return;
            StoryProgressData = progress ?? new StoryProgressData();
            StoryRoguelikeRunData = story;*/

            Report(0.65f, "Initializing resources");
            await Task.Delay(m_initDelay);
            if (m_destroyed) return;
            InitResourceManager();
            Report(0.80f, "Initializing static data");
            await Task.Delay(m_initDelay);
            if (m_destroyed) return;
            InitDataBaseManager();
            // Add cross-table ID and run-data validation here, when those schemas are finalized.

            Report(0.95f, "Finalizing initialization");
            await Task.Delay(m_initDelay);
            PlayData.LastLoginTime = loginTime;
            //if (progress == null) SaveManager.Save(StoryProgressData);
            SaveManager.Save(PlayData);
            State = GameInitializationState.Ready;
        }
        catch (Exception e)
        {
            if (m_destroyed) return;
            State = GameInitializationState.Failed;
            InitializationError = e.Message;
            Debug.LogException(e);
            OnInitializationFailed?.Invoke(InitializationError);
            return;
        }
        Report(1f, "Ready");
        OnInitialized?.Invoke();
    }

    private PlatformService CreatePlatform()
    {
        if (m_platformMode == PlatformMode.LocalDevelopment)
        {
            if (!Application.isEditor && !Debug.isDebugBuild)
                throw new InvalidOperationException("LocalDevelopment is restricted to development builds.");
            return new LocalPlatformService(m_testDlcIDs);
        }
#if AETHERFALL_STEAM
        return new SteamPlatformService();
#else
        throw new InvalidOperationException("Steam mode requires Steamworks.NET and AETHERFALL_STEAM.");
#endif
    }

    // INTEGRATION: the latest implementations were not available. Adjust only these two
    // methods if the existing constructors or Init signatures require asset references.
    private void InitResourceManager()
    {
        ResourceManager.Initialize();
    }
    private void InitDataBaseManager()
    {
        DataBaseManager.Initialize();
    }

    private void RegisterMigrations()
    {
        // V1 has no earlier schema. Later register each file's n -> n+1 transformation here.
    }

    private void ApplySettings()
    {
        ApplyScreenSettings();
        ApplyVolumes();
        // Localization is not implemented: UI can read PlayData.Language.
    }

    public void ApplyScreenSettings()
    {
        FullScreenMode mode = PlayData.IsFullScreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
        if (PlayData.ScreenWidth > 0 && PlayData.ScreenHeight > 0)
        {
            int width = Mathf.Min(PlayData.ScreenWidth, Mathf.Max(1, Display.main.systemWidth));
            int height = Mathf.Min(PlayData.ScreenHeight, Mathf.Max(1, Display.main.systemHeight));
            Screen.SetResolution(width, height, mode);
        }
        else
        {
            Screen.fullScreenMode = mode;
        }
    }

    private void ApplyVolumes()
    {
        SetVolume(m_bgmParameter, PlayData.BGMVolume);
        SetVolume(m_sfxParameter, PlayData.SFXVolume);
        SetVolume(m_voiceParameter, PlayData.VoiceVolume);
    }
    private void SetVolume(string parameter, float linear)
    {
        if (m_audioMixer == null) return;
        float db = linear <= 0f ? -80f : Mathf.Max(-80f, 20f * Mathf.Log10(linear));
        if (!m_audioMixer.SetFloat(parameter, db)) Debug.LogWarning("AudioMixer parameter not found: " + parameter);
    }

    public void SaveSettings()
    {
        RequireReady();
        SaveManager.Save(PlayData);
        ApplyVolumes();
    }

    // Call only at a new-run start or after an entire node (including rewards) completes.
    // Never call on node entry, mid-node, on scene exit or on application quit.
    public void CommitNormalRun(RogueLikeRunData data)
    {
        RequireReady();
        SaveManager.Save(data);
        RogueLikeRunData = data;
    }

    /*public void CommitStoryRun(StoryRoguelikeRunData data)
    {
        RequireReady();
        SaveManager.Save(data);
        StoryRoguelikeRunData = data;
    }*/

    // Call before resuming after abandoning an unfinished node, including returning from lobby.
    public void ReloadNormalCheckpoint()
    {
        RequireReady();
        RogueLikeRunData = SaveManager.Load<RogueLikeRunData>();
    }
    
    /*
    public void ReloadStoryCheckpoint()
    {
        RequireReady();
        StoryRoguelikeRunData = SaveManager.Load<StoryRoguelikeRunData>();
    }
    public void SaveStoryProgress()
    {
        RequireReady();
        SaveManager.Save(StoryProgressData);
    }*/

    public void EndNormalRun()
    {
        RequireReady();
        SaveManager.DeleteRun<RogueLikeRunData>();
        RogueLikeRunData = null;
    }

    /*public void EndStoryRun()
    {
        RequireReady();
        SaveManager.DeleteRun<StoryRoguelikeRunData>();
        StoryRoguelikeRunData = null;
    }*/
    // Story completion changes two files: the caller must explicitly save progress, then end run.
    // A crash-safe multi-file completion/recovery protocol is deferred until story flow is defined.

    private void RequireReady()
    {
        if (!IsReady) throw new InvalidOperationException("GameManager is not ready.");
    }
    private void Report(float progress, string stage)
    {
        Progress = progress;
        Stage = stage;
        OnInitializationProgress?.Invoke(progress, stage);

        if (m_bootUI != null)
        {
            m_bootUI.SetProgress(progress);
        }
    }

    private void Update()
    {
        if (Instance == this) PlatformService?.Tick();
    }
    private void OnDestroy()
    {
        m_destroyed = true;
        if (Instance != this) return;
        // Intentionally no automatic save on exit.
        PlatformService?.Dispose();
        Instance = null;
    }
}
