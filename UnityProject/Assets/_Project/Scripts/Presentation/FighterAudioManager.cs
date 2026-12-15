using UnityEngine;
using Fighter.Simulation.Core;

namespace Fighter.Presentation
{
    public enum MusicTrackKind
    {
        None,
        Intro,
        Title,
        MainMenu,
        CharSelect,
        StageOEA,
        StageWashington,
        StageKremlin,
        StageBuckingham,
        StageONU,
        StageGlobalSummit, // Legacy fallback alias
        Victory
    }

    /// <summary>
    /// Persistent Flow Music (DeepMind Lyria) Non-MIDI Audio Manager across all 4 scenes & 5 parallax stages.
    /// Automatically preserves itself across scene transitions (DontDestroyOnLoad) and smoothly routes
    /// dedicated stereo music tracks for Intro, Main Menu, Character Select, every Stage (OEA, Washington,
    /// Kremlin, Buckingham, ONU), Victory, and high-impact fighting SFX.
    /// </summary>
    public class FighterAudioManager : MonoBehaviour
    {
        public static FighterAudioManager Instance { get; private set; }

        [Header("Flow Music / Lyria BGM Clips (Stereo WAV/MP3 — Zero MIDI)")]
        public AudioClip BgmIntro;
        public AudioClip BgmTitle;
        public AudioClip BgmMainMenu;
        public AudioClip BgmCharSelect;
        public AudioClip BgmStageOEA;
        public AudioClip BgmStageWashington;
        public AudioClip BgmStageKremlin;
        public AudioClip BgmStageBuckingham;
        public AudioClip BgmStageONU;
        public AudioClip BgmStageGlobalSummit;
        public AudioClip BgmVictory;

        [Header("Combat & UI SFX (Non-MIDI)")]
        public AudioClip SfxHitLight;
        public AudioClip SfxHitHeavy;
        public AudioClip SfxBlock;
        public AudioClip SfxGuardCrush;
        public AudioClip SfxLauncher;
        public AudioClip SfxSuperFlash;
        public AudioClip SfxTag;
        public AudioClip SfxRoll;
        public AudioClip SfxProjectile;
        public AudioClip SfxKO;
        public AudioClip SfxUiMove;
        public AudioClip SfxUiConfirm;

        private AudioSource _musicSource;
        private AudioSource _sfxSource;
        private MusicTrackKind _currentTrack = MusicTrackKind.None;
        private bool _audioUnlocked;
        private float _duckTimer;
        private bool _pinchMode;
        private float _bgmGain = 0.85f;
        private float _sfxGain = 0.95f;

        public static MusicTrackKind StageToMusicTrack(int stageIndex) => stageIndex switch
        {
            0 => MusicTrackKind.StageOEA,
            1 => MusicTrackKind.StageWashington,
            2 => MusicTrackKind.StageKremlin,
            3 => MusicTrackKind.StageBuckingham,
            4 => MusicTrackKind.StageONU,
            _ => MusicTrackKind.StageOEA
        };

        public void ApplyVolumeSettings(float master, float bgm, float sfx)
        {
            AudioListener.volume = Mathf.Clamp01(master);
            _bgmGain = Mathf.Clamp01(bgm);
            _sfxGain = Mathf.Clamp01(sfx);
            if (_sfxSource != null) _sfxSource.volume = 0.9f * _sfxGain;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            if (transform.parent == null)
                DontDestroyOnLoad(gameObject);

            _musicSource = gameObject.AddComponent<AudioSource>();
            _musicSource.loop = true;
            _musicSource.volume = 0.45f;
            _musicSource.playOnAwake = false;

            _sfxSource = gameObject.AddComponent<AudioSource>();
            _sfxSource.loop = false;
            _sfxSource.volume = 0.85f;
            _sfxSource.playOnAwake = false;
        }

        public void UnlockWebAudio()
        {
            _audioUnlocked = true;
            if (_musicSource != null && _musicSource.clip != null && !_musicSource.isPlaying)
                _musicSource.Play();
        }

