using System;
using UnityEngine;
using Fighter.Simulation.Core;

namespace Fighter.Presentation
{
    public enum GamePlayMode
    {
        ArcadeVsCpu = 0,
        VersusLocal2P = 1,
        Training = 2,
        OnlineRollbackLab = 3
    }

    public enum ControlSchemeType
    {
        Classic = 0,
        Simple = 1
    }

    [Serializable]
    public class GameSettingsData
    {
        public ControlSchemeType ControlType = ControlSchemeType.Classic;
        public int InputDelayFrames = 1; // 0..4
        public bool ShowRollbackTelemetryHud = true;
        public bool ShowTrainingHitboxes = true;
        public float MasterVolume = 1.0f;
        public float BgmVolume = 0.85f;
        public float SfxVolume = 0.95f;
        public bool VSync60Lock = true;
        public int SimulatedLatencyFrames = 3;

        private const string PrefPrefix = "COP3V3_";

        public void Save()
        {
            PlayerPrefs.SetInt(PrefPrefix + "ControlType", (int)ControlType);
            PlayerPrefs.SetInt(PrefPrefix + "InputDelay", Mathf.Clamp(InputDelayFrames, 0, 4));
            PlayerPrefs.SetInt(PrefPrefix + "RollbackHud", ShowRollbackTelemetryHud ? 1 : 0);
            PlayerPrefs.SetInt(PrefPrefix + "TrainingHitbox", ShowTrainingHitboxes ? 1 : 0);
            PlayerPrefs.SetFloat(PrefPrefix + "MasterVol", Mathf.Clamp01(MasterVolume));
            PlayerPrefs.SetFloat(PrefPrefix + "BgmVol", Mathf.Clamp01(BgmVolume));
            PlayerPrefs.SetFloat(PrefPrefix + "SfxVol", Mathf.Clamp01(SfxVolume));
            PlayerPrefs.SetInt(PrefPrefix + "VSync60", VSync60Lock ? 1 : 0);
            PlayerPrefs.SetInt(PrefPrefix + "SimLatency", Mathf.Clamp(SimulatedLatencyFrames, 1, 6));
            PlayerPrefs.Save();
            ApplyRuntime();
        }

        public static GameSettingsData Load()
        {
            var d = new GameSettingsData
            {
                ControlType = (ControlSchemeType)PlayerPrefs.GetInt(PrefPrefix + "ControlType", 0),
                InputDelayFrames = Mathf.Clamp(PlayerPrefs.GetInt(PrefPrefix + "InputDelay", 1), 0, 4),
                ShowRollbackTelemetryHud = PlayerPrefs.GetInt(PrefPrefix + "RollbackHud", 1) == 1,
                ShowTrainingHitboxes = PlayerPrefs.GetInt(PrefPrefix + "TrainingHitbox", 1) == 1,
                MasterVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(PrefPrefix + "MasterVol", 1.0f)),
                BgmVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(PrefPrefix + "BgmVol", 0.85f)),
                SfxVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(PrefPrefix + "SfxVol", 0.95f)),
                VSync60Lock = PlayerPrefs.GetInt(PrefPrefix + "VSync60", 1) == 1,
                SimulatedLatencyFrames = Mathf.Clamp(PlayerPrefs.GetInt(PrefPrefix + "SimLatency", 3), 1, 6)
            };
            d.ApplyRuntime();
            return d;
        }

        public void ResetDefaults()
        {
            ControlType = ControlSchemeType.Classic;
            InputDelayFrames = 1;
            ShowRollbackTelemetryHud = true;
            ShowTrainingHitboxes = true;
            MasterVolume = 1.0f;
            BgmVolume = 0.85f;
            SfxVolume = 0.95f;
            VSync60Lock = true;
            SimulatedLatencyFrames = 3;
            Save();
        }

        public void ApplyRuntime()
        {
            AudioListener.volume = MasterVolume;
            QualitySettings.vSyncCount = VSync60Lock ? 1 : 0;
            Application.targetFrameRate = 60;
        }
    }

    [Serializable]
    public class GameSessionConfig
    {
        public GamePlayMode Mode = GamePlayMode.ArcadeVsCpu;
        public int CpuDifficulty = 2;
        public int SimulatedNetLatencyFrames = 3; // ~100ms RTT rollback test mode
        public int InputDelayFrames = 1;
        public ControlSchemeType ControlType = ControlSchemeType.Classic;
        public bool ShowRollbackTelemetry = true;
        public bool DefaultShowTrainingHitboxes = true;
        public string OnlineRoomCode = "SUMMIT-01";
        public string SignalingServerUrl = "ws://127.0.0.1:8787";

        public int[] Team1CharIds = { FighterRosterCatalog.IdTheDon, FighterRosterCatalog.IdTheTsar, FighterRosterCatalog.IdTheDon };
        public AssistSlotType[] Team1Assists = { AssistSlotType.Alpha, AssistSlotType.Beta, AssistSlotType.Gamma };
        public byte[] Team1Palettes = { 0, 1, 2 };

        public int[] Team2CharIds = { FighterRosterCatalog.IdTheTsar, FighterRosterCatalog.IdTheDon, FighterRosterCatalog.IdTheTsar };
        public AssistSlotType[] Team2Assists = { AssistSlotType.Alpha, AssistSlotType.Beta, AssistSlotType.Gamma };
        public byte[] Team2Palettes = { 0, 3, 4 };

        public static readonly Color[] PaletteTints =
        {
            Color.white,                             // 0: Original
            new Color(1.00f, 0.90f, 0.72f, 1f),      // 1: Golden Executive
            new Color(0.76f, 0.88f, 1.00f, 1f),      // 2: Arctic Steel
            new Color(1.00f, 0.78f, 0.78f, 1f),      // 3: Crimson Summit
            new Color(0.84f, 0.80f, 1.00f, 1f),      // 4: Midnight Shadow
            new Color(0.80f, 1.00f, 0.88f, 1f)       // 5: Emerald Parody
        };
    }
}
