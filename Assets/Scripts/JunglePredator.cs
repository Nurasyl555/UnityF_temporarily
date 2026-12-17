using SunfallHaven.Core;
using SunfallHaven.Interaction;
using UnityEngine;
using UnityEngine.AI;

namespace SunfallHaven.Environment
{
    [DefaultExecutionOrder(50)]
    public sealed class JunglePredator : MonoBehaviour
    {
        private enum State { Waiting, Hunting, Retreating, Hidden, Attacking }
        private State state;
        private JungleHunt hunt;
        private NavMeshAgent agent;
        private Animator animator;
        private JunglePredatorAudio sounds;
        private NavMeshPath path;
        private bool wolf;
        private float until, nextRoute;
        private Vector3 den;
        private bool hasDen;
        private int currentAnimation;
        private Vector3 spawn;
        private Quaternion spawnRotation;
        private Transform visual;
        private float nextAttack;
        private static readonly int AttackState = Animator.StringToHash("Base Layer.Attack");
        public bool AttackPlaying => sounds && sounds.AttackPlaying;
        private Vector3 Target => hunt.Player.transform.position;

        private void Awake()
        {
            path = new NavMeshPath();
        }

        public void Initialize(JungleHunt owner, Transform model, bool isWolf)
        {
            hunt = owner;
            wolf = isWolf;
            agent = gameObject.AddComponent<NavMeshAgent>();
            agent.areaMask = 1;
            agent.radius = wolf ? 1.25f : 1.65f;
            agent.height = wolf ? 3 : 4;
            agent.acceleration = 15;
            agent.angularSpeed = wolf ? 220 : 140;
            agent.avoidancePriority = wolf ? 45 : 55;
            agent.autoTraverseOffMeshLink = false;
            agent.updatePosition = true;
            agent.obstacleAvoidanceType = ObstacleAvoidanceType.HighQualityObstacleAvoidance;
            BuildBody(model);
            spawn = transform.position;
            spawnRotation = transform.rotation;
            animator = model.GetComponentInChildren<Animator>();
            if (animator)
            {
                animator.applyRootMotion = false;
                animator.runtimeAnimatorController = Resources.Load<RuntimeAnimatorController>(
                    wolf ? "JungleWolfHunt" : "JungleBearHunt");
            }
            sounds = gameObject.AddComponent<JunglePredatorAudio>();
            sounds.Initialize(animator, agent, wolf);
            ResetToStart();
        }

        public void ResetToStart()
        {
            state = State.Waiting;
            hasDen = false;
            nextRoute = nextAttack = 0f;
            until = Time.time + (wolf ? 2f : 6f);
            if (agent.Warp(spawn) ||
                (NavMesh.SamplePosition(spawn, out var safe, 12f, agent.areaMask) && agent.Warp(safe.position)))
            {
                agent.ResetPath();
                agent.velocity = Vector3.zero;
                agent.isStopped = true;
            }
            transform.SetPositionAndRotation(agent.isOnNavMesh ? agent.nextPosition : spawn, spawnRotation);
            agent.updateRotation = true;
            if (animator) animator.updateMode = AnimatorUpdateMode.Normal;
            visual.localPosition = Vector3.zero;
            sounds.ResetToStart(wolf);
            Animate("Idle", true);
        }

        public void FinishAttack()
        {
            sounds.FinishAttack();
            if (agent.isOnNavMesh) agent.isStopped = true;
            if (animator && state == State.Attacking)
                animator.updateMode = AnimatorUpdateMode.UnscaledTime;
        }

        private void BuildBody(Transform model)
        {
            visual = model;
            var body = gameObject.AddComponent<CapsuleCollider>();
            body.radius = agent.radius;
            body.height = agent.height;
            body.center = Vector3.up * body.height / 2f;
            var rb = gameObject.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;
        }

        // Retained for JungleHunt's LateUpdate. No mesh corrections are needed here.
        public void PrepareContactPose() { }
        public void SeparateFrom(JunglePredator other) { }

