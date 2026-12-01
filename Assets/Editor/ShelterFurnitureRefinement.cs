using System.Collections.Generic;
using System.Globalization;
using UnityEditor;
using UnityEngine;

namespace LostSalvage
{
    // 가구를 다시 생성하지 않고 모서리와 작은 마감 부품을 추가한다.
    public static class ShelterFurnitureRefinement
    {
        private const string Folder = "Assets/Art/ShelterFacilities";

        public static void Apply(Transform facilities)
        {
            if (!AssetDatabase.IsValidFolder(Folder + "/RefinedMeshes"))
                AssetDatabase.CreateFolder(Folder, "RefinedMeshes");
            Material steel = AssetDatabase.LoadAssetAtPath<Material>(Folder + "/Furniture_steel.mat");
            Material dark = AssetDatabase.LoadAssetAtPath<Material>(Folder + "/Furniture_rubber.mat");
            Material canvas = AssetDatabase.LoadAssetAtPath<Material>(Folder + "/Cot_canvas.mat");
            Material paper = AssetDatabase.LoadAssetAtPath<Material>(Folder + "/Guide_paper.mat");

            foreach (string name in new[] { "Work Desk", "Storage Chest", "Rest Bed", "Flashlight Charger" })
            {
                Transform item = facilities.Find(name);
                if (!item) continue;
                if (!item.Find("Details"))
                {
                    Transform details = new GameObject("Details").transform;
                    details.SetParent(item, false);
                    switch (name)
                    {
                        case "Work Desk": Desk(details, steel, dark); break;
                        case "Storage Chest": Chest(details, steel, dark, paper); break;
                        case "Rest Bed": Bed(details, canvas, paper, steel); break;
                        case "Flashlight Charger": Charger(details, steel, dark); break;
                    }
                }
                foreach (MeshFilter filter in item.GetComponentsInChildren<MeshFilter>())
                {
                    if (!filter.sharedMesh || filter.sharedMesh.name != "Cube") continue;
                    Vector3 size = filter.transform.localScale;
                    if (Mathf.Min(size.x, size.y, size.z) < .018f) continue;
                    float radius = Mathf.Min(.014f, Mathf.Min(size.x, size.y, size.z) * .22f);
                    if (filter.name == "Pillow" || filter.name == "Canvas mattress")
                        radius = Mathf.Min(.055f, size.y * .35f);
                    string key = string.Format(CultureInfo.InvariantCulture, "{0:F4}_{1:F4}_{2:F4}_{3:F4}", size.x, size.y, size.z, radius);
                    string path = Folder + "/RefinedMeshes/Bevel_" + key + ".asset";
                    Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                    if (!mesh)
                    {
                        mesh = BeveledBox(size, radius);
                        AssetDatabase.CreateAsset(mesh, path);
                    }
                    filter.sharedMesh = mesh;
                    filter.transform.localScale = Vector3.one;
                    // 외형의 모서리만 깎고 기존 충돌 범위는 유지한다.
                    BoxCollider collider = filter.GetComponent<BoxCollider>();
                    if (collider) collider.size = size;
                }
            }
            AssetDatabase.SaveAssets();
        }

        private static void Desk(Transform root, Material steel, Material dark)
        {
            foreach (float x in new[] { -.82f, .82f })
                foreach (float z in new[] { -.30f, .30f })
                    Screw(root, new Vector3(x,.869f,z), steel);
            Strip(root, "Worktop edge band", new Vector3(0,.819f,.428f), new Vector3(1.86f,.045f,.008f), dark);
            Strip(root, "Drawer reveal", new Vector3(.56f,.779f,.354f), new Vector3(.54f,.008f,.012f), dark);
            foreach (float x in new[] { .48f, .64f })
                Strip(root, "Handle mounting lug", new Vector3(x,.68f,.397f), new Vector3(.025f,.04f,.023f), steel);
            Transform book = root.parent.Find("Player Guide Book");
            if (!book) return;
            Transform detail = new GameObject("Binding details").transform;
            detail.SetParent(book, false);
            foreach (float z in new[] { -.19f,.19f })
                Strip(detail, "Spine binding band", new Vector3(-.195f,.045f,z), new Vector3(.007f,.062f,.025f), dark);
            foreach (float z in new[] { -.195f,.195f })
                Strip(detail, "Cover border", new Vector3(.015f,.087f,z), new Vector3(.3f,.002f,.004f), steel);
        }

