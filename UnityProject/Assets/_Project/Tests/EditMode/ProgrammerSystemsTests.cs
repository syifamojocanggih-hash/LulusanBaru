using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using LulusanBaru.CV;
using LulusanBaru.Dreams;
using LulusanBaru.Economy;
using LulusanBaru.Jobs;
using LulusanBaru.NPC;
using LulusanBaru.Save;
using LulusanBaru.Stats;
using LulusanBaru.TimeSystem;
using LulusanBaru.UI;

namespace LulusanBaru.Tests
{
    public class ProgrammerSystemsTests
    {
        private GameObject _root;
        private GameTimeManager _time;
        private CharacterStatsManager _stats;
        private EconomyManager _economy;
        private WorkShiftManager _shifts;
        private AutoCVManager _cv;
        private JobApplicationManager _apps;
        private SideJobManager _sideJobs;
        private CourseAndExamManager _courses;
        private AgendaManager _agenda;
        private SaveLoadManager _save;
        private string _tempSaveDir;

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("TestRoot");
            _time = _root.AddComponent<GameTimeManager>();
            _stats = _root.AddComponent<CharacterStatsManager>();
            _economy = _root.AddComponent<EconomyManager>();
            _shifts = _root.AddComponent<WorkShiftManager>();
            _cv = _root.AddComponent<AutoCVManager>();
            _apps = _root.AddComponent<JobApplicationManager>();
            _sideJobs = _root.AddComponent<SideJobManager>();
            _courses = _root.AddComponent<CourseAndExamManager>();
            _agenda = _root.AddComponent<AgendaManager>();
            _save = _root.AddComponent<SaveLoadManager>();

            _apps.ConfigureDependencies(_time, _stats, _economy, _shifts, _cv);
            _sideJobs.ConfigureDependencies(_time, _stats, _economy);
            _courses.ConfigureDependencies(_time, _stats, _economy, _cv);
            _agenda.ConfigureDependencies(_time, _sideJobs, _shifts);

            _tempSaveDir = Path.Combine(Path.GetTempPath(), "LulusanBaruTests_" + Guid.NewGuid().ToString("N"));
            _save.SetSaveRootDirectory(_tempSaveDir);
            _save.SetAutosaveOnSleep(false);

            // Wire private SerializedField refs via reflection for standalone EditMode unit tests
            SetField(_economy, "statsManager", _stats);
            SetField(_shifts, "timeManager", _time);
            SetField(_shifts, "statsManager", _stats);
            SetField(_cv, "shiftManager", _shifts);
            SetField(_save, "timeManager", _time);
            SetField(_save, "statsManager", _stats);
            SetField(_save, "economyManager", _economy);
            SetField(_save, "shiftManager", _shifts);
            SetField(_save, "cvManager", _cv);

            _stats.InitializeNewCharacter(EducationBackground.SMA_IPS);
            _economy.InitializeNewGame();
            _cv.InitializeProfile("Raka", EducationBackground.SMA_IPS);
        }

        [TearDown]
        public void TearDown()
        {
            if (_root != null) UnityEngine.Object.DestroyImmediate(_root);
            if (!string.IsNullOrEmpty(_tempSaveDir) && Directory.Exists(_tempSaveDir))
            {
                try { Directory.Delete(_tempSaveDir, recursive: true); } catch { /* ignore */ }
            }
        }

        [Test]
        public void TimeManager_ShiftsAndNightSleepRecovery()
        {
            _time.RestoreTimeState(1, 22 * 60, false); // 22:00 Malam
            Assert.AreEqual(ShiftType.Malam, _time.CurrentShift);

            _time.MarkNightShiftWorked();
            SleepResult nightSleep = _time.SleepUntilMorning();
            Assert.AreEqual(2, nightSleep.newDay);
            Assert.AreEqual(6, _time.CurrentHour);
            Assert.IsTrue(nightSleep.wasAfterNightShift);
            Assert.AreEqual(0.60f, nightSleep.sleepRecoveryMultiplier, 0.001f);

            bool interrupted = !_time.WaitUntilHour(18, (d, h) => h == 12);
            Assert.IsTrue(interrupted);
            Assert.AreEqual(12, _time.CurrentHour);
        }

