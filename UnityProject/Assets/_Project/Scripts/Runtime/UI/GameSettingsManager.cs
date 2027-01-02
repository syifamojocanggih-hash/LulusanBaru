using System;
using UnityEngine;
using LulusanBaru.Jobs;
using LulusanBaru.TimeSystem;

namespace LulusanBaru.UI
{
    [Serializable]
    public class GameSettingsData
    {
        public float textScale = 1.0f;           // 0.85 .. 1.40
        public bool relaxedMinigameTimer;        // 1.5x waktu minigame
        public bool showIconsWithColor = true;   // GDD 12: ikon selain warna
        public float masterVolume = 1.0f;
        public float musicVolume = 0.8f;
        public float ambienceVolume = 0.7f;
        public float sfxVolume = 0.9f;
    }

    /// <summary>
    /// P39 (inti logika) / GDD 12 — Pengaturan, pause, ukuran teks, timer pelonggaran, dan volume.
    /// Tersimpan otomatis ke PlayerPrefs agar tetap aktif antar sesi tanpa menimpa file save.
    /// </summary>
    public class GameSettingsManager : MonoBehaviour
    {
        private const string PrefKeyTextScale = "LB_TextScale";
        private const string PrefKeyRelaxedTimer = "LB_RelaxedTimer";
        private const string PrefKeyShowIcons = "LB_ShowIcons";
        private const string PrefKeyMasterVol = "LB_MasterVol";
        private const string PrefKeyMusicVol = "LB_MusicVol";
        private const string PrefKeyAmbienceVol = "LB_AmbienceVol";
        private const string PrefKeySfxVol = "LB_SfxVol";

        [SerializeField] private GameTimeManager timeManager;
        [SerializeField] private DishwashingMinigameController dishwashingMinigame;
        [SerializeField] private SequenceMinigameController sequenceMinigame;
        [SerializeField] private RouteAndLoadMinigameController routeMinigame;
        [SerializeField] private ResponseChoiceMinigameController responseMinigame;

        private GameSettingsData _settings = new GameSettingsData();
        private bool _isGamePaused;

        public GameSettingsData Settings => _settings;
        public bool IsGamePaused => _isGamePaused;

        public event Action<GameSettingsData> OnSettingsChanged;
        public event Action<bool> OnPauseChanged;

        private void Awake()
        {
            LoadSettings();
            ApplyToRuntimeSystems();
        }

        public void ConfigureDependencies(
            GameTimeManager time,
            DishwashingMinigameController dish,
            SequenceMinigameController seq,
            RouteAndLoadMinigameController route,
            ResponseChoiceMinigameController resp)
        {
            timeManager = time;
            dishwashingMinigame = dish;
            sequenceMinigame = seq;
            routeMinigame = route;
            responseMinigame = resp;
            ApplyToRuntimeSystems();
        }

        public void SetPaused(bool paused)
        {
            if (_isGamePaused == paused) return;
            _isGamePaused = paused;
            if (timeManager != null) timeManager.IsPaused = paused;
            OnPauseChanged?.Invoke(_isGamePaused);
        }

        public void SetTextScale(float scale)
        {
            _settings.textScale = Mathf.Clamp(scale, 0.85f, 1.40f);
            SaveAndBroadcast();
        }

        public void SetRelaxedMinigameTimer(bool enabled)
        {
            _settings.relaxedMinigameTimer = enabled;
            SaveAndBroadcast();
        }

        public void SetShowIconsWithColor(bool enabled)
        {
            _settings.showIconsWithColor = enabled;
            SaveAndBroadcast();
        }

        public void SetVolumes(float master, float music, float ambience, float sfx)
        {
            _settings.masterVolume = Mathf.Clamp01(master);
            _settings.musicVolume = Mathf.Clamp01(music);
            _settings.ambienceVolume = Mathf.Clamp01(ambience);
            _settings.sfxVolume = Mathf.Clamp01(sfx);
            SaveAndBroadcast();
        }

        public void LoadSettings()
        {
            _settings.textScale = Mathf.Clamp(PlayerPrefs.GetFloat(PrefKeyTextScale, 1.0f), 0.85f, 1.40f);
            _settings.relaxedMinigameTimer = PlayerPrefs.GetInt(PrefKeyRelaxedTimer, 0) == 1;
            _settings.showIconsWithColor = PlayerPrefs.GetInt(PrefKeyShowIcons, 1) == 1;
            _settings.masterVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(PrefKeyMasterVol, 1.0f));
            _settings.musicVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(PrefKeyMusicVol, 0.8f));
            _settings.ambienceVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(PrefKeyAmbienceVol, 0.7f));
            _settings.sfxVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(PrefKeySfxVol, 0.9f));
        }

        public void SaveSettings()
        {
            PlayerPrefs.SetFloat(PrefKeyTextScale, _settings.textScale);
            PlayerPrefs.SetInt(PrefKeyRelaxedTimer, _settings.relaxedMinigameTimer ? 1 : 0);
            PlayerPrefs.SetInt(PrefKeyShowIcons, _settings.showIconsWithColor ? 1 : 0);
            PlayerPrefs.SetFloat(PrefKeyMasterVol, _settings.masterVolume);
            PlayerPrefs.SetFloat(PrefKeyMusicVol, _settings.musicVolume);
            PlayerPrefs.SetFloat(PrefKeyAmbienceVol, _settings.ambienceVolume);
            PlayerPrefs.SetFloat(PrefKeySfxVol, _settings.sfxVolume);
            PlayerPrefs.Save();
        }

        public void ApplyToRuntimeSystems()
        {
            AudioListener.volume = _settings.masterVolume;
            if (dishwashingMinigame != null) dishwashingMinigame.SetRelaxedTimer(_settings.relaxedMinigameTimer);
            if (sequenceMinigame != null) sequenceMinigame.SetRelaxedTimer(_settings.relaxedMinigameTimer);
            if (routeMinigame != null) routeMinigame.SetRelaxedTimer(_settings.relaxedMinigameTimer);
            if (responseMinigame != null) responseMinigame.SetRelaxedTimer(_settings.relaxedMinigameTimer);
        }

        private void SaveAndBroadcast()
        {
            SaveSettings();
            ApplyToRuntimeSystems();
            OnSettingsChanged?.Invoke(_settings);
        }
    }
}
