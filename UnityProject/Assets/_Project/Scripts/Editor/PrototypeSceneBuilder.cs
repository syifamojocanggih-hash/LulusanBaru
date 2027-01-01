using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using LulusanBaru.Core;
using LulusanBaru.CV;
using LulusanBaru.Economy;
using LulusanBaru.Jobs;
using LulusanBaru.Save;
using LulusanBaru.Stats;
using LulusanBaru.TimeSystem;
using LulusanBaru.World;

namespace LulusanBaru.Editor
{
    public static class PrototypeSceneBuilder
    {
        private const string DataRoot = "Assets/_Project/Data";
        private const string JobsDir = "Assets/_Project/Data/Jobs";
        private const string ScenePath = "Assets/_Project/Scenes/Prototype_Playtest.unity";

        [MenuItem("Lulusan Baru/Build Prototype Playtest Scene")]
        public static void BuildAll()
        {
            EnsureFolder(DataRoot);
            EnsureFolder(JobsDir);
            EnsureFolder("Assets/_Project/Scenes");

            TimeConfigSO timeConfig = GetOrCreateAsset<TimeConfigSO>($"{DataRoot}/TimeConfig.asset");
            StatsBalanceConfigSO statsConfig = GetOrCreateAsset<StatsBalanceConfigSO>($"{DataRoot}/StatsBalanceConfig.asset");
            EconomyConfigSO economyConfig = GetOrCreateAsset<EconomyConfigSO>($"{DataRoot}/EconomyConfig.asset");

            List<JobDefinitionSO> entryJobs = CreateEntryJobAssets();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            // Ground plane (24m x 24m)
            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Placeholder_Ground";
            ground.transform.position = Vector3.zero;
            ground.transform.localScale = new Vector3(2.4f, 1f, 2.4f);

            // Placeholder MC (1.75m height, 0.32m radius per P06)
            GameObject player = new GameObject("Placeholder_MC");
            player.transform.position = new Vector3(0f, 0.05f, 0f);
            CharacterController cc = player.AddComponent<CharacterController>();
            cc.height = 1.75f;
            cc.radius = 0.32f;
            cc.center = new Vector3(0f, 0.875f, 0f);

            GameObject visual = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            visual.name = "MC_Visual_Placeholder";
            visual.transform.SetParent(player.transform, false);
            visual.transform.localPosition = new Vector3(0f, 0.875f, 0f);
            visual.transform.localScale = new Vector3(0.64f, 0.875f, 0.64f);
            Object.DestroyImmediate(visual.GetComponent<Collider>());

            PlayerMovementController movement = player.AddComponent<PlayerMovementController>();

            Camera mainCam = Camera.main;
            if (mainCam == null)
            {
                GameObject camObj = new GameObject("Main Camera");
                camObj.tag = "MainCamera";
                mainCam = camObj.AddComponent<Camera>();
            }
            ThirdPersonCameraController camCtrl = mainCam.gameObject.AddComponent<ThirdPersonCameraController>();
            SetRef(camCtrl, "target", player.transform);
            SetRef(movement, "cameraTransform", mainCam.transform);

            // Managers root
            GameObject managers = new GameObject("_Managers");
            GameTimeManager timeMgr = managers.AddComponent<GameTimeManager>();
            CharacterStatsManager statsMgr = managers.AddComponent<CharacterStatsManager>();
            EconomyManager econMgr = managers.AddComponent<EconomyManager>();
            WorkShiftManager shiftMgr = managers.AddComponent<WorkShiftManager>();
            DishwashingMinigameController dishMinigame = managers.AddComponent<DishwashingMinigameController>();
            SideJobManager sideJobMgr = managers.AddComponent<SideJobManager>();
            AutoCVManager cvMgr = managers.AddComponent<AutoCVManager>();
            JobApplicationManager appMgr = managers.AddComponent<JobApplicationManager>();
            SimplePhoneController phoneCtrl = managers.AddComponent<SimplePhoneController>();
            SaveLoadManager saveMgr = managers.AddComponent<SaveLoadManager>();
            CourseAndExamManager courseMgr = managers.AddComponent<CourseAndExamManager>();
            AgendaManager agendaMgr = managers.AddComponent<AgendaManager>();
            GameLoopCoordinator coordinator = managers.AddComponent<GameLoopCoordinator>();
            PrototypePlaytestHUD hud = managers.AddComponent<PrototypePlaytestHUD>();

            SetRef(timeMgr, "config", timeConfig);
            SetRef(statsMgr, "config", statsConfig);
            SetRef(econMgr, "config", economyConfig);
            SetRef(econMgr, "statsManager", statsMgr);

            SetRef(shiftMgr, "timeManager", timeMgr);
            SetRef(shiftMgr, "statsManager", statsMgr);

            SetRef(sideJobMgr, "timeManager", timeMgr);
            SetRef(sideJobMgr, "statsManager", statsMgr);
            SetRef(sideJobMgr, "economyManager", econMgr);

            SetRef(cvMgr, "shiftManager", shiftMgr);

            SetRef(appMgr, "timeManager", timeMgr);
            SetRef(appMgr, "statsManager", statsMgr);
            SetRef(appMgr, "economyManager", econMgr);
            SetRef(appMgr, "shiftManager", shiftMgr);
            SetRef(appMgr, "cvManager", cvMgr);

            SetRef(phoneCtrl, "playerMovement", movement);
            SetRef(phoneCtrl, "cameraController", camCtrl);
            SetRef(phoneCtrl, "timeManager", timeMgr);
            SetRef(phoneCtrl, "cvManager", cvMgr);
            SetRef(phoneCtrl, "economyManager", econMgr);
            SetObjectList(phoneCtrl, "listedJobs", entryJobs);

            SetRef(saveMgr, "timeManager", timeMgr);
            SetRef(saveMgr, "statsManager", statsMgr);
            SetRef(saveMgr, "economyManager", econMgr);
            SetRef(saveMgr, "shiftManager", shiftMgr);
            SetRef(saveMgr, "cvManager", cvMgr);
            SetBool(saveMgr, "autosaveOnSleep", false);

            SetRef(courseMgr, "timeManager", timeMgr);
            SetRef(courseMgr, "statsManager", statsMgr);
            SetRef(courseMgr, "economyManager", econMgr);
            SetRef(courseMgr, "cvManager", cvMgr);

            SetRef(agendaMgr, "timeManager", timeMgr);
            SetRef(agendaMgr, "sideJobManager", sideJobMgr);
            SetRef(agendaMgr, "shiftManager", shiftMgr);

            SetRef(coordinator, "timeManager", timeMgr);
            SetRef(coordinator, "statsManager", statsMgr);
            SetRef(coordinator, "economyManager", econMgr);
            SetRef(coordinator, "shiftManager", shiftMgr);
            SetRef(coordinator, "dishwashingMinigame", dishMinigame);
            SetRef(coordinator, "sideJobManager", sideJobMgr);
            SetRef(coordinator, "cvManager", cvMgr);
            SetRef(coordinator, "applicationManager", appMgr);
            SetRef(coordinator, "phoneController", phoneCtrl);
            SetRef(coordinator, "saveLoadManager", saveMgr);
            SetRef(coordinator, "courseManager", courseMgr);
            SetRef(coordinator, "agendaManager", agendaMgr);
            if (entryJobs.Count > 0)
            {
                SetRef(coordinator, "defaultDishwashingJob", entryJobs[0]);
            }

            SetRef(hud, "coordinator", coordinator);
            SetRef(hud, "playerMovement", movement);
            SetRef(hud, "cameraController", camCtrl);

            // Placeholder world interactables
            SpawnInteractable("Placeholder_KasurKos", new Vector3(-4f, 0.35f, 4f), new Vector3(1.2f, 0.7f, 2.0f),
                "Tekan [E] - Kasur Kos (Tidur lewat [F1])", "Interaksi Kasur Kos Bu Ratmi.");
            SpawnInteractable("Placeholder_WarungBuTini", new Vector3(4f, 1.05f, 4f), new Vector3(2.4f, 2.1f, 0.4f),
                "Tekan [E] - Warung Makan Bu Tini", "Interaksi Warung Makan Bu Tini.");
            SpawnInteractable("Placeholder_BalaiKursus", new Vector3(0f, 1.1f, 7f), new Vector3(3.0f, 2.2f, 0.4f),
                "Tekan [E] - Balai Kursus (Kursus & Ujian lewat [F1])", "Interaksi Balai Kursus Kota Sumberasri.");

            GameObject river = GameObject.CreatePrimitive(PrimitiveType.Cube);
            river.name = "Placeholder_SungaiMemancing";
            river.transform.position = new Vector3(-6f, 0.25f, -3f);
            river.transform.localScale = new Vector3(3.0f, 0.5f, 1.6f);
            FishingActivityController fishing = river.AddComponent<FishingActivityController>();
            SetRef(fishing, "timeManager", timeMgr);
            SetRef(fishing, "statsManager", statsMgr);
            SetRef(fishing, "economyManager", econMgr);

            EditorSceneManager.SaveScene(scene, ScenePath);
            AddSceneToBuildSettings(ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log($"[LulusanBaru] Prototype scene & ScriptableObjects built at {ScenePath}");
        }

        public static void BuildAllFromCLI()
        {
            BuildAll();
        }

        private static List<JobDefinitionSO> CreateEntryJobAssets()
        {
            var defs = new[]
            {
                ("Job_01_CuciPiring", "cuci_piring", "Cuci Piring", "Warung Makan Bu Tini", 70000, 30f, SkillType.Memasak, SkillType.Ketelitian, MinigamePattern.Sortir, 0, 0, false, false),
                ("Job_02_Kurir", "kurir", "Kurir", "Pangkalan Kurir Jono", 85000, 40f, SkillType.Ketelitian, SkillType.Komunikasi, MinigamePattern.RuteDanBeban, 0, 0, true, false),
                ("Job_03_KuliAngkut", "kuli_angkut", "Kuli Angkut Pasar", "Pasar Koh Aan", 95000, 50f, SkillType.Ketelitian, SkillType.Komunikasi, MinigamePattern.RuteDanBeban, 0, 35, false, false),
                ("Job_04_PenjagaToko", "penjaga_toko", "Penjaga Toko", "Minimarket", 65000, 25f, SkillType.Komunikasi, SkillType.Ketelitian, MinigamePattern.Sortir, 0, 0, false, false),
                ("Job_05_SebarBrosur", "sebar_brosur", "Sebar Brosur", "Pangkalan Kurir Jono", 60000, 30f, SkillType.Komunikasi, SkillType.Ketelitian, MinigamePattern.RuteDanBeban, 0, 0, false, false),
                ("Job_06_BantuBengkel", "bantu_bengkel", "Bantu Bengkel", "Bengkel Pak Darto", 65000, 35f, SkillType.Mekanik, SkillType.Ketelitian, MinigamePattern.Urutan, 0, 0, false, false),
                ("Job_07_JagaFotokopi", "jaga_fotokopi", "Jaga Fotokopi", "Percetakan Mbak Sekar", 65000, 25f, SkillType.DesainKomputer, SkillType.Ketelitian, MinigamePattern.Sortir, 0, 0, false, false),
                ("Job_08_JagaTamanBaca", "jaga_taman_baca", "Jaga Taman Baca", "Balai Kursus Kak Bimo", 60000, 20f, SkillType.Akademik, SkillType.Komunikasi, MinigamePattern.PilihRespons, 0, 0, false, false)
            };

            var list = new List<JobDefinitionSO>(defs.Length);
            foreach (var d in defs)
            {
                string path = $"{JobsDir}/{d.Item1}.asset";
                JobDefinitionSO job = GetOrCreateAsset<JobDefinitionSO>(path);
                job.jobId = d.Item2;
                job.displayName = d.Item3;
                job.workplaceName = d.Item4;
                job.baseWageRp = d.Item5;
                job.baseEnergyCost = d.Item6;
                job.shiftDurationHours = 4f;
                job.mainSkill = d.Item7;
                job.subSkill = d.Item8;
                job.minigamePattern = d.Item9;
                job.minMainSkillLevel = d.Item10;
                job.minPhysique = d.Item11;
                job.requiresBicycle = d.Item12;
                job.requiresLaptop = d.Item13;
                job.isAdvancedJob = false;
                EditorUtility.SetDirty(job);
                list.Add(job);
            }
            return list;
        }

        private static T GetOrCreateAsset<T>(string path) where T : ScriptableObject
        {
            T existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing != null) return existing;
            T created = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(created, path);
            return created;
        }

