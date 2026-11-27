using UnityEngine;

namespace Survivalist
{
    internal sealed class CampaignEffects
    {
        private struct Fleck
        {
            internal Transform Transform;
            internal MeshRenderer Renderer;
            internal Vector3 Velocity;
            internal float Time;
        }

        private readonly Fleck[] pieces = new Fleck[48];
        private readonly Material dark;
        private readonly Material red;
        private readonly Material spark;
        private int next;

        internal CampaignEffects(Transform parent, CampaignArt art)
        {
            dark = art.Paint("492825");
            red = art.Paint("874139");
            spark = art.Paint("FFD196", true);
            for (int i = 0; i < pieces.Length; i++)
            {
                Transform part = art.Box(parent, "Impact fleck", Vector3.zero, Vector3.one, red, false);
                part.gameObject.SetActive(false);
                pieces[i] = new Fleck { Transform = part, Renderer = part.GetComponent<MeshRenderer>() };
            }
        }

        internal void Hit(Vector3 point, Vector3 normal, bool armored)
        {
            int count = armored ? 7 : 9;
            for (int i = 0; i < count; i++)
            {
                ref Fleck piece = ref pieces[next];
                next = (next + 1) % pieces.Length;
                float size = Random.Range(0.027f, 0.067f);
                piece.Transform.position = point + normal * 0.04f + Random.insideUnitSphere * 0.07f;
                piece.Transform.localScale = new Vector3(size, size, size * (armored ? 2.9f : 1.45f));
                piece.Transform.rotation = Random.rotation;
                piece.Renderer.sharedMaterial = armored ? spark : i % 2 == 0 ? dark : red;
                piece.Velocity = normal * Random.Range(0.8f, 2.9f) + Random.insideUnitSphere * 1.65f + Vector3.up * 0.5f;
                piece.Time = Random.Range(0.18f, 0.42f);
                piece.Transform.gameObject.SetActive(true);
            }
        }

        internal void Tick(float delta)
        {
            for (int i = 0; i < pieces.Length; i++)
            {
                ref Fleck piece = ref pieces[i];
                if (piece.Time <= 0) continue;
                piece.Time -= delta;
                if (piece.Time <= 0)
                {
                    piece.Transform.gameObject.SetActive(false);
                    continue;
                }
                piece.Transform.position += piece.Velocity * delta;
                piece.Velocity.y -= 6.2f * delta;
            }
        }

        internal void Clear()
        {
            for (int i = 0; i < pieces.Length; i++)
            {
                pieces[i].Time = 0;
                pieces[i].Transform.gameObject.SetActive(false);
            }
        }
    }
}
