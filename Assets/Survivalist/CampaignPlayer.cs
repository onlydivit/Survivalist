using System;
using UnityEngine;

namespace Survivalist
{
    internal sealed class CampaignPlayer
    {
        internal const int MagazineSize = 12;
        internal readonly GameObject Root;
        internal Camera Camera { get; }
        internal int Health { get; set; }
        internal int Ammo { get; private set; }
        internal int Reserve { get; private set; }
        internal bool Reloading => reloadTime > 0;
        internal Vector3 Position => Root.transform.position;
        private readonly CharacterController controller;
        private readonly Transform weapon;
        private readonly Transform flash;
        private readonly Vector3 rest = new(0.25f, -0.22f, 0.47f);
        private float pitch;
        private float velocityY;
        private float reloadTime;
        private float fireTime;
        private float recoil;
        private float step;
        private float flashTime;

        internal CampaignPlayer(Transform parent, CampaignArt art)
        {
            Root = new GameObject("Survivor") { layer = 2 };
            Root.transform.SetParent(parent, false);
            controller = Root.AddComponent<CharacterController>();
            controller.height = 1.76f;
            controller.center = Vector3.up * 0.88f;
            controller.radius = 0.36f;
            controller.stepOffset = 0.26f;
            controller.minMoveDistance = 0;

            var cameraObject = new GameObject("Survivor view");
            cameraObject.transform.SetParent(Root.transform, false);
            Camera = cameraObject.AddComponent<Camera>();
            Camera.fieldOfView = 65;
            Camera.clearFlags = CameraClearFlags.SolidColor;
            Camera.nearClipPlane = 0.05f;
            Camera.farClipPlane = 115f;
            Camera.allowHDR = false;
            cameraObject.AddComponent<AudioListener>();

            weapon = new GameObject("Field carbine").transform;
            weapon.SetParent(Camera.transform, false);
            Material steel = art.Paint("435054", style: SurfaceStyle.Metal);
            Material dark = art.Paint("25343A");
            Material grip = art.Paint("634F39");
            Material edge = art.Paint("83918A");
            art.Beveled(weapon, "Receiver", new Vector3(0, 0.014f, 0.075f), new Vector3(0.098f, 0.093f, 0.36f), steel, false);
            art.Beveled(weapon, "Vent rail", new Vector3(0, 0.066f, 0.098f), new Vector3(0.079f, 0.014f, 0.3f), edge, false);
            art.Beveled(weapon, "Stock", new Vector3(0, -0.015f, -0.131f), new Vector3(0.082f, 0.085f, 0.17f), dark, false);
            art.Beveled(weapon, "Barrel", new Vector3(0, 0.034f, 0.31f), new Vector3(0.049f, 0.049f, 0.17f), dark, false);
            for (int i = 0; i < 4; i++)
                art.Box(weapon, "Rail notch", new Vector3(0, 0.074f, 0.071f + i * 0.036f),
                    new Vector3(0.071f, 0.005f, 0.013f), dark, false);
            art.Box(weapon, "Sight", new Vector3(0, 0.087f, 0.199f), new Vector3(0.039f, 0.044f, 0.042f), dark, false);
            art.Beveled(weapon, "Magazine", new Vector3(0, -0.09f, 0.137f), new Vector3(0.065f, 0.137f, 0.091f), dark, false)
                .localRotation = Quaternion.Euler(15, 0, 0);
            art.Box(weapon, "Grip", new Vector3(0, -0.079f, -0.045f), new Vector3(0.077f, 0.125f, 0.075f), grip, false);
            art.Box(weapon, "Indicator", new Vector3(-0.051f, 0.025f, 0.135f), new Vector3(0.007f, 0.012f, 0.039f),
                art.Paint("F2BF77", true), false);
            flash = art.Box(weapon, "Muzzle flash", new Vector3(0, 0.034f, 0.412f), new Vector3(0.09f, 0.09f, 0.145f),
                art.Paint("FFDD9B", true), false);
            flash.gameObject.SetActive(false);
        }

        internal void Enter(Vector3 position, Vector3 forward, int reserve, Color sky)
        {
            controller.enabled = false;
            Root.transform.SetPositionAndRotation(position + Vector3.up * 0.07f, Quaternion.LookRotation(forward));
            Camera.transform.localPosition = Vector3.up * 1.59f;
            Camera.transform.localRotation = Quaternion.identity;
            Camera.backgroundColor = sky;
            pitch = 0f;
            velocityY = -2;
            fireTime = 0f;
            reloadTime = 0f;
            recoil = 0f;
            flashTime = 0f;
            Health = 100;
            Ammo = MagazineSize;
            Reserve = reserve;
            Root.SetActive(true);
            controller.enabled = true;
        }

        internal void Tick(float dt, Vector2 direction, Vector2 look, bool sprint, bool jump)
        {
            Root.transform.Rotate(0, look.x, 0);
            pitch = Mathf.Clamp(pitch - look.y, -71f, 75f);
            Camera.transform.localRotation = Quaternion.Euler(pitch, 0, 0);
            if (controller.isGrounded) velocityY = jump ? 4.2f : -2f;
            velocityY -= 16f * dt;
            Vector3 move = Root.transform.right * direction.x + Root.transform.forward * direction.y;
            float speed = sprint ? 6.65f : 4.9f;
            controller.Move((Vector3.ClampMagnitude(move, 1f) * speed + Vector3.up * velocityY) * dt);

            if (reloadTime > 0)
            {
                reloadTime -= dt;
                if (reloadTime <= 0)
                {
                    int rounds = Mathf.Min(MagazineSize - Ammo, Reserve);
                    Ammo += rounds;
                    Reserve -= rounds;
                }
            }
            fireTime = Mathf.Max(0, fireTime - dt);
            recoil = Mathf.MoveTowards(recoil, 0, dt * 0.85f);
            flashTime -= dt;
            if (flashTime <= 0 && flash.gameObject.activeSelf) flash.gameObject.SetActive(false);
            step += dt * (sprint ? 13 : 9);
            float sway = Mathf.Sin(step) * direction.magnitude * 0.012f;
            float lower = Reloading ? Mathf.Sin(Mathf.Clamp01(reloadTime / 1.08f) * Mathf.PI) * 0.2f : 0;
            weapon.localPosition = rest + new Vector3(sway, -lower - Mathf.Abs(sway) - recoil * 0.12f, -recoil);
            weapon.localRotation = Quaternion.Euler(-2f - recoil * 24f + lower * 60f, -7f, -4f);
        }

        internal bool TryFire(CampaignAudio audio, Action<RaycastHit> onHit)
        {
            if (fireTime > 0 || Reloading) return false;
            if (Ammo <= 0)
            {
                Reload(audio);
                return false;
            }
            Ammo--;
            fireTime = 0.25f;
            recoil = 0.1f;
            flashTime = 0.047f;
            flash.gameObject.SetActive(true);
            audio.Play(Cue.Fire);
            // Match this shot to the pose currently visible between physics steps.
            Physics.SyncTransforms();
            if (Physics.Raycast(Camera.transform.position, Camera.transform.forward, out RaycastHit hit,
                70f, 1, QueryTriggerInteraction.Collide)) onHit(hit);
            return true;
        }

        internal void Reload(CampaignAudio audio)
        {
            if (Reloading || Ammo == MagazineSize || Reserve == 0) return;
            reloadTime = 1.08f;
            audio.Play(Cue.Reload);
        }

        internal void AddAmmo(int rounds) => Reserve += rounds;
    }
}
