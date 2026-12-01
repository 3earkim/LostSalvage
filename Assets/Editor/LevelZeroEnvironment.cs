using System.Collections.Generic;
using UnityEngine;

namespace LostSalvage
{
    // 최초 편집용 맵을 만드는 도구다. 실행 중에는 저장된 씬을 불러오므로 사용하지 않는다.
    public sealed class LevelZeroEnvironment
    {
        public const int Width = 96, Depth = 72;
        public const float Cell = 2.8f, Height = 2.85f;
        public const float ShelterSize = 8f;
        public readonly bool[,] Walls = new bool[Width, Depth];
        public readonly List<Light> Fixtures = new List<Light>();
        public readonly List<Object> Resources = new List<Object>();
        public Transform Root { get; private set; }
        // 중앙 부근의 벽을 출입문으로 사용해 처음부터 좌우로 탐험할 수 있게 한다.
        private const int EntranceX = Width / 2 + 1;
        private const int EntranceZ = Depth / 2 - 1;
        public static readonly Vector2Int[] EntrancePassages =
        {
            new Vector2Int(45, 37), new Vector2Int(51, 38),
            new Vector2Int(46, 35), new Vector2Int(52, 35)
        };
        public Vector3 ExplorationArrival => new Vector3(Cell * EntranceX, .05f, Cell * EntranceZ + 3.1f);

        Material wallpaper, carpet, ceiling, trim, dark, metal, paper, glow, stain;
        Transform cellParent;
        public static Vector3 Position(int x, int z) => new Vector3(x * Cell, 0, z * Cell);
        public LevelZeroEnvironment()
        {
            // 32×24칸의 방 배치를 이어 붙이고 구역 사이의 경계에 통로를 낸다.
            for (int x = 0; x < Width; x++)
            {
                for (int z = 0; z < Depth; z++)
                {
                    bool wall = IsBaseWall(x % 32, z % 24);
                    bool eastPassage = x > 0 && x < Width - 1 && (x % 32 == 31 || x % 32 == 0) &&
                        (z % 24 == 3 || z % 24 == 9 || z % 24 == 16 || z % 24 == 21);
                    bool northPassage = z > 0 && z < Depth - 1 && (z % 24 == 23 || z % 24 == 0) &&
                        (x % 32 == 3 || x % 32 == 10 || x % 32 == 16 || x % 32 == 22 || x % 32 == 29);
                    Walls[x, z] = wall && !eastPassage && !northPassage;
                }
            }
            // 귀환 문 주변의 좌우 벽과 뒤쪽 복도를 연결하는 통로다.
            foreach (Vector2Int passage in EntrancePassages) Walls[passage.x, passage.y] = false;
        }

        private static bool IsBaseWall(int x, int z)
        {
            // 각 벽 구간의 조건 중 하나라도 맞으면 벽이다.
            return x == 0 || z == 0 || x == 31 || z == 23 ||
                (x == 4 && z > 0 && z < 10 && z != 3 && z != 7) ||
                (x == 8 && z > 1 && z < 11 && z != 3 && z != 6 && z != 9) ||
                (z == 5 && x > 4 && x < 13 && x != 6 && x != 10) ||
                (z == 8 && x > 4 && x < 13 && x != 6 && x != 11) ||
                (x == 13 && z > 0 && z < 22 && z != 3 && z != 10 && z != 17 && z != 21) ||
                (x == 19 && z > 2 && z < 23 && z != 5 && z != 12 && z != 19) ||
                (x == 24 && z > 0 && z < 22 && z != 3 && z != 9 && z != 16 && z != 21) ||
                (z == 6 && x > 14 && x < 27 && x != 17 && x != 22 && x != 25) ||
                (z == 11 && x > 0 && x < 27 && x != 3 && x != 10 && x != 16 && x != 22 && x != 25) ||
                (z == 17 && x > 2 && x < 26 && x != 5 && x != 10 && x != 16 && x != 22) ||
                (z == 21 && x > 0 && x < 24 && x != 3 && x != 8 && x != 15 && x != 20) ||
                (x == 3 && z > 13 && z < 20 && z != 16) ||
                (x == 9 && z > 12 && z < 23 && z != 15 && z != 19) ||
                (x == 27 && z > 0 && z < 23 && z != 3 && z != 9 && z != 16 && z != 21) ||
                (z == 6 && x > 27 && x < 31 && x != 29) ||
                (z == 13 && x > 27 && x < 31 && x != 28) ||
                (z == 19 && x > 27 && x < 31 && x != 30);
        }

