using UnityEngine;

namespace SunfallHaven.Interaction
{
    /// <summary>
    /// Interactive lever/button at the Lighthouse.
    /// Requires campfire extinguished, Island1 palms cut, and Island2 pines cut before activation.
    /// Pressing E activates the lighthouse lights and unlocks Island 3 / VictoryChest.
    /// </summary>
    public class LighthouseBeacon : MonoBehaviour, IInteractable
    {
        [Header("Interaction")]
        [SerializeField] private string activatePrompt = "Press E to activate Lighthouse";
        [SerializeField] private string activatedBannerText = "Lighthouse activated! Cross to Island 3 and open the chest!";

        [Header("Prerequisites")]
        [SerializeField] private LighthouseCampfire requiredCampfire;
        [SerializeField] private string island1TreeGroup = "Island1";
        [SerializeField] private string island2TreeGroup = "Island2";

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

            if (requiredCampfire == null)
            {
                requiredCampfire = FindFirstObjectByType<LighthouseCampfire>();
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

        public bool AreIsland1TasksDone()
        {
            if (CampfireStillBurning) return false;
            CuttableTree.GetGroupProgress(island1TreeGroup, out int cut, out int total);
            return total == 0 || cut >= total;
        }

        public bool AreIsland2TreesDone(out int cut, out int total)
        {
            CuttableTree.GetGroupProgress(island2TreeGroup, out cut, out total);
            return total == 0 || cut >= total;
        }

        public bool ArePrerequisitesMet()
        {
            return AreIsland1TasksDone() && AreIsland2TreesDone(out _, out _);
        }

        public string GetInteractionPrompt(GameObject interactor)
        {
            if (IsActivated)
            {
                return string.Empty;
            }

            if (CampfireStillBurning)
            {
                return "Put out the campfire first";
            }

            CuttableTree.GetGroupProgress(island1TreeGroup, out int cut1, out int total1);
            if (total1 > 0 && cut1 < total1)
            {
                return $"Cut all palms on Island 1 first ({cut1}/{total1})";
            }

            if (!AreIsland2TreesDone(out int cut2, out int total2))
            {
                return $"Cut all pines on Island 2 first ({cut2}/{total2})";
            }

            return activatePrompt;
        }

        public bool CanInteract(GameObject interactor)
        {
            return !IsActivated && ArePrerequisitesMet();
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
