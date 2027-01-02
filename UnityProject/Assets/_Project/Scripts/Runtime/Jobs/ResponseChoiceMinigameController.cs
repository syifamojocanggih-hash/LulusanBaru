using System;
using System.Collections.Generic;
using UnityEngine;

namespace LulusanBaru.Jobs
{
    [Serializable]
    public class CustomerResponsePrompt
    {
        public string situationText;
        public string[] choices;
        public float[] choiceScores; // 0..100

        public CustomerResponsePrompt(string situationText, string[] choices, float[] choiceScores)
        {
            this.situationText = situationText;
            this.choices = choices;
            this.choiceScores = choiceScores;
        }
    }

    /// <summary>
    /// P18 / GDD 6.3 — Pola minigame Pilih Respons (Penjaga Toko, Desain, Tutor Les).
    /// </summary>
    public class ResponseChoiceMinigameController : MonoBehaviour
    {
        [SerializeField] private float basePromptTimerSeconds = 20f;
        [SerializeField] private bool relaxedTimerAccessibility;

        private readonly List<CustomerResponsePrompt> _prompts = new List<CustomerResponsePrompt>();
        private bool _isRunning;
        private int _promptIndex;
        private float _timerRemaining;
        private float _scoreSum;
        private int _answeredCount;

        public bool IsRunning => _isRunning;
        public int CurrentPromptIndex => _promptIndex;
        public int TotalPrompts => _prompts.Count;
        public CustomerResponsePrompt ActivePrompt => (_promptIndex >= 0 && _promptIndex < _prompts.Count) ? _prompts[_promptIndex] : null;
        public float CurrentScore0To100 => _answeredCount == 0 ? 75f : Mathf.Clamp(_scoreSum / _answeredCount, 0f, 100f);

        public event Action<CustomerResponsePrompt> OnPromptShown;
        public event Action<float> OnPromptAnswered;
        public event Action<float> OnMinigameFinished;

        public void SetRelaxedTimer(bool enabled) => relaxedTimerAccessibility = enabled;

        public void StartWithPrompts(IReadOnlyList<CustomerResponsePrompt> prompts)
        {
            _prompts.Clear();
            if (prompts != null) _prompts.AddRange(prompts);
            if (_prompts.Count == 0) _prompts.AddRange(BuildDefaultShopPrompts());

            _isRunning = true;
            _promptIndex = 0;
            _scoreSum = 0f;
            _answeredCount = 0;
            ShowCurrent();
        }

        private void Update()
        {
            if (!_isRunning) return;
            _timerRemaining -= Time.deltaTime;
            if (_timerRemaining <= 0f)
            {
                SubmitChoice(-1); // Timeout = skor 20
            }
        }

        public void SubmitChoice(int optionIndex)
        {
            CustomerResponsePrompt prompt = ActivePrompt;
            if (!_isRunning || prompt == null) return;

            float earned = 20f;
            if (optionIndex >= 0 && optionIndex < prompt.choiceScores.Length)
            {
                earned = Mathf.Clamp(prompt.choiceScores[optionIndex], 0f, 100f);
            }

            _scoreSum += earned;
            _answeredCount++;
            OnPromptAnswered?.Invoke(earned);

            _promptIndex++;
            if (_promptIndex >= _prompts.Count)
            {
                _isRunning = false;
                OnMinigameFinished?.Invoke(CurrentScore0To100);
                return;
            }
            ShowCurrent();
        }

        private void ShowCurrent()
        {
            _timerRemaining = basePromptTimerSeconds * (relaxedTimerAccessibility ? 1.5f : 1f);
            OnPromptShown?.Invoke(ActivePrompt);
        }

        public static List<CustomerResponsePrompt> BuildDefaultShopPrompts() => new List<CustomerResponsePrompt>
        {
            new CustomerResponsePrompt(
                "Pelanggan bingung mencari saus sambal botol kecil.",
                new[] { "Antar langsung ke rak bumbu sambil senyum", "Tunjuk arah rak belakang", "Bilang mungkin habis" },
                new[] { 100f, 60f, 25f }),
            new CustomerResponsePrompt(
                "Harga di rak beda Rp2.000 dengan layar kasir.",
                new[] { "Minta maaf, cek label, dan bantu panggil supervisor", "Suruh bayar harga kasir saja", "Biarkan pelanggan pergi" },
                new[] { 100f, 45f, 15f }),
            new CustomerResponsePrompt(
                "Antrean mulai panjang saat jam pulang kantor.",
                new[] { "Fokus scan rapi dan sapa singkat tiap pelanggan", "Scan asal cepat tanpa cek kembalian", "Istirahat sebentar" },
                new[] { 95f, 40f, 10f }),
            new CustomerResponsePrompt(
                "Ada pelanggan lansia membawa belanjaan berat.",
                new[] { "Bantu masukkan ke kantong dan tawarkan pegang sampai pintu", "Berikan kantong tipis saja", "Diam saja" },
                new[] { 100f, 55f, 20f })
        };
    }
}