        public bool Open(int x, int z) => x >= 0 && z >= 0 && x < Width && z < Depth && !Walls[x, z];
        // 북동쪽과 남동쪽의 방 묶음은 정전 상태이며, 사이 통로는 밝게 남긴다.
        public static bool IsDarkCell(int x, int z) =>
            (x >= 54 && z >= 38) || (x >= 64 && z <= 23);
        public void Build(RectInt? cellRange = null)
        {
            Root = new GameObject("LEVEL 0 / The Lobby").transform;
            wallpaper = Surface("Faded flock wallpaper", new Color(.64f, .58f, .34f), 0);
            carpet = Surface("Damp carpet fibers", new Color(.37f, .33f, .22f), 1);
            ceiling = Surface("Acoustic ceiling", new Color(.69f, .67f, .52f), 2);
            trim = Material("Old skirting", new Color(.29f, .24f, .12f));
            dark = Material("Bakelite", new Color(.07f, .075f, .06f));
            metal = Material("Oxidized metal", new Color(.29f, .31f, .26f));
            paper = Material("Paper", new Color(.76f, .72f, .5f));
            glow = Material("Warm fluorescent diffuser", new Color(.65f, .62f, .42f), new Color(1f, .88f, .5f) * .75f);
            stain = StainMaterial();
            var range = cellRange ?? new RectInt(0, 0, Width, Depth);
            for (int x = range.xMin; x < range.xMax; x++)
            {
                for (int z = range.yMin; z < range.yMax; z++)
                {
                    cellParent = null;
                    if (cellRange.HasValue)
                    {
                        cellParent = new GameObject("Cell " + x + "," + z).transform;
                        cellParent.SetParent(Root, false);
                    }

                    var p = Position(x, z);
                    if (Walls[x, z])
                    {
                        Box("Wallpaper partition", p + Vector3.up * Height / 2, new Vector3(Cell, Height, Cell), wallpaper);
                        // Skirting on each exposed face makes the geometry read as interior architecture.
                        for (int side = 0; side < 4; side++)
                        {
                            int dx = side == 0 ? 1 : side == 1 ? -1 : 0, dz = side == 2 ? 1 : side == 3 ? -1 : 0;
                            if (!Open(x + dx, z + dz)) continue;

                            var edge = p + new Vector3(dx * (Cell / 2 + .012f), .075f, dz * (Cell / 2 + .012f));
                            Box("Dark wooden baseboard", edge, new Vector3(dx == 0 ? Cell : .045f, .15f, dz == 0 ? Cell : .045f), trim, false);
                            if ((x + z + side) % 7 == 0)
                            {
                                Vector3 outlet = edge + Vector3.up * .28f;
                                Box("Yellowed electrical outlet", outlet, new Vector3(dx == 0 ? .15f : .055f, .22f, dz == 0 ? .15f : .055f), paper, false);
                                Box("Outlet socket", outlet + new Vector3(dx * .032f, 0, dz * .032f), new Vector3(dx == 0 ? .04f : .008f, .055f, dz == 0 ? .04f : .008f), dark, false);
                            }
                        }

                        continue;
                    }

                    Box("Carpet", p + Vector3.down * .09f, new Vector3(Cell, .18f, Cell), carpet);
                    Box("Suspended ceiling", p + Vector3.up * (Height + .045f), new Vector3(Cell, .09f, Cell), ceiling);
                    for (int j = 0; j < 2; j++)
                    {
                        Box("Ceiling T-grid", p + new Vector3(-Cell / 2 + j * Cell / 2, Height - .016f, 0), new Vector3(.018f, .028f, Cell), metal, false);
                        Box("Ceiling T-grid", p + new Vector3(0, Height - .016f, -Cell / 2 + j * Cell / 2), new Vector3(Cell, .028f, .018f), metal, false);
                    }

                    if ((x + z) % 3 == 0 || (x == 2 && z == 2)) Fixture(p, IsDarkCell(x, z));

                    if (x % 4 == 2 && z % 5 == 1)
                    {
                        Box("Ceiling ventilation grille", p + new Vector3(.65f, Height - .035f, .65f), new Vector3(.45f, .025f, .45f), metal, false);
                        for (int slat = 0; slat < 7; slat++)
                        {
                            Box("Ventilation slot", p + new Vector3(.65f, Height - .051f, .49f + slat * .05f), new Vector3(.35f, .006f, .017f), dark, false);
                        }
                    }

                    if ((x * 7 + z * 11) % 9 == 0)
                    {
                        Mark("Damp carpet discoloration", p + new Vector3(.23f, .009f, .2f), new Vector2(1.6f, 1.1f), true, x * 31 + z * 17);
                        Mark("Ceiling water stain", p + new Vector3(.3f, Height - .007f, -.4f), new Vector2(.85f, .65f), false, x * 17);
                    }

                    if ((x * 3 + z) % 13 == 0)
                    {
                        var trash = Box("Discarded paper", p + new Vector3(-.6f, .015f, .5f), new Vector3(.19f, .015f, .27f), paper, false);
                        trash.transform.rotation = Quaternion.Euler(0, x * 29, 0);
                    }
                }
            }

            // Sparse architectural details keep the empty, repetitive space readable.
            foreach (var cell in new[]
            {
                new Vector2Int(2, 7),
                new Vector2Int(11, 2),
                new Vector2Int(10, 10),
                new Vector2Int(16, 3),
                new Vector2Int(16, 8),
                new Vector2Int(22, 4),
                new Vector2Int(5, 14),
                new Vector2Int(7, 19),
                new Vector2Int(11, 22),
                new Vector2Int(16, 14),
                new Vector2Int(17, 19),
                new Vector2Int(22, 14),
                new Vector2Int(22, 20),
                new Vector2Int(26, 18)
            }

            )
            {
                if (!range.Contains(cell)) continue;

                cellParent = cellRange.HasValue ? Root.Find("Cell " + cell.x + "," + cell.y) : null;
                var p = Position(cell.x, cell.y);
                Box("Wallpaper wrapped column", p + Vector3.up * Height / 2, new Vector3(.65f, Height, .65f), wallpaper);
                Box("Column skirting", p + Vector3.up * .07f, new Vector3(.7f, .14f, .7f), trim);
                Box("Column ceiling collar", p + Vector3.up * (Height - .05f), new Vector3(.73f, .1f, .73f), ceiling, false);
            }

            cellParent = null;
            // 기둥은 형광등보다 나중에 만들어지므로 완성된 배치에서 겹침을 정리한다.
            LevelZeroLighting.RemoveOverlappingFixtures(Root);
            Fixtures.RemoveAll(light => !light);
            if (range.Contains(new Vector2Int(EntranceX, EntranceZ)))
            {
                BuildDoor(new Vector3(Cell * EntranceX, 0, Cell * EntranceZ + Cell / 2 + .045f), Quaternion.identity, false);
            }
        }