        private static void Chest(Transform root, Material steel, Material dark, Material paper)
        {
            foreach (float x in new[] { -.62f,.62f })
                foreach (float z in new[] { -.34f,.34f })
                {
                    Strip(root, "Chest rubber foot", new Vector3(x,.025f,z), new Vector3(.12f,.05f,.12f), dark);
                    Screw(root, new Vector3(x,.769f,z), steel);
                }
            foreach (float x in new[] { -.49f,.49f })
            {
                Strip(root, "Latch pivot", new Vector3(x,.62f,.456f), new Vector3(.085f,.026f,.018f), steel);
                Strip(root, "Latch keyhole", new Vector3(x,.553f,.456f), new Vector3(.012f,.026f,.004f), dark);
            }
            foreach (float x in new[] { -.7f,.7f })
            {
                Strip(root, "Handle lower bar", new Vector3(x,.34f,0), new Vector3(.04f,.035f,.23f), steel);
                foreach (float z in new[] { -.115f,.115f })
                    Strip(root, "Handle hinge", new Vector3(x,.385f,z), new Vector3(.04f,.12f,.03f), steel);
            }
            Strip(root, "Inventory label holder", new Vector3(0,.44f,.406f), new Vector3(.31f,.12f,.018f), steel);
            Strip(root, "Blank inventory label", new Vector3(0,.44f,.417f), new Vector3(.26f,.075f,.004f), paper);
        }

        private static void Bed(Transform root, Material canvas, Material paper, Material steel)
        {
            Material blanket = root.parent.Find("Folded blanket").GetComponent<Renderer>().sharedMaterial;
            foreach (float x in new[] { -.57f,.57f })
                foreach (float z in new[] { -.96f,.96f })
                    Strip(root, "Leg socket", new Vector3(x,.25f,z), new Vector3(.1f,.13f,.1f), steel);
            foreach (float x in new[] { -.59f,.59f })
            {
                Strip(root, "Mattress piping", new Vector3(x,.49f,0), new Vector3(.008f,.008f,1.97f), paper);
                for (int i = 0; i < 14; i++)
                    Strip(root, "Blanket hem stitch", new Vector3(x,.591f,-.24f+i*.088f), new Vector3(.012f,.004f,.025f), canvas);
            }
            for (int i = 0; i < 5; i++)
            {
                var fold = Strip(root, "Soft blanket fold", new Vector3(-.41f+i*.2f,.584f,.39f), new Vector3(.025f,.012f,1.04f), blanket);
                fold.transform.localRotation = Quaternion.Euler(0f,-4f+i*2f,0f);
            }
            foreach (float x in new[] { -.35f,.35f })
                Strip(root, "Pillow edge seam", new Vector3(x,.615f,-.72f), new Vector3(.008f,.01f,.28f), canvas);
        }

        private static void Charger(Transform root, Material steel, Material dark)
        {
            foreach (float x in new[] { -.19f,.19f })
                foreach (float z in new[] { -.12f,.12f }) Screw(root, new Vector3(x,1.197f,z), steel);
            Strip(root, "Unit case joint", new Vector3(0,1.047f,.178f), new Vector3(.44f,.006f,.006f), dark);
            Strip(root, "Status light bezel", new Vector3(-.15f,1.12f,.186f), new Vector3(.08f,.045f,.008f), steel);
            Strip(root, "Unpowered status lens", new Vector3(-.15f,1.12f,.192f), new Vector3(.05f,.018f,.004f), dark);
            Strip(root, "Cable strain relief", new Vector3(.23f,1.04f,-.18f), new Vector3(.06f,.045f,.07f), dark);
            Strip(root, "Power supply socket", new Vector3(.3f,.24f,-.23f), new Vector3(.07f,.13f,.04f), steel);
            foreach (float x in new[] { -.27f,.27f })
                foreach (float z in new[] { -.19f,.19f })
                    Strip(root, "Stand leveling foot", new Vector3(x,.012f,z), new Vector3(.09f,.024f,.09f), dark);
        }