        public void CheckBite()
        {
            if (!hunt || !hunt.Player || Time.timeScale <= 0f || SceneLoader.IsLoading ||
                !agent.isOnNavMesh || !WithinBiteRange() || hunt.OnCrate() ||
                TrapWhiteTree.Shelters(hunt.Player.transform) ||
                !HasClearBitePath(hunt.Player.bounds.center)) return;
            if (state == State.Hunting && Time.time >= nextAttack)
                BeginAttack();
            else if (state == State.Attacking && animator)
            {
                var pose = animator.IsInTransition(0)
                    ? animator.GetNextAnimatorStateInfo(0)
                    : animator.GetCurrentAnimatorStateInfo(0);
                if (pose.fullPathHash == AttackState && pose.normalizedTime >= 0.10f &&
                    pose.normalizedTime < 0.95f) hunt.Caught();
            }
        }

        private void Update()
        {
            if (!hunt || !hunt.Player || Time.timeScale <= 0f || SceneLoader.IsLoading) return;
            if (!agent.isOnNavMesh)
            {
                if (NavMesh.SamplePosition(transform.position, out var hit, 3f, agent.areaMask))
                    agent.Warp(hit.position);
                return;
            }
            bool shield = TrapWhiteTree.Shelters(hunt.Player.transform);
            if (shield && state != State.Retreating && state != State.Hidden)
            {
                agent.isStopped = false;
                agent.updateRotation = true;
                state = State.Retreating;
                hasDen = false;
                nextRoute = 0;
                agent.ResetPath();
            }
            switch (state)
            {
                case State.Waiting:
                    if (Time.time >= until)
                    {
                        agent.isStopped = false;
                        state = State.Hunting;
                    }
                    break;
                case State.Retreating:
                    if (!shield && !hasDen)
                    {
                        state = State.Hunting;
                        nextRoute = 0;
                        break;
                    }
                    Retreat();
                    break;
                case State.Hidden:
                    Animate("Idle");
                    if (shield) until = Mathf.Max(until, Time.time + (wolf ? 0.4f : 2.8f));
                    if (!shield && Time.time >= until)
                    {
                        state = State.Hunting;
                        nextRoute = 0;
                    }
                    break;
                case State.Hunting:
                    Chase();
                    break;
                case State.Attacking:
                    var pose = animator.IsInTransition(0) ? animator.GetNextAnimatorStateInfo(0)
                                                          : animator.GetCurrentAnimatorStateInfo(0);
                    if (pose.fullPathHash == AttackState ? pose.normalizedTime < 1f : Time.time < until) break;
                    // A missed swing ends normally. The animal closes the distance again.
                    nextAttack = Time.time + 0.25f;
                    agent.isStopped = false;
                    agent.updateRotation = true;
                    state = State.Hunting;
                    nextRoute = 0;
                    break;
            }
        }

        private bool WithinBiteRange()
        {
            if (!hunt.Player || !hunt.Player.enabled) return false;
            Bounds player = hunt.Player.bounds;
            Vector3 offset = Vector3.ProjectOnPlane(player.center - transform.position, Vector3.up);
            // A visible lunge only counts when the two physical bodies are also close.
            float reach = agent.radius + player.extents.x + 0.8f;
            return offset.sqrMagnitude <= reach * reach &&
                player.min.y < transform.position.y + agent.height &&
                player.max.y > transform.position.y &&
                Vector3.Dot(transform.forward, offset.normalized) > 0.55f;
        }

        private bool HasClearBitePath(Vector3 center)
        {
            if (hunt.TrunkBlocks(transform.position, center)) return false;
            Vector3 bodyAxis = transform.position + Vector3.up * (agent.height * 0.75f);
            Vector3 gap = center - bodyAxis;
            // Ignore both rigs but respect solid scenery between the contact points.
            foreach (var hit in Physics.RaycastAll(bodyAxis, gap.normalized, gap.magnitude, ~0, QueryTriggerInteraction.Ignore))
                if (!hit.transform.IsChildOf(transform) && !hit.transform.IsChildOf(hunt.Player.transform))
                    return false;
            return true;
        }