        public void BuildSafeRoom()
        {
            Root = new GameObject("Shelter / Reserved for future facilities").transform;
            var wall = Material("Shelter painted plaster", new Color(.43f, .47f, .43f));
            var floor = Surface("Shelter concrete", new Color(.31f, .34f, .32f), 1);
            floor.mainTextureScale = Vector2.one * (ShelterSize / 6f);
            var roof = Material("Shelter ceiling", new Color(.52f, .55f, .49f));
            trim = Material("Shelter skirting", new Color(.13f, .19f, .17f));
            dark = Material("Shelter door rubber", new Color(.055f, .07f, .06f));
            metal = Material("Shelter brushed steel", new Color(.29f, .34f, .31f));
            float halfSize = ShelterSize / 2f;
            float sideWallLength = halfSize - .9f;
            float sideWallCenter = (halfSize + .9f) / 2f;
            Box("Shelter floor", new Vector3(0, -.1f, 0), new Vector3(ShelterSize, .2f, ShelterSize), floor);
            Box("Shelter ceiling", new Vector3(0, 3.05f, 0), new Vector3(ShelterSize + .2f, .1f, ShelterSize + .2f), roof);
            Box("Shelter left wall", new Vector3(-halfSize, 1.5f, 0), new Vector3(.2f, 3, ShelterSize + .2f), wall);
            Box("Shelter right wall", new Vector3(halfSize, 1.5f, 0), new Vector3(.2f, 3, ShelterSize + .2f), wall);
            Box("Shelter rear wall", new Vector3(0, 1.5f, -halfSize), new Vector3(ShelterSize + .2f, 3, .2f), wall);
            Box("Shelter door wall L", new Vector3(-sideWallCenter, 1.5f, halfSize), new Vector3(sideWallLength, 3, .2f), wall);
            Box("Shelter door wall R", new Vector3(sideWallCenter, 1.5f, halfSize), new Vector3(sideWallLength, 3, .2f), wall);
            Box("Shelter door lintel", new Vector3(0, 2.74f, halfSize), new Vector3(1.8f, .52f, .2f), wall);
            for (int side = 0; side < 3; side++)
            {
                float edge = halfSize - .12f;
                Box("Shelter wall base", new Vector3(side == 0 ? -edge : side == 1 ? edge : 0, .065f, side == 2 ? -edge : 0), new Vector3(side == 2 ? ShelterSize - .2f : .045f, .13f, side == 2 ? .045f : ShelterSize - .2f), trim, false);
            }

            var diffuser = Material("Shelter ceiling light", new Color(.8f, .88f, .78f), new Color(.8f, 1, .88f) * 1.5f);
            // 넓어진 방의 네 구역에 같은 조명을 배치한다.
            foreach (float x in new[] { -ShelterSize / 4f, ShelterSize / 4f })
            {
                foreach (float z in new[] { -ShelterSize / 4f, ShelterSize / 4f })
                {
                    CreateShelterLight(x, z, diffuser);
                }
            }
            BuildDoor(new Vector3(0, 0, halfSize - .12f), Quaternion.Euler(0, 180, 0), true);
        }

