using System;
using UnityEngine;
using UnityEngine.AI;

namespace Survivalist
{
    internal sealed class CampaignHostage
    {
        private readonly GameObject root;
        private readonly NavMeshAgent agent;
        private readonly Transform leftLeg;
        private readonly Transform rightLeg;
        private readonly Transform model;
        private readonly int slot;
        private float repath;
        private float gait;
        private float hurt;
        internal int Health { get; private set; } = 100;
        internal bool Safe { get; private set; }
        internal Vector3 Position => root.transform.position;
        internal readonly Action<int> TakeDamage;

        internal CampaignHostage(Transform parent, CampaignArt art, Vector3 point, int slot)
        {
            this.slot = slot;
            TakeDamage = Damage;
            root = new GameObject($"Hostage {slot + 1}");
            root.SetActive(false);
            root.transform.SetParent(parent, false);
            if (NavMesh.SamplePosition(point, out NavMeshHit hit, 2.8f, NavMesh.AllAreas))
                point = hit.position;
            root.transform.position = point;
            agent = root.AddComponent<NavMeshAgent>();
            agent.speed = 4.25f;
            agent.radius = 0.27f;
            agent.height = 1.7f;
            agent.acceleration = 15f;
            agent.angularSpeed = 480f;
            agent.stoppingDistance = 0.35f;
            agent.obstacleAvoidanceType = ObstacleAvoidanceType.LowQualityObstacleAvoidance;
            model = new GameObject("Survivor model").transform;
            model.SetParent(root.transform, false);
            var plain = art.Paint("283C41");
            var jacket = art.Paint(slot == 0 ? "B49C64" : "7594A1");
            var skin = art.Paint(slot == 0 ? "B98B72" : "88654F");
            art.Beveled(model, "Jacket", new Vector3(0, 1.09f, 0), new Vector3(0.42f, 0.48f, 0.26f), jacket);
            art.Beveled(model, "Pack", new Vector3(0, 1.11f, -0.17f), new Vector3(0.32f, 0.36f, 0.15f), plain);
            art.Beveled(model, "Face", new Vector3(0, 1.49f, 0.025f), new Vector3(0.23f, 0.27f, 0.23f), skin);
            art.Beveled(model, "Cap", new Vector3(0, 1.64f, 0.045f), new Vector3(0.25f, 0.085f, 0.3f), plain);
            art.Box(model, "Cap brim", new Vector3(0, 1.615f, 0.15f), new Vector3(0.21f, 0.022f, 0.16f), plain, false);
            art.Box(model, "Left eye", new Vector3(-0.05f, 1.528f, 0.142f), new Vector3(0.028f, 0.021f, 0.013f), plain, false);
            art.Box(model, "Right eye", new Vector3(0.05f, 1.528f, 0.142f), new Vector3(0.028f, 0.021f, 0.013f), plain, false);
            art.Beveled(model, "Arm", new Vector3(-0.26f, 1.08f, 0.03f), new Vector3(0.11f, 0.43f, 0.14f), jacket);
            art.Beveled(model, "Arm", new Vector3(0.26f, 1.08f, 0.04f), new Vector3(0.11f, 0.43f, 0.14f), jacket);
            leftLeg = CreateLeg(-0.105f);
            rightLeg = CreateLeg(0.105f);
            var marker = art.Box(model, "Survivor signal", Vector3.up * 1.93f, new Vector3(0.09f, 0.09f, 0.09f),
                art.Paint("8DE0C8", true), false);
            marker.localRotation = Quaternion.Euler(26, 45, 18);
            root.SetActive(true);
            if (agent.isOnNavMesh) agent.isStopped = true;

            Transform CreateLeg(float x)
            {
                var joint = new GameObject("Hip").transform;
                joint.SetParent(model, false);
                joint.localPosition = new Vector3(x, 0.87f, 0);
                art.Box(joint, "Trousers", new Vector3(0, -0.36f, 0), new Vector3(0.16f, 0.72f, 0.18f), plain);
                art.Box(joint, "Boot", new Vector3(0, -0.80f, 0.04f), new Vector3(0.17f, 0.14f, 0.26f), plain);
                return joint;
            }
        }

        internal void Tick(float delta, Transform player, Vector3 exit)
        {
            if (Health == 0 || Safe || !agent.isOnNavMesh) return;
            if (Infected.Distance(Position, exit) < 2.5f)
            {
                Safe = true;
                agent.isStopped = true;
                return;
            }

            repath -= delta;
            if (repath <= 0)
            {
                repath = 0.24f + slot * 0.08f;
                bool headingOut = Infected.Distance(player.position, exit) < 5f;
                Vector3 target = headingOut ? exit + Vector3.right * (slot == 0 ? -0.75f : 0.75f)
                    : player.position - player.forward * (2.0f + slot * 0.85f) + player.right * (slot == 0 ? -0.6f : 0.6f);
                agent.speed = Infected.Distance(Position, player.position) > 8 ? 5.25f : 4.25f;
                if (NavMesh.SamplePosition(target, out NavMeshHit hit, 2.6f, NavMesh.AllAreas))
                {
                    agent.isStopped = Infected.Distance(Position, hit.position) < 0.65f;
                    if (!agent.isStopped) agent.SetDestination(hit.position);
                }
            }
            hurt = Mathf.MoveTowards(hurt, 0f, delta * 2.9f);
            gait += delta * 11f;
            float swing = Mathf.Sin(gait) * Mathf.Min(28f, agent.velocity.magnitude * 8f);
            leftLeg.localRotation = Quaternion.Euler(swing, 0, 0);
            rightLeg.localRotation = Quaternion.Euler(-swing, 0, 0);
            model.localRotation = Quaternion.Euler(hurt * 15f, 0, hurt * 10f);
        }

        private void Damage(int amount)
        {
            if (Safe || Health == 0) return;
            Health = Mathf.Max(0, Health - amount);
            hurt = 1f;
            if (Health == 0)
            {
                if (agent.isOnNavMesh) agent.isStopped = true;
                model.localRotation = Quaternion.Euler(0, 0, 87);
            }
        }

        internal void Stop()
        {
            if (agent.isOnNavMesh) agent.isStopped = true;
        }
    }
}
