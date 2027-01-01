using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using LulusanBaru.CV;
using LulusanBaru.Economy;
using LulusanBaru.Jobs;
using LulusanBaru.Stats;
using LulusanBaru.TimeSystem;

namespace LulusanBaru.Core
{
    /// <summary>
    /// HUD & Panel Playtest sementara (IMGUI) supaya semua sistem programmer
    /// bisa langsung diuji di Unity Play Mode tanpa menunggu UI final dari 3D Artist (A19).
    /// Tekan [F1] untuk membuka/menutup Panel Uji, [Tab] untuk HP Sederhana.
    /// </summary>
    public class PrototypePlaytestHUD : MonoBehaviour
    {
        [SerializeField] private GameLoopCoordinator coordinator;
        [SerializeField] private PlayerMovementController playerMovement;
        [SerializeField] private ThirdPersonCameraController cameraController;

        private bool _showDebugPanel;
        private Vector2 _scrollPos;
        private SkillType _selectedSkill = SkillType.Memasak;
        private int _selectedJobIndex;

        private void Update()
        {
            var kb = Keyboard.current;
            if (kb != null && kb.f1Key.wasPressedThisFrame)
            {
                SetDebugPanelOpen(!_showDebugPanel);
            }
        }

        private void SetDebugPanelOpen(bool open)
        {
            _showDebugPanel = open;
            bool phoneOpen = coordinator != null && coordinator.PhoneController != null && coordinator.PhoneController.IsPhoneOpen;
            bool lockPlayer = _showDebugPanel || phoneOpen;

            if (playerMovement != null) playerMovement.IsInputLocked = lockPlayer;
            if (cameraController != null)
            {
                cameraController.IsCameraLocked = lockPlayer;
                cameraController.SetCursorLocked(!lockPlayer);
            }
        }

        private void OnGUI()
        {
            if (coordinator == null) return;

            DrawCornerHUD();

            if (coordinator.PhoneController != null && coordinator.PhoneController.IsPhoneOpen)
            {
                DrawPhonePanel(coordinator.PhoneController);
            }

            if (_showDebugPanel)
            {
                DrawPlaytestPanel();
            }

            if (playerMovement != null && playerMovement.CurrentInteractable != null && !_showDebugPanel)
            {
                string prompt = playerMovement.CurrentInteractable.InteractionPrompt;
                GUI.Box(new Rect(Screen.width * 0.5f - 190f, Screen.height - 80f, 380f, 34f), prompt);
            }
        }

        private void DrawCornerHUD()
        {
            var t = coordinator.TimeManager;
            var s = coordinator.StatsManager;
            var e = coordinator.EconomyManager;

            string dayText = t != null ? $"Hari {t.CurrentDay} ({t.DayOfWeekName}) {t.FormattedTime} [{t.CurrentShift}]" : "Waktu N/A";
            string moneyText = e != null ? $"Rp{e.BalanceRp:N0} | Utang: Rp{e.DebtRp:N0}" : "Saldo N/A";
            string statText = s != null
                ? $"Energi {s.Energy:0}/{s.MaxEnergy:0} | Sehat {s.Health:0} | Fisik {s.Physique:0} | Stres {s.Stress:0}"
                : "Stat N/A";

            GUI.Box(new Rect(12f, 12f, 430f, 92f), "Lulusan Baru — Prototype Playtest");
            GUI.Label(new Rect(22f, 34f, 410f, 20f), dayText);
            GUI.Label(new Rect(22f, 52f, 410f, 20f), $"{moneyText}   |   [F1] Uji Sistem   [Tab] HP");
            GUI.Label(new Rect(22f, 70f, 410f, 20f), statText);
            GUI.Label(new Rect(22f, 88f, 410f, 18f), coordinator.LastStatusMessage);
        }