        [Test]
        public void StatsManager_FormulasAndExamLockAndDiminishingReturns()
        {
            _stats.InitializeNewCharacter(EducationBackground.SMK_TataBoga);
            Assert.AreEqual(10, _stats.GetSkill(SkillType.Memasak).level);

            float cost1 = _stats.CalculateWorkEnergyCost(30f, isSecondShift: false);
            Assert.AreEqual(30f * (1.3f - 30f / 200f), cost1, 0.01f);

            float cost2 = _stats.CalculateWorkEnergyCost(30f, isSecondShift: true);
            Assert.AreEqual(cost1 * 1.5f, cost2, 0.01f);

            // Diminishing returns: 1st 100%, 2nd 50%, 3rd 0%
            float xp1 = _stats.AddSkillXp(SkillType.Memasak, XpSourceType.Course, 40f, "Sesi 1");
            float xp2 = _stats.AddSkillXp(SkillType.Memasak, XpSourceType.Course, 40f, "Sesi 2");
            float xp3 = _stats.AddSkillXp(SkillType.Memasak, XpSourceType.Course, 40f, "Sesi 3");
            Assert.AreEqual(40f, xp1, 0.01f);
            Assert.AreEqual(20f, xp2, 0.01f);
            Assert.AreEqual(0f, xp3, 0.01f);

            // Exam lock at level 24
            _stats.RestoreStatsState(100f, 100f, 80f, 30f, 10f, 0, 0, 0, false,
                new List<SkillRuntimeState> { new SkillRuntimeState { skillType = SkillType.Memasak, level = 24, passedExamTier = 0 } });
            _stats.AddSkillXp(SkillType.Memasak, XpSourceType.Course, 100f, "Lock test");
            Assert.AreEqual(24, _stats.GetSkill(SkillType.Memasak).level);
            Assert.IsTrue(_stats.CanTakeSkillExam(SkillType.Memasak, 10, out int fee, out _));
            Assert.AreEqual(100000, fee);

            _stats.CompleteSkillExam(SkillType.Memasak, 10, passed: false);
            Assert.IsFalse(_stats.CanTakeSkillExam(SkillType.Memasak, 12, out _, out _));
            Assert.IsTrue(_stats.CanTakeSkillExam(SkillType.Memasak, 17, out _, out _));
            _stats.CompleteSkillExam(SkillType.Memasak, 17, passed: true);
            Assert.AreEqual(25, _stats.GetSkill(SkillType.Memasak).level);
        }

        [Test]
        public void EconomyManager_RentGraceMovesToSharedRoomAndDebtInstallment()
        {
            Assert.AreEqual(500000, _economy.BalanceRp);
            _economy.CheckRentDueOnNewDay(30);
            Assert.IsTrue(_economy.IsRentPending);

            for (int d = 31; d <= 38; d++)
            {
                _economy.CheckRentDueOnNewDay(d);
            }
            Assert.IsTrue(_economy.IsInSharedRoom);
            Assert.AreEqual(350000, _economy.CurrentRentAmountRp);

            _economy.AddHospitalDebt(38);
            Assert.AreEqual(750000, _economy.DebtRp);
            Assert.IsTrue(_economy.PayDebtInstallment(38, 200000));
            Assert.AreEqual(550000, _economy.DebtRp);
        }

        [Test]
        public void SaveLoadManager_RoundTripRestoresStatsAndFallbackToBackup()
        {
            _time.RestoreTimeState(12, 14 * 60 + 30, workedNightShift: true);
            _stats.ModifyEnergy(-35f, "Kerja");
            _stats.ModifyPhysique(20f, "Olahraga");
            _stats.AddSkillXp(SkillType.Akademik, XpSourceType.Course, 40f, "Kursus");
            _economy.AddIncome(12, 250000, "Gaji", "Bonus");
            _economy.CheckRentDueOnNewDay(30);
            _shifts.RestoreDailyShiftCount(1);

            Assert.IsTrue(_save.SaveSlot(1));
            // Save twice so .bak exists
            _stats.ModifyEnergy(-10f, "Kerja 2");
            Assert.IsTrue(_save.SaveSlot(1));

            // Mutate runtime state
            _stats.InitializeNewCharacter(EducationBackground.SMA_IPA);
            _economy.InitializeNewGame();
            _time.RestoreTimeState(1, 360, false);

            // Corrupt primary file to force .bak fallback
            File.WriteAllText(_save.GetSlotPath(1), "{BROKEN_JSON");
            Assert.IsTrue(_save.LoadSlot(1));

            Assert.AreEqual(12, _time.CurrentDay);
            Assert.IsTrue(_time.WorkedNightShiftToday);
            Assert.AreEqual(750000, _economy.BalanceRp);
            Assert.IsTrue(_economy.IsRentPending);
            Assert.AreEqual(50f, _stats.Physique, 0.01f);
            Assert.AreEqual(65f, _stats.Energy, 0.01f); // backup captured before -10f
            Assert.AreEqual(1, _shifts.ShiftsWorkedToday);
        }