        public AudioClip ResolveClip(MusicTrackKind track) => track switch
        {
            MusicTrackKind.Intro => BgmIntro ?? BgmTitle,
            MusicTrackKind.Title => BgmTitle ?? BgmIntro,
            MusicTrackKind.MainMenu => BgmMainMenu ?? BgmTitle,
            MusicTrackKind.CharSelect => BgmCharSelect ?? BgmMainMenu ?? BgmTitle,
            MusicTrackKind.StageOEA => BgmStageOEA ?? BgmStageGlobalSummit,
            MusicTrackKind.StageWashington => BgmStageWashington ?? BgmStageGlobalSummit,
            MusicTrackKind.StageKremlin => BgmStageKremlin ?? BgmStageGlobalSummit,
            MusicTrackKind.StageBuckingham => BgmStageBuckingham ?? BgmStageGlobalSummit,
            MusicTrackKind.StageONU => BgmStageONU ?? BgmStageGlobalSummit,
            MusicTrackKind.StageGlobalSummit => BgmStageGlobalSummit ?? BgmStageOEA,
            MusicTrackKind.Victory => BgmVictory ?? BgmMainMenu,
            _ => null
        };

        public void PlayMusic(MusicTrackKind track)
        {
            if (_currentTrack == track && _musicSource != null && _musicSource.isPlaying) return;
            _currentTrack = track;

            AudioClip clip = ResolveClip(track);
            if (_musicSource == null) return;

            if (clip == null)
            {
                _musicSource.Stop();
                return;
            }

            if (_musicSource.clip == clip && _musicSource.isPlaying) return;
            _musicSource.clip = clip;
            _musicSource.pitch = 1.0f;
            _pinchMode = false;
            if (_audioUnlocked || !Application.isPlaying)
                _musicSource.Play();
        }

        public void SetPinchIntensity(bool pinch)
        {
            _pinchMode = pinch;
        }

        public void TriggerSuperDuck(float duration = 0.65f)
        {
            _duckTimer = Mathf.Max(_duckTimer, duration);
        }

        private void Update()
        {
            if (_musicSource == null) return;
            float targetPitch = _pinchMode ? 1.08f : 1.0f;
            _musicSource.pitch = Mathf.Lerp(_musicSource.pitch, targetPitch, Time.unscaledDeltaTime * 4f);

            if (_duckTimer > 0f)
            {
                _duckTimer -= Time.unscaledDeltaTime;
                _musicSource.volume = Mathf.Lerp(_musicSource.volume, 0.16f * _bgmGain, Time.unscaledDeltaTime * 14f);
            }
            else
            {
                _musicSource.volume = Mathf.Lerp(_musicSource.volume, 0.50f * _bgmGain, Time.unscaledDeltaTime * 6f);
            }
        }

        public void PlayUiMove() => PlayOneShot(SfxUiMove, 0.7f);
        public void PlayUiConfirm() => PlayOneShot(SfxUiConfirm, 0.8f);

        public void PlaySimEvent(SimEventKind kind)
        {
            switch (kind)
            {
                case SimEventKind.HitLight: PlayOneShot(SfxHitLight, 0.85f); break;
                case SimEventKind.HitHeavy:
                case SimEventKind.WallBounce:
                case SimEventKind.GroundBounce: PlayOneShot(SfxHitHeavy, 0.95f); break;
                case SimEventKind.Block:
                case SimEventKind.Pushblock: PlayOneShot(SfxBlock, 0.8f); break;
                case SimEventKind.GuardCrush: PlayOneShot(SfxGuardCrush, 1.0f); break;
                case SimEventKind.Launcher: PlayOneShot(SfxLauncher, 0.9f); break;
                case SimEventKind.SuperFlash:
                case SimEventKind.DelayedHyperCombo:
                case SimEventKind.TeamHyperCombo:
                case SimEventKind.FactorViral:
                    TriggerSuperDuck();
                    PlayOneShot(SfxSuperFlash, 1.0f);
                    break;
                case SimEventKind.AssistCall:
                case SimEventKind.HardTag:
                case SimEventKind.Snapback: PlayOneShot(SfxTag, 0.85f); break;
                case SimEventKind.DodgeRoll: PlayOneShot(SfxRoll ?? SfxTag, 0.75f); break;
                case SimEventKind.ProjectileSpawn: PlayOneShot(SfxProjectile ?? SfxLauncher, 0.75f); break;
                case SimEventKind.CharacterKO:
                case SimEventKind.MatchEnd: PlayOneShot(SfxKO, 1.0f); break;
            }
        }

        private void PlayOneShot(AudioClip clip, float scale)
        {
            if (clip == null || _sfxSource == null) return;
            _sfxSource.PlayOneShot(clip, scale);
        }
    }
}
