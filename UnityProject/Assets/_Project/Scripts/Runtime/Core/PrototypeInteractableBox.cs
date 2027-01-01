using System;
using UnityEngine;

namespace LulusanBaru.Core
{
    public class PrototypeInteractableBox : MonoBehaviour, IInteractable
    {
        [SerializeField] private string prompt = "Tekan [E] untuk berinteraksi";
        [SerializeField] private string logMessage = "Interaksi placeholder berhasil.";

        public string InteractionPrompt => prompt;
        public bool CanInteract => true;

        public event Action<GameObject> OnInteracted;

        public void Configure(string newPrompt, string newLogMessage)
        {
            prompt = newPrompt;
            logMessage = newLogMessage;
        }

        public void Interact(GameObject interactor)
        {
            Debug.Log($"[LulusanBaru] {logMessage} (oleh {interactor.name})");
            OnInteracted?.Invoke(interactor);
        }
    }
}