        private static void SpawnInteractable(string objName, Vector3 pos, Vector3 scale, string prompt, string message)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = objName;
            go.transform.position = pos;
            go.transform.localScale = scale;
            PrototypeInteractableBox box = go.AddComponent<PrototypeInteractableBox>();
            box.Configure(prompt, message);
        }

        private static void SetRef(Object target, string fieldName, Object value)
        {
            SerializedObject so = new SerializedObject(target);
            SerializedProperty prop = so.FindProperty(fieldName);
            if (prop != null)
            {
                prop.objectReferenceValue = value;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void SetBool(Object target, string fieldName, bool value)
        {
            SerializedObject so = new SerializedObject(target);
            SerializedProperty prop = so.FindProperty(fieldName);
            if (prop != null)
            {
                prop.boolValue = value;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void SetObjectList<T>(Object target, string fieldName, List<T> items) where T : Object
        {
            SerializedObject so = new SerializedObject(target);
            SerializedProperty prop = so.FindProperty(fieldName);
            if (prop != null)
            {
                prop.arraySize = items.Count;
                for (int i = 0; i < items.Count; i++)
                {
                    prop.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
                }
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void AddSceneToBuildSettings(string scenePath)
        {
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            foreach (var s in scenes)
            {
                if (s.path == scenePath) return;
            }
            scenes.Add(new EditorBuildSettingsScene(scenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        private static void EnsureFolder(string assetPath)
        {
            if (AssetDatabase.IsValidFolder(assetPath)) return;
            string parent = Path.GetDirectoryName(assetPath)?.Replace('\\', '/');
            string folderName = Path.GetFileName(assetPath);
            if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent))
            {
                EnsureFolder(parent);
            }
            AssetDatabase.CreateFolder(parent, folderName);
        }
    }
}
