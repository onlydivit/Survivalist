using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace Survivalist
{
    [DisallowMultipleComponent]
    public sealed class CampaignGame : MonoBehaviour
    {
        private enum ViewState { Menu, Playing, Paused, Result }
        private const string ProgressKey = "survivalist.campaign.completed";
        private const string CampaignScene = "Assets/Survivalist/Survivalist.unity";
        private const float UseRange = 2.7f;
        private const int HeadshotPoints = 80;
        private const int BodyHitPoints = 10;
        private static readonly int[] CacheSites = { 8, 7, 5, 4, 6, 9, 2, 3, 10, 11 };
        private readonly DistrictLayout[] districts = new DistrictLayout[5];
        private readonly List<Infected> infected = new(12);
        private readonly List<CampaignHostage> hostages = new(2);
        private readonly Dictionary<Collider, Infected> hitboxes = new();
        private readonly List<FieldObject> objects = new();
        private readonly List<FieldObject> remaining = new();
        private readonly List<Barricade> barriers = new();
        private CampaignArt art;
        private CampaignAudio audio;
        private CampaignEffects effects;
        private Action<int> playerDamage;
        private CampaignView view;
        private CampaignPlayer player;
        private DistrictLayout world;
        private Transform stage;
        private Camera overview;
        private Light sun;
        private Material skybox;
        private Material originalSkybox;
        private Mission mission;
        private ViewState state;
        private FieldObject gate;
        private FieldObject console;
        private FieldObject rally;
        private Vector3 entry;
        private bool phaseStarted;
        private bool gateReady;
        private int selected;
        private int completed;
        private int spawned;
        private int defeated;
        private int missionScore;
        private int queued;
        private int runners;
        private int decoys;
        private float nextSpawn;
        private float remainingTime;
        private float elapsed;
        private float bannerTime;
        private float refreshTime;
        private float damageFlash;
        private float hitFlash;
        private float repairTime;
        private float decoyLife;
        private string banner;
        private bool useBefore;
        private bool jumpRequested;
        private int moveFinger = -1;
        private int aimFinger = -1;
        private Vector2 touchOrigin;
        private Barricade repairing;
        private Transform decoyBeacon;
        [SerializeField] private Material surfaceMaterial;
        [SerializeField] private Material signalMaterial;
        [SerializeField] private Material skyMaterial;
        [Tooltip("On scene start in the Editor or a development build, unlock every mission and pause campaign saving.")]
        [SerializeField] private bool unlockAllMissionsForTesting;

        internal bool Mobile => Application.isMobilePlatform && !Application.isEditor;
        internal bool IsTestingMissions { get; private set; }
        private int NextCampaignMission => Mathf.Min(CampaignCatalog.Count, completed + 1);
        private int Unlocked => IsTestingMissions ? CampaignCatalog.Count : NextCampaignMission;
        private int ActiveLimit => Mathf.Min(infected.Count, mission.Capacity);

        private void Awake()
        {
            if (!surfaceMaterial || !signalMaterial)
            {
                Debug.LogError("The Survivalist scene needs its surface material.");
                enabled = false;
                return;
            }
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = Mobile ? 30 : 60;
            IsTestingMissions = unlockAllMissionsForTesting && Debug.isDebugBuild;
            completed = Mathf.Clamp(PlayerPrefs.GetInt(ProgressKey), 0, CampaignCatalog.Count);
            selected = NextCampaignMission;
            art = new CampaignArt(surfaceMaterial, signalMaterial);
            audio = new CampaignAudio(gameObject);
            effects = new CampaignEffects(transform, art);
            playerDamage = DamagePlayer;
            player = new CampaignPlayer(transform, art);
            player.Root.SetActive(false);
            var menuCamera = new GameObject("District overview", typeof(Camera), typeof(AudioListener));
            menuCamera.transform.SetParent(transform, false);
            overview = menuCamera.GetComponent<Camera>();
            if (skyMaterial)
            {
                originalSkybox = RenderSettings.skybox;
                skybox = new Material(skyMaterial);
                RenderSettings.skybox = skybox;
            }
            overview.clearFlags = skybox ? CameraClearFlags.Skybox : CameraClearFlags.SolidColor;
            player.Camera.clearFlags = overview.clearFlags;
            overview.fieldOfView = 53f;
            overview.farClipPlane = 130f;
            overview.allowHDR = false;

            var daylight = new GameObject("District sun", typeof(Light));
            daylight.transform.SetParent(transform, false);
            daylight.transform.rotation = Quaternion.Euler(32, -35, 0);
            sun = daylight.GetComponent<Light>();
            sun.type = LightType.Directional;
            sun.shadows = LightShadows.Hard;
            sun.shadowBias = 0.11f;
            sun.shadowNormalBias = 0.28f;
            RenderSettings.sun = sun;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 23;
            RenderSettings.fogEndDistance = 78;

            var pool = new GameObject("Infected pool").transform;
            pool.SetParent(transform, false);
            int poolSize = Mobile ? 8 : 12;
            for (int i = 0; i < poolSize; i++)
            {
                var enemy = new Infected(pool, art);
                infected.Add(enemy);
                foreach (Collider hitbox in enemy.ShotHitboxes) hitboxes.Add(hitbox, enemy);
            }
            view = new CampaignView(this, art.Grain(SurfaceStyle.Concrete));
            ReturnToMenu();
        }

        private void Update()
        {
            if (view == null) return;
            view.Resize();
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (state == ViewState.Paused) Resume();
                else if (state == ViewState.Playing) Pause();
                return;
            }
            if (state != ViewState.Playing) return;

            float dt = Time.deltaTime;
            elapsed += dt;
            bannerTime -= dt;
            damageFlash = Mathf.MoveTowards(damageFlash, 0, dt * 2.8f);
            hitFlash = Mathf.MoveTowards(hitFlash, 0, dt * 5f);
            ReadControls(out Vector2 movement, out Vector2 look);
            player.Tick(dt, movement, look, !Mobile && Input.GetKey(KeyCode.LeftShift),
                jumpRequested || (!Mobile && Input.GetKeyDown(KeyCode.Space)));
            jumpRequested = false;
            if (!Mobile && Input.GetKeyDown(KeyCode.R)) Reload();
            if (!Mobile && Input.GetKeyDown(KeyCode.Q)) Decoy();
            bool wantsFire = Mobile ? view.FireHeld : Input.GetMouseButton(0);
            bool fired = wantsFire && player.TryFire(audio, OnShot);
            if (fired && mission.GunfireAttracts)
            {
                int attracted = Attract(player.Position, 17f + mission.Tier * 0.7f, false);
                if (attracted > 0 && bannerTime <= 0) Message("Gunfire drew attention", 1.5f);
            }

            Barricade nearby = NearestBarrier();
            FieldObject use = NearestObject();
            bool holding = Mobile ? view.UseHeld : Input.GetKey(KeyCode.E);
            if (holding && nearby != null && !fired && movement.sqrMagnitude < 0.13f) Repair(nearby, dt);
            else
            {
                repairTime = 0;
                repairing = null;
                if (holding && !useBefore && use != null) Interact(use);
            }
            useBefore = holding;
            if (state != ViewState.Playing) return;

            bool escorting = mission.Objective == ObjectiveKind.Rescue && phaseStarted;
            if (escorting)
                foreach (CampaignHostage hostage in hostages) hostage.Tick(dt, player.Root.transform, gate.Position);

            AdvanceEncounter(dt);
            if (state != ViewState.Playing) return;
            effects.Tick(dt);
            foreach (Infected enemy in infected)
            {
                if (enemy.Active && state == ViewState.Playing)
                {
                    Vector3 target = player.Position;
                    Action<int> damage = playerDamage;
                    if (escorting)
                    {
                        float closest = Infected.Distance(enemy.Position, target);
                        foreach (CampaignHostage hostage in hostages)
                        {
                            float distance = Infected.Distance(enemy.Position, hostage.Position);
                            if (hostage.Safe || hostage.Health == 0 || distance + 0.6f >= closest) continue;
                            target = hostage.Position;
                            damage = hostage.TakeDamage;
                            closest = distance;
                        }
                    }
                    enemy.Tick(dt, target, player.Position, damage,
                        mission.Objective == ObjectiveKind.Lockdown && phaseStarted, audio);
                }
            }
            if (escorting && state == ViewState.Playing)
            {
                foreach (CampaignHostage hostage in hostages)
                {
                    if (hostage.Health > 0) continue;
                    Finish(false, "A hostage was lost.");
                    return;
                }
            }

            refreshTime -= dt;
            if (refreshTime <= 0 && state == ViewState.Playing)
            {
                refreshTime = 0.06f;
                RefreshHud(nearby, use);
            }
        }

        internal void SelectMissionSlot(int slot)
        {
            selected = (selected - 1) / CampaignCatalog.DistrictSize * CampaignCatalog.DistrictSize + slot + 1;
            ShowMenu();
        }

        internal void SelectDistrict(int change)
        {
            int district = Mathf.Clamp((selected - 1) / CampaignCatalog.DistrictSize + change, 0, districts.Length - 1);
            selected = district * CampaignCatalog.DistrictSize + 1;
            ShowMenu();
        }

        internal void BeginSelected()
        {
            if (selected <= Unlocked) StartMission(selected);
        }

        internal void Restart() => StartMission(mission.Number);

        internal void ReturnToMenu()
        {
            foreach (Infected enemy in infected) enemy.Hide();
            ClearScenario();
            player.Root.SetActive(false);
            overview.gameObject.SetActive(true);
            state = ViewState.Menu;
            LockCursor(false);
            ShowMenu();
        }

        private void ShowMenu()
        {
            var selection = new Mission(selected);
            OpenDistrict(selection.District, false);
            ApplyLighting(false, 0);
            overview.transform.position = selection.District == 0
                ? new Vector3(0.5f, 2.7f, -27.1f) : new Vector3(6.8f, 6.6f, -29.8f);
            overview.transform.LookAt(new Vector3(1f, 2.95f, 8f));
            view.Menu(selection, Unlocked, completed);
        }

        private void StartMission(int number)
        {
            mission = new Mission(number);
            selected = number;
            foreach (Infected enemy in infected) enemy.Hide();
            ClearScenario();
            if (!OpenDistrict(mission.District, true))
            {
                ReturnToMenu();
                view.Modal("District unavailable", "The navigation surface could not be created.", "", null, false);
                return;
            }

            stage = new GameObject($"Mission {number:00} objectives").transform;
            stage.SetParent(transform, false);
            phaseStarted = false;
            gateReady = false;
            spawned = defeated = queued = runners = 0;
            missionScore = 0;
            decoys = mission.Objective == ObjectiveKind.Extract ? (mission.Tier < 6 ? 2 : 1) : 0;
            nextSpawn = 2.1f;
            elapsed = remainingTime = damageFlash = hitFlash = repairTime = refreshTime = decoyLife = 0;
            useBefore = jumpRequested = false;
            ResetTouches();
            CreateObjectives();
            ApplyLighting(mission.Objective == ObjectiveKind.Blackout, 0);
            overview.gameObject.SetActive(false);
            Vector3 face = mission.Number == 1 ? Vector3.forward : (Vector3.zero - entry).normalized;
            player.Enter(entry, face, mission.StartingReserve, overview.backgroundColor);
            state = ViewState.Playing;
            view.Field(mission);
            view.ShowScore(missionScore);
            LockCursor(true);
            Message(mission.Name, 2.5f);
            RefreshHud(null, NearestObject());
        }

        private void CreateObjectives()
        {
            Vector3[] sites = DistrictLayout.Sites;
            int entryIndex = mission.Pass == 0 ? 0 : (mission.District % 2 == 0 ? 5 : 4);
            entry = sites[entryIndex];
            Vector3 exit = sites[mission.Pass == 0 ? 1 : (entryIndex == 5 ? 4 : 5)];
            if (mission.Objective == ObjectiveKind.Lockdown)
                exit = sites[mission.Pass == 0 ? 9 : 8];

            gate = Place(FieldObjectKind.Gate, exit, false);
            int startSlot = mission.Number == 1 ? 0 : (mission.District * 2 + mission.Pass * 3 + (int)mission.Objective) % CacheSites.Length;
            if (mission.Objective is ObjectiveKind.Supplies or ObjectiveKind.Blackout)
            {
                FieldObjectKind kind = mission.Objective == ObjectiveKind.Supplies ? FieldObjectKind.Supply : FieldObjectKind.Fuse;
                for (int i = 0; i < CacheSites.Length && remaining.Count < mission.Targets; i++)
                {
                    Vector3 site = sites[CacheSites[(startSlot + i * 3) % CacheSites.Length]];
                    if (Infected.Distance(site, entry) > 7f && Infected.Distance(site, exit) > 3f)
                        remaining.Add(Place(kind, site));
                }
            }
            else if (mission.Objective is ObjectiveKind.Lockdown or ObjectiveKind.Extract)
            {
                Vector3 panel = mission.Objective == ObjectiveKind.Lockdown
                    ? exit - Vector3.forward * Mathf.Sign(exit.z) * 2.1f
                    : sites[mission.Pass == 0 ? 8 : 9];
                console = Place(FieldObjectKind.Console, panel);
                if (mission.Objective == ObjectiveKind.Lockdown)
                {
                    float z = exit.z;
                    barriers.Add(new Barricade(stage, art, new Vector3(-4.4f, 0, z), new Vector3(-5.65f, 0, z)));
                    barriers.Add(new Barricade(stage, art, new Vector3(4.4f, 0, z), new Vector3(5.65f, 0, z)));
                }
            }
            else if (mission.Objective == ObjectiveKind.Rescue)
            {
                Vector3 position = sites[mission.District % 2 == 0 ? 6 : 7];
                rally = Place(FieldObjectKind.Rally, position);
                for (int i = 0; i < 2; i++)
                {
                    Vector3 offset = new(i == 0 ? -0.8f : 0.8f, 0f, 0.86f);
                    hostages.Add(new CampaignHostage(stage, art, position + offset, i));
                }
            }

            Place(FieldObjectKind.Ammo, entry + (Vector3.zero - entry).normalized * 2.4f + Vector3.right * 0.95f);
            Place(FieldObjectKind.Ammo, sites[6] + Vector3.forward * 1.5f);
            Place(FieldObjectKind.Ammo, sites[7] - Vector3.forward * 1.5f);
            if (mission.Objective == ObjectiveKind.Sweep && mission.Tier >= 5)
                Place(FieldObjectKind.Ammo, sites[9] + Vector3.right * 1.6f);
            decoyBeacon = art.Box(stage, "Noise decoy", Vector3.zero, new Vector3(0.25f, 0.18f, 0.25f),
                art.Paint("F4AE65", true), false);
            decoyBeacon.gameObject.SetActive(false);
        }

        private FieldObject Place(FieldObjectKind kind, Vector3 position, bool visible = true)
        {
            var fieldObject = new FieldObject(stage, art, kind, position, visible);
            objects.Add(fieldObject);
            return fieldObject;
        }

        private bool OpenDistrict(int district, bool navigable)
        {
            DistrictLayout next = districts[district] ??= new DistrictLayout(district, art, transform);
            if (world != next || !navigable) world?.Close();
            world = next;
            return world.Open(navigable);
        }

        private void ApplyLighting(bool blackout, int restored)
        {
            Color sky = blackout
                ? Color.Lerp(CampaignArt.Hex("293841"), world.SkyColor, 0.07f + restored * 0.12f)
                : world.SkyColor;
            bool jungle = world == districts[districts.Length - 1];
            RenderSettings.fogColor = sky;
            RenderSettings.fogStartDistance = jungle ? 6f : 18f;
            RenderSettings.fogEndDistance = jungle ? 36f : 81f;
            RenderSettings.ambientLight = blackout
                ? Color.Lerp(CampaignArt.Hex("334755"), CampaignArt.Hex("85928F"), restored * 0.2f)
                : jungle ? CampaignArt.Hex("9CA48A") : CampaignArt.Hex("A29C8E");
            sun.color = blackout ? CampaignArt.Hex("A3C9F3") : world.SunColor;
            sun.intensity = blackout ? 0.43f + restored * 0.21f : jungle ? 0.95f : 1.45f;
            sun.transform.rotation = Quaternion.Euler(world.SunAngle, -144f, 0);
            if (skybox)
            {
                skybox.SetColor("_Horizon", sky);
                skybox.SetColor("_Zenith", blackout ? CampaignArt.Hex("152633") : world.ZenithColor);
                skybox.SetColor("_SunColor", sun.color * (blackout ? 0.14f : jungle ? 0.58f : 0.9f));
                skybox.SetVector("_SunDirection", -sun.transform.forward);
            }
            overview.backgroundColor = sky;
            player.Camera.backgroundColor = sky;
        }

        private void AdvanceEncounter(float dt)
        {
            if (decoyLife > 0)
            {
                decoyLife -= dt;
                if (decoyLife <= 0) decoyBeacon.gameObject.SetActive(false);
            }
            if (phaseStarted && mission.Objective is ObjectiveKind.Lockdown or ObjectiveKind.Extract)
            {
                remainingTime = Mathf.Max(0, remainingTime - dt);
                if (remainingTime <= 0)
                {
                    if (mission.Objective == ObjectiveKind.Extract)
                    {
                        Finish(false, "The pickup window closed.");
                        return;
                    }
                    if (!gateReady) OpenGate("Shelter unlocked");
                }
            }

            if (gateReady && Infected.Distance(player.Position, gate.Position) <= 1.28f)
            {
                if (mission.Objective != ObjectiveKind.Rescue || hostages.TrueForAll(hostage => hostage.Safe && hostage.Health > 0))
                {
                    Finish(true, mission.Objective == ObjectiveKind.Rescue
                        ? "Both hostages reached refuge with you." : "You reached safety.");
                    return;
                }
            }

            nextSpawn -= dt;
            if (nextSpawn > 0 || ActiveCount() >= ActiveLimit) return;
            bool wave = mission.Objective switch
            {
                ObjectiveKind.Sweep => spawned < mission.Targets,
                ObjectiveKind.Supplies => spawned < (phaseStarted ? mission.HordeSize : 3 + mission.Tier / 2),
                ObjectiveKind.Lockdown => phaseStarted && !gateReady,
                ObjectiveKind.Blackout => queued > 0 || (!gateReady && spawned < 2 + mission.Tier / 2),
                ObjectiveKind.Extract => phaseStarted || spawned < 2 + mission.Tier / 3,
                ObjectiveKind.Rescue => spawned < (phaseStarted ? mission.HordeSize : 2 + mission.Tier / 4),
                _ => false
            };
            if (wave) Spawn();
        }

        private void Spawn()
        {
            Infected available = null;
            foreach (var enemy in infected)
                if (!enemy.Active)
                {
                    available = enemy;
                    break;
                }
            if (available == null) return;

            InfectedKind role = InfectedKind.Walker;
            if (runners > 0) role = InfectedKind.Runner;
            else if (mission.HasPouncers && (mission.Jungle ? spawned % 4 == 1 : spawned % 7 == 4))
                role = InfectedKind.Pouncer;
            else if (mission.HasBrutes && spawned % 5 == 3) role = InfectedKind.Brute;
            else if (mission.Tier >= 4 && spawned % 4 == 3 && mission.Objective != ObjectiveKind.Sweep)
                role = InfectedKind.Runner;
            bool hunt = mission.Objective is ObjectiveKind.Sweep or ObjectiveKind.Lockdown ||
                phaseStarted && (mission.Objective is ObjectiveKind.Extract or ObjectiveKind.Supplies or ObjectiveKind.Rescue) ||
                role is InfectedKind.Runner or InfectedKind.Pouncer;
            Vector3 point;
            Barricade barrier = mission.Objective == ObjectiveKind.Lockdown ? barriers[spawned % barriers.Count] : null;
            if (mission.Number == 1)
            {
                float x = spawned == 0 ? 0 : spawned == 1 ? -2.3f : 2.3f;
                point = new Vector3(x, 0, -14f + spawned * 2f);
            }
            else if (!mission.Jungle || role != InfectedKind.Pouncer || !TryAmbush(out point))
            {
                var approaches = DistrictLayout.Approaches;
                point = approaches[0];
                for (int i = 0; i < approaches.Length; i++)
                {
                    point = approaches[(spawned + i + mission.Tier * 3 + (int)mission.Objective) % approaches.Length];
                    if (Infected.Distance(point, player.Position) > (hunt ? 9f : 11f)) break;
                }
            }
            nextSpawn = mission.SpawnInterval;
            if (!NavMesh.SamplePosition(point, out NavMeshHit hit, 3f, NavMesh.AllAreas)) return;
            available.Spawn(hit.position, role, hunt, barrier, mission.Tier);
            if (decoyLife > 0) available.Hear(decoyBeacon.position, 29f, true);
            spawned++;
            if (queued > 0) queued--;
            if (runners > 0) runners--;
            if (role == InfectedKind.Runner && mission.Objective == ObjectiveKind.Blackout)
            {
                audio.Play(Cue.Runner, 0.72f);
                Message("Runner approaching", 1.55f);
            }
        }

        private bool TryAmbush(out Vector3 point)
        {
            Transform facing = player.Root.transform;
            for (int i = 0; i < 6; i++)
            {
                float angle = (i % 2 == 0 ? 1f : -1f) * (96f + i / 2 * 26f);
                Vector3 direction = Quaternion.Euler(0, angle, 0) * facing.forward;
                if (!NavMesh.SamplePosition(player.Position + direction * (6f + i * 0.22f),
                    out NavMeshHit hit, 1.8f, NavMesh.AllAreas)) continue;
                if (Infected.Distance(player.Position, hit.position) < 5f ||
                    Vector3.Dot(facing.forward, (hit.position - player.Position).normalized) > 0.1f) continue;
                bool besideHostage = false;
                foreach (CampaignHostage hostage in hostages)
                    if (!hostage.Safe && Infected.Distance(hostage.Position, hit.position) < 4f)
                        besideHostage = true;
                if (besideHostage) continue;
                point = hit.position;
                return true;
            }
            point = Vector3.zero;
            return false;
        }

        private int ActiveCount()
        {
            int count = 0;
            foreach (var enemy in infected) if (enemy.Active) count++;
            return count;
        }

        private void OnShot(RaycastHit hit)
        {
            if (!hitboxes.TryGetValue(hit.collider, out Infected enemy) || !enemy.Active) return;
            hitFlash = 1f;
            bool headshot = hit.collider == enemy.HeadHitbox;
            int points = headshot ? HeadshotPoints : BodyHitPoints;
            missionScore += points;
            view.ShowScore(missionScore, points, headshot);
            StrikeResult result = enemy.Strike(player.Position);
            effects.Hit(hit.point, hit.normal, result == StrikeResult.Armor);
            audio.PlayAt(result == StrikeResult.Armor ? Cue.Armor : result == StrikeResult.Defeated ? Cue.Down : Cue.Hit,
                hit.point, 0.86f);
            if (result != StrikeResult.Defeated) return;
            defeated++;
            if (mission.Objective == ObjectiveKind.Sweep && defeated >= mission.Targets)
                OpenGate("Route cleared");
        }

        private void DamagePlayer(int amount)
        {
            player.Health = Mathf.Max(0, player.Health - amount);
            damageFlash = 1;
            repairTime = 0;
            audio.Play(Cue.Hit);
            if (player.Health <= 0) Finish(false, "The infected overran your position.");
        }

        private void Interact(FieldObject target)
        {
            target.Use();
            if (target.Kind == FieldObjectKind.Ammo)
            {
                player.AddAmmo(21);
                audio.Play(Cue.Pickup);
                Message("+21 rounds", 1.4f);
                return;
            }
            if (target == rally)
            {
                rally = null;
                phaseStarted = true;
                nextSpawn = 0.35f;
                Attract(target.Position, 30f, false);
                OpenGate("Hostages following · lead them to refuge");
                return;
            }
            if (target == console)
            {
                phaseStarted = true;
                remainingTime = mission.Objective == ObjectiveKind.Lockdown ? mission.HoldTime : mission.ExtractionTime;
                console = null;
                nextSpawn = 0.6f;
                audio.Play(Cue.Alert, 0.59f);
                Attract(target.Position, 33f, false);
                if (mission.Objective == ObjectiveKind.Extract) OpenGate("Extraction called");
                else Message("Gate timer started", 1.8f);
                return;
            }
            remaining.Remove(target);
            if (target.Kind == FieldObjectKind.Fuse)
            {
                ApplyLighting(true, mission.Targets - remaining.Count);
                queued += 1 + mission.Tier / 4;
                runners++;
                nextSpawn = Mathf.Min(nextSpawn, 0.55f);
                audio.Play(Cue.Alert, 0.55f);
                Attract(target.Position, 28f, false);
                Message("Power restored · alarm triggered", 2.3f);
            }
            else
            {
                phaseStarted = true;
                nextSpawn = Mathf.Min(nextSpawn, 0.25f);
                player.AddAmmo(12);
                audio.Play(Cue.Pickup);
                audio.Play(Cue.Alert, 0.52f);
                Attract(target.Position, 28f, false);
                Message("Cache loaded · horde inbound", 1.8f);
            }
            if (remaining.Count == 0)
            {
                if (mission.Objective == ObjectiveKind.Blackout && runners > 0 && ActiveCount() < ActiveLimit)
                    Spawn();
                OpenGate(mission.Objective == ObjectiveKind.Blackout ? "Grid online · reach the safe zone" : "Supplies loaded · break through the horde");
            }
        }

        private void Repair(Barricade barrier, float dt)
        {
            if (repairing != barrier) repairTime = 0;
            repairing = barrier;
            repairTime += dt;
            if (repairTime < 1.35f) return;
            barrier.Repair();
            audio.Play(Cue.Pickup, 0.48f);
            repairTime = 0;
            Message("Barrier repaired", 1.12f);
        }

        private void OpenGate(string message)
        {
            gateReady = true;
            gate.Reveal();
            Message(message, 2.2f);
        }

        internal void Reload()
        {
            if (state == ViewState.Playing) player.Reload(audio);
        }

        internal void Jump()
        {
            if (state == ViewState.Playing) jumpRequested = true;
        }

        internal void Decoy()
        {
            if (state != ViewState.Playing || decoys <= 0 || decoyLife > 0) return;
            Vector3 forward = player.Root.transform.forward;
            Vector3 start = player.Position + Vector3.up * 0.7f;
            float distance = Physics.Raycast(start, forward, out RaycastHit wall, 11f, Infected.ObstacleMask, QueryTriggerInteraction.Ignore)
                ? Mathf.Max(1f, wall.distance - 0.7f) : 11f;
            Vector3 target = player.Position + forward * distance;
            if (!NavMesh.SamplePosition(target, out NavMeshHit hit, 2.8f, NavMesh.AllAreas)) return;
            decoys--;
            decoyLife = 4.8f;
            decoyBeacon.position = hit.position + Vector3.up * 0.1f;
            decoyBeacon.gameObject.SetActive(true);
            int affected = Attract(hit.position, 29f, true);
            audio.Play(Cue.Alert, 0.46f);
            Message(affected > 0 ? "Decoy diverted nearby infected" : "Decoy deployed", 1.65f);
        }

        private int Attract(Vector3 point, float radius, bool decoy)
        {
            int count = 0;
            foreach (var enemy in infected) if (enemy.Hear(point, radius, decoy)) count++;
            return count;
        }

        private FieldObject NearestObject()
        {
            FieldObject nearest = null;
            float range = UseRange;
            foreach (var item in objects)
            {
                if (!item.Root.gameObject.activeSelf || item.Kind == FieldObjectKind.Gate ||
                    (item.Kind == FieldObjectKind.Fuse && !remaining.Contains(item))) continue;
                float distance = Infected.Distance(player.Position, item.Position);
                if (distance >= range) continue;
                if (Physics.Linecast(player.Position + Vector3.up * 0.85f, item.Position + Vector3.up * 0.85f, Infected.ObstacleMask,
                        QueryTriggerInteraction.Ignore)) continue;
                nearest = item;
                range = distance;
            }
            return nearest;
        }

        private Barricade NearestBarrier()
        {
            foreach (Barricade barrier in barriers)
                if (barrier.Health < 100 && Infected.Distance(player.Position, barrier.Position) <= UseRange)
                    return barrier;
            return null;
        }

        private void RefreshHud(Barricade near, FieldObject item)
        {
            string order = !gateReady ? mission.Order : mission.Objective switch
            {
                ObjectiveKind.Extract => "Reach pickup before the timer ends",
                ObjectiveKind.Rescue => "Escort both hostages to refuge",
                ObjectiveKind.Supplies => "Deliver the supplies to safety",
                _ => "Enter the marked safe zone"
            };
            string hint = mission.Objective switch
            {
                ObjectiveKind.Sweep => $"{defeated} / {mission.Targets} infected cleared",
                ObjectiveKind.Supplies => $"{mission.Targets - remaining.Count} / {mission.Targets} caches loaded" +
                    (phaseStarted ? "  ·  Horde active" : ""),
                ObjectiveKind.Lockdown when phaseStarted && !gateReady => $"Gate opens in {Mathf.CeilToInt(remainingTime)}s",
                ObjectiveKind.Lockdown when !phaseStarted => "Start the gate timer at the shelter panel",
                ObjectiveKind.Blackout => $"{mission.Targets - remaining.Count} / {mission.Targets} circuits restored",
                ObjectiveKind.Extract when phaseStarted => $"{Mathf.CeilToInt(remainingTime)}s until pickup closes",
                ObjectiveKind.Extract => "Find the radio and call for pickup",
                ObjectiveKind.Rescue when phaseStarted => $"{(hostages[0].Safe ? 1 : 0) + (hostages[1].Safe ? 1 : 0)} / 2 hostages at refuge",
                ObjectiveKind.Rescue => "Reach the marked rally point",
                _ => "Gate open"
            };
            string interact = near != null
                ? repairTime > 0 ? $"Repairing  {repairTime / 1.35f:P0}" : $"{(Mobile ? "Hold USE" : "Hold E")}  ·  Repair barrier"
                : item == null ? "" : $"{(Mobile ? "USE" : "E")}  ·  {item.Label}";
            string tactical = mission.Objective switch
            {
                ObjectiveKind.Lockdown => $"BARRIERS    {barriers[0].Health}%   /   {barriers[1].Health}%",
                ObjectiveKind.Extract => $"DECOYS    {decoys}" + (Mobile ? "" : "    [Q]"),
                ObjectiveKind.Rescue => $"HOSTAGE A    {hostages[0].Health}%      HOSTAGE B    {hostages[1].Health}%",
                _ => ""
            };
            view.UpdateField(order, hint, player.Health, player.Ammo, player.Reserve, player.Reloading,
                bannerTime > 0 ? banner : "", interact, tactical, damageFlash, hitFlash);
            FieldObject marker = gateReady ? gate : console ?? rally;
            if (marker == null)
            {
                float best = float.MaxValue;
                foreach (FieldObject objective in remaining)
                {
                    float distance = Infected.Distance(player.Position, objective.Position);
                    if (distance >= best) continue;
                    marker = objective;
                    best = distance;
                }
            }
            view.Track(player.Camera, marker == null ? Vector3.zero : marker.Position + Vector3.up * 1.9f, marker == null
                ? "" : $"{marker.Label.ToUpperInvariant()}   {Infected.Distance(player.Position, marker.Position):0} m");
        }

        private void Message(string text, float time)
        {
            banner = text;
            bannerTime = time;
        }

        internal void Pause()
        {
            if (state != ViewState.Playing) return;
            state = ViewState.Paused;
            foreach (var enemy in infected) enemy.Stop(true);
            foreach (var hostage in hostages) hostage.Stop();
            LockCursor(false);
            ResetTouches();
            view.Modal("Mission paused", mission.Name, "Resume", Resume, true);
        }

        private void Resume()
        {
            foreach (var enemy in infected) enemy.Stop(false);
            view.Field(mission);
            state = ViewState.Playing;
            LockCursor(true);
        }

        private void Finish(bool won, string details)
        {
            state = ViewState.Result;
            foreach (var enemy in infected) enemy.Stop(true);
            foreach (var hostage in hostages) hostage.Stop();
            effects.Clear();
            LockCursor(false);
            ResetTouches();
            if (won)
            {
                if (!IsTestingMissions)
                {
                    completed = Mathf.Max(completed, mission.Number);
                    PlayerPrefs.SetInt(ProgressKey, completed);
                    PlayerPrefs.Save();
                }
                audio.Play(Cue.Complete);
            }
            string time = $"{Mathf.FloorToInt(elapsed / 60):00}:{Mathf.FloorToInt(elapsed) % 60:00}";
            bool hasNext = won && mission.Number < CampaignCatalog.Count;
            if (hasNext) selected = mission.Number + 1;
            Action next = hasNext ? () => StartMission(mission.Number + 1) : won ? null : Restart;
            view.Modal(won ? "Mission complete" : "Mission failed", $"{details}\n{time}  ·  {defeated} infected cleared\nScore   {missionScore}",
                hasNext ? "Next mission" : "Retry mission", next, won);
        }

        private void ReadControls(out Vector2 movement, out Vector2 look)
        {
            if (!Mobile)
            {
                movement = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
                look = new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y")) * 2.2f;
                return;
            }

            movement = Vector2.zero;
            look = Vector2.zero;
            bool movePresent = false;
            bool aimPresent = false;
            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch touch = Input.GetTouch(i);
                if (touch.phase is TouchPhase.Ended or TouchPhase.Canceled) continue;
                if (touch.phase == TouchPhase.Began && !view.IsAction(touch.position))
                {
                    if (touch.position.x < Screen.width * 0.45f && moveFinger == -1)
                    {
                        moveFinger = touch.fingerId;
                        touchOrigin = touch.position;
                    }
                    else if (touch.position.x >= Screen.width * 0.45f && aimFinger == -1)
                        aimFinger = touch.fingerId;
                }
                if (touch.fingerId == moveFinger)
                {
                    movement = Vector2.ClampMagnitude((touch.position - touchOrigin) / (Screen.height * 0.13f), 1f);
                    movePresent = true;
                }
                if (touch.fingerId == aimFinger)
                {
                    look = touch.deltaPosition * (87f / Screen.height);
                    aimPresent = true;
                }
            }
            if (!movePresent) moveFinger = -1;
            if (!aimPresent) aimFinger = -1;
        }

        private void ResetTouches()
        {
            moveFinger = aimFinger = -1;
            view.ClearTouches();
        }

        private void LockCursor(bool locked)
        {
            if (Mobile) return;
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

        private void ClearScenario()
        {
            if (stage)
            {
                stage.gameObject.SetActive(false);
                Destroy(stage.gameObject);
            }
            objects.Clear();
            remaining.Clear();
            barriers.Clear();
            hostages.Clear();
            effects?.Clear();
            audio?.Silence();
            repairing = null;
            console = null;
            gate = null;
            rally = null;
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused && view != null) Pause();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void OpenFromLegacyEntry()
        {
            if (SceneManager.GetActiveScene().path == "Assets/Scenes/LoadingScene.unity" &&
                SceneUtility.GetBuildIndexByScenePath(CampaignScene) >= 0)
                SceneManager.LoadSceneAsync(CampaignScene);
        }

        private void OnDestroy()
        {
            if (skybox)
            {
                if (RenderSettings.skybox == skybox) RenderSettings.skybox = originalSkybox;
                Destroy(skybox);
            }
            foreach (DistrictLayout district in districts) district?.Dispose();
            audio?.Dispose();
            art?.Dispose();
        }
    }
}
