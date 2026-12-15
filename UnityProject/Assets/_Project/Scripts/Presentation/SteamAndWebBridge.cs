using UnityEngine;

namespace Fighter.Presentation
{
    /// <summary>
    /// Cross-platform bridge for Steam (Windows/Linux via Steamworks.NET) and Browser (WebGL).
    /// Add STEAMWORKS_NET scripting define after importing Steamworks.NET to enable live Steam calls.
    /// </summary>
    public sealed class SteamAndWebBridge : MonoBehaviour
    {
        public static SteamAndWebBridge Instance { get; private set; }
        public bool IsSteamInitialized { get; private set; }
        public string ActivePlatformLabel { get; private set; }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            Application.runInBackground = true;
            Application.targetFrameRate = 60;

#if UNITY_WEBGL && !UNITY_EDITOR
            ActivePlatformLabel = "WEBGL_BROWSER";
#elif STEAMWORKS_NET
            ActivePlatformLabel = "STEAM_PC";
            TryInitSteam();
#else
            ActivePlatformLabel = "STANDALONE_PC";
#endif
        }

        public void SetRichPresence(string status)
        {
#if STEAMWORKS_NET
            if (IsSteamInitialized)
            {
                Steamworks.SteamFriends.SetRichPresence("status", status);
            }
#endif
        }

        public void UnlockAchievement(string achievementId)
        {
#if STEAMWORKS_NET
            if (IsSteamInitialized)
            {
                Steamworks.SteamUserStats.SetAchievement(achievementId);
                Steamworks.SteamUserStats.StoreStats();
            }
#endif
        }

#if STEAMWORKS_NET
        private void TryInitSteam()
        {
            IsSteamInitialized = Steamworks.SteamAPI.Init();
        }

        private void Update()
        {
            if (IsSteamInitialized) Steamworks.SteamAPI.RunCallbacks();
        }

        private void OnDestroy()
        {
            if (IsSteamInitialized) Steamworks.SteamAPI.Shutdown();
        }
#endif
    }
}