        [Test]
        public void JobApplicationManager_ScoringCooldownAndExaggerationLockout()
        {
            JobDefinitionSO job = ScriptableObject.CreateInstance<JobDefinitionSO>();
            job.jobId = "jaga_toko";
            job.displayName = "Penjaga Toko";
            job.workplaceName = "Minimarket";
            job.mainSkill = SkillType.Komunikasi;

            _time.RestoreTimeState(5, 8 * 60, false);
            var rejected = _apps.ApplyAndEvaluate(job, new[] { "Salah" }, 20f, hasBossRecommendation: false);
            Assert.IsFalse(rejected.accepted);
            Assert.AreEqual(5, rejected.cooldownDaysApplied);
            Assert.IsTrue(_apps.IsOnCooldown(job.jobId, job.workplaceName, 8, out _, out _));

            // Exaggeration failed practical test -> -10 rep, 10-day workplace lockout
            _time.RestoreTimeState(15, 8 * 60, false);
            float repBefore = _shifts.GetWorkplaceReputation(job.workplaceName);
            var exagFail = _apps.ApplyAndEvaluate(job, new[] { "Ramah", "Teliti", "Komunikasi" }, 90f, true, exaggerateCV: true, practicalTestPassed: false);
            Assert.IsFalse(exagFail.accepted);
            Assert.IsTrue(exagFail.practicalTestFailed);
            Assert.AreEqual(repBefore - 10f, _shifts.GetWorkplaceReputation(job.workplaceName), 0.01f);
            Assert.IsTrue(_apps.IsOnCooldown(job.jobId, job.workplaceName, 24, out _, out _));
            Assert.IsFalse(_apps.IsOnCooldown(job.jobId, job.workplaceName, 25, out _, out _));

            UnityEngine.Object.DestroyImmediate(job);
        }

        [Test]
        public void SideJobManager_All12PatternedJobsAndBlockedBeforeDay4()
        {
            var day3Ctx = new SideJobContext { day = 3, dayOfWeek = "Sabtu", hour = 8, weather = WeatherCondition.Hujan };
            Assert.AreEqual(0, _sideJobs.GetEligibleSideJobs(day3Ctx).Count);

            var foundIds = new HashSet<string>();
            void Collect(SideJobContext c)
            {
                foreach (var o in _sideJobs.GetEligibleSideJobs(c)) foundIds.Add(o.sideJobId);
            }

            Collect(new SideJobContext { day = 6, dayOfWeek = "Sabtu", hour = 8, weather = WeatherCondition.Hujan, season = SeasonCondition.MusimPanen });
            Collect(new SideJobContext { day = 6, dayOfWeek = "Sabtu", hour = 20, weather = WeatherCondition.SetelahHujan });
            Collect(new SideJobContext { day = 7, dayOfWeek = "Minggu", hour = 12, weather = WeatherCondition.Panas });
            Collect(new SideJobContext { day = 7, dayOfWeek = "Minggu", hour = 8, weather = WeatherCondition.Cerah });
            Collect(new SideJobContext { day = 30, dayOfWeek = "Selasa", hour = 16, weather = WeatherCondition.SetelahHujanDeras, mechanicSkill = 25, designSkill = 25, academicSkill = 25, generalRelation = 30, buTiniRelation = 60 });

            Assert.AreEqual(12, foundIds.Count, $"Expected 12 unique patterned side jobs, got: {string.Join(", ", foundIds)}");
        }

