using UnityEngine;
using UnityEngine.SceneManagement;
using Fighter.Simulation.Core;

namespace Fighter.Core
{
    public enum ArcadeMode25D
    {
        Versus3v3Cpu = 0,
        Versus3v3Local2P = 1,
        ArcadeTower = 2,
        TrainingLab = 3
    }

    public enum StageKind25D
    {
        OEA = 0,
        Washington = 1,
        Kremlin = 2,
        Buckingham = 3,
        ONU = 4
    }

    public enum TrainingDummyGuardMode
    {
        NoGuard = 0,
        GuardAll = 1,
        AutoBlockAfterFirstHit = 2
    }

    /// <summary>
    /// Persistent cross-scene game state for the 4-scene 2.5D arcade loop:
    /// 01_SplashIntro -> 02_MainMenu -> 03_CharacterSelect -> 04_BattleArena
    /// </summary>
    public sealed class GameSession25D : MonoBehaviour
    {
        public const string SceneSplash = "01_SplashIntro";
        public const string SceneMainMenu = "02_MainMenu";
        public const string SceneCharSelect = "03_CharacterSelect";
        public const string SceneBattleArena = "04_BattleArena";

        private static GameSession25D _instance;
        public static GameSession25D Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = FindAnyObjectByType<GameSession25D>();
                    if (_instance == null)
                    {
                        var go = new GameObject("GameSession25D");
                        _instance = go.AddComponent<GameSession25D>();
                        DontDestroyOnLoad(go);
                    }
                }
                return _instance;
            }
        }

        public ArcadeMode25D Mode = ArcadeMode25D.Versus3v3Cpu;
        public StageKind25D SelectedStage = StageKind25D.OEA;
        public TrainingDummyGuardMode DummyGuard = TrainingDummyGuardMode.NoGuard;
        public bool ShowHitboxVisualizer = false;
        public int ArcadeTowerStageIndex = 0;

        // 3v3 Squads (Point, Mid, Anchor) across 13 100%-unique World Leaders (ZERO duplicates!)
        public int[] Team1Ids = { 0, 6, 7 }; // The Mogul, The Eternal Queen, King Charles
        public AssistSlotType[] Team1Assists = { AssistSlotType.Alpha, AssistSlotType.Beta, AssistSlotType.Gamma };
        public byte[] Team1Palettes = { 0, 0, 0 };

        public int[] Team2Ids = { 1, 3, 5 }; // The Bear Tactician, La Doctora, The Chainsaw
        public AssistSlotType[] Team2Assists = { AssistSlotType.Alpha, AssistSlotType.Beta, AssistSlotType.Gamma };
        public byte[] Team2Palettes = { 0, 0, 0 };

        // Audio / Graphics prefs
        public float MasterVolume = 1.0f;
        public float BgmVolume = 0.80f;
        public float SfxVolume = 0.95f;
        public bool EnablePostProcessing = true;

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            _instance = this;
            DontDestroyOnLoad(gameObject);
            Application.targetFrameRate = 60;
            Time.fixedDeltaTime = 1f / 60f;
        }

        public void LoadScene(string sceneName)
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(sceneName);
        }

        public void ApplyAudioPrefs()
        {
            AudioListener.volume = Mathf.Clamp01(MasterVolume);
        }
    }
}
