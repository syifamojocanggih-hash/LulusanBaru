using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using LulusanBaru.Core;
using LulusanBaru.Economy;
using LulusanBaru.Jobs;
using LulusanBaru.TimeSystem;

namespace LulusanBaru.CV
{
    public enum PhoneTab
    {
        Lowongan = 0,
        CV = 1,
        Keuangan = 2
    }

    /// <summary>
    /// P12 — HP Sederhana (tombol Tab): pusat lowongan, CV otomatis, dan ringkasan keuangan.
    /// </summary>
    public class SimplePhoneController : MonoBehaviour
    {
        [SerializeField] private PlayerMovementController playerMovement;
        [SerializeField] private ThirdPersonCameraController cameraController;
        [SerializeField] private GameTimeManager timeManager;
        [SerializeField] private AutoCVManager cvManager;
        [SerializeField] private EconomyManager economyManager;
        [SerializeField] private List<JobDefinitionSO> listedJobs = new List<JobDefinitionSO>();

        public bool IsPhoneOpen { get; private set; }
        public PhoneTab ActiveTab { get; private set; } = PhoneTab.Lowongan;
        public IReadOnlyList<JobDefinitionSO> ListedJobs => listedJobs;

        public event Action<bool> OnPhoneToggled;
        public event Action<PhoneTab> OnTabChanged;

        private void Update()
        {
            var kb = Keyboard.current;
            if (kb != null && kb.tabKey.wasPressedThisFrame)
            {
                SetPhoneOpen(!IsPhoneOpen);
            }
        }

        public void SetPhoneOpen(bool open)
        {
            if (IsPhoneOpen == open) return;
            IsPhoneOpen = open;

            if (playerMovement != null) playerMovement.IsInputLocked = open;
            if (cameraController != null)
            {
                cameraController.IsCameraLocked = open;
                cameraController.SetCursorLocked(!open);
            }
            if (timeManager != null) timeManager.IsPaused = open;

            OnPhoneToggled?.Invoke(IsPhoneOpen);
        }

        public void SwitchTab(PhoneTab tab)
        {
            ActiveTab = tab;
            OnTabChanged?.Invoke(ActiveTab);
        }

        public string GetCVText() => cvManager != null ? cvManager.BuildFormattedSummary() : string.Empty;

        public string GetFinanceSummaryText()
        {
            if (economyManager == null) return "Saldo: Rp0";
            string rentNote = economyManager.IsRentPending
                ? $"TAGIHAN KOS AKTIF: Rp{economyManager.CurrentRentAmountRp:N0}"
                : "Kos bulan ini aman";
            return $"Saldo: Rp{economyManager.BalanceRp:N0} | Utang: Rp{economyManager.DebtRp:N0} | {rentNote}";
        }
    }
}
