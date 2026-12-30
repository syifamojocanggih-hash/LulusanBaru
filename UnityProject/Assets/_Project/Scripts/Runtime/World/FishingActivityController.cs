using System;
using UnityEngine;
using LulusanBaru.Core;
using LulusanBaru.Economy;
using LulusanBaru.Stats;
using LulusanBaru.TimeSystem;

namespace LulusanBaru.World
{
    [Serializable]
    public struct FishCatchResult
    {
        public string fishName;
        public int sellValueRp;
        public bool canBeCooked;
    }

    /// <summary>
    /// P14 — Kegiatan Memancing di Sungai (GDD 6.5): 2 jam game, Stres -8, ikan bisa dijual atau dimasak.
    /// </summary>
    public class FishingActivityController : MonoBehaviour, IInteractable
    {
        private static readonly FishCatchResult[] CatchPool =
        {
            new FishCatchResult { fishName = "Ikan Lele", sellValueRp = 15000, canBeCooked = true },
            new FishCatchResult { fishName = "Ikan Nila", sellValueRp = 20000, canBeCooked = true },
            new FishCatchResult { fishName = "Ikan Gurame", sellValueRp = 32000, canBeCooked = true },
            new FishCatchResult { fishName = "Ikan Wader", sellValueRp = 10000, canBeCooked = true }
        };

        [SerializeField] private GameTimeManager timeManager;
        [SerializeField] private CharacterStatsManager statsManager;
        [SerializeField] private EconomyManager economyManager;
        [SerializeField] private float activityHours = 2f;
        [SerializeField] private float stressRelief = 8f;
        [SerializeField] private float biteWindowSeconds = 2.5f;

        private bool _isWaitingForBite;
        private bool _isBiting;
        private float _stateTimer;

        public string InteractionPrompt => _isWaitingForBite || _isBiting
            ? "Tekan [E] untuk Tarik Pancing!"
            : "Tekan [E] untuk Memancing (2 Jam, Stres -8)";
        public bool CanInteract => true;
        public bool IsBiting => _isBiting;

        public event Action OnLineCast;
        public event Action OnFishBiting;
        public event Action<FishCatchResult> OnFishCaught;
        public event Action OnFishingMissed;

        public void Interact(GameObject interactor)
        {
            if (!_isWaitingForBite && !_isBiting)
            {
                CastLine();
            }
            else
            {
                TryReelIn();
            }
        }

        public void CastLine()
        {
            _isWaitingForBite = true;
            _isBiting = false;
            _stateTimer = UnityEngine.Random.Range(1.5f, 3.5f);
            OnLineCast?.Invoke();
        }

        private void Update()
        {
            if (_isWaitingForBite)
            {
                _stateTimer -= Time.deltaTime;
                if (_stateTimer <= 0f)
                {
                    _isWaitingForBite = false;
                    _isBiting = true;
                    _stateTimer = biteWindowSeconds;
                    OnFishBiting?.Invoke();
                }
            }
            else if (_isBiting)
            {
                _stateTimer -= Time.deltaTime;
                if (_stateTimer <= 0f)
                {
                    _isBiting = false;
                    CompleteFishingSession(caught: false);
                    OnFishingMissed?.Invoke();
                }
            }
        }

        public void TryReelIn()
        {
            if (_isBiting)
            {
                _isBiting = false;
                FishCatchResult catchResult = CatchPool[UnityEngine.Random.Range(0, CatchPool.Length)];
                CompleteFishingSession(caught: true);
                OnFishCaught?.Invoke(catchResult);
            }
            else if (_isWaitingForBite)
            {
                _isWaitingForBite = false;
                CompleteFishingSession(caught: false);
                OnFishingMissed?.Invoke();
            }
        }

        public void SellFish(FishCatchResult fish)
        {
            if (economyManager != null && fish.sellValueRp > 0)
            {
                int day = timeManager != null ? timeManager.CurrentDay : 1;
                economyManager.AddIncome(day, fish.sellValueRp, "Memancing", $"Jual {fish.fishName}");
            }
        }

        public void CookFish(FishCatchResult fish)
        {
            if (!fish.canBeCooked || statsManager == null) return;
            statsManager.AddSkillXp(SkillType.Memasak, XpSourceType.SelfPractice, 4f, $"Masak {fish.fishName}");
            statsManager.ModifyHealth(1f, $"Makan hasil pancing ({fish.fishName})");
        }

        private void CompleteFishingSession(bool caught)
        {
            if (timeManager != null) timeManager.AdvanceHours(activityHours);
            if (statsManager != null)
            {
                statsManager.ModifyStress(-stressRelief, caught ? "Memancing (dapat ikan)" : "Memancing santai");
            }
        }
    }
}
