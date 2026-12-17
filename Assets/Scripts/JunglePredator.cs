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
        private CapsuleCollider[] bodyColliders;
        private float contactRadius;
        private float bodyHeight;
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
            Bounds local = MeasureLocalBounds(model);
            float bodyRadius = Mathf.Clamp(Mathf.Min(local.size.x, local.size.z) * 0.36f, agent.radius, 3.6f);
            bodyHeight = Mathf.Max(agent.height, Mathf.Max(local.max.y, bodyRadius * 2f));
            float centerX = Mathf.Clamp(local.center.x, -0.4f, 0.4f);
            float centerZ = Mathf.Clamp(local.center.z, -bodyRadius * 0.35f, bodyRadius * 0.35f);

            var body = gameObject.AddComponent<CapsuleCollider>();
            body.direction = 1;
            body.radius = bodyRadius;
            body.height = bodyHeight;
            body.center = new Vector3(centerX, bodyHeight * 0.5f, centerZ);

            contactRadius = Mathf.Max(agent.radius, Mathf.Abs(centerZ) + bodyRadius);

            if (local.size.z > bodyRadius * 2.4f)
            {
                var spine = gameObject.AddComponent<CapsuleCollider>();
                spine.direction = 2;
                spine.radius = bodyRadius * 0.85f;
                spine.height = Mathf.Clamp(local.size.z * 0.8f, bodyRadius * 2f, bodyRadius * 3.8f);
                float spineZ = Mathf.Clamp(local.center.z, -bodyRadius * 0.45f, bodyRadius * 0.45f);
                spine.center = new Vector3(centerX, Mathf.Max(spine.radius, bodyHeight * 0.38f), spineZ);
                bodyColliders = new[] { body, spine };
                contactRadius = Mathf.Max(contactRadius, Mathf.Abs(spineZ) + spine.height * 0.5f);
            }
            else
            {
                bodyColliders = new[] { body };
            }

            var rb = gameObject.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;
        }

        private Bounds MeasureLocalBounds(Transform model)
        {
            bool hasBounds = false;
            Bounds local = default;
            foreach (var r in model.GetComponentsInChildren<Renderer>(true))
            {
                if (!r.enabled) continue;
                Bounds wb = r.bounds;
                Vector3 c = wb.center;
                Vector3 e = wb.extents;
                for (int sx = -1; sx <= 1; sx += 2)
                for (int sy = -1; sy <= 1; sy += 2)
                for (int sz = -1; sz <= 1; sz += 2)
                {
                    Vector3 pt = transform.InverseTransformPoint(c + new Vector3(e.x * sx, e.y * sy, e.z * sz));
                    if (!hasBounds)
                    {
                        local = new Bounds(pt, Vector3.zero);
                        hasBounds = true;
                    }
                    else
                    {
                        local.Encapsulate(pt);
                    }
                }
            }

            if (!hasBounds)
            {
                local = new Bounds(
                    Vector3.up * (agent.height * 0.5f),
                    new Vector3(agent.radius * 2f, agent.height, agent.radius * 2f));
            }
            return local;
        }

        public void PrepareContactPose()
        {
            ResolvePlayerCollision();
        }

        public void SeparateFrom(JunglePredator other)
        {
            if (!other || other == this || bodyColliders == null || other.bodyColliders == null ||
                Time.timeScale <= 0f || SceneLoader.IsLoading) return;

            for (int i = 0; i < bodyColliders.Length; i++)
            {
                var myCol = bodyColliders[i];
                if (!myCol || !myCol.enabled) continue;
                for (int j = 0; j < other.bodyColliders.Length; j++)
                {
                    var otherCol = other.bodyColliders[j];
                    if (!otherCol || !otherCol.enabled) continue;

                    if (!Physics.ComputePenetration(
                            myCol, transform.position, transform.rotation,
                            otherCol, other.transform.position, other.transform.rotation,
                            out Vector3 direction, out float distance))
                        continue;

                    Vector3 flatDir = Vector3.ProjectOnPlane(direction, Vector3.up);
                    if (flatDir.sqrMagnitude < 0.0001f)
                        flatDir = Vector3.ProjectOnPlane(transform.position - other.transform.position, Vector3.up);
                    if (flatDir.sqrMagnitude < 0.0001f)
                        flatDir = transform.right;
                    flatDir.Normalize();

                    float half = distance * 0.5f + 0.01f;
                    PushSelf(flatDir * half);
                    other.PushSelf(-flatDir * half);
                    Physics.SyncTransforms();
                }
            }
        }

        private void PushSelf(Vector3 delta)
        {
            if (delta.sqrMagnitude < 0.000001f) return;
            if (agent && agent.enabled && agent.isOnNavMesh)
                agent.Move(delta);
            else
                transform.position += delta;
        }

        private void ResolvePlayerCollision()
        {
            if (!hunt || !hunt.Player || !hunt.Player.enabled || bodyColliders == null ||
                Time.timeScale <= 0f || SceneLoader.IsLoading) return;

            CharacterController player = hunt.Player;
            for (int i = 0; i < bodyColliders.Length; i++)
            {
                var col = bodyColliders[i];
                if (!col || !col.enabled) continue;

                if (!Physics.ComputePenetration(
                        player, player.transform.position, player.transform.rotation,
                        col, transform.position, transform.rotation,
                        out Vector3 direction, out float distance))
                    continue;

                if (Mathf.Abs(direction.y) < 0.55f)
                {
                    Vector3 flatDir = Vector3.ProjectOnPlane(direction, Vector3.up);
                    if (flatDir.sqrMagnitude < 0.0001f)
                        flatDir = Vector3.ProjectOnPlane(player.transform.position - transform.position, Vector3.up);
                    if (flatDir.sqrMagnitude < 0.0001f)
                        flatDir = transform.forward;
                    flatDir.Normalize();

                    // Push predator back half-way first, then move player out of any remaining overlap.
                    PushSelf(-flatDir * (distance * 0.5f));
                    Physics.SyncTransforms();

                    if (Physics.ComputePenetration(
                            player, player.transform.position, player.transform.rotation,
                            col, transform.position, transform.rotation,
                            out Vector3 remDir, out float remDist))
                    {
                        Vector3 remFlat = Vector3.ProjectOnPlane(remDir, Vector3.up);
                        if (remFlat.sqrMagnitude < 0.0001f) remFlat = flatDir;
                        remFlat.Normalize();

                        bool wasGrounded = player.isGrounded;
                        Vector3 playerDelta = remFlat * (remDist + 0.01f);
                        if (wasGrounded) playerDelta.y = -0.02f;
                        player.Move(playerDelta);
                        Physics.SyncTransforms();

                        if (Physics.ComputePenetration(
                                player, player.transform.position, player.transform.rotation,
                                col, transform.position, transform.rotation,
                                out Vector3 finalDir, out float finalDist))
                        {
                            Vector3 finalFlat = Vector3.ProjectOnPlane(finalDir, Vector3.up);
                            if (finalFlat.sqrMagnitude < 0.0001f) finalFlat = flatDir;
                            PushSelf(-finalFlat.normalized * (finalDist + 0.01f));
                            Physics.SyncTransforms();
                        }
                    }
                }
                else
                {
                    Vector3 slide = Vector3.ProjectOnPlane(player.transform.position - transform.position, Vector3.up);
                    if (slide.sqrMagnitude < 0.0001f) slide = transform.forward;
                    player.Move(direction * distance + slide.normalized * (0.15f * Mathf.Min(1f, distance * 4f)));
                    Physics.SyncTransforms();
                }
            }
        }

        public void CheckBite()
        {
            if (!hunt || !hunt.Player || Time.timeScale <= 0f || SceneLoader.IsLoading) return;
            ResolvePlayerCollision();
            if (!agent.isOnNavMesh || !WithinBiteRange() || hunt.OnCrate() ||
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
            float reach = Mathf.Max(agent.radius, contactRadius) + player.extents.x + 0.9f;
            float verticalReach = Mathf.Max(agent.height, bodyHeight);
            bool facing = offset.sqrMagnitude < 0.0001f || Vector3.Dot(transform.forward, offset.normalized) > 0.55f;
            return offset.sqrMagnitude <= reach * reach &&
                player.min.y < transform.position.y + verticalReach &&
                player.max.y > transform.position.y &&
                facing;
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
            agent.stoppingDistance = Mathf.Max(agent.radius, contactRadius) + hunt.Player.bounds.extents.x + 0.05f;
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
