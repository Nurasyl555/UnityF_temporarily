using System.Collections.Generic;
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
        private Transform visual, pelvis;
        private Vector3 pelvisAtRest;
        private float footprint; // Clearance between predators, also used to plan routes around obstacles.
        private SkinnedMeshRenderer[] skins;
        private Mesh contactPose;
        private readonly List<Vector3> poseVertices = new List<Vector3>();
        private float nextAttack;
        private Transform hips, leftShoulder, rightShoulder;
        private const float ContactTolerance = 0.06f; // world units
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
            agent.updatePosition = false;
            agent.obstacleAvoidanceType = ObstacleAvoidanceType.HighQualityObstacleAvoidance;
            BuildBody(model);
            var targetAnimator = hunt.Player.GetComponentInChildren<Animator>();
            if (targetAnimator && targetAnimator.isHuman)
            {
                hips = targetAnimator.GetBoneTransform(HumanBodyBones.Hips);
                leftShoulder = targetAnimator.GetBoneTransform(HumanBodyBones.LeftUpperArm);
                rightShoulder = targetAnimator.GetBoneTransform(HumanBodyBones.RightUpperArm);
            }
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
            skins = model.GetComponentsInChildren<SkinnedMeshRenderer>();
            contactPose = new Mesh { name = "Predator contact pose" };
            contactPose.MarkDynamic();
            Vector3 front = transform.position + transform.forward * agent.radius + Vector3.up * agent.radius;
            Vector3 back = front - transform.forward * (2f * agent.radius);
            foreach (var bone in model.GetComponentsInChildren<Transform>(true))
            {
                if (bone.name == (wolf ? "Bip01 Head" : "Jaw_M")) front = bone.position;
                if (bone.name == (wolf ? "Bip01 Pelvis" : "Root_M")) pelvis = bone;
                if (bone.name == (wolf ? "Bip01 Pelvis" : "Tail0_M")) back = bone.position;
            }

            if (pelvis) pelvisAtRest = transform.InverseTransformPoint(pelvis.position);

            float length = Vector3.ProjectOnPlane(front - back, Vector3.up).magnitude;
            footprint = Mathf.Max(wolf ? 4.5f : 5.5f, length * 0.5f + agent.radius);
            // The solid core leaves room for the animated head and paws to reach the player.
            var collider = gameObject.AddComponent<CapsuleCollider>();
            collider.radius = agent.radius;
            collider.height = Mathf.Max(agent.height, 2f * agent.radius);
            collider.center = Vector3.up * (collider.height * 0.5f);
            var rigidBody = gameObject.AddComponent<Rigidbody>();
            rigidBody.isKinematic = true;
            rigidBody.useGravity = false;
        }

        private void LateUpdate()
        {
            if (!visual) return;
            // Rebuild from this frame's pose so contact corrections never accumulate.
            visual.localPosition = Vector3.zero;
            if (pelvis)
            {
                Vector3 delta = pelvisAtRest - transform.InverseTransformPoint(pelvis.position);
                delta.y = 0f;
                visual.localPosition += delta;
            }

            if (!hunt.Player || !hunt.Player.enabled) return;
            Bounds player = hunt.Player.bounds;
            Vector3 center = player.center;
            float radius = Mathf.Min(player.extents.x, player.extents.z);
            if (hips && leftShoulder && rightShoulder)
            {
                center.x = hips.position.x;
                center.z = hips.position.z;
                radius = Mathf.Min(radius, Vector3.Distance(leftShoulder.position, rightShoulder.position) * 0.5f);
            }
            Vector3 towardPlayer = Vector3.ProjectOnPlane(center - transform.position, Vector3.up);
            float near = footprint * 2f + player.extents.x;
            if (towardPlayer.sqrMagnitude > near * near ||
                player.min.y > transform.position.y + footprint * 2f || player.max.y < transform.position.y)
                return;

            Vector3 normal = towardPlayer.sqrMagnitude > 0.001f ? towardPlayer.normalized : transform.forward;
            float gap = PoseGap(center, radius, player.extents.y, normal);
            if (gap < 0f) visual.position += normal * gap;
            if (Time.timeScale <= 0f || SceneLoader.IsLoading || gap > ContactTolerance ||
                Vector3.Dot(transform.forward, normal) < 0.55f ||
                (state != State.Hunting && state != State.Attacking) ||
                hunt.OnCrate() || TrapWhiteTree.Shelters(hunt.Player.transform) ||
                !HasClearBitePath(center)) return;

            if (state == State.Hunting)
            {
                if (Time.time >= nextAttack) BeginAttack(normal);
                return;
            }

            // The target may have moved, jumped or taken shelter since the wind-up.
            var pose = animator.IsInTransition(0) ? animator.GetNextAnimatorStateInfo(0)
                                                  : animator.GetCurrentAnimatorStateInfo(0);
            if (pose.fullPathHash == AttackState && pose.normalizedTime >= 0.10f && pose.normalizedTime < 0.95f)
                hunt.Caught();
        }

        // Signed forward distance from the posed mesh to the near side of the player's
        // upright body capsule. A paw passing beside the shoulder or over the head misses.
        private float PoseGap(Vector3 center, float radius, float halfHeight, Vector3 normal)
        {
            float nearest = float.PositiveInfinity;
            float straight = Mathf.Max(0f, halfHeight - radius);
            Vector3 side = Vector3.Cross(Vector3.up, normal);
            foreach (var skin in skins)
            {
                if (!skin.enabled || !skin.sharedMesh) continue;
                skin.BakeMesh(contactPose, false);
                contactPose.GetVertices(poseVertices);
                Matrix4x4 toWorld = skin.transform.localToWorldMatrix;
                foreach (var vertex in poseVertices)
                {
                    Vector3 offset = toWorld.MultiplyPoint3x4(vertex) - center;
                    float lateral = Vector3.Dot(offset, side);
                    float vertical = Mathf.Max(0f, Mathf.Abs(offset.y) - straight);
                    float chord = radius * radius - lateral * lateral - vertical * vertical;
                    if (chord < 0f) continue;
                    float gap = -Vector3.Dot(offset, normal) - Mathf.Sqrt(chord);
                    nearest = Mathf.Min(nearest, gap);
                }
            }
            return nearest;
        }

        private void OnDestroy()
        {
            if (contactPose) Destroy(contactPose);
        }

        private static float SafeFraction(Vector3 from, Vector3 to, Vector3 center, float clearance)
        {
            Vector3 offset = from - center;
            Vector3 step = to - from;
            offset.y = step.y = 0f;
            float approach = Vector3.Dot(offset, step);
            if (approach >= 0f) return 1f;
            float remaining = offset.sqrMagnitude - clearance * clearance;
            if (remaining <= 0f) return 0f;
            float discriminant = approach * approach - step.sqrMagnitude * remaining;
            if (discriminant <= 0f) return 1f;
            return Mathf.Clamp01(remaining / (-approach + Mathf.Sqrt(discriminant)));
        }

        private void MoveOnGround()
        {
            // Resolve both swept distances before committing the navigation step.
            Vector3 from = transform.position;
            Vector3 next = agent.nextPosition;
            var other = hunt.Other(this);
            Bounds player = hunt.Player.bounds;
            float fraction = other
                ? SafeFraction(from, next, other.transform.position, footprint + other.footprint)
                : 1f;
            if (player.min.y < next.y + agent.height && player.max.y > next.y)
                fraction = Mathf.Min(fraction, SafeFraction(from, next, player.center, agent.radius + player.extents.x));
            if (fraction < 1f)
            {
                next = Vector3.Lerp(from, next, fraction);
                agent.nextPosition = next;
                agent.velocity = Vector3.zero;
            }
            transform.position = next;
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
            if (state == State.Attacking)
                agent.nextPosition = transform.position;
            else
                MoveOnGround();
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

        private void BeginAttack(Vector3 facing)
        {
            if (!animator || !animator.HasState(0, AttackState)) return;
            agent.ResetPath();
            agent.isStopped = true;
            agent.velocity = Vector3.zero;
            agent.updateRotation = false;
            transform.rotation = Quaternion.LookRotation(facing);
            state = State.Attacking;
            until = Time.time + 0.5f;
            Animate("Attack", true);
            sounds.PlayAttack();
        }

        private void Chase()
        {
            agent.speed = wolf ? 11f : 9.5f;
            if (Time.time >= nextRoute)
            {
                nextRoute = Time.time + (wolf ? 0.45f : 0.85f);
                bool sampled = NavMesh.SamplePosition(Target, out var hit, 18f, agent.areaMask);
                if (sampled &&
                    agent.CalculatePath(hit.position, path) && path.status == NavMeshPathStatus.PathComplete &&
                    !hunt.OnCrate())
                {
                    agent.stoppingDistance = agent.radius + hunt.Player.bounds.extents.x - 0.1f;
                    agent.SetPath(path);
                }
                else
                {
                    WaitOnBank(sampled ? hit.position : Target);
                }
            }
            Animate(agent.velocity.sqrMagnitude > 0.12f ? "Run" : "Idle");
        }

        private void WaitOnBank(Vector3 target)
        {
            // A partial path ends on our bank. Approach the edge in separate lanes.
            Vector3 end = transform.position;
            if (agent.CalculatePath(target, path) && path.corners.Length > 0)
            {
                Vector3[] corners = path.corners;
                end = corners[corners.Length - 1];
            }
            else if (NavMesh.Raycast(transform.position, Target, out var edge, agent.areaMask))
            {
                end = edge.position;
            }
            Vector3 direction = Vector3.ProjectOnPlane(Target - end, Vector3.up);
            if (direction.sqrMagnitude < 0.01f)
                direction = Vector3.ProjectOnPlane(Target - spawn, Vector3.up);
            direction.Normalize();
            Vector3 side = Vector3.Cross(Vector3.up, direction) * (wolf ? 1f : -1f);
            Vector3 spot = end - direction * footprint + side * (footprint + 1.5f);
            agent.stoppingDistance = 0.8f;
            if (NavMesh.SamplePosition(spot, out var wait, 5f, agent.areaMask) &&
                agent.CalculatePath(wait.position, path) && path.status == NavMeshPathStatus.PathComplete)
                agent.SetPath(path);
            else agent.ResetPath();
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