        private void CreateShelterLight(float x, float z, Material diffuser)
        {
            Box("Shelter lamp housing", new Vector3(x, 2.97f, z - .2f), new Vector3(1.4f, .08f, .5f), metal, false);
            Box("Shelter lamp diffuser", new Vector3(x, 2.92f, z - .2f), new Vector3(1.28f, .025f, .4f), diffuser, false);
            var lamp = new GameObject("Shelter ceiling illumination").AddComponent<Light>();
            lamp.transform.SetParent(Root);
            lamp.transform.position = new Vector3(x, 2.5f, z);
            lamp.type = LightType.Point;
            lamp.color = new Color(.84f, .94f, .88f);
            lamp.intensity = 3.8f;
            lamp.range = 7;
        }

        void BuildDoor(Vector3 p, Quaternion rotation, bool outward)
        {
            var doorRoot = new GameObject(outward ? "Door / Enter Level 0" : "Door / Return to Shelter").transform;
            doorRoot.SetParent(Root);
            doorRoot.position = p;
            doorRoot.rotation = rotation;
            var gate = doorRoot.gameObject.AddComponent<LevelZeroDoor>();
            gate.leadsToExploration = outward;
            DoorPart(doorRoot, "Steel door", new Vector3(0, 1.16f, 0), new Vector3(1.6f, 2.32f, .12f), metal);
            DoorPart(doorRoot, "Frame L", new Vector3(-.85f, 1.2f, 0), new Vector3(.1f, 2.4f, .2f), dark);
            DoorPart(doorRoot, "Frame R", new Vector3(.85f, 1.2f, 0), new Vector3(.1f, 2.4f, .2f), dark);
            DoorPart(doorRoot, "Frame top", new Vector3(0, 2.4f, 0), new Vector3(1.8f, .12f, .2f), dark);
            DoorPart(doorRoot, "Door handle", new Vector3(-.52f, 1.05f, .13f), new Vector3(.07f, .25f, .09f), trim);
            var indicator = Material("Door locator light", outward ? new Color(.65f, .52f, .22f) : new Color(.24f, .62f, .48f), outward ? new Color(.5f, .35f, .1f) : new Color(.12f, .6f, .38f));
            DoorPart(doorRoot, "Door locator strip", new Vector3(0, 2.63f, .05f), new Vector3(.8f, .05f, .05f), indicator);
            var marker = new GameObject("Door identification");
            marker.transform.SetParent(doorRoot);
            marker.transform.localPosition = new Vector3(0, 1.65f, .075f);
            marker.transform.localRotation = Quaternion.Euler(0, 180, 0);
            var text = marker.AddComponent<TextMesh>();
            text.text = outward ? "LEVEL 0" : "SHELTER";
            text.fontSize = 48;
            text.characterSize = .032f;
            text.anchor = TextAnchor.MiddleCenter;
            text.color = new Color(.79f, .83f, .74f);
            marker.GetComponent<MeshRenderer>().sharedMaterial = UnityEngine.Resources.Load<Material>("DoorLabel");
            marker.AddComponent<DoorLabel>();
            if (!outward) ReturnDoorLighting.Add(doorRoot);
        }

