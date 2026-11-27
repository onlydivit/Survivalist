using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace Survivalist
{
    internal sealed class Barricade
    {
        internal readonly Vector3 Position;
        internal readonly Vector3 Front;
        private readonly Transform wall;
        private readonly BoxCollider collider;
        private readonly Transform condition;
        internal int Health { get; private set; } = 100;
        internal bool Intact => Health > 0;

        internal Barricade(Transform parent, CampaignArt art, Vector3 position, Vector3 front)
        {
            Position = position;
            Front = front;
            var footing = new GameObject("Barricade").transform;
            footing.SetParent(parent, false);
            footing.localPosition = position;
            footing.rotation = Quaternion.LookRotation(front - position);
            wall = art.Box(footing, "Steel barrier", new Vector3(0, 0.62f, 0), new Vector3(2.65f, 1.24f, 0.27f),
                art.Paint("76664F"));
            collider = wall.gameObject.AddComponent<BoxCollider>();
            art.Box(footing, "Feet", new Vector3(0, 0.08f, 0), new Vector3(2.7f, 0.16f, 0.78f),
                art.Paint("353E40"));
            art.Box(footing, "Condition strip background", new Vector3(0, 1.29f, 0), new Vector3(2.35f, 0.075f, 0.27f),
                art.Paint("262D2E"));
            condition = art.Box(footing, "Condition strip", new Vector3(0, 1.35f, 0), new Vector3(2.35f, 0.06f, 0.23f),
                art.Paint("DFAD62", true), false);
        }

        internal void Damage(int amount) => SetHealth(Health - amount);
        internal void Repair() => SetHealth(Health + 55);

        private void SetHealth(int health)
        {
            Health = Mathf.Clamp(health, 0, 100);
            collider.enabled = Intact;
            wall.localScale = new Vector3(2.65f, Intact ? 1.24f : 0.19f, 0.27f);
            wall.localPosition = Vector3.up * (Intact ? 0.62f : 0.1f);
            condition.localScale = new Vector3(2.35f * Health / 100f, 0.06f, 0.23f);
        }
    }

    internal enum FieldObjectKind { Ammo, Supply, Fuse, Console, Gate, Rally }

    internal sealed class FieldObject
    {
        internal readonly FieldObjectKind Kind;
        internal readonly Vector3 Position;
        internal readonly Transform Root;
        private readonly Transform beacon;
        private readonly Transform repairedLights;

        internal FieldObject(Transform parent, CampaignArt art, FieldObjectKind kind, Vector3 position, bool visible)
        {
            Kind = kind;
            Position = position;
            Root = new GameObject(kind.ToString()).transform;
            Root.SetParent(parent, false);
            Root.localPosition = position;
            Material baseCoat = art.Paint("36494C");
            Material metal = art.Paint("617371");
            Material signal = art.Paint(kind is FieldObjectKind.Ammo or FieldObjectKind.Supply ? "E7BB74" : "75DDD1", true);
            if (kind == FieldObjectKind.Gate)
            {
                art.Box(Root, "Gate frame", Vector3.up * 0.025f, new Vector3(2.9f, 0.055f, 2.9f), baseCoat);
                for (int side = -1; side <= 1; side += 2)
                    art.Box(Root, "Gate light", new Vector3(side * 1.33f, 0.07f, 0), new Vector3(0.09f, 0.08f, 2.7f),
                        signal, false);
            }
            else if (kind is FieldObjectKind.Fuse or FieldObjectKind.Console or FieldObjectKind.Rally)
            {
                art.Box(Root, "Control cabinet", Vector3.up * 0.59f, new Vector3(0.78f, 1.18f, 0.46f), baseCoat);
                art.Box(Root, "Face plate", new Vector3(0, 0.85f, -0.24f), new Vector3(0.57f, 0.34f, 0.08f), metal);
                art.Box(Root, "Status screen", new Vector3(0, 0.88f, -0.292f), new Vector3(0.34f, 0.13f, 0.035f), signal, false);
            }
            else
            {
                bool supplies = kind == FieldObjectKind.Supply;
                var size = supplies ? new Vector3(0.84f, 0.51f, 0.62f) : new Vector3(0.53f, 0.33f, 0.41f);
                art.Box(Root, "Case body", Vector3.up * (size.y * 0.5f), size, baseCoat);
                art.Box(Root, "Case lid", Vector3.up * size.y, new Vector3(size.x + 0.05f, 0.08f, size.z), metal);
                art.Box(Root, "Case latch", new Vector3(0, size.y * 0.82f, -size.z * 0.51f),
                    new Vector3(0.19f, 0.12f, 0.035f), signal, false);
            }

            float markerHeight = kind == FieldObjectKind.Ammo ? 0.47f : 1.64f;
            float markerSize = kind == FieldObjectKind.Ammo ? 0.075f : 0.13f;
            beacon = art.Box(Root, "Objective marker", Vector3.up * markerHeight, Vector3.one * markerSize, signal, false);
            beacon.localRotation = Quaternion.Euler(27, 30, 45);
            if (kind == FieldObjectKind.Fuse)
            {
                repairedLights = new GameObject("Restored guide lights").transform;
                repairedLights.SetParent(Root, false);
                for (int i = 1; i <= 4; i++)
                {
                    var offset = new Vector3(0.55f, 0.055f, -i * 1.05f);
                    art.Box(repairedLights, "Floor light", offset, new Vector3(0.18f, 0.06f, 0.46f), signal, false);
                }
                repairedLights.gameObject.SetActive(false);
            }
            Root.gameObject.SetActive(visible);
        }

        internal void Use()
        {
            if (Kind == FieldObjectKind.Fuse)
            {
                beacon.gameObject.SetActive(false);
                repairedLights.gameObject.SetActive(true);
                return;
            }
            Root.gameObject.SetActive(false);
        }

        internal void Reveal() => Root.gameObject.SetActive(true);

        internal string Label => Kind switch
        {
            FieldObjectKind.Ammo => "Ammo",
            FieldObjectKind.Supply => "Supply cache",
            FieldObjectKind.Fuse => "Fuse box",
            FieldObjectKind.Console => "Control panel",
            FieldObjectKind.Rally => "Hostage rally point",
            _ => "Safe zone"
        };
    }

    internal enum InfectedKind { Walker, Runner, Brute, Pouncer }
    internal enum StrikeResult { Hit, Armor, Defeated }

    internal sealed class Infected
    {
        private const string MovementLayer = "InfectedMovement";
        internal static readonly int ObstacleMask = LayerMask.GetMask("Default", MovementLayer);
        private enum State { Roam, Investigate, Hunt }
        private readonly Transform model;
        private readonly Transform head;
        private readonly Transform leftArm;
        private readonly Transform rightArm;
        private readonly Transform leftLeg;
        private readonly Transform rightLeg;
        private readonly MeshRenderer jacket;
        private readonly MeshRenderer marker;
        private readonly Material normalCoat;
        private readonly Material fastCoat;
        private readonly Material bruteCoat;
        private readonly Material pounceCoat;
        private readonly Material hurtCoat;
        private readonly Transform plates;
        private readonly Transform spines;
        private readonly NavMeshAgent agent;
        private readonly GameObject root;
        private State state;
        private Vector3 destination;
        private Vector3 home;
        private float attackDelay;
        private float nextPath;
        private float inspectTime;
        private float decoyTime;
        private float patrolTime;
        private float swing;
        private float phase;
        private int health;
        private int armor;
        private InfectedKind kind;
        private Vector3 pounceTarget;
        private float windup;
        private float lunge;
        private float pounceCooldown;
        private float pace;
        private float vocalTimer;
        private float flinch;
        private bool forced;
        private Barricade barricade;

        private readonly List<Collider> shotHitboxes = new(17);
        internal IReadOnlyList<Collider> ShotHitboxes => shotHitboxes;
        internal readonly Collider HeadHitbox;
        internal bool Active => root.activeSelf;
        internal Vector3 Position => root.transform.position;
        private bool Fast => kind is InfectedKind.Runner or InfectedKind.Pouncer;

        internal Infected(Transform parent, CampaignArt art)
        {
            root = new GameObject("Infected") { layer = LayerMask.NameToLayer(MovementLayer) };
            root.SetActive(false);
            root.transform.SetParent(parent, false);
            var body = root.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;
            var capsule = root.AddComponent<CapsuleCollider>();
            capsule.center = Vector3.up * 0.91f;
            capsule.radius = 0.38f;
            capsule.height = 1.81f;
            agent = root.AddComponent<NavMeshAgent>();
            agent.height = 1.84f;
            agent.radius = 0.37f;
            agent.angularSpeed = 530;
            agent.acceleration = 9;
            agent.stoppingDistance = 1.16f;
            agent.obstacleAvoidanceType = ObstacleAvoidanceType.LowQualityObstacleAvoidance;

            model = Joint(root.transform, "Model", Vector3.zero);
            var skin = art.Paint("718777");
            var dark = art.Paint("354249");
            var boots = art.Paint("293235");
            normalCoat = art.Paint("697274");
            fastCoat = art.Paint("A35442");
            bruteCoat = art.Paint("494842");
            pounceCoat = art.Paint("646C44");
            hurtCoat = art.Paint("AD5749");
            jacket = art.Beveled(model, "Weathered jacket", new Vector3(0, 1.19f, 0), new Vector3(0.53f, 0.58f, 0.32f),
                normalCoat).GetComponent<MeshRenderer>();
            AddShotBox(jacket.transform);
            art.Box(model, "Jacket zip", new Vector3(0, 1.17f, 0.17f), new Vector3(0.045f, 0.38f, 0.023f), boots, false);
            AddShotBox(art.Beveled(model, "Collar", new Vector3(0, 1.49f, 0.012f), new Vector3(0.35f, 0.14f, 0.29f), dark, false));
            head = Joint(model, "Head pivot", new Vector3(0, 1.52f, 0.015f));
            Transform skull = art.Beveled(head, "Head", new Vector3(0, 0.185f, 0.016f), new Vector3(0.26f, 0.34f, 0.25f), skin);
            HeadHitbox = AddShotBox(skull);
            art.Beveled(head, "Brow", new Vector3(0, 0.251f, 0.142f), new Vector3(0.225f, 0.065f, 0.023f), dark, false);
            art.Beveled(head, "Mouth", new Vector3(0, 0.117f, 0.144f), new Vector3(0.135f, 0.047f, 0.029f), boots, false);
            for (int side = -1; side <= 1; side += 2)
                art.Box(head, "Eye", new Vector3(side * 0.069f, 0.215f, 0.146f), new Vector3(0.052f, 0.022f, 0.024f),
                    art.Paint("C79D5F", true), false);

            leftArm = Arm(-1);
            rightArm = Arm(1);
            leftLeg = Leg(-1);
            rightLeg = Leg(1);
            marker = art.Box(model, "Awareness signal", Vector3.up * 2.11f, new Vector3(0.105f, 0.22f, 0.105f),
                art.Paint("F8BD72", true), false).GetComponent<MeshRenderer>();
            marker.transform.localRotation = Quaternion.Euler(0, 45f, 0);
            plates = Joint(model, "Brute plates", Vector3.zero);
            var scrap = art.Paint("7B7970", style: SurfaceStyle.Metal);
            var chestPlate = art.Beveled(plates, "Chest shield", new Vector3(0, 1.24f, 0.185f), new Vector3(0.48f, 0.38f, 0.07f), scrap);
            AddShotBox(chestPlate);
            for (int side = -1; side <= 1; side += 2)
            {
                var shoulderPlate = art.Box(plates, "Rivet plate", new Vector3(side * 0.22f, 1.43f, 0.03f),
                    new Vector3(0.29f, 0.15f, 0.34f), scrap);
                AddShotBox(shoulderPlate);
            }
            spines = Joint(model, "Pouncer spines", Vector3.zero);
            for (int i = 0; i < 3; i++)
            {
                var spike = art.Box(spines, "Dorsal spike", new Vector3(0, 1.16f + i * 0.12f, -0.22f),
                    new Vector3(0.11f, 0.16f, 0.18f), art.Paint("AA9566"));
                spike.localRotation = Quaternion.Euler(-30, 0, 12);
                AddShotBox(spike);
            }

            Transform Arm(int side)
            {
                Transform arm = Joint(model, "Shoulder", new Vector3(side * 0.33f, 1.39f, 0));
                AddShotBox(art.Beveled(arm, "Sleeve", new Vector3(0, -0.16f, 0), new Vector3(0.17f, 0.36f, 0.21f), dark));
                AddShotBox(art.Beveled(arm, "Forearm", new Vector3(0, -0.41f, 0.035f), new Vector3(0.12f, 0.29f, 0.135f), skin));
                return arm;
            }

            Transform Leg(int side)
            {
                Transform leg = Joint(model, "Hip", new Vector3(side * 0.135f, 0.94f, 0));
                AddShotBox(art.Beveled(leg, "Leg", new Vector3(0, -0.385f, 0), new Vector3(0.215f, 0.77f, 0.25f), dark));
                AddShotBox(art.Beveled(leg, "Boot", new Vector3(0, -0.83f, 0.06f), new Vector3(0.24f, 0.21f, 0.34f), boots));
                return leg;
            }
        }

        private BoxCollider AddShotBox(Transform part)
        {
            var box = part.gameObject.AddComponent<BoxCollider>();
            box.isTrigger = true;
            shotHitboxes.Add(box);
            return box;
        }

        internal void Spawn(Vector3 position, InfectedKind role, bool hunt, Barricade barrier, int tier)
        {
            root.transform.SetPositionAndRotation(position, Quaternion.identity);
            home = position;
            destination = position;
            kind = role;
            forced = hunt;
            barricade = barrier;
            health = role == InfectedKind.Brute ? 5 : 3;
            armor = role == InfectedKind.Brute ? 2 : 0;
            attackDelay = 0.3f;
            nextPath = 0;
            inspectTime = 0;
            decoyTime = 0;
            patrolTime = 0;
            swing = 0;
            flinch = windup = lunge = 0;
            pounceCooldown = 0.45f;
            vocalTimer = UnityEngine.Random.Range(0.85f, 2.4f);
            phase = position.x;
            state = hunt ? State.Hunt : State.Roam;
            jacket.sharedMaterial = Coat();
            marker.enabled = false;
            plates.gameObject.SetActive(armor > 0);
            spines.gameObject.SetActive(role == InfectedKind.Pouncer);
            model.localScale = role == InfectedKind.Brute ? new Vector3(1.18f, 1f, 1.14f) : Vector3.one;
            pace = (Fast ? 3.4f : role == InfectedKind.Brute ? 1.9f : 2.05f) + tier * 0.095f;
            agent.speed = pace;
            root.SetActive(true);
        }

        internal void Hide() => root.SetActive(false);

        internal StrikeResult Strike(Vector3 shooter)
        {
            flinch = 0.92f;
            Vector3 direction = shooter - Position;
            direction.y = 0;
            bool blocked = armor > 0 && Vector3.Dot(root.transform.forward, direction.normalized) > 0.24f;
            if (blocked)
            {
                armor--;
                plates.gameObject.SetActive(armor > 0);
            }
            else health--;
            if (health > 0)
            {
                state = State.Hunt;
                decoyTime = 0;
                nextPath = 0;
                return blocked ? StrikeResult.Armor : StrikeResult.Hit;
            }
            Hide();
            return StrikeResult.Defeated;
        }

        private Material Coat() => kind switch
        {
            InfectedKind.Runner => fastCoat,
            InfectedKind.Brute => bruteCoat,
            InfectedKind.Pouncer => pounceCoat,
            _ => normalCoat
        };

        internal bool Hear(Vector3 sound, float radius, bool decoy)
        {
            if (!Active || Distance(Position, sound) > radius || (!decoy && state == State.Hunt)) return false;
            destination = sound;
            state = State.Investigate;
            inspectTime = decoy ? 5.2f : 4f;
            decoyTime = decoy ? 5.2f : 0;
            if (decoy && (windup > 0 || lunge > 0))
            {
                windup = lunge = 0;
                agent.speed = pace;
            }
            nextPath = 0;
            marker.enabled = true;
            return true;
        }

        internal void Stop(bool stopped)
        {
            if (Active && agent.isOnNavMesh) agent.isStopped = stopped;
        }

        internal void Tick(float delta, Vector3 target, Vector3 listener, Action<int> dealDamage,
            bool defending, CampaignAudio audio)
        {
            if (!agent.isOnNavMesh) return;
            float distance = Distance(Position, target);
            attackDelay -= delta;
            patrolTime += delta;
            swing = Mathf.MoveTowards(swing, 0f, delta * 3.2f);
            flinch = Mathf.MoveTowards(flinch, 0f, delta * 4.5f);
            decoyTime = Mathf.Max(0, decoyTime - delta);
            vocalTimer -= delta;
            if (vocalTimer <= 0 && Distance(Position, listener) < 18f)
            {
                vocalTimer = UnityEngine.Random.Range(3.8f, 6.4f);
                audio.PlayAt(Cue.Groan, Position, state == State.Hunt ? 0.84f : 0.57f);
            }
            if (kind == InfectedKind.Pouncer && decoyTime <= 0 &&
                TickPounce(delta, target, distance, dealDamage, audio))
            {
                Animate(delta);
                return;
            }
            if (distance <= 1.67f)
            {
                state = State.Hunt;
                agent.isStopped = true;
                Face(target);
                if (attackDelay <= 0 && Unblocked(target, 1.08f))
                {
                    attackDelay = Fast ? 1.04f : 1.38f;
                    swing = 1f;
                    audio.PlayAt(Cue.Snarl, Position, 0.73f);
                    dealDamage(kind == InfectedKind.Brute ? 23 : Fast ? 16 : 12);
                }
            }
            else
            {
                nextPath -= delta;
                if (nextPath <= 0)
                {
                    nextPath = 0.34f;
                    if (decoyTime <= 0 && (forced || CanSee(target, distance))) state = State.Hunt;

                    if (defending && barricade is { Intact: true } && decoyTime <= 0 && distance > 2.25f)
                    {
                        Move(barricade.Front);
                        if (Distance(Position, barricade.Front) < 1.55f)
                        {
                            agent.isStopped = true;
                            Face(barricade.Position);
                            if (attackDelay <= 0)
                            {
                                attackDelay = 1.15f;
                                swing = 1f;
                                audio.PlayAt(Cue.Snarl, Position, 0.65f);
                                barricade.Damage(kind == InfectedKind.Brute ? 29 : Fast ? 22 : 14);
                            }
                        }
                    }
                    else if (state == State.Hunt) Move(target);
                    else if (state == State.Investigate) Move(destination);
                    else Move(home + new Vector3(Mathf.Sin(patrolTime * 0.42f + home.z), 0,
                        Mathf.Cos(patrolTime * 0.42f + home.x)) * 1.8f);
                }
                if (state == State.Investigate)
                {
                    inspectTime -= delta;
                    if (inspectTime <= 0) state = State.Roam;
                }
            }

            marker.enabled = state == State.Investigate && inspectTime > 0.4f;
            Animate(delta);
        }

        private bool TickPounce(float delta, Vector3 target, float distance, Action<int> dealDamage, CampaignAudio audio)
        {
            pounceCooldown -= delta;
            if (windup > 0)
            {
                windup -= delta;
                if (windup <= 0)
                {
                    lunge = 0.68f;
                    agent.speed = 8.2f;
                    Move(pounceTarget);
                }
                return true;
            }
            if (lunge > 0)
            {
                lunge -= delta;
                if (distance <= 1.85f && Unblocked(target, 1.05f))
                {
                    swing = 1f;
                    dealDamage(24);
                    lunge = 0;
                }
                if (lunge <= 0)
                {
                    agent.speed = pace;
                    attackDelay = 1.16f;
                    nextPath = 0;
                }
                return true;
            }
            if (pounceCooldown > 0 || distance < 2.9f || distance > 7.7f || !CanSee(target, distance))
                return false;
            pounceCooldown = 5.6f;
            pounceTarget = target;
            windup = 0.40f;
            agent.isStopped = true;
            Face(target);
            state = State.Hunt;
            marker.enabled = true;
            audio.PlayAt(Cue.Pounce, Position, 1.65f, true);
            return true;
        }

        private bool CanSee(Vector3 target, float distance) => distance <= 8.8f && Unblocked(target, 1.4f);

        private bool Unblocked(Vector3 target, float height) =>
            !Physics.Linecast(Position + Vector3.up * height, target + Vector3.up * height, ObstacleMask,
                QueryTriggerInteraction.Ignore);

        private void Face(Vector3 point)
        {
            Vector3 direction = point - Position;
            direction.y = 0;
            if (direction.sqrMagnitude > 0.01f) root.transform.rotation = Quaternion.LookRotation(direction);
        }

        private void Move(Vector3 target)
        {
            if (!NavMesh.SamplePosition(target, out NavMeshHit hit, 2.3f, NavMesh.AllAreas)) return;
            agent.isStopped = false;
            agent.SetDestination(hit.position);
        }

        private void Animate(float delta)
        {
            float gait = Mathf.Clamp01(agent.velocity.magnitude / 1.6f);
            phase += delta * (Fast ? 12f : 8f);
            float step = Mathf.Sin(phase) * gait;
            float stagger = Mathf.Cos(phase * 0.5f);
            float spring = lunge > 0 ? Mathf.Sin(lunge / 0.68f * Mathf.PI) * 0.30f : 0;
            model.localPosition = Vector3.up * (Mathf.Abs(step) * 0.045f + spring - (windup > 0 ? 0.20f : 0));
            model.localRotation = Quaternion.Euler(5f + swing * 12f - flinch * 13f, 0f, step * 4f + flinch * 5f);
            Material coat = flinch > 0.58f ? hurtCoat : Coat();
            if (jacket.sharedMaterial != coat) jacket.sharedMaterial = coat;
            float reach = state == State.Roam ? -15f : -57f;
            leftArm.localRotation = Quaternion.Euler(reach - swing * 31f + step * 18f, 0, -7f);
            rightArm.localRotation = Quaternion.Euler(reach - swing * 27f - step * 15f, 0, 7f);
            leftLeg.localRotation = Quaternion.Euler(step * 29f, 0, 0);
            rightLeg.localRotation = Quaternion.Euler(-step * 29f, 0, 0);
            head.localRotation = Quaternion.Euler(stagger * 5f, step * 8f, 4f);
        }

        private static Transform Joint(Transform parent, string name, Vector3 position)
        {
            var joint = new GameObject(name).transform;
            joint.SetParent(parent, false);
            joint.localPosition = position;
            return joint;
        }

        internal static float Distance(Vector3 first, Vector3 second)
        {
            float x = first.x - second.x;
            float z = first.z - second.z;
            return Mathf.Sqrt(x * x + z * z);
        }
    }
}