        private void DrawPhonePanel(SimplePhoneController phone)
        {
            Rect panel = new Rect(Screen.width - 360f, 16f, 344f, 420f);
            GUI.Box(panel, "HP Sederhana (Tab Tutup)");

            GUILayout.BeginArea(new Rect(panel.x + 12f, panel.y + 28f, panel.width - 24f, panel.height - 40f));
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Lowongan")) phone.SwitchTab(PhoneTab.Lowongan);
            if (GUILayout.Button("CV")) phone.SwitchTab(PhoneTab.CV);
            if (GUILayout.Button("Keuangan")) phone.SwitchTab(PhoneTab.Keuangan);
            GUILayout.EndHorizontal();

            GUILayout.Space(8f);
            if (phone.ActiveTab == PhoneTab.Lowongan)
            {
                for (int i = 0; i < phone.ListedJobs.Count; i++)
                {
                    var job = phone.ListedJobs[i];
                    if (job == null) continue;
                    GUILayout.Label($"• {job.displayName} ({job.workplaceName}) - Rp{job.baseWageRp:N0}");
                }
            }
            else if (phone.ActiveTab == PhoneTab.CV)
            {
                GUILayout.TextArea(phone.GetCVText(), GUILayout.Height(300f));
            }
            else
            {
                GUILayout.Label(phone.GetFinanceSummaryText());
                if (coordinator.EconomyManager != null && coordinator.EconomyManager.IsRentPending)
                {
                    if (GUILayout.Button("Bayar Sewa Kos")) coordinator.DoPayRent();
                }
            }
            GUILayout.EndArea();
        }

        private void DrawPlaytestPanel()
        {
            Rect rect = new Rect(12f, 114f, 430f, Mathf.Min(560f, Screen.height - 130f));
            GUI.Box(rect, "Panel Uji Sistem Programmer (F1 Tutup)");

            GUILayout.BeginArea(new Rect(rect.x + 10f, rect.y + 26f, rect.width - 20f, rect.height - 34f));
            _scrollPos = GUILayout.BeginScrollView(_scrollPos);

            GUILayout.Label("Waktu & Istirahat (P08)");
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Tunggu +2j")) coordinator.TimeManager?.AdvanceHours(2f);
            if (GUILayout.Button("Ke 11:00")) coordinator.DoWaitUntilHour(11);
            if (GUILayout.Button("Tidur (06:00)")) coordinator.DoSleep();
            GUILayout.EndHorizontal();

            GUILayout.Space(6f);
            GUILayout.Label("Makan & Ekonomi (P11)");
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Makan Hemat (20k)")) coordinator.DoEat(MealTier.Hemat);
            if (GUILayout.Button("Makan Layak (35k)")) coordinator.DoEat(MealTier.Layak);
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Beli Sepeda (400k)")) coordinator.DoBuyBicycle();
            if (GUILayout.Button("Beli Laptop (600k)")) coordinator.DoBuyLaptop();
            GUILayout.EndHorizontal();

            GUILayout.Space(6f);
            GUILayout.Label("Shift & Kerja (P10)");
            var jobs = coordinator.PhoneController != null ? coordinator.PhoneController.ListedJobs : null;
            if (jobs != null && jobs.Count > 0)
            {
                _selectedJobIndex = Mathf.Clamp(_selectedJobIndex, 0, jobs.Count - 1);
                JobDefinitionSO job = jobs[_selectedJobIndex];
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("<")) _selectedJobIndex = (_selectedJobIndex - 1 + jobs.Count) % jobs.Count;
                GUILayout.Label(job != null ? $"{job.displayName} (Rp{job.baseWageRp:N0})" : "N/A");
                if (GUILayout.Button(">")) _selectedJobIndex = (_selectedJobIndex + 1) % jobs.Count;
                GUILayout.EndHorizontal();
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("Kerja (Skor 82)")) coordinator.DoCompleteQuickShift(job, 82f);
                if (GUILayout.Button("Lamar + Wawancara"))
                {
                    if (coordinator.ApplicationManager != null)
                    {
                        var res = coordinator.ApplicationManager.ApplyAndEvaluate(job, new List<string> { "Disiplin", "Teliti", "Tahan Banting" }, 90f, false);
                        coordinator.SetStatus(res.summaryMessage);
                    }
                }
                GUILayout.EndHorizontal();
            }

