using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace Survivalist
{
    public sealed class DistrictLayout : IDisposable
    {
        public static readonly Vector3[] Sites =
        {
            new(0, 0, -24), new(0, 0, 24), new(-23, 0, -18), new(23, 0, 18),
            new(23, 0, -18), new(-23, 0, 18), new(-17.5f, 0, 0), new(17.5f, 0, 0),
            new(0, 0, -11), new(0, 0, 11), new(-11, 0, -23), new(11, 0, 23)
        };
        public static readonly Vector3[] Approaches =
        {
            new(-24, 0, -25), new(24, 0, 25), new(-24, 0, 25), new(24, 0, -25),
            new(0, 0, -28), new(0, 0, 28), new(-26, 0, 0), new(26, 0, 0)
        };

        private static readonly string[] Sky = { "BC9D7F", "BA8872", "CAB498", "99ABB3", "657D69" };
        private static readonly string[] Zenith = { "394C57", "5B4D52", "55646B", "3A5668", "273B3B" };
        private static readonly string[] Ground = { "69635A", "5D534C", "68645A", "706B62", "474A31" };
        private static readonly string[] Light = { "FFE2BB", "FFD1AD", "FFE3BF", "D5E6F2", "D3DF9D" };
        private static readonly string[] BaseWall = { "685E53", "514843", "74675A", "635C52", "55563C" };
        private static readonly string[] Trim = { "998C73", "A76E48", "A69B87", "938F84", "6A6346" };
        private static readonly string[] Foliage = { "3C4E36", "4C653B", "567044", "65764A" };

        private readonly CampaignArt art;
        private readonly int index;
        private readonly Dictionary<Material, List<CombineInstance>> batches = new();
        private readonly List<NavMeshBuildSource> sources = new();
        private readonly List<Mesh> meshes = new();
        private readonly GameObject root;
        private NavMeshData navMesh;
        private NavMeshDataInstance activeNavMesh;
        public Color SkyColor => CampaignArt.Hex(Sky[index]);
        public Color ZenithColor => CampaignArt.Hex(Zenith[index]);
        public Color SunColor => CampaignArt.Hex(Light[index]);
        public float SunAngle => 24f + index * 4f;

        public DistrictLayout(int index, CampaignArt art, Transform parent)
        {
            this.art = art;
            this.index = index;
            root = new GameObject(CampaignCatalog.Districts[index]);
            root.transform.SetParent(parent, false);
            Build();
            root.SetActive(false);
        }

        public bool Open(bool navigable)
        {
            root.SetActive(true);
            if (!navigable) return true;
            if (activeNavMesh.valid) return true;
            if (!navMesh)
            {
                var settings = NavMesh.GetSettingsByIndex(0);
                settings.agentRadius = 0.42f;
                settings.agentClimb = 0.25f;
                settings.overrideVoxelSize = true;
                settings.voxelSize = 0.17f;
                settings.overrideTileSize = true;
                settings.tileSize = 128;
                navMesh = NavMeshBuilder.BuildNavMeshData(settings, sources,
                    new Bounds(new Vector3(0, 2, 0), new Vector3(62, 9, 65)), Vector3.zero, Quaternion.identity);
            }
            if (!navMesh) return false;
            activeNavMesh = NavMesh.AddNavMeshData(navMesh);
            return activeNavMesh.valid;
        }

        public void Close()
        {
            if (activeNavMesh.valid) activeNavMesh.Remove();
            root.SetActive(false);
        }

        private void Build()
        {
            SurfaceStyle surface = index == 4 ? SurfaceStyle.Dirt : SurfaceStyle.Concrete;
            Box(0, -0.4f, 0, 60, 0.8f, 64, Ground[index], true, true, style: surface);
            Box(0, -0.45f, 5, 155, 0.75f, 166, Ground[index], style: surface);
            float edgeHeight = index == 4 ? 0.65f : 1.6f;
            Box(0, edgeHeight * 0.5f, -31.4f, 60, edgeHeight, 0.7f, BaseWall[index], true, style: surface);
            Box(0, edgeHeight * 0.5f, 31.4f, 60, edgeHeight, 0.7f, BaseWall[index], true, style: surface);
            Box(-29.4f, edgeHeight * 0.5f, 0, 0.7f, edgeHeight, 63, BaseWall[index], true, style: surface);
            Box(29.4f, edgeHeight * 0.5f, 0, 0.7f, edgeHeight, 63, BaseWall[index], true, style: surface);
            if (index != 4)
            {
                Box(0, 1.65f, 31.4f, 60, 0.15f, 0.84f, Trim[index], style: SurfaceStyle.Concrete);
                Box(29.4f, 1.65f, 0, 0.85f, 0.15f, 63, Trim[index], style: SurfaceStyle.Concrete);
            }

            switch (index)
            {
                case 0: Market(); break;
                case 1: Foundry(); break;
                case 2: Highway(); break;
                case 3: Stadium(); break;
                case 4: Jungle(); break;
            }
            MergeGeometry();
        }

        private void Market()
        {
            Box(0, 0.006f, 0, 35, 0.012f, 35.8f, "AA9D82", style: SurfaceStyle.Tile);
            Box(0, 0.008f, -24, 42, 0.016f, 11, "4E4F49", style: SurfaceStyle.Asphalt);
            Box(0, 4.15f, -18, 35, 1.25f, 0.54f, "694738", style: SurfaceStyle.Metal);
            Box(-0.4f, 4.21f, -18.29f, 15, 1.09f, 0.07f, "3B3832");
            Sign("HOLLOW MARKET", new Vector3(-0.4f, 4.18f, -18.34f), 1.07f, "E7CC94");
            for (int side = -1; side <= 1; side += 2)
            {
                Box(side * 11.2f, 1.7f, -18, 11, 3.4f, 0.55f, "897A60", true, style: SurfaceStyle.Concrete);
                Box(side * 11.2f, 2.02f, -18.31f, 8.3f, 1.4f, 0.08f, "343931");
                Box(side * 11.2f, 2.7f, -18.37f, 8.35f, 0.12f, 0.13f, "554C39");
                Box(side * 16.8f, 2, -11.45f, 0.48f, 4, 12.7f, "8A7B62", true, style: SurfaceStyle.Concrete);
                Box(side * 16.8f, 1.7f, 10.1f, 0.48f, 3.4f, 13.6f, "756956", true, style: SurfaceStyle.Concrete);
                Box(side * 10.9f, 1.62f, 17.8f, 11.7f, 3.24f, 0.52f, "756956", true, style: SurfaceStyle.Concrete);
                Box(side * 10.85f, 2.1f, 17.49f, 6.8f, 2.9f, 0.08f, "4C635B", style: SurfaceStyle.Metal);
                for (int strip = -2; strip <= 2; strip++)
                {
                    float x = side * (10.9f + strip * 1.62f);
                    Box(x, 3.52f, -19.04f, 1.61f, 0.21f, 1.65f,
                        strip % 2 == 0 ? "9D5138" : "A99875", style: SurfaceStyle.Metal);
                    Box(x, 0.023f, -24, 0.08f, 0.025f, 5, "9E9271");
                }
                for (int i = -2; i <= 2; i++)
                {
                    float z = i * 6.5f;
                    Box(side * 9.55f, 4.43f, z, 15.2f, 0.21f, 0.23f, "594C3C", style: SurfaceStyle.Metal);
                    if (i != 0)
                    {
                        Box(side * 15.35f, 2.2f, z, 0.24f, 4.4f, 0.24f, "594C3C", true);
                        MarketShelf(side * (i % 2 == 0 ? 8.1f : 11.75f), z);
                    }
                }
                Box(side * 12, 4.59f, side * 8.6f, 10, 0.25f, 11, "6C6158", style: SurfaceStyle.Metal);
                Box(side * 7.7f, 0.52f, -15.2f, 3.3f, 1.04f, 1.14f, "66534C", true, style: SurfaceStyle.Metal);
                Box(side * 7.7f, 1.06f, -15.2f, 3.4f, 0.12f, 1.2f, "AD9C82");
                Box(side * 8.85f, 1.24f, -15.36f, 0.42f, 0.23f, 0.33f, "333E3A");
                CargoStack(side * 15.5f, 23, side < 0);
            }
            Wreck(-15.5f, -24, 92, "694538", false);
            Wreck(17.4f, -25.4f, 83, "77795A", false);
            Rubble(-12, -9, 15, 11);
            Rubble(12, 10, 15, 12);
            AddStreetFixtures();
        }

        private void MarketShelf(float x, float z)
        {
            const string metal = "665D4F";
            Box(x, 0.94f, z, 4.4f, 1.88f, 0.5f, metal, true, style: SurfaceStyle.Metal);
            for (int level = 0; level < 4; level++)
            {
                float y = 0.23f + level * 0.52f;
                Box(x, y, z, 4.54f, 0.11f, 1.07f, "948879");
                for (int item = 0; item < 5; item++)
                {
                    if ((level + item) % 3 == 0) continue;
                    float side = item % 2 == 0 ? 0.38f : -0.39f;
                    Box(x + (item - 2) * 0.73f, y + 0.16f, z + side, 0.25f, 0.24f, 0.22f,
                        item % 3 == 0 ? "987041" : item % 3 == 1 ? "777D56" : "9F5841");
                }
            }
        }

        private void Foundry()
        {
            Box(0, 0.01f, 0, 7, 0.02f, 61, "424746", style: SurfaceStyle.Asphalt);
            Box(0, 0.012f, 0, 58, 0.02f, 7, "424746", style: SurfaceStyle.Asphalt);
            for (int z = -27; z <= 27; z += 5)
            {
                if (Mathf.Abs(z) < 5) continue;
                Box(0, 0.022f, z, 0.13f, 0.012f, 2.1f, "A5A084");
                Box(-3.7f, 0.035f, z, 0.28f, 0.08f, 4.9f, "7B7E70");
                Box(3.7f, 0.035f, z, 0.28f, 0.08f, 4.9f, "7B7E70");
            }
            Building(-11, -12, 9, 6.8f, 11, "5F5149", "A17153", true);
            Building(11, -12, 9, 5.1f, 12, "5A544C", "947D61", false);
            Building(11, 12, 9, 6.3f, 11, "64584C", "9C6B4E", true);
            Tank(-11, 12, 6.4f, 4.4f, "746659");
            Cylinder(-15, 7, 15, 1.25f, 14, "776456");
            Cylinder(13, 7, 15, 1.3f, 14, "776456");
            Box(0, 4.7f, 12, 19, 0.44f, 0.6f, "98725B");
            Box(0, 4.7f, -13, 19, 0.3f, 0.45f, "957455");
            Box(9, 1.7f, 6.43f, 4.2f, 0.21f, 0.15f, "E79556", glow: true);
            for (int side = -1; side <= 1; side += 2)
            {
                Box(side * 11, 2.9f, -6.28f, 7.1f, 0.31f, 0.34f, "98664A", style: SurfaceStyle.Metal);
                Box(side * 14.45f, 1.63f, -6.29f, 0.39f, 2.43f, 0.38f, "98664A", style: SurfaceStyle.Metal);
                CargoStack(side * 11.8f, 5.8f, side < 0);
            }
            Rubble(-13, -18, 13, 58);
            AddStreetFixtures();
        }

        private void Highway()
        {
            Box(0, 0.009f, 0, 23, 0.018f, 90, "4C4D46", style: SurfaceStyle.Asphalt);
            Box(0, 0.012f, 0, 55, 0.024f, 6.6f, "54544A", style: SurfaceStyle.Asphalt);
            for (int side = -1; side <= 1; side += 2)
            {
                Box(side * 10.8f, 0.021f, -1, 0.13f, 0.01f, 57, "B4A68D");
                for (int z = -28; z < 30; z += 5)
                {
                    if (Mathf.Abs(z) < 4) continue;
                    Box(side * 3.8f, 0.025f, z, 0.13f, 0.02f, 2.45f, "C0AC7D");
                    Box(side * 12.4f, 0.32f, z, 0.65f, 0.64f, 4.5f, "8A8171", true, style: SurfaceStyle.Concrete);
                }
                Box(side * 22, 5.14f, 12.5f, 19, 0.95f, 7.2f, "81776A", style: SurfaceStyle.Concrete);
                Box(side * 15.2f, 2.45f, 12.5f, 1.36f, 4.9f, 3.1f, "746B60", true, style: SurfaceStyle.Concrete);
                Box(side * 15.2f, 4.3f, 12.5f, 1.8f, 0.56f, 4f, "948879");
                Box(side * 22, 5.67f, 9.2f, 19, 0.62f, 0.28f, "9D9684");
                Box(side * 12.5f, 6.25f, 11.3f, 0.18f, 2.3f, 0.18f, "695447", yaw: side * 25);
                Rubble(side * 15.5f, 12.7f, 17, 91 + side);
                Rubble(side * 4.1f, -7.7f, 12, 32 + side);
            }
            Wreck(-5.4f, -17.4f, 28, "8E563A", false);
            Wreck(7.7f, -13.5f, -45, "6D756A", true);
            Wreck(-8.2f, 8.3f, 166, "AA956A", false);
            Wreck(7.4f, 19.1f, 57, "60695A", false);
            Wreck(19.6f, -8.4f, -31, "797760", false);
            Wreck(-18, 8, -65, "7E5342", true);
            Wreck(-7.8f, 26.5f, -16, "626D6D", false);
            Wreck(7.7f, 35, 31, "886A50", false);
            Box(18.8f, 2.35f, -15, 0.18f, 4.7f, 0.17f, "615848");
            Box(18.8f, 4.25f, -15, 3.6f, 1.06f, 0.14f, "4F6654", style: SurfaceStyle.Metal);
            Sign("EXIT CLOSED", new Vector3(18.8f, 4.25f, -15.09f), 0.43f, "D8C9A8");
            AddStreetFixtures();
        }

        private void Wreck(float x, float z, float heading, string color, bool overturned)
        {
            Quaternion yaw = Quaternion.Euler(0, heading, 0);
            Quaternion body = yaw * (overturned ? Quaternion.Euler(0, 0, 168) : Quaternion.Euler(0, 0, -6));
            Vector3 origin = new(x, overturned ? 0.94f : 0.69f, z);
            AddCollision(new Vector3(x, 0.68f, z), new Vector3(1.96f, 1.36f, 3.9f), false, yaw);
            Piece(Vector3.zero, new Vector3(2.04f, 0.53f, 4.48f), color, art.BeveledCube, Quaternion.identity);
            Piece(new Vector3(0, 0.42f, -0.32f), new Vector3(1.72f, 0.53f, 2.06f),
                "303630", art.BeveledCube, Quaternion.identity);
            Piece(new Vector3(0, 0.72f, -0.37f), new Vector3(1.75f, 0.14f, 1.86f), color, art.BeveledCube, Quaternion.identity);
            Piece(new Vector3(0, 0.39f, 0.74f), new Vector3(1.61f, 0.07f, 0.64f),
                "535E55", art.Cube, Quaternion.Euler(-51, 0, 0));
            Piece(new Vector3(0, 0.27f, 1.43f), new Vector3(1.79f, 0.13f, 1.41f), color, art.Cube,
                Quaternion.Euler(-8, 0, 0));
            Piece(new Vector3(0, -0.07f, 2.29f), new Vector3(1.93f, 0.18f, 0.19f),
                "51534C", art.Cube, Quaternion.identity);
            for (int side = -1; side <= 1; side += 2)
            {
                Piece(new Vector3(side * 0.71f, 0.12f, 2.24f), new Vector3(0.48f, 0.19f, 0.08f),
                    side == 1 ? "B5AD94" : "7B7666", art.Cube, Quaternion.identity);
                Piece(new Vector3(side * 0.83f, 0.055f, -2.24f), new Vector3(0.27f, 0.18f, 0.08f),
                    "803F31", art.Cube, Quaternion.identity);
                Piece(new Vector3(side * 1.025f, -0.15f, 1.34f), new Vector3(0.83f, 0.16f, 0.83f),
                    "2C2D28", art.Cylinder, Quaternion.Euler(0, 0, 90));
                Piece(new Vector3(side * 1.03f, -0.15f, -1.39f), new Vector3(0.83f, 0.16f, 0.83f),
                    "2C2D28", art.Cylinder, Quaternion.Euler(0, 0, 90));
                Piece(new Vector3(side * 1.19f, -0.15f, 1.34f), new Vector3(0.42f, 0.043f, 0.42f),
                    "746E5E", art.Cylinder, Quaternion.Euler(0, 0, 90));
                Piece(new Vector3(side * 1.19f, -0.15f, -1.39f), new Vector3(0.42f, 0.043f, 0.42f),
                    "746E5E", art.Cylinder, Quaternion.Euler(0, 0, 90));
            }

            void Piece(Vector3 offset, Vector3 size, string tint, Mesh mesh, Quaternion rotation)
            {
                Vector3 center = origin + body * offset;
                Shape(center.x, center.y, center.z, size.x, size.y, size.z, tint, mesh,
                    style: SurfaceStyle.Metal, rotation: body * rotation);
            }
        }

        private void Stadium()
        {
            Box(0, 0.009f, 0, 26.5f, 0.015f, 43, "60724C", style: SurfaceStyle.Foliage);
            Box(0, 0.02f, 0, 25, 0.009f, 0.10f, "BAB59F");
            for (int i = -3; i <= 3; i++)
                Box(0, 0.017f, i * 6, 26, 0.008f, 2.95f, "687D53", style: SurfaceStyle.Foliage);
            const string line = "C6BDA3";
            for (int side = -1; side <= 1; side += 2)
            {
                Box(side * 12.6f, 0.022f, 0, 0.12f, 0.01f, 41, line);
                Box(0, 0.022f, side * 20.5f, 25.2f, 0.01f, 0.12f, line);
                Box(0, 0.023f, side * 15.6f, 12, 0.01f, 0.12f, line);
                Box(side * 6, 0.024f, 18.05f, 0.12f, 0.01f, 5, line);
                Box(side * 6, 0.024f, -18.05f, 0.12f, 0.01f, 5, line);
                Box(side * 15.35f, 0.013f, 0, 3.5f, 0.014f, 45, "885F51", style: SurfaceStyle.Dirt);
                Box(side * 15.1f, 0.023f, 0, 0.085f, 0.01f, 45, "B8A78D");
                Box(0, 0.012f, side * 23.4f, 33.6f, 0.013f, 3.54f, "885F51", style: SurfaceStyle.Dirt);
                Box(0, 0.023f, side * 22.6f, 33.6f, 0.01f, 0.09f, "B8A78D");
                Box(0, 2.45f, side * 20.5f, 6.4f, 0.11f, 0.11f, "B7B4A3");
                Box(3.18f, 1.22f, side * 20.5f, 0.11f, 2.45f, 0.11f, "B7B4A3");
                Box(-3.18f, 1.22f, side * 20.5f, 0.11f, 2.45f, 0.11f, "B7B4A3");
                Stands(side, -10.15f, false);
                Stands(side, 10.15f, side > 0);
                Floodlight(side * 24f, -22f, side);
                Floodlight(side * 24f, 22f, side);
            }
            for (int i = 0; i < 12; i++)
            {
                float angle = i * 30f;
                Vector3 point = Quaternion.Euler(0, angle, 0) * Vector3.forward * 3.65f;
                Box(point.x, 0.025f, point.z, 1.84f, 0.01f, 0.08f, line, yaw: angle);
            }
            Box(-9, 1.22f, -24.7f, 4, 2.44f, 3.25f, "6C6A55", true, style: SurfaceStyle.Concrete);
            Box(0, 3.15f, -27.15f, 12.8f, 0.86f, 4.26f, "69665C", style: SurfaceStyle.Concrete);
            Box(0, 3.14f, -24.99f, 6, 0.6f, 0.09f, "3A413B");
            Sign("PLAYERS' TUNNEL", new Vector3(0, 3.14f, -25.05f), 0.48f, "E0D3B6");
            Box(0, 5.5f, 28.5f, 8.8f, 2.65f, 0.4f, "3B4541");
            Box(0, 5.6f, 28.28f, 8.3f, 2.08f, 0.07f, "2E3A35");
            Box(-3.85f, 2.12f, 28.5f, 0.37f, 4.85f, 0.39f, "675E51");
            Box(3.85f, 2.12f, 28.5f, 0.37f, 4.85f, 0.39f, "675E51");
            Sign("FLOODLIGHT STADIUM", new Vector3(0, 5.64f, 28.22f), 0.54f, "D6BC90");
            Rubble(15, 7, 15, 81);
            Rubble(-13.1f, -13f, 18, 82);
        }

        private void Stands(int side, float z, bool collapsed)
        {
            Box(side * 23.4f, 1.5f, z, 6.2f, 3f, 12.35f, "7E7568", true, style: SurfaceStyle.Concrete);
            int rows = collapsed ? 4 : 6;
            for (int row = 0; row < rows; row++)
            {
                float x = side * (19.35f + row * 1.05f);
                float height = 0.64f + row * 0.60f;
                Box(x, height * 0.5f, z, 1.05f, height, 12.45f, "918575", row < 2, style: SurfaceStyle.Concrete);
                for (int seat = -5; seat <= 5; seat++)
                {
                    if (seat == 0 || (seat + 3 * row) % 7 == 4) continue;
                    Box(x + side * 0.16f, height + 0.125f, z + seat, 0.38f, 0.23f, 0.62f,
                        row % 2 == 0 ? "795143" : "62716E");
                    Box(x + side * 0.37f, height + 0.34f, z + seat, 0.11f, 0.35f, 0.62f,
                        row % 2 == 0 ? "795143" : "62716E");
                }
            }
            Box(side * 26.7f, 2.53f, z, 0.49f, 5.06f, 12.4f, "746E65", style: SurfaceStyle.Concrete);
            if (collapsed)
            {
                Box(side * 24.8f, 2.03f, z + 2.7f, 2.8f, 0.37f, 5.1f, "9B8E79", yaw: 28);
                Rubble(side * 18.6f, z + 2.2f, 14, 85);
            }
        }

        private void Floodlight(float x, float z, int side)
        {
            Box(x, 5.3f, z, 0.31f, 10.6f, 0.31f, "5E6259", style: SurfaceStyle.Metal);
            Box(x, 10.4f, z, 0.4f, 1.24f, 3.2f, "746F60", style: SurfaceStyle.Metal);
            for (int i = -1; i <= 1; i++)
                Box(x - side * 0.22f, 10.45f, z + i, 0.15f, 0.67f, 0.74f, "B7B4A3");
        }

        private void Jungle()
        {
            Box(0, 0.008f, 0, 5.2f, 0.016f, 61, "7E684A", style: SurfaceStyle.Dirt);
            Box(0, 0.009f, 0, 55.5f, 0.018f, 4.3f, "77644A", style: SurfaceStyle.Dirt);
            var random = new System.Random(791);
            for (int i = 0; i < 100; i++)
            {
                float x = (float)random.NextDouble() * 55f - 27.5f;
                float z = (float)random.NextDouble() * 61f - 30.5f;
                if (Mathf.Abs(x) < 3.7f || Mathf.Abs(z) < 2.9f ||
                    Array.Exists(Sites, site => (site - new Vector3(x, 0, z)).sqrMagnitude < 11f)) continue;
                float scale = 0.69f + (float)random.NextDouble() * 0.71f;
                Tree(x, z, scale, i, true);
                float brushX = x + Mathf.Sign(x) * 0.9f;
                Shape(brushX, 0.51f, z - 0.8f, 2.8f, 0.98f, 2.25f, Foliage[i % 4], art.Canopy,
                    style: SurfaceStyle.Foliage, rotation: Quaternion.Euler(0, i * 41f, 0));
            }
            for (int i = -5; i <= 5; i++)
            {
                Tree(i * 6f, 36.5f + Mathf.Cos(i) * 3f, 1.31f, 10 + i, false);
                Tree(34f + Mathf.Sin(i) * 4f, i * 7f, 1.41f, 10 + i, false);
                Tree(-34f + Mathf.Sin(i) * 4f, i * 7f, 1.25f, 10 + i, false);
            }
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = -24; i <= 24; i += 6)
                {
                    if (i == 0) continue;
                    Box(side * (3.1f + Mathf.Sin(i) * 0.62f), 0.013f, i, 2.12f, 0.024f, 2.4f, "68583E",
                        style: SurfaceStyle.Dirt, yaw: 17 * side);
                }
                Box(side * 9.4f, 1.46f, 15.9f, 4.1f, 2.92f, 0.82f, "5C5F46", true, style: SurfaceStyle.Concrete);
                Box(side * 11.54f, 0.93f, 17, 0.74f, 1.9f, 2.75f, "626249", true, style: SurfaceStyle.Concrete);
                Shape(side * 9.6f, 3.05f, 16.1f, 5.7f, 1.48f, 3f, Foliage[1], art.Canopy, style: SurfaceStyle.Foliage);
                Box(side * 7.7f, 0.31f, -16.1f, 3.7f, 0.62f, 1.13f, "534637", true, style: SurfaceStyle.Bark, yaw: -32f);
                Rubble(side * 10.3f, side * 17.5f, 17, 42 + side);
            }
        }

        private void Tree(float x, float z, float scale, int variety, bool solid)
        {
            float height = (5.3f + variety % 4 * 0.69f) * scale;
            Cylinder(x, height * 0.47f, z, 0.46f * scale, height, "594C3D", solid, SurfaceStyle.Bark);
            Shape(x + 1.21f * scale, height * 0.59f, z, 0.29f * scale, 1.46f * scale, 0.28f * scale,
                "594C3D", art.Cylinder, style: SurfaceStyle.Bark, rotation: Quaternion.Euler(0, 0, -53f));
            Shape(x - 0.81f * scale, height * 0.69f, z + 0.53f, 0.25f * scale, 1.3f * scale, 0.28f * scale,
                "594C3D", art.Cylinder, style: SurfaceStyle.Bark, rotation: Quaternion.Euler(18, 22, 49));
            for (int layer = 0; layer < 3; layer++)
            {
                float offset = (layer - 1) * 1.5f * scale;
                float radius = (4f + (variety + layer) % 3 * 0.65f) * scale;
                Shape(x + offset, height * (0.78f + layer * 0.08f), z + Mathf.Sin(variety * 4f + layer) * scale,
                    radius, 2.25f * scale, radius * 0.9f, Foliage[(variety + layer) % 4], art.Canopy,
                    style: SurfaceStyle.Foliage, rotation: Quaternion.Euler(0, variety * 37f, 0));
            }
            if (variety % 4 == 0)
                Box(x + 1.45f * scale, height * 0.55f, z - 0.18f, 0.07f, height * 0.46f, 0.08f, "566649");
        }

        private void Rubble(float x, float z, int count, int seed)
        {
            var random = new System.Random(seed);
            for (int i = 0; i < count; i++)
            {
                float nextX = x + (float)(random.NextDouble() - 0.5) * 8f;
                float nextZ = z + (float)(random.NextDouble() - 0.5) * 5f;
                float size = 0.17f + (float)random.NextDouble() * 0.45f;
                Shape(nextX, size * 0.12f, nextZ, size * 1.58f, size * 0.51f, size,
                    i % 2 == 0 ? "817766" : "695F50", art.Canopy, style: SurfaceStyle.Concrete,
                    rotation: Quaternion.Euler(0f, i * 123f, 0f));
            }
        }

        private void Sign(string wording, Vector3 position, float size, string color)
        {
            var item = new GameObject(wording, typeof(TextMesh));
            item.transform.SetParent(root.transform, false);
            item.transform.localPosition = position;
            var sign = item.GetComponent<TextMesh>();
            sign.text = wording;
            sign.fontSize = 70;
            sign.characterSize = size / 7f;
            sign.anchor = TextAnchor.MiddleCenter;
            sign.fontStyle = FontStyle.Bold;
            sign.color = CampaignArt.Hex(color);
            var renderer = item.GetComponent<MeshRenderer>();
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        private void CargoStack(float x, float z, bool tall)
        {
            Box(x, 0.65f, z, 3, 1.3f, 1.2f, "736A52", true);
            if (tall) Box(x - 0.8f, 1.65f, z + 0.15f, 1.4f, 0.7f, 1.0f, "927D57");
        }

        private void Tank(float x, float z, float diameter, float height, string color)
        {
            Cylinder(x, height * 0.5f, z, diameter, height, color, true, SurfaceStyle.Metal);
            Cylinder(x, height * 0.82f, z, diameter + 0.12f, 0.2f, "8B9582");
            Cylinder(x, height + 0.14f, z, diameter * 0.8f, 0.32f, "89968B");
            Box(x, height + 0.43f, z, 1.4f, 0.45f, 1.4f, "465955");
        }

        private void Building(float x, float z, float width, float height, float depth,
            string color, string trim, bool roof)
        {
            Box(x, height * 0.5f, z, width, height, depth, color, true, style: SurfaceStyle.Concrete);
            if (roof)
                Shape(x, height, z, width + 0.4f, 1.6f, depth + 0.5f, "3F4140", art.RidgeRoof, style: SurfaceStyle.Metal);
            else
                Box(x, height + 0.12f, z, width + 0.32f, 0.24f, depth + 0.32f, trim);

            float face = z - Mathf.Sign(z) * (depth * 0.5f + 0.035f);
            Box(x, 0.2f, face, width, 0.36f, 0.09f, trim);
            Box(x, 0.98f, face, 1.33f, 1.98f, 0.095f, "293435");
            for (int offset = -1; offset <= 1; offset++)
            {
                Box(x + offset * 2.75f, height * 0.66f, face, 1.5f, 1.1f, 0.1f, trim);
                Box(x + offset * 2.75f, height * 0.66f, face - Mathf.Sign(z) * 0.06f, 1.32f, 0.88f, 0.04f, "35454B");
            }
        }

        private void AddStreetFixtures()
        {
            for (int side = -1; side <= 1; side += 2)
            {
                for (int z = -20; z <= 20; z += 10)
                {
                    float x = side * (z == 0 ? 20 : 4.35f);
                    Box(x, 1.9f, z, 0.13f, 3.8f, 0.13f, "4B5252");
                    Box(x - side * 0.5f, 3.76f, z, 1.1f, 0.14f, 0.16f, "4B5252");
                    Box(x - side * 0.97f, 3.65f, z, 0.28f, 0.11f, 0.28f, "E8D5A5");
                }
                Box(side * 24, 0.43f, -8, 1.1f, 0.88f, 3.1f, Trim[index], true);
                Box(side * 24, 0.48f, 8, 1.15f, 0.96f, 2.8f, BaseWall[index], true);
            }
        }

        private void Box(float x, float y, float z, float width, float height, float depth, string color,
            bool solid = false, bool ground = false, bool glow = false, SurfaceStyle style = SurfaceStyle.Paint, float yaw = 0f)
        {
            Quaternion rotation = Quaternion.Euler(0, yaw, 0);
            Shape(x, y, z, width, height, depth, color, art.Cube, glow, style, rotation);
            if (solid) AddCollision(new Vector3(x, y, z), new Vector3(width, height, depth), ground, rotation);
        }

        private void Cylinder(float x, float y, float z, float width, float height, string color, bool solid = false,
            SurfaceStyle style = SurfaceStyle.Paint)
        {
            Shape(x, y, z, width, height * 0.5f, width, color, art.Cylinder, style: style);
            if (solid) AddCollision(new Vector3(x, y, z), new Vector3(width, height, width), false);
        }

        private void Shape(float x, float y, float z, float width, float height, float depth, string color,
            Mesh mesh, bool glow = false, SurfaceStyle style = SurfaceStyle.Paint, Quaternion? rotation = null)
        {
            Material material = art.Paint(color, glow, style);
            if (!batches.TryGetValue(material, out List<CombineInstance> geometry))
                batches.Add(material, geometry = new List<CombineInstance>());
            geometry.Add(new CombineInstance
            {
                mesh = mesh,
                transform = Matrix4x4.TRS(new Vector3(x, y, z), rotation ?? Quaternion.identity, new Vector3(width, height, depth))
            });
        }

        private void AddCollision(Vector3 center, Vector3 size, bool ground, Quaternion? rotation = null)
        {
            var shape = new GameObject(ground ? "Ground collision" : "Structure collision");
            shape.transform.SetParent(root.transform, false);
            shape.transform.localPosition = center;
            shape.transform.localRotation = rotation ?? Quaternion.identity;
            shape.AddComponent<BoxCollider>().size = size;
            sources.Add(new NavMeshBuildSource
            {
                shape = NavMeshBuildSourceShape.Box,
                transform = shape.transform.localToWorldMatrix,
                size = size,
                area = ground ? 0 : 1
            });
        }

        private void MergeGeometry()
        {
            foreach (var batch in batches)
            {
                var mesh = new Mesh { name = batch.Key.name + " district geometry" };
                mesh.CombineMeshes(batch.Value.ToArray(), true, true);
                Vector3[] vertices = mesh.vertices;
                Vector3[] normals = mesh.normals;
                Vector2[] uv = new Vector2[vertices.Length];
                for (int i = 0; i < vertices.Length; i++)
                {
                    Vector3 point = vertices[i] * 0.26f;
                    Vector3 normal = normals[i];
                    uv[i] = Mathf.Abs(normal.y) > 0.63f ? new Vector2(point.x, point.z)
                        : new Vector2(Mathf.Abs(normal.x) > Mathf.Abs(normal.z) ? point.z : point.x, point.y);
                }
                mesh.uv = uv;
                mesh.UploadMeshData(true);
                meshes.Add(mesh);
                CampaignArt.Part(root.transform, mesh.name, Vector3.zero, Vector3.one, batch.Key, mesh);
            }
            batches.Clear();
        }

        public void Dispose()
        {
            Close();
            foreach (Mesh mesh in meshes) UnityEngine.Object.Destroy(mesh);
            if (navMesh) UnityEngine.Object.Destroy(navMesh);
            UnityEngine.Object.Destroy(root);
        }
    }
}
