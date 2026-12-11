using SunfallHaven.Core;
using UnityEngine;
using UnityEngine.AI;

namespace SunfallHaven.Environment
{
    public sealed class JunglePredatorAudio : MonoBehaviour
    {
        private struct Paw
        {
            public Transform bone;
            public float previous, peak;
        }

        private readonly Paw[] paws = new Paw[4];
        private Animator animator;
        private NavMeshAgent agent;
        private AudioClip step;
        private AudioSource feet, voice, bite;
        private double nextCall, nextStep;
        private float modelHeight;
        private bool finishing;
        public bool AttackPlaying => bite && bite.isPlaying;
        private bool paused, tracking;
        private static readonly int Walk = Animator.StringToHash("Base Layer.Walk");
        private static readonly int Run = Animator.StringToHash("Base Layer.Run");

        public void Initialize(Animator rig, NavMeshAgent navigation, bool wolf)
        {
            var bank = Resources.Load<JungleSoundBank>("JungleSoundBank");
            if (!bank)
            {
                Debug.LogError("[Jungle] Missing JungleSoundBank.", this);
                enabled = false;
                return;
            }
            agent = navigation;
            animator = rig;
            step = wolf ? bank.wolfStep : bank.bearStep;
            feet = NewSource(6f, 48f);
            voice = NewSource(13f, 125f);
            bite = NewSource(16f, 85f);
            bite.priority = 16;
            voice.clip = wolf ? bank.wolfVoice : bank.bearVoice;
            bite.clip = wolf ? bank.wolfAttack : bank.bearAttack;
            if (bite.clip && bite.clip.loadState == AudioDataLoadState.Unloaded) bite.clip.LoadAudioData();
            ApplyVolume(SettingsManager.Current);
            if (!rig) return;
            // Track the same animated pose even when the predator is just outside the camera.
            rig.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            string[] names = wolf
                ? new[] { "Bip01 L Toe0", "Bip01 R Toe0", "Bip01 L Hand", "Bip01 R Hand" }
                : new[] { "MiddleToe1_L", "MiddleToe1_R", "MiddleFinger1_L", "MiddleFinger1_R" };
            foreach (Transform bone in rig.GetComponentsInChildren<Transform>(true))
            {
                int i = System.Array.IndexOf(names, bone.name);
                if (i >= 0) paws[i].bone = bone;
            }
            modelHeight = agent.height;
        }

        private AudioSource NewSource(float near, float far)
        {
            AudioSource source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = false;
            source.spatialBlend = 1f;
            source.dopplerLevel = 0f;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = near;
            source.maxDistance = far;
            return source;
        }

        private void OnEnable() => SettingsManager.Changed += ApplyVolume;
        private void OnDisable() => SettingsManager.Changed -= ApplyVolume;

        private void ApplyVolume(GameSettings s)
        {
            if (!feet) return;
            // These three sources use the listener directly, even in a menu with a mixer.
            float gain = s.sfxVolume * (SettingsManager.UsesMixer ? s.masterVolume : 1f);
            feet.volume = 0.65f * gain;
            voice.volume = 0.70f * gain;
            bite.volume = gain;
        }

        public void PlayAttack()
        {
            if (!bite || !bite.clip || bite.isPlaying) return;
            feet.Stop();
            voice.Stop();
            bite.timeSamples = 0;
            bite.Play();
        }

        public void FinishAttack()
        {
            finishing = true;
            if (paused && bite) bite.UnPause();
            if (feet) feet.Stop();
            if (voice) voice.Stop();
        }

        public void ResetToStart(bool wolf)
        {
            if (!feet) return;
            feet.Stop();
            voice.Stop();
            bite.Stop();
            finishing = paused = tracking = false;
            nextStep = 0;
            nextCall = Time.timeAsDouble + (wolf ? 3.0 : 10.5);
        }

        private void LateUpdate()
        {
            if (!feet || finishing) return;
            bool freeze = Time.timeScale <= 0f || SceneLoader.IsLoading;
            if (freeze != paused)
            {
                paused = freeze;
                if (freeze) { feet.Pause(); voice.Pause(); bite.Pause(); }
                else { feet.UnPause(); voice.UnPause(); bite.UnPause(); }
                tracking = false;
            }
            if (freeze || bite.isPlaying) return;
            double now = Time.timeAsDouble;
            if (now >= nextCall)
            {
                if (voice.clip) voice.Play();
                nextCall += 15.0 * (1.0 + System.Math.Floor((now - nextCall) / 15.0));
            }
            if (!animator || agent.velocity.sqrMagnitude < 0.12f)
            {
                tracking = false;
                return;
            }
            var pose = animator.IsInTransition(0) ? animator.GetNextAnimatorStateInfo(0) : animator.GetCurrentAnimatorStateInfo(0);
            if (pose.fullPathHash != Walk && pose.fullPathHash != Run)
            {
                tracking = false;
                return;
            }
            SampleContacts(now);
        }

        private void SampleContacts(double now)
        {
            float lowest = float.PositiveInfinity;
            for (int i = 0; i < paws.Length; i++)
                if (paws[i].bone) lowest = Mathf.Min(lowest, paws[i].bone.position.y - transform.position.y);

            bool contact = false;
            for (int i = 0; i < paws.Length; i++)
            {
                ref Paw paw = ref paws[i];
                if (!paw.bone) continue;
                float y = paw.bone.position.y - transform.position.y;
                if (!tracking) paw.peak = y;
                paw.peak = Mathf.Max(paw.peak, y);
                // A lifted paw has descended and just stopped falling near the support plane.
                // Using the pose means clip speed and gait changes alter the sound timing directly.
                if (tracking && paw.peak - y > modelHeight * 0.025f &&
                    y >= paw.previous - modelHeight * 0.05f * Time.deltaTime)
                {
                    if (y <= lowest + modelHeight * 0.15f) contact = true;
                    paw.peak = y;
                }
                paw.previous = y;
            }
            tracking = true;
            // Simultaneous contacts produce one impact rather than doubling its loudness.
            if (contact && now >= nextStep && step)
            {
                feet.PlayOneShot(step);
                nextStep = now + 0.055;
            }
        }
    }
}