        private void BeginAttack()
        {
            if (!animator || !animator.HasState(0, AttackState)) return;
            agent.ResetPath();
            agent.isStopped = true;
            agent.velocity = Vector3.zero;
            agent.updateRotation = false;
            state = State.Attacking;
            until = Time.time + 0.5f;
            Animate("Attack", true);
            sounds.PlayAttack();
        }

        private void Chase()
        {
            agent.speed = wolf ? 11f : 9.5f;
            agent.stoppingDistance = agent.radius + hunt.Player.bounds.extents.x - 0.1f;
            if (Time.time >= nextRoute)
            {
                nextRoute = Time.time + (wolf ? 0.45f : 0.85f);
                if (hunt.OnCrate()) agent.ResetPath();
                else if (NavMesh.SamplePosition(Target, out var hit, 18f, agent.areaMask))
                    agent.SetDestination(hit.position);
                else agent.ResetPath();
            }
            if (WithinBiteRange())
            {
                Vector3 facing = Vector3.ProjectOnPlane(Target - transform.position, Vector3.up);
                if (facing.sqrMagnitude > 0.001f)
                    transform.rotation = Quaternion.RotateTowards(transform.rotation,
                        Quaternion.LookRotation(facing), agent.angularSpeed * Time.deltaTime);
            }
            Animate(agent.velocity.sqrMagnitude > 0.12f ? "Run" : "Idle");
        }

        private void Retreat()
        {
            if (hasDen && !agent.pathPending && Vector3.Distance(transform.position, den) < 1.8f)
            {
                agent.ResetPath();
                state = State.Hidden;
                until = Time.time + (wolf ? 8f : 10f);
                Animate("Idle");
                return;
            }
            if (Time.time >= nextRoute && (!hasDen || (!agent.pathPending && (!agent.hasPath || agent.isPathStale))))
            {
                hasDen = TryFindDen(out den);
                if (hasDen)
                {
                    agent.speed = wolf ? 9f : 7f;
                    agent.stoppingDistance = 0.7f;
                    agent.SetDestination(den);
                }
                nextRoute = Time.time + 1.5f;
            }
            Animate(agent.velocity.sqrMagnitude > 0.12f ? "Run" : "Idle");
        }

        private bool TryFindDen(out Vector3 result)
        {
            result = transform.position;
            float best = float.PositiveInfinity;
            foreach (var tree in hunt.Hideouts)
            {
                if (!tree) continue;
                Vector3 trunk = tree.transform.position;
                Vector3 away = Vector3.ProjectOnPlane(trunk - Target, Vector3.up);
                if (away.sqrMagnitude < 12f * 12f) continue;
                Vector3 side = Vector3.Cross(Vector3.up, away.normalized);
                Vector3 behind = trunk + away.normalized * 8f + side * (wolf ? 2f : -2f);
                if (!NavMesh.SamplePosition(behind, out var hit, 8f, agent.areaMask) ||
                    Vector3.Dot(hit.position - trunk, away.normalized) < 2f) continue;
                if (!agent.CalculatePath(hit.position, path) || path.status != NavMeshPathStatus.PathComplete) continue;
                Vector3[] corners = path.corners;
                float distance = 0;
                for (int i = 1; i < corners.Length; i++) distance += Vector3.Distance(corners[i-1], corners[i]);
                if (distance >= best) continue;
                best = distance;
                result = hit.position;
            }
            return !float.IsPositiveInfinity(best);
        }

        private void Animate(string stateName, bool restart = false)
        {
            if (!animator || !animator.runtimeAnimatorController) return;
            int id = Animator.StringToHash("Base Layer." + stateName);
            if (restart || currentAnimation != id)
            {
                animator.CrossFadeInFixedTime(id, 0.12f, 0, 0f);
                currentAnimation = id;
            }
            else if (!animator.IsInTransition(0))
            {
                var playing = animator.GetCurrentAnimatorStateInfo(0);
                if (!playing.loop && playing.normalizedTime >= 1f && stateName != "Attack")
                    animator.Play(id, 0, 0f);
            }
        }
    }
}