        void DoorPart(Transform parent, string name, Vector3 p, Vector3 size, Material material)
        {
            var g = Box(name, Vector3.zero, size, material);
            g.transform.SetParent(parent, false);
            g.transform.localPosition = p;
            g.transform.localRotation = Quaternion.identity;
        }

        Material StainMaterial()
        {
            var texture = new Texture2D(128, 128, TextureFormat.RGBA32, true)
            {
                wrapMode = TextureWrapMode.Clamp
            };
            for (int y = 0; y < 128; y++)
            {
                for (int x = 0; x < 128; x++)
                {
                    float dx = (x - 63.5f) / 63.5f, dy = (y - 63.5f) / 63.5f;
                    float n = Mathf.PerlinNoise(x * .06f + 21, y * .06f + 5);
                    float alpha = Mathf.Clamp01((1 - Mathf.Sqrt(dx * dx + dy * dy) - n * .45f) * 2) * .32f;
                    texture.SetPixel(x, y, new Color(.15f, .13f, .065f, alpha));
                }
            }

            texture.Apply();
            Resources.Add(texture);
            var m = new Material(Shader.Find("Universal Render Pipeline/Unlit"))
            {
                name = "Soft water discoloration"
            };
            m.SetColor("_BaseColor", Color.white);
            m.SetTexture("_BaseMap", texture);
            m.SetFloat("_Surface", 1);
            m.SetFloat("_ZWrite", 0);
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.SetOverrideTag("RenderType", "Transparent");
            m.renderQueue = 3000;
            Resources.Add(m);
            return m;
        }