        [Test]
        public void CourseAndExamManager_SixSessionsGrantsCertificate()
        {
            _economy.AddIncome(1, 500000, "Test", "Modal kursus");
            bool gotCert = false;
            for (int i = 1; i <= 6; i++)
            {
                _stats.ModifyEnergy(100f, "Reset test");
                _time.SleepUntilMorning();
                Assert.IsTrue(_courses.TryTakeCourseSession(SkillType.Memasak, out var o, out string err), err);
                if (o.certificateAwarded) gotCert = true;
            }

            Assert.IsTrue(gotCert);
            Assert.Contains("Kursus Masak Dasar", _cv.Profile.certificates);
        }

        [Test]
        public void AgendaManager_TriggersReminderOneHourBeforeAndMarksMissed()
        {
            string triggeredMsg = null;
            bool missed = false;
            _agenda.OnReminderTriggered += (e, m) => triggeredMsg = m;
            _agenda.OnAgendaMissed += e => missed = true;

            _agenda.AddEntry("shift_1", 2, 10, 4, "Shift Warung", AgendaCategory.Shift, 0, 30f, "Warung Bu Tini");
            _agenda.EvaluateAtTime(2, 8, 59);
            Assert.IsNull(triggeredMsg);

            _agenda.EvaluateAtTime(2, 9, 0);
            Assert.IsNotNull(triggeredMsg);

            _agenda.EvaluateAtTime(2, 14, 0);
            Assert.IsTrue(missed);
            Assert.AreEqual(47f, _shifts.GetWorkplaceReputation("Warung Bu Tini"), 0.01f);
        }

        [Test]
        public void Minigames_SequenceRouteAndResponseScoreProperly()
        {
            var seq = _root.AddComponent<SequenceMinigameController>();
            float seqFinal = -1f;
            seq.OnMinigameFinished += s => seqFinal = s;
            seq.StartWithTasks(new List<SequenceOrderTask> { new SequenceOrderTask("Test", false, "A", "B") });
            Assert.IsFalse(seq.SubmitStep("B"));
            Assert.IsTrue(seq.SubmitStep("A"));
            Assert.IsTrue(seq.SubmitStep("B"));
            Assert.Greater(seqFinal, 60f);

            var route = _root.AddComponent<RouteAndLoadMinigameController>();
            route.StartJob("kurir");
            Assert.IsTrue(route.TryLoadItem(0));
            Assert.IsTrue(route.DeliverToZone("Gang Utama"));

            var resp = _root.AddComponent<ResponseChoiceMinigameController>();
            float respFinal = -1f;
            resp.OnMinigameFinished += s => respFinal = s;
            resp.StartWithPrompts(ResponseChoiceMinigameController.BuildDefaultShopPrompts());
            for (int i = 0; i < 4; i++) resp.SubmitChoice(0);
            Assert.GreaterOrEqual(respFinal, 95f);
        }

        [Test]
        public void WorkShiftManager_AdvancedRequirementsAndFreelanceWageRange()
        {
            JobDefinitionSO designer = ScriptableObject.CreateInstance<JobDefinitionSO>();
            designer.jobId = "desainer_lepas";
            designer.displayName = "Desainer Lepas";
            designer.workplaceName = "Studio Percetakan";
            designer.baseWageRp = 90000;
            designer.maxWageRp = 250000;
            designer.mainSkill = SkillType.DesainKomputer;
            designer.minMainSkillLevel = 35;
            designer.requiresLaptop = true;
            designer.isAdvancedJob = true;

            Assert.IsFalse(_shifts.CanMeetAdvancedRequirements(designer, 0, false, false, false, out _));

            _stats.RestoreStatsState(100f, 100f, 90f, 40f, 10f, 0, 0, 0, false,
                new List<SkillRuntimeState> { new SkillRuntimeState { skillType = SkillType.DesainKomputer, level = 40, passedExamTier = 25 } });
            Assert.IsFalse(_shifts.CanMeetAdvancedRequirements(designer, 0, false, false, false, out _)); // missing laptop
            Assert.IsTrue(_shifts.CanMeetAdvancedRequirements(designer, 0, false, false, true, out _));

            ShiftOutcome outcome = _shifts.CompleteShift(designer, 95f);
            Assert.Greater(outcome.wageEarnedRp, 180000);
            UnityEngine.Object.DestroyImmediate(designer);
        }