        private static GameObject Strip(Transform parent, string name, Vector3 position, Vector3 size, Material material)
            => EditorModeling.Box(parent, name, position, size, material);

        private static void Screw(Transform parent, Vector3 position, Material material)
            => EditorModeling.Part(parent, "Countersunk screw", position, new Vector3(.018f, .002f, .018f),
                material, PrimitiveType.Cylinder);

        private static Mesh BeveledBox(Vector3 size, float radius)
        {
            // 6개 면, 12개 모서리 면, 8개 꼭짓점 면으로 단순한 깎인 상자를 만든다.
            Vector3 half = size * .5f;
            Vector3 inset = half - Vector3.one * radius;
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            var uv = new List<Vector2>();
            void Face(params Vector3[] points)
            {
                Vector3 center = Vector3.zero;
                foreach (Vector3 point in points) center += point;
                center /= points.Length;
                Vector3 normal = Vector3.Cross(points[1]-points[0],points[2]-points[0]);
                if (Vector3.Dot(normal,center) < 0f) System.Array.Reverse(points);
                int start = vertices.Count;
                foreach (Vector3 point in points)
                {
                    vertices.Add(point);
                    Vector3 n = new Vector3(Mathf.Abs(normal.x),Mathf.Abs(normal.y),Mathf.Abs(normal.z));
                    uv.Add(n.y >= n.x && n.y >= n.z ? new Vector2(point.x/size.x+.5f,point.z/size.z+.5f) :
                           n.x >= n.z ? new Vector2(point.z/size.z+.5f,point.y/size.y+.5f) :
                           new Vector2(point.x/size.x+.5f,point.y/size.y+.5f));
                }
                for (int i = 1; i < points.Length-1; i++)
                {
                    triangles.Add(start); triangles.Add(start+i); triangles.Add(start+i+1);
                }
            }
            for (int axis = 0; axis < 3; axis++)
            {
                int b = (axis+1)%3, c = (axis+2)%3;
                foreach (float sign in new[] { -1f,1f })
                {
                    var points = new Vector3[4];
                    for (int i = 0; i < 4; i++)
                    {
                        points[i][axis] = sign*half[axis];
                        points[i][b] = (i<2?-1f:1f)*inset[b];
                        points[i][c] = (i==0||i==3?-1f:1f)*inset[c];
                    }
                    Face(points);
                }
            }
            for (int a = 0; a < 3; a++)
                for (int b = a+1; b < 3; b++)
                    foreach (float sa in new[] { -1f,1f })
                        foreach (float sb in new[] { -1f,1f })
                        {
                            int c = 3-a-b;
                            var points = new Vector3[4];
                            for (int i = 0; i < 4; i++)
                            {
                                points[i][a] = sa*(i<2?half[a]:inset[a]);
                                points[i][b] = sb*(i<2?inset[b]:half[b]);
                                points[i][c] = (i==0||i==3?-1f:1f)*inset[c];
                            }
                            Face(points);
                        }
            foreach (float x in new[] { -1f,1f })
                foreach (float y in new[] { -1f,1f })
                    foreach (float z in new[] { -1f,1f })
                        Face(new Vector3(x*half.x,y*inset.y,z*inset.z),
                             new Vector3(x*inset.x,y*half.y,z*inset.z),
                             new Vector3(x*inset.x,y*inset.y,z*half.z));
            Mesh mesh = new Mesh { name = "Beveled furniture box" };
            mesh.SetVertices(vertices); mesh.SetTriangles(triangles,0); mesh.SetUVs(0,uv);
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            return mesh;
        }
    }
}