        void Mark(string name, Vector3 p, Vector2 size, bool floor, float angle)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Quad);
            g.name = name;
            g.transform.SetParent(cellParent ? cellParent : Root);
            g.transform.position = p;
            g.transform.rotation = Quaternion.Euler(floor ? 90 : -90, angle, 0);
            g.transform.localScale = new Vector3(size.x, size.y, 1);
            g.GetComponent<Renderer>().sharedMaterial = stain;
            g.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Remove(g.GetComponent<Collider>());
        }

        void Fixture(Vector3 p, bool broken)
        {
            Vector3 at = p + Vector3.up * (Height - .075f);
            Box("Fluorescent housing", at, new Vector3(.42f, .11f, 1.22f), metal, false);
            for (int i = 0; i < 2; i++)
            {
                Box("Fluorescent tube", at + new Vector3(-.1f + i * .2f, -.065f, 0), new Vector3(.09f, .045f, 1.04f), broken ? paper : glow, false);
            }

            if (broken) return;

            var light = new GameObject("Fluorescent warm pool").AddComponent<Light>();
            light.transform.SetParent(cellParent ? cellParent : Root);
            light.transform.position = at + Vector3.down * .2f;
            light.type = LightType.Point;
            light.color = new Color(1, .88f, .6f);
            light.intensity = .26f;
            light.range = 4.5f;
            light.shadows = LightShadows.None;
            Fixtures.Add(light);
        }

        public Material Material(string name, Color color, Color? emission = null)
        {
            var m = new Material(Shader.Find("Universal Render Pipeline/Lit"))
            {
                name = name,
                color = color
            };
            m.SetFloat("_Smoothness", .12f);
            if (emission.HasValue)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", emission.Value);
            }

            Resources.Add(m);
            return m;
        }

        Material Surface(string name, Color color, int kind)
        {
            var tex = new Texture2D(256, 256)
            {
                name = name,
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Bilinear
            };
            var random = new System.Random(170 + kind);
            for (int y = 0; y < 256; y++)
            {
                for (int x = 0; x < 256; x++)
                {
                    float n = (float)random.NextDouble() * .13f - .065f;
                    float value = 1;
                    if (kind == 0)
                    {
                        float a = (x % 64 - 32) / 32f, b = (y % 64 - 32) / 32f;
                        float diamond = Mathf.Abs(a) + Mathf.Abs(b);
                        value -= Mathf.Abs(diamond - .64f) < .055f ? .11f : 0;
                        value -= x % 64 < 2 ? .065f : 0;
                        value -= Mathf.PerlinNoise(x * .019f, y * .02f) * .17f;
                    }
                    else if (kind == 1)
                    {
                        value += (x % 3 == 0 ? .025f : -.01f);
                        value -= Mathf.PerlinNoise(x * .035f, y * .035f) * .2f;
                    }
                    else
                    {
                        value -= x % 128 < 2 || y % 128 < 2 ? .26f : 0;
                        if (random.NextDouble() < .17)
                        {
                            value -= .2f;
                        }
                    }

                    tex.SetPixel(x, y, new Color(color.r * (value + n), color.g * (value + n), color.b * (value + n)));
                }
            }

            tex.Apply();
            Resources.Add(tex);
            var m = Material(name, Color.white);
            m.mainTexture = tex;
            m.mainTextureScale = kind == 0 ? new Vector2(2, 2.8f) : Vector2.one;
            return m;
        }

        public GameObject Box(string name, Vector3 pos, Vector3 size, Material mat, bool solid = true)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
            g.name = name;
            g.transform.SetParent(cellParent ? cellParent : Root);
            g.transform.position = pos;
            g.transform.localScale = size;
            g.GetComponent<Renderer>().sharedMaterial = mat;
            if (!solid) Remove(g.GetComponent<Collider>());

            return g;
        }

        static void Remove(Object obj)
        {
            if (Application.isPlaying) Object.Destroy(obj);
            else
            {
                Object.DestroyImmediate(obj);
            }
        }

    }
}
