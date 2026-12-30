using UnityEngine;

namespace LulusanBaru.Core
{
    public class PrototypeInteractableBox : MonoBehaviour, IInteractable
    {
        [SerializeField] private string prompt = "Tekan [E] untuk berinteraksi";
        [SerializeField] private string logMessage = "Interaksi placeholder berhasil.";

        public string InteractionPrompt => prompt;
        public bool CanInteract => true;

        public void Configure(string newPrompt, string newLogMessage)
        {
            prompt = newPrompt;
            logMessage = newLogMessage;
        }

        public void Interact(GameObject interactor)
        {
            Debug.Log($"[LulusanBaru] {logMessage} (oleh {interactor.name})");
        }
    }

    public class PrototypeSandboxBootstrap : MonoBehaviour
    {
        [SerializeField] private bool spawnIfNoPlayerFound = true;

        private void Start()
        {
            if (!spawnIfNoPlayerFound || FindFirstObjectByType<PlayerMovementController>() != null)
            {
                return;
            }

            // Ground plane (20m x 20m)
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Placeholder_Ground";
            ground.transform.localScale = new Vector3(2f, 1f, 2f);

            // Placeholder MC (1.75m height, 0.32m radius per P06)
            var player = new GameObject("Placeholder_MC");
            player.transform.position = new Vector3(0f, 0.1f, 0f);
            var cc = player.AddComponent<CharacterController>();
            cc.height = 1.75f;
            cc.radius = 0.32f;
            cc.center = new Vector3(0f, 0.875f, 0f);

            var visual = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            visual.name = "MC_Visual_Placeholder";
            visual.transform.SetParent(player.transform, false);
            visual.transform.localPosition = new Vector3(0f, 0.875f, 0f);
            visual.transform.localScale = new Vector3(0.64f, 0.875f, 0.64f);
            Destroy(visual.GetComponent<Collider>());

            var movement = player.AddComponent<PlayerMovementController>();

            Camera mainCam = Camera.main;
            if (mainCam == null)
            {
                var camObj = new GameObject("Main Camera");
                camObj.tag = "MainCamera";
                mainCam = camObj.AddComponent<Camera>();
            }

            var camController = mainCam.GetComponent<ThirdPersonCameraController>();
            if (camController == null)
            {
                camController = mainCam.gameObject.AddComponent<ThirdPersonCameraController>();
            }

            camController.SetTarget(player.transform);
            movement.SetCameraTransform(mainCam.transform);

            // Placeholder interactable props (Kasur Kos & Pintu Warung)
            SpawnProp("Placeholder_KasurKos", new Vector3(-3f, 0.4f, 3f), new Vector3(1.2f, 0.6f, 2.0f),
                "Tekan [E] untuk Tidur (Lompat ke 06.00)", "MC tidur di kasur kos.");
            SpawnProp("Placeholder_PintuWarung", new Vector3(3f, 1.05f, 3f), new Vector3(1.0f, 2.1f, 0.2f),
                "Tekan [E] untuk Masuk Warung Bu Tini", "MC berinteraksi dengan pintu Warung Bu Tini.");
        }

        private static void SpawnProp(string propName, Vector3 pos, Vector3 scale, string prompt, string message)
        {
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = propName;
            box.transform.position = pos;
            box.transform.localScale = scale;
            var interactable = box.AddComponent<PrototypeInteractableBox>();
            interactable.Configure(prompt, message);
        }
    }
}