        [Test]
        public void DreamsEndingsAndFreeMode_BusinessStagesAndEndingOrder()
        {
            var dreams = _root.AddComponent<DreamAndEndingManager>();
            dreams.ConfigureDependencies(_time, _stats, _economy, _cv);
            dreams.SetActiveDream(DreamType.KuliahMandiri);

            _stats.RestoreStatsState(100f, 100f, 80f, 40f, 10f, 0, 0, 0, false,
                new List<SkillRuntimeState>
                {
                    new SkillRuntimeState { skillType = SkillType.Akademik, level = 40, passedExamTier = 25 },
                    new SkillRuntimeState { skillType = SkillType.Memasak, level = 35, passedExamTier = 25 }
                });
            _economy.AddIncome(10, 500000, "Test", "Tabungan kuliah"); // total 1.000.000
            Assert.IsTrue(dreams.SubmitCollegeEntranceTest(75f));

            var eval30 = dreams.EvaluateMilestone(30, 50);
            Assert.AreEqual(100f, eval30.dreamProgress.overallPercent, 0.01f);

            var ending = dreams.ResolveEnding(50, 50f, 65f);
            Assert.AreEqual(EndingType.MimpiTercapai, ending.endingType);
            Assert.IsTrue(ending.freeModeUnlocked);
            Assert.IsTrue(dreams.EnterFreeMode());
            Assert.IsTrue(dreams.IsFreeModeActive);

            // Business stage 1 upgrade check (Warung 30% of 900k = 270k, skill 25)
            Assert.IsTrue(dreams.TryUpgradeBusinessStage(BusinessType.Warung, out _));
            Assert.AreEqual(1, dreams.GetBusinessStage(BusinessType.Warung));
            Assert.AreEqual(270000, dreams.GetBusinessPaidRp(BusinessType.Warung));
        }

        [Test]
        public void NpcAndEvents_EightNpcsTenEventsAnd14DayCooldown()
        {
            var npcs = _root.AddComponent<NpcRelationManager>();
            npcs.InitializeDefaultNpcs();
            Assert.AreEqual(8, npcs.GetAllNpcs().Count);
            Assert.IsTrue(npcs.TalkDaily("bu_tini", 1));
            Assert.IsFalse(npcs.TalkDaily("bu_tini", 1));
            Assert.AreEqual(27, npcs.GetRelation("bu_tini"));

            var events = _root.AddComponent<StoryEventManager>();
            events.ConfigureDependencies(_time, _stats, _economy, _shifts, npcs);
            Assert.AreEqual(10, events.AllEvents.Count);
            Assert.AreEqual(StoryChapter.Ujian, StoryEventManager.GetChapterForDay(40));

            StoryEventDefinition jonoEvent = events.GetEventById("jono_pinjam_100k");
            Assert.IsTrue(events.CanTriggerEvent(jonoEvent, 5, 10f));
            _time.RestoreTimeState(5, 8 * 60, false);
            Assert.IsTrue(events.ApplyChoice(jonoEvent, 0, out _)); // loan 100k
            Assert.AreEqual(400000, _economy.BalanceRp);
            Assert.IsFalse(events.CanTriggerEvent(jonoEvent, 12, 10f));
            Assert.IsTrue(events.CanTriggerEvent(jonoEvent, 19, 10f));
        }

        [Test]
        public void GameSettingsManager_PauseAndTextScaleClamp()
        {
            var settings = _root.AddComponent<GameSettingsManager>();
            var dish = _root.AddComponent<DishwashingMinigameController>();
            settings.ConfigureDependencies(_time, dish, null, null, null);

            settings.SetPaused(true);
            Assert.IsTrue(_time.IsPaused);
            settings.SetTextScale(9f);
            Assert.AreEqual(1.40f, settings.Settings.textScale, 0.001f);
            settings.SetRelaxedMinigameTimer(true);
            Assert.IsTrue(settings.Settings.relaxedMinigameTimer);
            settings.SetPaused(false);
        }

        private static void SetField(object target, string fieldName, object value)
        {
            var field = target.GetType().GetField(fieldName, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            Assert.IsNotNull(field, $"Field '{fieldName}' not found on {target.GetType().Name}");
            field.SetValue(target, value);
        }
    }
}
