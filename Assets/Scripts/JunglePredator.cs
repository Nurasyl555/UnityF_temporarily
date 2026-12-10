using SunfallHaven.Core;
using SunfallHaven.Interaction;
using UnityEngine;
using UnityEngine.AI;

namespace SunfallHaven.Environment
{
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
        private float WalkSpeed => wolf ? 5.2f : 3.8f;
        private float Reach => wolf ? 4.1f : 5f;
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
            animator = model.GetComponentInChildren<Animator>();
            if (animator)
            {
                animator.applyRootMotion = false;
                animator.runtimeAnimatorController = Resources.Load<RuntimeAnimatorController>(
                    wolf ? "JungleWolfHunt" : "JungleBearHunt");
            }
            sounds = gameObject.AddComponent<JunglePredatorAudio>();
            sounds.Initialize(animator, agent, wolf);
            until = Time.time + (wolf ? 2f : 6f);
            Animate("Idle");
        }

        private void Update()
        {
            if (!hunt || !hunt.Player || !agent.isOnNavMesh || Time.timeScale <= 0 || SceneLoader.IsLoading) return;
            bool shield = TrapWhiteTree.Shelters(hunt.Player.transform);
            if (shield && state != State.Retreating && state != State.Hidden)
            {
                sounds.CancelAttack();
                state = State.Retreating;
                hasDen = false;
                nextRoute = 0;
                agent.ResetPath();
            }
            switch (state)
            {
                case State.Waiting:
                    if (Time.time >= until) state = State.Hunting;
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
                    if (Time.time < until) break;
                    if (CanBite()) hunt.Caught();
                    state = State.Hunting;
                    nextRoute = 0;
                    break;
            }
        }

        private bool CanBite()
        {
            Vector3 feet = hunt.Player.bounds.center;
            feet.y = hunt.Player.bounds.min.y;
            Vector3 gap = feet - transform.position;
            if (Mathf.Abs(gap.y) > 3f) return false;
            gap.y = 0;
            if (gap.sqrMagnitude > Reach * Reach || hunt.OnCrate()) return false;
            Vector3 eye = transform.position + Vector3.up * (wolf ? 2f : 3f);
            if (!Physics.Linecast(eye, hunt.Player.bounds.center, out var hit, ~0, QueryTriggerInteraction.Ignore))
                return true;
            return hit.transform.IsChildOf(hunt.Player.transform);
        }

        private void Chase()
        {
            if (CanBite())
            {
                agent.ResetPath();
                Vector3 facing = Vector3.ProjectOnPlane(Target - transform.position, Vector3.up);
                if (facing.sqrMagnitude > 0.001f) transform.rotation = Quaternion.LookRotation(facing);
                state = State.Attacking;
                until = Time.time + (wolf ? 0.55f : 0.9f);
                Animate("Attack", true);
                sounds.PlayAttack();
                return;
            }
            agent.speed = WalkSpeed;
            agent.stoppingDistance = 1f;
            if (Time.time >= nextRoute)
            {
                nextRoute = Time.time + (wolf ? 0.45f : 0.85f);
                // Sample a ground destination. An elevated crate is never a destination surface.
                if (NavMesh.SamplePosition(Target, out var hit, 18f, agent.areaMask))
                    agent.SetDestination(hit.position);
                else agent.ResetPath();
            }
            Animate(agent.velocity.sqrMagnitude > 0.12f ? "Walk" : "Idle");
        }

        private void Retreat()
        {
            if (hasDen && !agent.pathPending && Vector3.Distance(transform.position, den) < 1.8f)
            {
                agent.ResetPath();
                state = State.Hidden;
                until = Time.time + (wolf ? 14f : 16f);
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
