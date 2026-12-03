using UnityEngine;

namespace SunfallHaven.Interaction
{
    /// <summary>
    /// Interactive lever/button at the Lighthouse.
    /// Pressing E activates the lighthouse lights and unlocks the VictoryChest.
    /// </summary>
    public class LighthouseBeacon : MonoBehaviour, IInteractable
    {
        [Header("Interaction")]
        [SerializeField] private string activatePrompt = "Press E to activate Lighthouse";
        [SerializeField] private string activatedBannerText = "Lighthouse activated! Open the treasure chest!";

        [Header("Visuals & Lights")]
        [Tooltip("Optional lever/handle Transform that tilts when activated")]
        [SerializeField] private Transform leverHandle;
        [SerializeField] private Vector3 activatedLeverRotation = new Vector3(-45f, 0f, 0f);

        [Tooltip("Lights inside/on top of the lighthouse to turn ON when activated")]
        [SerializeField] private Light[] beaconLights;

        [Tooltip("Optional glowing object or beam at the top of the lighthouse")]
        [SerializeField] private GameObject beaconGlowObject;

        [Tooltip("Optional object to rotate continuously once activated (e.g. lighthouse Spot Light)")]
        [SerializeField] private Transform rotatingBeam;
        [SerializeField] private float beamRotateSpeed = 45f;

        public static event System.Action<string> OnAnyBeaconActivated;

        [SerializeField] private LighthouseCampfire requiredCampfire;
        public bool CampfireStillBurning => requiredCampfire != null && !requiredCampfire.IsOut;

        public bool IsActivated { get; private set; }

        private float bannerTimer;
        private GUIStyle bannerStyle;

        private void Awake()
        {
            if (GetComponentInChildren<Collider>(true) == null)
            {
                BoxCollider fallback = gameObject.AddComponent<BoxCollider>();
                fallback.size = new Vector3(1.5f, 2f, 1.5f);
                fallback.center = new Vector3(0f, 0.8f, 0f);
            }

            SetLightsState(false);
        }

        private void Update()
        {
            if (bannerTimer > 0f)
            {
                bannerTimer -= Time.deltaTime;
            }

            if (IsActivated && rotatingBeam != null)
            {
                rotatingBeam.Rotate(Vector3.up, beamRotateSpeed * Time.deltaTime, Space.World);
            }
        }

        public string GetInteractionPrompt(GameObject interactor)
        {
            if (CampfireStillBurning) return "Put out the campfire first";
            return IsActivated ? string.Empty : activatePrompt;
        }

        public bool CanInteract(GameObject interactor)
        {
            return !IsActivated && !CampfireStillBurning;
        }

        public void Interact(GameObject interactor)
        {
            if (!CanInteract(interactor))
            {
                return;
            }

            IsActivated = true;
            SetLightsState(true);

            if (leverHandle != null)
            {
                leverHandle.localRotation = Quaternion.Euler(activatedLeverRotation);
            }

            if (OnAnyBeaconActivated != null)
            {
                OnAnyBeaconActivated.Invoke(activatedBannerText);
            }
            else
            {
                bannerTimer = 3f;
            }
            Debug.Log("[Lighthouse] Beacon activated!");
        }

        private void SetLightsState(bool active)
        {
            if (beaconLights != null)
            {
                foreach (Light l in beaconLights)
                {
                    if (l != null) l.enabled = active;
                }
            }

            if (beaconGlowObject != null)
            {
                beaconGlowObject.SetActive(active);
            }
        }

        private void OnGUI()
        {
            if (bannerTimer <= 0f || string.IsNullOrEmpty(activatedBannerText))
            {
                return;
            }

            if (bannerStyle == null)
            {
                bannerStyle = new GUIStyle(GUI.skin.box)
                {
                    fontSize = 20,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter
                };
                bannerStyle.normal.textColor = new Color(1f, 0.9f, 0.4f);
            }

            Rect rect = new Rect((Screen.width - 520f) * 0.5f, 50f, 520f, 44f);
            GUI.Box(rect, activatedBannerText, bannerStyle);
        }
    }
}
