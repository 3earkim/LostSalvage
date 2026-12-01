using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace LostSalvage
{
    // 안전실 가구의 외형과 상호작용 표식을 씬에 저장한다.
    public static class ShelterFurnitureAuthoring
    {
        private const string Folder = "Assets/Art/ShelterFacilities";

        [MenuItem("Lost Salvage/Add Shelter Furniture")]
        public static void AddToShelter()
        {
            if (EditorApplication.isPlaying) return;
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/BackroomsLevel0.unity");
            LevelZeroArea area = LevelZeroArea.Find(scene, true);
            Transform facilities = area.Root.Find("Facilities");
            if (!facilities)
            {
                facilities = new GameObject("Facilities").transform;
                facilities.SetParent(area.Root, false);
            }
            if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/Art", "ShelterFacilities");

            Material wood = Material("Desk wood", new Color(.32f, .23f, .14f));
            Material steel = Material("Furniture steel", new Color(.18f, .22f, .21f), .65f);
            Material dark = Material("Furniture rubber", new Color(.035f, .045f, .041f));
            Material cream = Material("Guide paper", new Color(.75f, .73f, .59f));
            Material cover = Material("Guide cloth cover", new Color(.15f, .25f, .21f));
            Material olive = Material("Storage olive enamel", new Color(.24f, .28f, .18f), .25f);
            Material fabric = Material("Cot blanket", new Color(.27f, .34f, .29f));
            Material mattress = Material("Cot canvas", new Color(.49f, .50f, .40f));
            Material yellow = Material("Charger ochre casing", new Color(.66f, .44f, .10f), .15f);
            AddTexture(wood, "Wood grain", true);
            AddTexture(fabric, "Blanket weave", false);

            // 중앙 통로와 양쪽 문의 앞을 비워 두고 벽을 따라 배치한다.
            if (!facilities.Find("Work Desk"))
            {
                Transform desk = Group(facilities, "Work Desk", new Vector3(-3.3f, 0f, 1.0f), 90f);
                Box(desk, "Wood worktop", new Vector3(0,.82f,0), new Vector3(1.9f,.09f,.85f), wood, true);
                Box(desk, "Desk rear apron", new Vector3(0,.66f,-.34f), new Vector3(1.72f,.23f,.055f), wood);
                foreach (float x in new[] { -.82f, .82f })
                {
                    foreach (float z in new[] { -.3f, .3f })
                    {
                        Box(desk, "Steel desk leg", new Vector3(x,.39f,z), new Vector3(.055f,.78f,.055f), steel, true);
                        Box(desk, "Rubber foot", new Vector3(x,.025f,z), new Vector3(.075f,.05f,.075f), dark);
                    }
                    Box(desk, "Leg cross brace", new Vector3(x,.2f,0), new Vector3(.04f,.04f,.65f), steel);
                }
                Box(desk, "Drawer body", new Vector3(.56f,.66f,0), new Vector3(.52f,.22f,.68f), wood, true);
                Box(desk, "Drawer face", new Vector3(.56f,.66f,.355f), new Vector3(.53f,.23f,.035f), wood);
                Box(desk, "Drawer pull", new Vector3(.56f,.68f,.39f), new Vector3(.17f,.025f,.035f), steel);
                Transform book = Group(desk, "Player Guide Book", new Vector3(-.28f,.87f,.05f), -12f);
                book.gameObject.AddComponent<ShelterGuideBook>();
                var bookCollider = book.gameObject.AddComponent<BoxCollider>();
                bookCollider.center = new Vector3(0f, .05f, 0f);
                bookCollider.size = new Vector3(.4f, .1f, .5f);
                Box(book, "Bottom cover", new Vector3(0,.012f,0), new Vector3(.38f,.022f,.49f), cover);
                Box(book, "Page block", new Vector3(.007f,.041f,0), new Vector3(.35f,.04f,.455f), cream);
                Box(book, "Top cover", new Vector3(0,.072f,0), new Vector3(.38f,.022f,.49f), cover);
                Box(book, "Book spine", new Vector3(-.18f,.042f,0), new Vector3(.025f,.08f,.49f), cover);
                Box(book, "Cover inset", new Vector3(.015f,.085f,0), new Vector3(.29f,.003f,.36f), cream);
                for (int i = 0; i < 4; i++)
                    Box(book, "Page edge line", new Vector3(.008f,.028f+i*.008f,.229f), new Vector3(.34f,.0015f,.002f), mattress);
                var title = new GameObject("Guide cover title");
                title.transform.SetParent(book, false);
                title.transform.localPosition = new Vector3(.015f,.089f,.05f);
                title.transform.localRotation = Quaternion.Euler(90f,180f,0f);
                TextMesh text = title.AddComponent<TextMesh>();
                text.text = "SURVIVAL\nGUIDE";
                text.fontSize = 64;
                text.characterSize = .011f;
                text.anchor = TextAnchor.MiddleCenter;
                text.color = new Color(.12f,.18f,.14f);
                title.GetComponent<MeshRenderer>().sharedMaterial = Resources.Load<Material>("DoorLabel");
                title.AddComponent<DoorLabel>();
                Box(book, "Cloth bookmark", new Vector3(.1f,.023f,.26f), new Vector3(.035f,.004f,.11f), yellow);
            }

            if (!facilities.Find("Storage Chest"))
            {
                Transform chest = Group(facilities, "Storage Chest", new Vector3(-3.2f,0f,-1.75f), 90f);
                Box(chest, "Chest body", new Vector3(0,.34f,0), new Vector3(1.35f,.6f,.8f), olive, true);
                Box(chest, "Lid seam", new Vector3(0,.65f,0), new Vector3(1.37f,.025f,.82f), dark);
                Box(chest, "Chest lid", new Vector3(0,.71f,0), new Vector3(1.4f,.10f,.85f), olive, true);
                foreach (float x in new[] { -.49f,.49f })
                {
                    Box(chest, "Lid reinforcing strap", new Vector3(x,.766f,0), new Vector3(.07f,.012f,.84f), steel);
                    Box(chest, "Latch backing", new Vector3(x,.58f,.414f), new Vector3(.11f,.2f,.025f), steel);
                    Box(chest, "Latch clasp", new Vector3(x,.59f,.439f), new Vector3(.065f,.12f,.025f), dark);
                    Box(chest, "Rear hinge", new Vector3(x,.65f,-.423f), new Vector3(.14f,.09f,.04f), steel);
                }
                foreach (float x in new[] { -.65f,.65f })
                {
                    Box(chest, "Corner guard", new Vector3(x,.35f,.406f), new Vector3(.065f,.58f,.03f), steel);
                    Box(chest, "Side handle", new Vector3(x*1.06f,.43f,0), new Vector3(.055f,.045f,.26f), dark);
                }
            }

            if (!facilities.Find("Rest Bed"))
            {
                Transform bed = Group(facilities, "Rest Bed", new Vector3(3.08f,0f,-.8f), 0f);
                Box(bed, "Bed frame", new Vector3(0,.30f,0), new Vector3(1.35f,.13f,2.25f), steel, true);
                foreach (float x in new[] { -.57f,.57f })
                    foreach (float z in new[] { -.96f,.96f })
                        Box(bed, "Bed leg", new Vector3(x,.14f,z), new Vector3(.07f,.28f,.07f), steel, true);
                Box(bed, "Canvas mattress", new Vector3(0,.44f,0), new Vector3(1.25f,.18f,2.12f), mattress, true);
                Box(bed, "Folded blanket", new Vector3(0,.555f,.31f), new Vector3(1.22f,.065f,1.38f), fabric);
                Box(bed, "Blanket folded edge", new Vector3(0,.596f,-.32f), new Vector3(1.22f,.02f,.14f), fabric);
                foreach (float x in new[] { -.605f,.605f })
                    Box(bed, "Blanket hanging side", new Vector3(x,.45f,.31f), new Vector3(.025f,.24f,1.38f), fabric);
                Box(bed, "Pillow", new Vector3(0,.59f,-.72f), new Vector3(.80f,.14f,.42f), cream);
                Box(bed, "Pillow center fold", new Vector3(0,.661f,-.72f), new Vector3(.69f,.003f,.015f), mattress);
                Box(bed, "Headboard", new Vector3(0,.56f,-1.13f), new Vector3(1.35f,.65f,.055f), steel, true);
                Box(bed, "Foot rail", new Vector3(0,.48f,1.13f), new Vector3(1.35f,.25f,.055f), steel, true);
            }

            if (!facilities.Find("Flashlight Charger"))
            {
                Transform charger = Group(facilities, "Flashlight Charger", new Vector3(3.25f,0f,2.25f), 270f);
                Box(charger, "Equipment stand", new Vector3(0,.48f,0), new Vector3(.65f,.94f,.5f), steel, true);
                Box(charger, "Stand top", new Vector3(0,.98f,0), new Vector3(.72f,.06f,.56f), dark);
                Box(charger, "Stand front inset", new Vector3(0,.5f,.255f), new Vector3(.5f,.67f,.015f), dark);
                Box(charger, "Charging unit", new Vector3(0,1.1f,0), new Vector3(.49f,.18f,.35f), yellow, true);
                Box(charger, "Charging cradle recess", new Vector3(0,1.195f,0), new Vector3(.22f,.015f,.27f), dark);
                foreach (float x in new[] { -.14f,.14f })
                    Box(charger, "Cradle side rail", new Vector3(x,1.23f,0), new Vector3(.04f,.08f,.27f), steel);
                foreach (float z in new[] { -.08f,.08f })
                    Box(charger, "Charging contact", new Vector3(0,1.207f,z), new Vector3(.09f,.008f,.018f), steel);
                Box(charger, "Unlit status indicator", new Vector3(-.15f,1.12f,.18f), new Vector3(.06f,.025f,.008f), dark);
                for (int i = 0; i < 4; i++)
                    Box(charger, "Cooling slot", new Vector3(.251f,1.08f,-.09f+i*.055f), new Vector3(.007f,.06f,.018f), dark);
                // 케이블도 저장되는 모델이며 충전 기능과 연결하지 않는다.
                for (int i = 0; i < 16; i++)
                {
                    float a = i / 16f * Mathf.PI * 2f;
                    float b = (i+1) / 16f * Mathf.PI * 2f;
                    Cable(charger, new Vector3(.22f+Mathf.Cos(a)*.12f,1.02f,.02f+Mathf.Sin(a)*.15f),
                          new Vector3(.22f+Mathf.Cos(b)*.12f,1.02f,.02f+Mathf.Sin(b)*.15f), dark);
                }
                Cable(charger, new Vector3(.24f,1.02f,-.1f), new Vector3(.3f,.95f,-.24f), dark);
                Cable(charger, new Vector3(.3f,.95f,-.24f), new Vector3(.3f,.22f,-.24f), dark);
            }

            Transform restBed = facilities.Find("Rest Bed");
            if (restBed && !restBed.GetComponent<ShelterBed>()) restBed.gameObject.AddComponent<ShelterBed>();
            Transform flashlightCharger = facilities.Find("Flashlight Charger");
            if (flashlightCharger && !flashlightCharger.GetComponent<FlashlightCharger>()) flashlightCharger.gameObject.AddComponent<FlashlightCharger>();
            Transform storageChest = facilities.Find("Storage Chest");
            if (storageChest && !storageChest.GetComponent<StorageChest>()) storageChest.gameObject.AddComponent<StorageChest>();
            ShelterFurnitureRefinement.Apply(facilities);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Selection.activeGameObject = facilities.gameObject;
        }

        private static Transform Group(Transform parent, string name, Vector3 position, float yaw)
        {
            Transform group = new GameObject(name).transform;
            group.SetParent(parent, false);
            group.localPosition = position;
            group.localRotation = Quaternion.Euler(0,yaw,0);
            Undo.RegisterCreatedObjectUndo(group.gameObject, "Add " + name);
            return group;
        }

        private static void Box(Transform parent, string name, Vector3 position, Vector3 size, Material material, bool solid = false)
            => EditorModeling.Box(parent, name, position, size, material, solid);

        private static void Cable(Transform parent, Vector3 from, Vector3 to, Material material)
        {
            var cable = EditorModeling.Part(parent, "Power cable", (from + to) * .5f,
                new Vector3(.014f, Vector3.Distance(from, to) * .5f, .014f), material, PrimitiveType.Cylinder);
            cable.transform.localRotation = Quaternion.FromToRotation(Vector3.up, to - from);
        }

        private static Material Material(string name, Color color, float metallic = 0f)
            => EditorModeling.LoadMaterial(Folder, name, color, metallic, .22f);

        private static void AddTexture(Material material, string name, bool wood)
        {
            string path = Folder + "/" + name.Replace(' ','_') + ".asset";
            Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (!texture)
            {
                texture = new Texture2D(128,128,TextureFormat.RGBA32,true);
                texture.name = name;
                for (int y = 0; y < 128; y++)
                    for (int x = 0; x < 128; x++)
                    {
                        float grain = wood ? Mathf.PerlinNoise(x*.025f,y*.65f) : ((x+y)%2)*.15f;
                        float value = .8f + grain*.2f;
                        texture.SetPixel(x,y,new Color(value,value,value));
                    }
                texture.Apply();
                AssetDatabase.CreateAsset(texture,path);
            }
            material.mainTexture = texture;
            EditorUtility.SetDirty(material);
        }
    }
}