            GUILayout.Space(6f);
            GUILayout.Label("Keahlian, Kursus & Ujian (P09, P25)");
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("< Skill")) _selectedSkill = (SkillType)(((int)_selectedSkill + 5) % 6);
            GUILayout.Label($"{_selectedSkill} Lv {coordinator.StatsManager?.GetSkill(_selectedSkill).level ?? 0}");
            if (GUILayout.Button("Skill >")) _selectedSkill = (SkillType)(((int)_selectedSkill + 1) % 6);
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Latihan (+10 XP)")) coordinator.DoSelfPractice(_selectedSkill);
            if (GUILayout.Button("Kursus (75k/+40XP)"))
            {
                if (coordinator.CourseManager != null)
                {
                    if (coordinator.CourseManager.TryTakeCourseSession(_selectedSkill, out var o, out var err))
                        coordinator.SetStatus(o.certificateAwarded ? $"Sertifikat diraih: {o.certificateName}!" : $"Kursus #{o.sessionNumber} (+{o.xpGained:0} XP).");
                    else
                        coordinator.SetStatus(err);
                }
            }
            if (GUILayout.Button("Ujian"))
            {
                if (coordinator.CourseManager != null)
                {
                    if (coordinator.CourseManager.TryTakeSkillExam(_selectedSkill, 80f, out var e, out var err))
                        coordinator.SetStatus(e.message);
                    else
                        coordinator.SetStatus(err);
                }
            }
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Olahraga")) coordinator.DoExercise();
            if (GUILayout.Button("Istirahat / Hobi")) coordinator.DoRestOrHobby();
            GUILayout.EndHorizontal();

            GUILayout.Space(6f);
            GUILayout.Label("Job Dadakan Hari 4+ (P21)");
            if (GUILayout.Button("Cari Job Dadakan Sekarang"))
            {
                var offer = coordinator.SideJobManager?.TrySpawnPrototypeSideJob();
                coordinator.SetStatus(offer != null
                    ? $"Job dadakan muncul: {offer.title} (+Rp{offer.wageRp:N0})"
                    : "Belum hari ke-4 atau sudah mencapai batas 2/hari.");
            }
            if (coordinator.SideJobManager != null)
            {
                for (int i = 0; i < coordinator.SideJobManager.ActiveOffers.Count; i++)
                {
                    var o = coordinator.SideJobManager.ActiveOffers[i];
                    if (GUILayout.Button($"Ambil: {o.title} (+Rp{o.wageRp:N0})"))
                    {
                        if (coordinator.SideJobManager.TryAcceptAndComplete(o, out string reason))
                            coordinator.SetStatus($"Selesai: {o.title}!");
                        else
                            coordinator.SetStatus(reason);
                        break;
                    }
                }
            }

            GUILayout.Space(6f);
            GUILayout.Label("Simpan / Muat (P13)");
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Simpan Slot 1"))
                coordinator.SetStatus(coordinator.SaveLoadManager.SaveSlot(1) ? "Tersimpan ke Slot 1." : "Gagal simpan.");
            if (GUILayout.Button("Muat Slot 1"))
                coordinator.SetStatus(coordinator.SaveLoadManager.LoadSlot(1) ? "Slot 1 dimuat." : "Slot 1 kosong/rusak.");
            if (GUILayout.Button("Muat Autosave"))
                coordinator.SetStatus(coordinator.SaveLoadManager.LoadSlot(0) ? "Autosave dimuat." : "Autosave kosong.");
            GUILayout.EndHorizontal();

            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }
    }
}
