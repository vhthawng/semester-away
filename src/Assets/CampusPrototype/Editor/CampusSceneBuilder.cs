using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HocKyDauTien.Prototype.Editor
{
    public static class CampusSceneBuilder
    {
        public const string ScenePath = "Assets/Scenes/CampusPrototype.unity";
        const string Root = "Assets/CampusPrototype";
        static readonly Dictionary<string, Material> Materials = new Dictionary<string, Material>();
        static readonly Dictionary<string, RectInt> VisibleRects = new Dictionary<string, RectInt>();
        static Mesh quad;
        static Transform ground, scenery, plants;
        static CampusPlayer player;

        [MenuItem("Campus Prototype/01 - Rebuild scene")]
        public static void RebuildFromMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (System.IO.File.Exists(ScenePath) && !EditorUtility.DisplayDialog("Dựng lại bản mẫu", "Tạo lại bố cục CampusPrototype từ mã dựng cảnh?", "Dựng lại", "Hủy")) return;
            Build();
        }

        public static void Build()
        {
            EnsureFolder(Root + "/Generated");
            EnsureFolder("Assets/Scenes");
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            Materials.Clear(); VisibleRects.Clear();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            scene.name = "CampusPrototype";
            EditorSettings.defaultBehaviorMode = EditorBehaviorMode.Mode2D;
            EditorSettings.serializationMode = SerializationMode.ForceText;
            PlayerSettings.companyName = "Nhom13";
            PlayerSettings.productName = "Hoc Ky Dau Tien";
            PlayerSettings.defaultScreenWidth = 1440;
            PlayerSettings.defaultScreenHeight = 900;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            QualitySettings.antiAliasing = 0;
            Physics2D.gravity = Vector2.zero;

            quad = SaveAsset(UnitQuad(), Root + "/Generated/UnitQuad.asset");
            ground = Group("01 - San va loi di");
            scenery = Group("02 - Cong trinh va dao cu");
            plants = Group("03 - Cay xanh");
            BuildGround();
            BuildPlayer();

            var classroom = Place("Giang duong", "khoi-giang-duong-v1", new Vector2(-5, 8), 20, false);
            Box(classroom, new Vector2(18.8f, 2.4f), new Vector2(0, 1.2f));
            var administration = Place("Nha dieu hanh", "toa-nha-dieu-hanh-v1", new Vector2(16, 7), 12, false);
            Box(administration, new Vector2(10.5f, 2.8f), new Vector2(0, 1.4f));

            var pond = Place("Ho trung tam", "ho-trung-tam-v1", new Vector2(0, -3.2f), 8.4f, false, -7000);
            var water = pond.AddComponent<PolygonCollider2D>();
            var points = new Vector2[48];
            for (int i = 0; i < points.Length; i++)
            {
                float a = i * Mathf.PI * 2 / points.Length;
                points[i] = new Vector2(Mathf.Cos(a) * 3.8f, 3.7f + Mathf.Sin(a) * 3.2f);
            }
            water.points = points;

            var gate = Place("Cong truong", "cong-truong-v1", new Vector2(0, -14.5f), 17, false);
            Box(gate, new Vector2(16.5f, 0.5f), new Vector2(0, 0.25f));
            var sign = Place("Bang hieu", "bang-hieu-truong-v1", new Vector2(-13.3f, -13.5f), 7.8f, false);
            Box(sign, new Vector2(7.6f, 0.7f), new Vector2(0, 0.35f));

            Bench("GheTay", new Vector2(-8.2f, 1.15f));
            Bench("GheDong", new Vector2(8.2f, 1.15f));
            Bench("GheNamTay", new Vector2(-5.5f, -6.7f));
            Bench("GheNamDong", new Vector2(5.5f, -6.7f));

            Tree("Tan rong tay bac", "cay-tan-rong-v1", new Vector2(-20.5f, 8.5f), 7.8f, 0.42f);
            Tree("Tan rong tay nam", "cay-tan-rong-v1", new Vector2(-20.2f, -4.3f), 7.2f, 0.42f);
            Tree("Cay cao dong bac", "cay-than-cao-v1", new Vector2(22.2f, 7.0f), 8.6f, 0.28f);
            Tree("Cay cao tay", "cay-than-cao-v1", new Vector2(-16.4f, 2.8f), 7.1f, 0.28f);
            Tree("Hoa do tay nam", "cay-hoa-do-v1", new Vector2(-16.2f, -8.6f), 6.2f, 0.42f);
            Tree("Hoa do dong nam", "cay-hoa-do-v1", new Vector2(19.4f, -8.2f), 6.4f, 0.42f);
            foreach (var p in new[] { new Vector2(-6.7f, 4), new Vector2(6.7f, 4), new Vector2(-7.2f, -5), new Vector2(7.2f, -5) })
                Tree("Cau canh", "cay-cau-canh-v1", p, 4.7f, 0.23f);
            Hedge(new Vector2(-17.3f, 5.7f), 5.2f);
            Hedge(new Vector2(17.1f, 4.8f), 7.5f);
            Hedge(new Vector2(-18.9f, -14.5f), 6.2f);
            Hedge(new Vector2(16.8f, -14.5f), 9.8f);
            foreach (var p in new[] { new Vector2(-10.3f, -3.8f), new Vector2(-10.3f, 3.1f), new Vector2(10.3f, -3.8f), new Vector2(10.3f, 3.1f), new Vector2(-3, -11), new Vector2(3, -11) })
                Place("Bui cay", "bui-cay-tron-v1", p, 1.2f, false).transform.SetParent(plants, true);

            BuildBoundary();
            var cameraObject = new GameObject("Main Camera");
            cameraObject.tag = "MainCamera";
            var camera = cameraObject.AddComponent<Camera>();
            camera.orthographic = true;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Hex("DDE6D3");
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 100;
            camera.transparencySortMode = TransparencySortMode.CustomAxis;
            camera.transparencySortAxis = Vector3.up;
            var follow = cameraObject.AddComponent<CampusCamera>();
            follow.target = player.transform;
            follow.Snap();
            var ui = new GameObject("04 - Huong dan Play Mode").AddComponent<CampusHud>();
            ui.player = player; ui.view = follow;
            Selection.activeGameObject = player.gameObject;
            if (SceneView.lastActiveSceneView != null)
            {
                SceneView.lastActiveSceneView.in2DMode = true;
                SceneView.lastActiveSceneView.LookAt(new Vector3(0, 0.5f, 0), Quaternion.identity, 21);
            }
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("CAMPUS_BUILD_OK: " + ScenePath + " | sprites=" + UnityEngine.Object.FindObjectsByType<SpriteRenderer>().Length);
        }

        static void BuildPlayer()
        {
            var avatar = Place("Sinh vien", "student-prototype-v1", new Vector2(0, -9), 1.65f, true);
            player = avatar.AddComponent<CampusPlayer>();
            player.visual = avatar.transform.Find("Sprite");
            player.characterRenderer = player.visual.GetComponent<SpriteRenderer>();
            var body = avatar.GetComponent<Rigidbody2D>();
            if (body == null) body = avatar.AddComponent<Rigidbody2D>();
            body.gravityScale = 0;
            body.freezeRotation = true;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            var feet = avatar.AddComponent<CircleCollider2D>();
            feet.radius = 0.24f; feet.offset = new Vector2(0, 0.24f);
            avatar.transform.SetParent(Group("00 - Nhan vat"), true);
        }

        static void Bench(string name, Vector2 position)
        {
            var obj = Place(name, "ghe-da-v1", position, 2.5f, false);
            Box(obj, new Vector2(2.18f, 0.52f), new Vector2(0, 0.26f));
        }

        static void Tree(string name, string sprite, Vector2 position, float height, float radius)
        {
            var obj = Place(name, sprite, position, height, true);
            obj.transform.SetParent(plants, true);
            var trunk = obj.AddComponent<CircleCollider2D>();
            trunk.radius = radius; trunk.offset = new Vector2(0, radius);
            var fade = obj.AddComponent<CanopyFade>();
            fade.image = obj.GetComponentInChildren<SpriteRenderer>(); fade.player = player.transform;
            if (VisibleRects.TryGetValue(sprite, out RectInt rect) && rect.height > 0)
            {
                fade.canopyHeight = height;
                fade.canopyHalfWidth = height * ((float)rect.width / rect.height) * 0.5f;
            }
        }

        static void Hedge(Vector2 position, float width)
        {
            var obj = Place("Hang rao xanh", "hang-rao-xanh-v1", position, width, false);
            obj.transform.SetParent(plants, true);
            Box(obj, new Vector2(width * 0.95f, 0.46f), new Vector2(0, 0.23f));
        }

        static GameObject Place(string name, string file, Vector2 position, float size, bool sizeIsHeight, int? fixedOrder = null)
        {
            string path = Root + "/Art/" + file + ".png";
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (sprite == null || texture == null) throw new InvalidOperationException("Missing sprite: " + path);
            if (!VisibleRects.TryGetValue(file, out RectInt rect))
            {
                var pixels = texture.GetPixels32();
                int minX = texture.width, minY = texture.height, maxX = 0, maxY = 0;
                for (int y = 0; y < texture.height; y++)
                    for (int x = 0; x < texture.width; x++)
                        if (pixels[y * texture.width + x].a >= 128)
                        { minX = Math.Min(minX, x); maxX = Math.Max(maxX, x); minY = Math.Min(minY, y); maxY = Math.Max(maxY, y); }
                if (minX > maxX) throw new InvalidOperationException("Empty alpha: " + path);
                rect = new RectInt(minX, minY, maxX - minX + 1, maxY - minY + 1);
                VisibleRects[file] = rect;
            }
            var root = new GameObject(name);
            root.transform.SetParent(scenery, false);
            root.transform.position = position;
            var visual = new GameObject("Sprite"); visual.transform.SetParent(root.transform, false);
            var image = visual.AddComponent<SpriteRenderer>(); image.sprite = sprite;
            float units = sizeIsHeight ? rect.height : rect.width;
            float scale = size * sprite.pixelsPerUnit / units;
            visual.transform.localScale = Vector3.one * scale;
            visual.transform.localPosition = new Vector3(-(rect.center.x - sprite.pivot.x) / sprite.pixelsPerUnit * scale, -(rect.yMin - sprite.pivot.y) / sprite.pixelsPerUnit * scale, 0);
            if (fixedOrder.HasValue) image.sortingOrder = fixedOrder.Value;
            else
            {
                var depth = root.AddComponent<FootDepth>(); depth.image = image;
                image.sortingOrder = Mathf.RoundToInt(-position.y * 100);
            }
            return root;
        }

        static void BuildGround()
        {
            Rect("Duong vien ngoai", new Vector2(0, 0.5f), new Vector2(50, 35), "6C875D", -10010);
            Rect("Loi dao ngoai", new Vector2(0, 0.5f), new Vector2(48.6f, 33.6f), "C7C5AC", -10005);
            Rect("Tham co", new Vector2(0, 0.5f), new Vector2(46.6f, 31.6f), "91A979", -10000);
            Rect("Co tay", new Vector2(-17, -1.5f), new Vector2(8.3f, 18), "8BA572", -9999);
            Rect("Co dong", new Vector2(17, -1.5f), new Vector2(8.4f, 17), "99AE7F", -9999);
            Rect("Truc cong", new Vector2(0, -1), new Vector2(4.5f, 27), "DCCFB4", -9000);
            Rect("Duong ngang ho", new Vector2(0, 0.4f), new Vector2(46.5f, 3.0f), "DCCFB4", -9000);
            Rect("Hien giang duong", new Vector2(0, 6.9f), new Vector2(46.4f, 2.5f), "DCCFB4", -9000);
            Rect("Loi tay", new Vector2(-12, 0), new Vector2(2.4f, 22), "DCCFB4", -9000);
            Rect("Loi dong", new Vector2(12, 0), new Vector2(2.4f, 22), "DCCFB4", -9000);
            Rect("Vien duong cong", new Vector2(0, -12.2f), new Vector2(46.5f, 3.6f), "C4C5AE", -9000);
            Rect("Duong cong", new Vector2(0, -12.2f), new Vector2(46.5f, 2.8f), "8C958C", -8999);
            Ring("Loi dao quanh ho", new Vector2(0, 0.5f), new Vector2(6.0f, 5.0f), new Vector2(4.3f, 3.75f), "DCCFB4", -8998);
            for (int y = -10; y <= 7; y++)
                Rect("Mach gach", new Vector2(0, y), new Vector2(4.45f, 0.025f), "CCBFA5", -8997);
            for (int x = -22; x <= 22; x++)
                Rect("Mach gach", new Vector2(x, 0.4f), new Vector2(0.025f, 2.95f), "CCBFA5", -8997);
        }

        static void BuildBoundary()
        {
            var parent = Group("05 - Ranh gioi");
            foreach (var item in new[] { new Vector4(-24.5f, 0.5f, 1, 36), new Vector4(24.5f, 0.5f, 1, 36), new Vector4(0, -16.5f, 50, 1), new Vector4(0, 17.5f, 50, 1) })
            {
                var wall = new GameObject("Boundary"); wall.transform.SetParent(parent, false);
                wall.transform.position = new Vector2(item.x, item.y);
                Box(wall, new Vector2(item.z, item.w), Vector2.zero);
            }
        }

        static Transform Group(string name) => new GameObject(name).transform;
        static void Box(GameObject obj, Vector2 size, Vector2 offset) { var c = obj.AddComponent<BoxCollider2D>(); c.size = size; c.offset = offset; }

        static void Rect(string name, Vector2 center, Vector2 size, string color, int order)
        {
            var obj = new GameObject(name); obj.transform.SetParent(ground, false); obj.transform.position = center;
            obj.transform.localScale = new Vector3(size.x, size.y, 1);
            obj.AddComponent<MeshFilter>().sharedMesh = quad;
            var renderer = obj.AddComponent<MeshRenderer>(); renderer.sharedMaterial = Material(color); renderer.sortingOrder = order;
        }

        static void Ring(string name, Vector2 center, Vector2 outer, Vector2 inner, string color, int order)
        {
            const int count = 96;
            var vertices = new Vector3[(count + 1) * 2]; var triangles = new int[count * 6];
            for (int i = 0; i <= count; i++)
            {
                float a = i * Mathf.PI * 2 / count;
                vertices[i * 2] = new Vector3(Mathf.Cos(a) * outer.x, Mathf.Sin(a) * outer.y);
                vertices[i * 2 + 1] = new Vector3(Mathf.Cos(a) * inner.x, Mathf.Sin(a) * inner.y);
                if (i == count) continue;
                int t = i * 6, v = i * 2;
                triangles[t] = v; triangles[t + 1] = v + 1; triangles[t + 2] = v + 2;
                triangles[t + 3] = v + 2; triangles[t + 4] = v + 1; triangles[t + 5] = v + 3;
            }
            var mesh = new Mesh { name = name, vertices = vertices, triangles = triangles };
            mesh.RecalculateBounds();
            mesh = SaveAsset(mesh, Root + "/Generated/PondWalkway.asset");
            var obj = new GameObject(name); obj.transform.SetParent(ground, false); obj.transform.position = center;
            obj.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = obj.AddComponent<MeshRenderer>(); renderer.sharedMaterial = Material(color); renderer.sortingOrder = order;
        }

        static Mesh UnitQuad()
        {
            return new Mesh { name = "UnitQuad", vertices = new[] { new Vector3(-0.5f, -0.5f), new Vector3(0.5f, -0.5f), new Vector3(0.5f, 0.5f), new Vector3(-0.5f, 0.5f) }, uv = new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up }, triangles = new[] { 0, 2, 1, 0, 3, 2 } };
        }

        static Material Material(string hex)
        {
            if (Materials.TryGetValue(hex, out var result)) return result;
            result = new Material(Shader.Find("Sprites/Default")) { name = "Ground_" + hex, color = Hex(hex) };
            result = SaveAsset(result, Root + "/Generated/Ground_" + hex + ".mat");
            Materials[hex] = result; return result;
        }

        static Color Hex(string hex) { ColorUtility.TryParseHtmlString("#" + hex, out var color); return color; }
        static T SaveAsset<T>(T asset, string path) where T : UnityEngine.Object
        {
            var existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing == null) { AssetDatabase.CreateAsset(asset, path); return asset; }
            EditorUtility.CopySerialized(asset, existing); UnityEngine.Object.DestroyImmediate(asset); return existing;
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            int slash = path.LastIndexOf('/'); string parent = path.Substring(0, slash);
            EnsureFolder(parent); AssetDatabase.CreateFolder(parent, path.Substring(slash + 1));
        }
    }
}
