using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HocKyDauTien.Prototype.Editor
{
    public static class CampusSceneBuilder
    {
        public const string ScenePath = "Assets/Scenes/CampusPrototype.unity";
        const string Root = "Assets/CampusPrototype";
        const float DioramaTilt = 0f; // 32-bit Hi-Bit 3/4 Top-Down Orthographic (toggle 2.5D via [V])
        static readonly Rect CampusBounds = new Rect(-50, -24, 102, 54);
        static readonly Dictionary<string, Material> Materials = new Dictionary<string, Material>();
        static readonly Dictionary<string, Texture2D> TileTextures = new Dictionary<string, Texture2D>();
        static readonly Dictionary<string, RectInt> VisibleRects = new Dictionary<string, RectInt>();
        static Mesh quad;
        static Transform ground, scenery, plants;
        static CampusPlayer player;

        [MenuItem("Campus Prototype/01 - Rebuild scene")]
        public static void RebuildFromMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (System.IO.File.Exists(ScenePath) && !EditorUtility.DisplayDialog("Dựng lại bản mẫu", "Tạo lại bố cục cơ sở Đông Hòa cho CampusPrototype?", "Dựng lại", "Hủy")) return;
            Build();
        }

        public static void Build()
        {
            EnsureFolder(Root + "/Generated");
            EnsureFolder("Assets/Scenes");
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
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

            BuildPlayer();
            PopulateDongHoaCampusWorld(player.transform);

            var cameraObject = new GameObject("Main Camera");
            cameraObject.tag = "MainCamera";
            var camera = cameraObject.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 6.25f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Hex("DDE6D3");
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 200f;
            camera.transparencySortMode = TransparencySortMode.CustomAxis;
            camera.transparencySortAxis = Vector3.up;
            var follow = cameraObject.AddComponent<CampusCamera>();
            follow.target = player.transform;
            follow.worldBounds = CampusBounds;
            follow.dioramaPerspective = false;
            follow.tiltAngle = 36f;
            follow.fieldOfView = 30f;
            follow.followHalfHeight = 6.25f;
            follow.overviewHalfHeight = 29f;
            follow.Snap();
            var tiltShift = cameraObject.AddComponent<TiltShiftDiorama>();
            tiltShift.campusCamera = follow;
            tiltShift.blurShader = AssetDatabase.LoadAssetAtPath<Shader>(Root + "/Runtime/TiltShiftDiorama.shader");
            var ui = new GameObject("04 - Huong dan Play Mode").AddComponent<CampusHud>();
            ui.player = player; ui.view = follow;
            Selection.activeGameObject = player.gameObject;
            if (SceneView.lastActiveSceneView != null)
            {
                SceneView.lastActiveSceneView.in2DMode = true;
                SceneView.lastActiveSceneView.LookAt(new Vector3(0, 3.0f, 0), Quaternion.identity, 32);
            }
            EditorSceneManager.SaveScene(scene, ScenePath);
            HocKyDauTien.Game.Editor.MainMenuSceneBuilder.RegisterAllBuildScenes();
            EditorSceneManager.playModeStartScene = null;
            AssetDatabase.SaveAssets();
            Debug.Log("CAMPUS_BUILD_OK: " + ScenePath + " | sprites=" + UnityEngine.Object.FindObjectsByType<SpriteRenderer>().Length);
        }

        static Transform activePlayerTransform;

        /// <summary>
        /// Populates the full 32-bit Hi-Bit Đông Hòa HCMUS campus (all 26 buildings/landmarks,
        /// walkways, pond, Vườn Điều, 2 parking lots, trees with CanopyFade, and outer boundaries)
        /// into the active scene for reuse across CampusPrototype and main P0 gameplay scenes.
        /// </summary>
        public static void PopulateDongHoaCampusWorld(Transform playerTransform)
        {
            HocKyDauTien.Game.Editor.CanteenAndFoliageSpriteImporter.ReimportAllFoliageTrees();
            EnsureFolder(Root + "/Generated");
            Materials.Clear(); TileTextures.Clear(); VisibleRects.Clear();
            activePlayerTransform = playerTransform;

            quad = SaveAsset(UnitQuad(), Root + "/Generated/UnitQuad.asset");
            ground = Group("01 - San va loi di");
            scenery = Group("02 - Cong trinh va dao cu");
            plants = Group("03 - Cay xanh");
            BuildGround();

            // Academic Row: all blocks rotated back horizontal (same orientation & equal width 8.4f as Tòa B)
            PlaceHorizontalBlock("Toa A", new Vector2(-41.0f, 0.0f), Color.white);
            var toaB = Place("Toa B", "giang-duong-mai-rang-cua-v1", new Vector2(-30.5f, 0.0f), 8.4f, false);
            Box(toaB, new Vector2(8.0f, 2.0f), new Vector2(0, 1.0f));
            Shadow(new Vector2(-30.5f, 1.1f), new Vector2(8.2f, 2.1f));
            Place("We Love HCMUS", "bieu-tuong-we-love-hcmus-v1", new Vector2(-30.5f, -2.2f), 5.4f, false);

            PlaceHorizontalBlock("Toa C", new Vector2(-19.0f, 0.0f), Color.white);
            PlaceHorizontalBlock("Toa D", new Vector2(-7.5f, 0.0f), Color.white);
            PlaceHorizontalBlock("Toa E", new Vector2(4.0f, 0.0f), Color.white);
            PlaceHorizontalBlock("Toa F", new Vector2(34.5f, 0.0f), Color.white);
            PlaceHorizontalBlock("Toa G", new Vector2(44.8f, 0.0f), new Color(0.84f, 0.87f, 0.90f, 1f));

            // Built walled + roofed connecting corridors linking B-C, C-D, and D-E (open ground passage underneath)
            PlaceConnectingBridge("Cau noi B-C", new Vector2(-24.75f, 0.2f));
            PlaceConnectingBridge("Cau noi C-D", new Vector2(-13.25f, 0.2f));
            PlaceConnectingBridge("Cau noi D-E", new Vector2(-1.75f, 0.2f));

            // North Row: Căn-tin (behind Tòa D), Tòa B4.2 (behind Tòa E), Nhà Thể Dục (behind Central Pond)
            var cantin = Place("Can tin", "can-tin-v1", new Vector2(-7.5f, 11.2f), 6.6f, false);
            Box(cantin, new Vector2(6.1f, 2.1f), new Vector2(0, 1.05f));
            Shadow(new Vector2(-7.5f, 12.2f), new Vector2(6.4f, 2.2f));
            var b42 = Place("Toa B4.2", "toa-b42-v1", new Vector2(4.0f, 12.6f), 6.6f, false);
            Box(b42, new Vector2(6.0f, 2.4f), new Vector2(0, 1.2f));
            Shadow(new Vector2(4.0f, 13.7f), new Vector2(6.3f, 2.5f));
            var gym = Place("Nha The Duc", "nha-the-duc-v1", new Vector2(24.8f, 11.2f), 10.2f, false);
            Box(gym, new Vector2(9.6f, 2.4f), new Vector2(0, 1.2f));
            Shadow(new Vector2(24.8f, 12.3f), new Vector2(9.9f, 2.5f));

            // Covered Walkways (Mái vòm) over 3-band brick paths
            Place("Mai vom B4.2", "hanh-lang-vom-xanh-v1", new Vector2(4.0f, 8.6f), 5.8f, false);
            Place("Mai vom Tay 1", "hanh-lang-vom-xanh-v1", new Vector2(-16.0f, -6.5f), 6.4f, false);
            Place("Mai vom Tay 2", "hanh-lang-vom-xanh-v1", new Vector2(-9.6f, -6.5f), 6.4f, false);
            Place("Mai vom Dong 1", "hanh-lang-vom-xanh-v1", new Vector2(18.0f, -6.5f), 6.5f, false);
            Place("Mai vom Dong 2", "hanh-lang-vom-xanh-v1", new Vector2(24.5f, -6.5f), 6.5f, false);
            Place("Mai vom Dong 3", "hanh-lang-vom-xanh-v1", new Vector2(31.0f, -6.5f), 6.5f, false);
            Place("Mai vom Dong 4", "hanh-lang-vom-xanh-v1", new Vector2(37.5f, -6.5f), 6.5f, false);

            // Parking Canopies & Perimeter Fences (with ONLY 1 entrance opening per parking lot)
            foreach (float px in new[] { -32.2f, -22.0f, -11.8f })
                Place("Mai che bai xe 1", "mai-che-bai-xe-v1", new Vector2(px, -16.8f), 9.8f, false);
            ParkingFence("Rao bai xe 1 Bac", new Vector2(-22.0f, -13.7f), new Vector2(32.4f, 0.25f));
            ParkingFence("Rao bai xe 1 Tay", new Vector2(-38.1f, -15.7f), new Vector2(0.25f, 4.1f));
            ParkingFence("Rao bai xe 1 Dong", new Vector2(-5.9f, -15.7f), new Vector2(0.25f, 4.1f));
            ParkingFence("Rao bai xe 1 Nam Tay", new Vector2(-28.0f, -17.7f), new Vector2(20.2f, 0.25f));
            ParkingFence("Rao bai xe 1 Nam Dong", new Vector2(-10.0f, -17.7f), new Vector2(8.2f, 0.25f));
            PlaceParkingGate("Tram barie bai xe 1", "tram-barie-bai-xe-v1", new Vector2(-16.0f, -18.1f), 4.2f, false, new Vector2(1.1f, 0.9f), new Vector2(-1.4f, 0.45f));

            foreach (float py in new[] { 20.0f, 23.0f })
                foreach (float px in new[] { 23.0f, 31.8f })
                    Place("Mai che bai xe 2", "mai-che-bai-xe-v1", new Vector2(px, py), 8.2f, false);
            ParkingFence("Rao bai xe 2 Bac", new Vector2(27.5f, 25.9f), new Vector2(18.2f, 0.25f));
            ParkingFence("Rao bai xe 2 Nam", new Vector2(27.5f, 19.5f), new Vector2(18.2f, 0.25f));
            ParkingFence("Rao bai xe 2 Dong", new Vector2(36.6f, 22.7f), new Vector2(0.25f, 6.5f));
            ParkingFence("Rao bai xe 2 Tay Nam", new Vector2(18.4f, 20.25f), new Vector2(0.25f, 1.5f));
            ParkingFence("Rao bai xe 2 Tay Bac", new Vector2(18.4f, 25.25f), new Vector2(0.25f, 1.3f));
            PlaceParkingGate("Tram barie bai xe 2", "tram-barie-bai-xe-doc-v1", new Vector2(18.1f, 21.1f), 3.8f, true, new Vector2(1.0f, 1.0f), new Vector2(0.0f, 3.0f));

            // Central Pond between Vườn Điều and Tòa F
            var pond = Place("Ho trung tam", "ho-trung-tam-v1", new Vector2(24.8f, -1.4f), 6.8f, false, -7000);
            var water = pond.AddComponent<PolygonCollider2D>();
            var points = new Vector2[48];
            for (int i = 0; i < points.Length; i++)
            {
                float a = i * Mathf.PI * 2 / points.Length;
                points[i] = new Vector2(Mathf.Cos(a) * 3.1f, 3.0f + Mathf.Sin(a) * 2.5f);
            }
            water.points = points;

            // Vườn Điều Study Courtyard (LEFT of Central Pond, right of Main Gate -> B4.2 Road)
            Bench("GheTay", new Vector2(15.2f, 0.2f));
            Bench("GheVuonDieu2", new Vector2(15.2f, 3.0f));
            Bench("GheVuonDieu3", new Vector2(18.4f, 0.2f));
            Bench("GheVuonDieu4", new Vector2(18.4f, 3.0f));
            StudyTable("BanDaVuonDieu1", new Vector2(15.2f, 1.6f));
            StudyTable("BanDaVuonDieu2", new Vector2(18.4f, 1.6f));
            // Trees placed cleanly IN FRONT of north hedge and flanking/in front of south hedge so no hedge ever slices a canopy
            Tree("CayVuonDieu1", "cay-tan-rong-v1", new Vector2(14.4f, 4.9f), 4.4f, 0.32f);
            Tree("CayVuonDieu2", "cay-tan-rong-v1", new Vector2(19.2f, 4.9f), 4.4f, 0.32f);
            Tree("CayVuonDieu3", "cay-tan-rong-v1", new Vector2(16.8f, -3.4f), 4.3f, 0.30f);
            Hedge(new Vector2(16.8f, 6.2f), 5.6f);
            Hedge(new Vector2(14.6f, -2.55f), 1.8f);
            Hedge(new Vector2(19.0f, -2.55f), 1.8f);

            // Courtyard Bench East of Pond (clear of Toa F wall)
            Bench("GheDong", new Vector2(28.9f, 1.8f));

            // South Entrance, School Sign & Nhà Điều Hành
            var gate = Place("Cong truong", "cong-truong-v1", new Vector2(10.6f, -20.0f), 12.2f, false);
            Box(gate, new Vector2(11.8f, 0.5f), new Vector2(0, 0.25f));
            var sign = Place("Bang hieu", "bang-hieu-truong-v1", new Vector2(0.2f, -19.2f), 5.8f, false);
            Box(sign, new Vector2(5.6f, 0.6f), new Vector2(0, 0.3f));
            var administration = Place("Nha dieu hanh", "toa-nha-dieu-hanh-v1", new Vector2(28.5f, -18.2f), 11.5f, false);
            Box(administration, new Vector2(10.4f, 2.6f), new Vector2(0, 1.3f));
            Shadow(new Vector2(28.5f, -16.9f), new Vector2(10.8f, 2.7f));
            var gateFlowerbed = Place("Bon hoa cong truong", "bon-hoa-cong-truong-v1", new Vector2(19.0f, -18.8f), 3.4f, false, -8985);
            Box(gateFlowerbed, new Vector2(3.2f, 5.4f), new Vector2(0, 2.7f));

            // Median Planters along Tòa E -> Bãi giữ xe 1 Boulevard
            // Tree sits squarely centered in grass bed slightly south of split left/right hedges so hedges never slice trunks
            foreach (float mx in new[] { -33.5f, -24.5f, -15.5f, -6.5f })
            {
                Hedge(new Vector2(mx - 1.95f, -10.80f), 1.9f);
                Hedge(new Vector2(mx + 1.95f, -10.80f), 1.9f);
                Tree("CayGiuaduong", "cay-than-cao-v1", new Vector2(mx, -10.86f), 4.5f, 0.24f);
            }

            // Stone-vine retaining walls & green hedges (positioned north of southern flamboyant trees so canopies draw cleanly in front)
            StoneWall(new Vector2(-34.0f, -18.8f), 7.4f);
            StoneWall(new Vector2(-26.6f, -18.8f), 7.4f);
            Hedge(new Vector2(20.0f, -9.2f), 6.4f);
            Hedge(new Vector2(36.5f, -9.2f), 6.4f);
            Hedge(new Vector2(40.0f, -19.0f), 6.0f);

            // Palms & Bushes symmetrically framing Central Pond lawns (matching aerial reference, 100% clear of HUB_CAMPUS_POND at 20.6,-1.4)
            foreach (var p in new[] {
                new Vector2(21.2f, 4.0f), new Vector2(28.4f, 4.0f),
                new Vector2(22.1f, -3.5f), new Vector2(27.5f, -3.5f),
                new Vector2(21.6f, 7.2f), new Vector2(28.0f, 7.2f)
            })
                Tree("Cau canh", "cay-cau-canh-v1", p, 3.2f, 0.20f);
            foreach (var p in new[] {
                new Vector2(22.6f, 5.8f), new Vector2(27.0f, 5.8f),
                new Vector2(23.5f, -3.6f), new Vector2(26.1f, -3.6f)
            })
                Place("Bui cay", "bui-cay-tron-v1", p, 0.9f, false).transform.SetParent(plants, true);

            // Signature Red Flamboyant Trees (Phượng vĩ hoa đỏ) lining sunny southern grass strips (clear of WestBrickPlaza, flowerbed, paths & buildings)
            // Keep named "Hoa do tay nam" at (7.6f, -2.4f) for CampusPrototypeVerifier canopy-fade & Y-sort checks
            Tree("Hoa do tay nam", "cay-hoa-do-v1", new Vector2(7.6f, -2.4f), 3.9f, 0.34f);
            foreach (var p in new[] {
                new Vector2(1.2f, -5.6f), new Vector2(5.4f, -6.2f),
                new Vector2(15.0f, -10.8f), new Vector2(22.6f, -10.8f),
                new Vector2(34.2f, -10.8f), new Vector2(41.8f, -10.8f),
                new Vector2(44.2f, -4.4f)
            })
                Tree("Cay ven duong", "cay-hoa-do-v1", p, 3.9f, 0.34f);

            // Lush Shade Trees (Cây tán rộng) around campus perimeters & framing main gate grass islands (keeping intersection wide open)
            foreach (var p in new[] {
                new Vector2(-46.5f, 4.5f), new Vector2(-46.5f, -4.5f), new Vector2(-46.5f, -13.5f),
                new Vector2(49.6f, 5.5f), new Vector2(49.6f, -4.5f), new Vector2(49.6f, -13.5f),
                new Vector2(-21.2f, -18.9f), new Vector2(-9.5f, -18.9f),
                new Vector2(-3.8f, -15.8f), new Vector2(38.6f, -15.8f), new Vector2(45.6f, -15.8f)
            })
                Tree("Cay tan rong", "cay-tan-rong-v1", p, 4.6f, 0.36f);

            // Tall Canopy Trees (Cây thân cao) cleanly spaced on north/east/west lawns & flanking main gate (zero overlap with roads/flowerbed)
            foreach (var p in new[] {
                new Vector2(-1.4f, 8.2f), new Vector2(7.4f, 8.2f),
                new Vector2(-1.4f, 15.2f), new Vector2(7.4f, 15.2f), new Vector2(7.4f, 20.0f),
                new Vector2(14.2f, 13.8f), new Vector2(14.2f, 18.6f),
                new Vector2(-14.5f, 11.8f), new Vector2(-24.5f, 8.2f), new Vector2(-36.0f, 8.2f),
                new Vector2(33.5f, 8.2f), new Vector2(39.6f, 8.2f),
                new Vector2(39.6f, 14.5f), new Vector2(44.8f, 13.8f),
                new Vector2(5.2f, -15.8f), new Vector2(14.8f, -16.2f)
            })
                Tree("Cay than cao", "cay-than-cao-v1", p, 4.6f, 0.25f);

            BuildBoundary();
        }

        static void PlaceHorizontalBlock(string name, Vector2 position, Color tint)
        {
            var obj = Place(name, "khoi-giang-duong-v1", position, 8.4f, false);
            var sr = obj.GetComponentInChildren<SpriteRenderer>();
            if (sr != null) sr.color = tint;
            Box(obj, new Vector2(8.0f, 2.0f), new Vector2(0, 1.0f));
            Shadow(new Vector2(position.x, position.y + 1.1f), new Vector2(8.2f, 2.1f));
        }

        static void PlaceConnectingBridge(string name, Vector2 position)
        {
            var obj = Place(name, "cau-noi-toa-nha-v1", position, 3.5f, false);
            // Side support column colliders only so player can walk cleanly through the center ground passage
            var c1 = obj.AddComponent<BoxCollider2D>(); c1.size = new Vector2(0.45f, 1.0f); c1.offset = new Vector2(-1.45f, 0.5f);
            var c2 = obj.AddComponent<BoxCollider2D>(); c2.size = new Vector2(0.45f, 1.0f); c2.offset = new Vector2(1.45f, 0.5f);
        }

        static void ParkingFence(string name, Vector2 center, Vector2 size)
        {
            Rect(name + "_Base", center, size, "64748B", -8992);
            Rect(name + "_Top", center + new Vector2(0, 0.08f), size, "475569", -8991);
            var obj = new GameObject(name);
            obj.transform.SetParent(scenery, false);
            obj.transform.position = center;
            Box(obj, size, Vector2.zero);
        }

        static void PlaceParkingGate(string name, string file, Vector2 position, float size, bool sizeIsHeight, Vector2 boothColSize, Vector2 boothColOffset)
        {
            var obj = Place(name, file, position, size, sizeIsHeight);
            Box(obj, boothColSize, boothColOffset);
        }

        static void Shadow(Vector2 center, Vector2 size) => Rect("Bong toa nha", center, size, "18241C", -8995, 0.24f);

        static void StudyTable(string name, Vector2 center)
        {
            Rect(name + "_Vien", center, new Vector2(1.45f, 0.72f), "A5A39B", -8994);
            Rect(name, center, new Vector2(1.32f, 0.60f), "D6D4CC", -8993);
            var obj = new GameObject(name + "_Col");
            obj.transform.SetParent(scenery, false);
            obj.transform.position = center;
            Box(obj, new Vector2(1.35f, 0.62f), Vector2.zero);
        }

        static void BrickWalkway(string name, Vector2 center, float length, bool horizontal = true)
        {
            Vector2 size = horizontal ? new Vector2(length, 2.08f) : new Vector2(2.08f, length);
            TiledRect(name, center, size, "tile-gach-32bit", "FAF2E2", -8997);
        }

        static void BuildPlayer()
        {
            var avatar = Place("Sinh vien", "Student/student-down-0", new Vector2(10.6f, -15.5f), 1.50f, true);
            player = avatar.AddComponent<CampusPlayer>();
            player.spawn = new Vector2(10.6f, -15.5f);
            player.visual = avatar.transform.Find("Sprite");
            player.characterRenderer = player.visual.GetComponent<SpriteRenderer>();
            player.downFrames = LoadFrames("Student/student-down-", 4);
            player.upFrames = LoadFrames("Student/student-up-", 4);
            player.sideFrames = LoadFrames("Student/student-side-", 4);

            // Pixel contact shadow anchored at character feet
            PlaceShadow(avatar.transform, new Vector2(0f, 0.02f), 0.92f, -8990);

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

        static Sprite[] LoadFrames(string prefix, int count)
        {
            var frames = new Sprite[count];
            for (int i = 0; i < count; i++)
            {
                string path = $"{Root}/Art/{prefix}{i}.png";
                frames[i] = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            }
            return frames;
        }

        static void Bench(string name, Vector2 position)
        {
            var obj = Place(name, "ghe-da-v1", position, 1.8f, false);
            Box(obj, new Vector2(1.55f, 0.44f), new Vector2(0, 0.22f));
        }

        static void Tree(string name, string sprite, Vector2 position, float height, float radius)
        {
            var obj = Place(name, sprite, position, height, true);
            obj.transform.SetParent(plants, true);
            var trunk = obj.AddComponent<CircleCollider2D>();
            trunk.radius = radius; trunk.offset = new Vector2(0, radius);
            PlaceShadow(obj.transform, new Vector2(0f, 0.04f), Mathf.Max(1.05f, radius * 5.2f), -8992);
            var fade = obj.AddComponent<CanopyFade>();
            fade.image = obj.GetComponentInChildren<SpriteRenderer>(); fade.player = activePlayerTransform;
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

        static void StoneWall(Vector2 position, float width)
        {
            var obj = Place("Tuong da day leo", "tuong-da-day-leo-v1", position, width, false);
            obj.transform.SetParent(plants, true);
            Box(obj, new Vector2(width * 0.95f, 0.55f), new Vector2(0, 0.28f));
        }

        static GameObject Place(string name, string file, Vector2 position, float size, bool sizeIsHeight, int? fixedOrder = null, bool flatOnGround = false)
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
            Vector3 rawOffset = new Vector3(-(rect.center.x - sprite.pivot.x) / sprite.pixelsPerUnit * scale, -(rect.yMin - sprite.pivot.y) / sprite.pixelsPerUnit * scale, 0f);
            if (fixedOrder.HasValue || flatOnGround || DioramaTilt == 0f)
            {
                visual.transform.localRotation = Quaternion.identity;
                visual.transform.localPosition = rawOffset;
                if (fixedOrder.HasValue) image.sortingOrder = fixedOrder.Value;
                else
                {
                    var depth = root.AddComponent<FootDepth>(); depth.image = image;
                    image.sortingOrder = Mathf.RoundToInt(-position.y * 100);
                }
            }
            else
            {
                Quaternion tilt = Quaternion.Euler(-DioramaTilt, 0f, 0f);
                visual.transform.localRotation = tilt;
                visual.transform.localPosition = tilt * rawOffset;
                var depth = root.AddComponent<FootDepth>(); depth.image = image;
                image.sortingOrder = Mathf.RoundToInt(-position.y * 100);
            }
            return root;
        }

        const string GroundArt = "Assets/Game/Art/Ground/";
        static void VuonDieuCourtyard()
        {
            var min = new Vector2(13.5f, -2.3f);
            var max = new Vector2(20.1f, 5.9f);
            TiledRect("San vuon dieu", (min + max) * 0.5f, max - min, GroundArt + "brick-red", "FFFFFF", -8997);

            var random = new System.Random(2026);
            for (int i = 0; i < 16; i++)
            {
                var p = new Vector2(min.x + 0.4f + (float)random.NextDouble() * (max.x - min.x - 0.8f),
                    min.y + 0.4f + (float)random.NextDouble() * (max.y - min.y - 0.8f));
                GroundSprite("dryleaf" + random.Next(3), p, -8991).flipX = random.Next(2) == 0;
            }
        }

        // ---- Hoàn thiện mặt nền: bó vỉa và chi tiết cỏ tính trên toàn bộ mặt lát ----

        struct Surface { public Rect area; public int order; public bool paved; }

        const float CurbHalf = 7f / 48f;      // nửa bề dày bó vỉa
        const float CornerSize = 29f / 48f;   // cạnh ảnh góc

        /// <summary>
        /// Dựng lại bó vỉa và chi tiết rải trên cỏ từ các mảng nền đang có. Gọi lại được sau khi
        /// một builder khác thêm hoặc nới mặt lát. Bó vỉa chỉ nằm ở ranh giữa mặt lát và cỏ.
        /// </summary>
        public static void FinishGround(Transform groundRoot)
        {
            ground = groundRoot;
            for (int i = ground.childCount - 1; i >= 0; i--)
            {
                string child = ground.GetChild(i).name;
                if (child.StartsWith("Nen_") && !child.StartsWith("Nen_dryleaf"))
                    UnityEngine.Object.DestroyImmediate(ground.GetChild(i).gameObject);
            }

            var surfaces = new List<Surface>();
            Bounds pond = default;
            foreach (var renderer in ground.GetComponentsInChildren<MeshRenderer>())
            {
                var material = renderer.sharedMaterial;
                if (material == null || material.mainTexture == null) continue;
                string art = material.mainTexture.name;
                bool grass = art == "grass";
                if (!grass && art != "asphalt" && art != "brick-red" && art != "tile-gach-32bit") continue;

                // Ảnh lát theo toạ độ thế giới để các mảng chồng nhau không lệch hoa văn.
                material.SetFloat("_WorldTile", art == "tile-gach-32bit" ? 1f : 4f);
                bool keepTint = renderer.name == "Duong vien ngoai" || renderer.name == "Tham co We Love HCMUS";
                if (!keepTint)
                    material.color = art == "tile-gach-32bit" ? Hex("FAF2E2") : art == "asphalt" ? Hex("EFECE6") : Color.white;
                EditorUtility.SetDirty(material);

                if (renderer.name == "Loi dao quanh ho") { pond = renderer.bounds; continue; }
                if (renderer.sortingOrder <= -10000) continue; // lớp lót dưới thảm cỏ
                var bounds = renderer.bounds;
                surfaces.Add(new Surface
                {
                    area = UnityEngine.Rect.MinMaxRect(Snap(bounds.min.x), Snap(bounds.min.y), Snap(bounds.max.x), Snap(bounds.max.y)),
                    order = renderer.sortingOrder,
                    paved = !grass
                });
            }
            surfaces.Sort((a, b) => a.order.CompareTo(b.order));

            BuildCurbs(surfaces, pond);
            ScatterGrassDecals(surfaces, pond);
            AssetDatabase.SaveAssets();
        }

        static float Snap(float value) => Mathf.Round(value * 100f) / 100f;

        static void BuildCurbs(List<Surface> surfaces, Bounds pond)
        {
            var xs = new SortedSet<float>();
            var ys = new SortedSet<float>();
            foreach (var s in surfaces) { xs.Add(s.area.xMin); xs.Add(s.area.xMax); ys.Add(s.area.yMin); ys.Add(s.area.yMax); }
            var x = new List<float>(xs);
            var y = new List<float>(ys);
            // Bỏ các mốc gần trùng do sai số toạ độ, tránh sinh mẩu bó vỉa thừa.
            for (int i = x.Count - 1; i > 0; i--) if (x[i] - x[i - 1] < 0.05f) x.RemoveAt(i);
            for (int i = y.Count - 1; i > 0; i--) if (y[i] - y[i - 1] < 0.05f) y.RemoveAt(i);
            int nx = x.Count - 1, ny = y.Count - 1;

            var cells = new bool[nx, ny];
            for (int i = 0; i < nx; i++)
                for (int j = 0; j < ny; j++)
                {
                    var p = new Vector2((x[i] + x[i + 1]) * 0.5f, (y[j] + y[j + 1]) * 0.5f);
                    foreach (var s in surfaces)
                        if (s.area.Contains(p)) cells[i, j] = s.paved;
                }
            bool Paved(int i, int j) => i >= 0 && j >= 0 && i < nx && j < ny && cells[i, j];

            // Các cạnh ranh giới, gộp những đoạn thẳng hàng liền nhau (chỉ số đỉnh đầu và đỉnh cuối).
            var horizontal = new List<Vector3Int>(); // (từ i, đến i, j)
            var vertical = new List<Vector3Int>();   // (từ j, đến j, i)
            void Collect(List<Vector3Int> into, int lines, int steps, Func<int, int, int> side)
            {
                for (int line = 0; line <= lines; line++)
                {
                    int start = 0, current = 0;
                    for (int k = 0; k <= steps; k++)
                    {
                        int value = k < steps ? side(k, line) : 0;
                        if (value == current) continue;
                        if (current != 0) into.Add(new Vector3Int(start, k, line));
                        start = k;
                        current = value;
                    }
                }
            }
            Collect(horizontal, ny, nx, (i, j) => Paved(i, j) == Paved(i, j - 1) ? 0 : Paved(i, j) ? 1 : -1);
            Collect(vertical, nx, ny, (j, i) => Paved(i, j) == Paved(i - 1, j) ? 0 : Paved(i, j) ? 1 : -1);

            // Đỉnh góc lồi (một ô lát) đủ rộng hai phía thì đặt ảnh góc bo.
            var reach = new Dictionary<Vector2Int, float>();
            foreach (var h in horizontal)
                foreach (var v in new[] { new Vector2Int(h.x, h.z), new Vector2Int(h.y, h.z) })
                    reach[v] = x[h.y] - x[h.x];
            var rounded = new HashSet<Vector2Int>();
            foreach (var e in vertical)
                foreach (var v in new[] { new Vector2Int(e.z, e.x), new Vector2Int(e.z, e.y) })
                {
                    if (!reach.TryGetValue(v, out float width) || width < 0.9f || y[e.y] - y[e.x] < 0.9f) continue;
                    int count = 0, sx = 0, sy = 0;
                    for (int dx = 0; dx < 2; dx++)
                        for (int dy = 0; dy < 2; dy++)
                            if (Paved(v.x - 1 + dx, v.y - 1 + dy)) { count++; sx = dx == 1 ? 1 : -1; sy = dy == 1 ? 1 : -1; }
                    var at = new Vector2(x[v.x], y[v.y]);
                    if (count != 1 || InPond(pond, at)) continue;
                    rounded.Add(v);
                    float inset = CornerSize * 0.5f - CurbHalf;
                    var corner = GroundSprite("curb-corner", at + new Vector2(sx * inset, sy * inset), -8994);
                    corner.flipX = sx < 0; // ảnh gốc: mặt lát nằm phía dưới bên phải
                    corner.flipY = sy > 0;
                }

            float cut = CornerSize - CurbHalf;
            foreach (var h in horizontal)
            {
                float from = x[h.x] + (rounded.Contains(new Vector2Int(h.x, h.z)) ? cut : -CurbHalf);
                float to = x[h.y] - (rounded.Contains(new Vector2Int(h.y, h.z)) ? cut : -CurbHalf);
                foreach (var part in OutsidePond(pond, from, to, y[h.z], true))
                    CurbEdge("curb-h", new Vector2((part.x + part.y) * 0.5f, y[h.z]), part.y - part.x);
            }
            foreach (var e in vertical)
            {
                float from = y[e.x] + (rounded.Contains(new Vector2Int(e.z, e.x)) ? cut : CurbHalf);
                float to = y[e.y] - (rounded.Contains(new Vector2Int(e.z, e.y)) ? cut : CurbHalf);
                foreach (var part in OutsidePond(pond, from, to, x[e.z], false))
                    CurbEdge("curb-v", new Vector2(x[e.z], (part.x + part.y) * 0.5f), part.y - part.x);
            }
        }

        static bool InPond(Bounds pond, Vector2 p)
        {
            if (pond.size.x <= 0f) return false;
            float dx = (p.x - pond.center.x) / pond.extents.x, dy = (p.y - pond.center.y) / pond.extents.y;
            return dx * dx + dy * dy < 1f;
        }

        // Cắt bỏ phần đoạn thẳng nằm trong vành hồ.
        static IEnumerable<Vector2> OutsidePond(Bounds pond, float from, float to, float fixedAt, bool horizontal)
        {
            if (to - from <= 0.05f) yield break;
            if (pond.size.x > 0f)
            {
                float across = horizontal ? (fixedAt - pond.center.y) / pond.extents.y : (fixedAt - pond.center.x) / pond.extents.x;
                if (Mathf.Abs(across) < 1f)
                {
                    float mid = horizontal ? pond.center.x : pond.center.y;
                    float half = (horizontal ? pond.extents.x : pond.extents.y) * Mathf.Sqrt(1f - across * across);
                    if (from < mid + half && to > mid - half)
                    {
                        if (mid - half - from > 0.05f) yield return new Vector2(from, mid - half);
                        if (to - mid - half > 0.05f) yield return new Vector2(mid + half, to);
                        yield break;
                    }
                }
            }
            yield return new Vector2(from, to);
        }

        static void CurbEdge(string art, Vector2 center, float length)
        {
            var renderer = GroundSprite(art, center, -8995);
            bool horizontal = art == "curb-h";
            var piece = renderer.sprite.bounds.size;
            float unit = horizontal ? piece.x : piece.y;
            // Lặp nguyên số viên đá rồi co giãn nhẹ cho khớp chiều dài.
            int count = Mathf.Max(1, Mathf.RoundToInt(length / unit));
            float stretch = length / (count * unit);
            renderer.drawMode = SpriteDrawMode.Tiled;
            renderer.size = horizontal ? new Vector2(count * unit, piece.y) : new Vector2(piece.x, count * unit);
            renderer.transform.localScale = horizontal ? new Vector3(stretch, 1f, 1f) : new Vector3(1f, stretch, 1f);
        }

        // Bụi cỏ, cỏ ba lá, hoa và sỏi rải đều trên thảm cỏ toàn khuôn viên.
        static void ScatterGrassDecals(List<Surface> surfaces, Bounds pond)
        {
            var random = new System.Random(2026);
            string[] art = { "tuft0", "tuft1", "tuft2", "tuft0", "tuft1", "clover0", "clover1", "flower0", "flower1", "pebble0", "pebble1", "pebble2" };
            const float cell = 1.6f;
            for (float x = -47.5f; x < 49.5f; x += cell)
                for (float y = -21.5f; y < 27.5f; y += cell)
                {
                    var p = new Vector2(x + (float)random.NextDouble() * cell, y + (float)random.NextDouble() * cell);
                    string name = art[random.Next(art.Length)];
                    bool flip = random.Next(2) == 0;
                    if (random.NextDouble() > 0.85) continue;
                    var reach = new Rect(p - new Vector2(0.45f, 0.45f), new Vector2(0.9f, 0.9f));
                    if (surfaces.Exists(s => s.paved && s.area.Overlaps(reach)) ||
                        pond.Contains(new Vector3(p.x, p.y, pond.center.z))) continue;
                    GroundSprite(name, p, -9996).flipX = flip;
                }
        }

        static SpriteRenderer GroundSprite(string art, Vector2 position, int order)
        {
            var obj = new GameObject("Nen_" + art); obj.transform.SetParent(ground, false); obj.transform.position = position;
            var renderer = obj.AddComponent<SpriteRenderer>();
            renderer.sprite = ImportGroundArt(art, false);
            renderer.sortingOrder = order;
            return renderer;
        }

        static Sprite ImportGroundArt(string art, bool repeat)
        {
            string path = GroundArt + art + ".png";
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer == null) throw new InvalidOperationException("Missing ground art: " + path);
            var wrap = repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            if (importer.textureType != TextureImporterType.Sprite || importer.spritePixelsPerUnit != 48 || importer.wrapMode != wrap ||
                importer.filterMode != FilterMode.Point || importer.textureCompression != TextureImporterCompression.Uncompressed)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 48;
                importer.wrapMode = wrap;
                importer.filterMode = FilterMode.Point;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                settings.spriteMeshType = SpriteMeshType.FullRect; // cần cho chế độ lặp của bó vỉa
                importer.SetTextureSettings(settings);
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        static void BuildGround()
        {
            // Seamless 48x48 32-bit Hi-Bit ground textures + curb trims & warm sunlight tinting
            TiledRect("Duong vien ngoai", new Vector2(1, 3.0f), new Vector2(102, 54), "tile-co-32bit", "A5BE94", -10010);
            TiledRect("Loi dao ngoai", new Vector2(1, 3.0f), new Vector2(100, 52), "tile-gach-32bit", "EDE7D8", -10005);
            TiledRect("Tham co", new Vector2(1, 3.0f), new Vector2(98, 50), "tile-co-32bit", "FFFFFF", -10000);
            TiledRect("Co tay", new Vector2(-24, 3.0f), new Vector2(44, 28), "tile-co-32bit", "F3FAED", -9999);
            TiledRect("Co dong", new Vector2(28, 3.0f), new Vector2(42, 28), "tile-co-32bit", "FFFDF5", -9999);

            // Walkways & continuous road: Cổng chính -> cuối B4.2 -> rẽ phải vào Bãi giữ xe 2
            TiledRect("Hien toa giang duong", new Vector2(2.0f, -1.0f), new Vector2(90, 3.2f), "tile-gach-32bit", "FAF2E2", -9000);
            TiledRect("Tham co We Love HCMUS", new Vector2(-30.5f, -2.5f), new Vector2(8.8f, 4.2f), "tile-co-32bit", "DDF2B8", -8997);
            TiledRect("Duong nhua cong - cuoi B4.2", new Vector2(10.6f, 2.05f), new Vector2(3.6f, 45.1f), "tile-betong-32bit", "EFECE6", -8999);
            TiledRect("Duong nhua re phai bai xe 2", new Vector2(14.15f, 22.8f), new Vector2(10.7f, 3.6f), "tile-betong-32bit", "EFECE6", -8998);

            // Corridor E - B4.2, Căn-tin patio & Gym paths (tiled brick pavers + stone curb trims)
            TiledRect("Hanh lang E - B4.2", new Vector2(4.0f, 8.2f), new Vector2(3.6f, 12.0f), "tile-gach-32bit", "FAF2E2", -9000);
            TiledRect("San can tin", new Vector2(-7.5f, 10.6f), new Vector2(8.0f, 3.2f), "tile-gach-32bit", "EFEBE2", -9000);
            TiledRect("Loi can tin", new Vector2(-7.5f, 7.0f), new Vector2(2.6f, 10.0f), "tile-gach-32bit", "FAF2E2", -9000);
            TiledRect("Loi noi can tin - B4.2", new Vector2(-1.8f, 10.9f), new Vector2(9.0f, 2.6f), "tile-gach-32bit", "FAF2E2", -9000);
            TiledRect("Loi nha the duc", new Vector2(24.8f, 7.6f), new Vector2(3.2f, 14.0f), "tile-gach-32bit", "FAF2E2", -9000);
            TiledRect("San nha the duc", new Vector2(24.8f, 11.4f), new Vector2(12.5f, 2.6f), "tile-gach-32bit", "FAF2E2", -9000);
            TiledRect("Loi nha dieu hanh", new Vector2(28.5f, -14.5f), new Vector2(4.4f, 14.0f), "tile-gach-32bit", "FAF2E2", -9000);

            // Vườn Điều brick study courtyard (LEFT of Central Pond, between main road & Pond)
            VuonDieuCourtyard();

            // Central Pond walkway ring (seamless paver texture)
            Ring("Loi dao quanh ho", new Vector2(24.8f, 1.7f), new Vector2(4.2f, 3.9f), new Vector2(3.5f, 3.0f), "FAF2E2", -8998);

            // 3-band Patterned Brick Walkways underneath all Mái vòm
            BrickWalkway("Gach mai vom Tay", new Vector2(-12.8f, -6.5f), 13.4f);
            BrickWalkway("Gach mai vom Dong", new Vector2(27.8f, -6.5f), 26.8f);
            BrickWalkway("Gach mai vom B4.2", new Vector2(4.0f, 9.2f), 6.2f);

            // Divided boulevard Tòa E -> Bãi giữ xe 1 with central median planters
            TiledRect("Duong noi E - Bai xe", new Vector2(-16.0f, -10.8f), new Vector2(48.0f, 4.4f), "tile-betong-32bit", "EFECE6", -8999);
            foreach (float mx in new[] { -33.5f, -24.5f, -15.5f, -6.5f })
            {
                TiledRect("Bon co giua duong", new Vector2(mx, -10.8f), new Vector2(6.0f, 0.92f), "tile-co-32bit", "FFFFFF", -8996);
            }

            // Bai giu xe 1 (SW lot with ONLY 1 South entrance at x=-16)
            TiledRect("Bai giu xe 1", new Vector2(-22.0f, -15.7f), new Vector2(32.0f, 3.8f), "tile-betong-32bit", "E5E3DD", -8999);
            TiledRect("Loi bai xe 1", new Vector2(-16.0f, -18.5f), new Vector2(3.6f, 5.0f), "tile-betong-32bit", "EFECE6", -8998);
            for (int sx = -36; sx <= -8; sx += 3)
                Rect("Vach xe 1", new Vector2(sx, -16.6f), new Vector2(0.08f, 1.5f), "D8DCD6", -8997);

            // Bai giu xe 2 (North behind Gym, with ONLY 1 West entrance from Cổng -> B4.2 road)
            TiledRect("Bai giu xe 2", new Vector2(27.5f, 22.7f), new Vector2(18.0f, 6.0f), "tile-betong-32bit", "E5E3DD", -8999);
            for (int sx = 20; sx <= 35; sx += 2)
            {
                Rect("Vach xe 2B", new Vector2(sx, 24.4f), new Vector2(0.08f, 1.6f), "D8DCD6", -8997);
                Rect("Vach xe 2N", new Vector2(sx, 21.1f), new Vector2(0.08f, 1.6f), "D8DCD6", -8997);
            }

            // South Entrance Public Road
            TiledRect("Duong cong", new Vector2(1, -21.0f), new Vector2(96, 2.4f), "tile-betong-32bit", "E5E3DD", -8999);
            FinishGround(ground);
        }

        static void BuildBoundary()
        {
            var parent = Group("05 - Ranh gioi");
            foreach (var item in new[] { new Vector4(-49.5f, 3, 1, 54), new Vector4(51.5f, 3, 1, 54), new Vector4(1, -23.5f, 102, 1), new Vector4(1, 29.5f, 102, 1) })
            {
                var wall = new GameObject("Boundary"); wall.transform.SetParent(parent, false);
                wall.transform.position = new Vector2(item.x, item.y);
                Box(wall, new Vector2(item.z, item.w), Vector2.zero);
            }
        }

        static Transform Group(string name) => new GameObject(name).transform;
        static void Box(GameObject obj, Vector2 size, Vector2 offset) { var c = obj.AddComponent<BoxCollider2D>(); c.size = size; c.offset = offset; }

        static void PlaceShadow(Transform parent, Vector2 localPos, float worldWidth, int sortingOrder)
        {
            var sp = AssetDatabase.LoadAssetAtPath<Sprite>(Root + "/Art/Tiles/shadow-oval-32bit.png");
            if (sp == null) return;
            var sh = new GameObject("ContactShadow");
            sh.transform.SetParent(parent, false);
            sh.transform.localPosition = new Vector3(localPos.x, localPos.y, 0f);
            float scale = worldWidth * sp.pixelsPerUnit / sp.rect.width;
            sh.transform.localScale = new Vector3(scale, scale, 1f);
            var sr = sh.AddComponent<SpriteRenderer>();
            sr.sprite = sp;
            sr.sortingOrder = sortingOrder;
        }

        static void Rect(string name, Vector2 center, Vector2 size, string color, int order, float alpha = 1f)
        {
            var obj = new GameObject(name); obj.transform.SetParent(ground, false); obj.transform.position = center;
            obj.transform.localScale = new Vector3(size.x, size.y, 1);
            obj.AddComponent<MeshFilter>().sharedMesh = quad;
            var renderer = obj.AddComponent<MeshRenderer>(); renderer.sharedMaterial = Material(color, alpha); renderer.sortingOrder = order;
        }

        static void TiledRect(string name, Vector2 center, Vector2 size, string tileFile, string tintHex, int order)
        {
            if (tileFile == "tile-co-32bit") tileFile = GroundArt + "grass";
            else if (tileFile == "tile-betong-32bit") tileFile = GroundArt + "asphalt";
            // Ảnh mặt nền mới rộng 192 điểm ảnh, phủ 4 x 4 đơn vị; ảnh cũ phủ 1 x 1.
            float tileUnits = 1f;
            if (tileFile.StartsWith(GroundArt)) { ImportGroundArt(tileFile.Substring(GroundArt.Length), true); tileUnits = 4f; }
            var obj = new GameObject(name); obj.transform.SetParent(ground, false); obj.transform.position = center;
            obj.transform.localScale = new Vector3(size.x, size.y, 1);
            obj.AddComponent<MeshFilter>().sharedMesh = quad;
            var renderer = obj.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = TiledMaterial(tileFile, tintHex, size.x / tileUnits, size.y / tileUnits);
            renderer.sortingOrder = order;
        }

        static void Ring(string name, Vector2 center, Vector2 outer, Vector2 inner, string color, int order)
        {
            const int count = 96;
            var vertices = new Vector3[(count + 1) * 2]; var uv = new Vector2[(count + 1) * 2]; var triangles = new int[count * 6];
            for (int i = 0; i <= count; i++)
            {
                float a = i * Mathf.PI * 2 / count;
                vertices[i * 2] = new Vector3(Mathf.Cos(a) * outer.x, Mathf.Sin(a) * outer.y);
                vertices[i * 2 + 1] = new Vector3(Mathf.Cos(a) * inner.x, Mathf.Sin(a) * inner.y);
                uv[i * 2] = new Vector2(vertices[i * 2].x, vertices[i * 2].y);
                uv[i * 2 + 1] = new Vector2(vertices[i * 2 + 1].x, vertices[i * 2 + 1].y);
                if (i == count) continue;
                int t = i * 6, v = i * 2;
                triangles[t] = v; triangles[t + 1] = v + 1; triangles[t + 2] = v + 2;
                triangles[t + 3] = v + 2; triangles[t + 4] = v + 1; triangles[t + 5] = v + 3;
            }
            var mesh = new Mesh { name = name, vertices = vertices, uv = uv, triangles = triangles };
            mesh.RecalculateBounds();
            mesh = SaveAsset(mesh, Root + "/Generated/PondWalkway.asset");
            var obj = new GameObject(name); obj.transform.SetParent(ground, false); obj.transform.position = center;
            obj.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = obj.AddComponent<MeshRenderer>(); renderer.sharedMaterial = TiledMaterial("tile-gach-32bit", color, 1f, 1f); renderer.sortingOrder = order;
        }

        static Mesh UnitQuad()
        {
            return new Mesh { name = "UnitQuad", vertices = new[] { new Vector3(-0.5f, -0.5f), new Vector3(0.5f, -0.5f), new Vector3(0.5f, 0.5f), new Vector3(-0.5f, 0.5f) }, uv = new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up }, triangles = new[] { 0, 2, 1, 0, 3, 2 } };
        }

        static Material Material(string hex, float alpha = 1f)
        {
            string key = alpha < 0.999f ? $"{hex}_{Mathf.RoundToInt(alpha * 100)}" : hex;
            if (Materials.TryGetValue(key, out var result)) return result;
            var c = Hex(hex); c.a = alpha;
            result = new Material(Shader.Find("Sprites/Default")) { name = "Ground_" + key, color = c };
            result = SaveAsset(result, Root + "/Generated/Ground_" + key + ".mat");
            Materials[key] = result; return result;
        }

        static Material TiledMaterial(string tileFile, string tintHex, float repeatX, float repeatY)
        {
            string safeKey = $"{System.IO.Path.GetFileName(tileFile)}_{tintHex}_{repeatX:0.#}x{repeatY:0.#}".Replace('.', '_');
            if (Materials.TryGetValue(safeKey, out var result)) return result;
            if (!TileTextures.TryGetValue(tileFile, out var tex))
            {
                string path = tileFile.StartsWith("Assets/") ? tileFile + ".png" : $"{Root}/Art/Tiles/{tileFile}.png";
                tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                if (tex == null) throw new InvalidOperationException("Missing tile texture: " + path);
                TileTextures[tileFile] = tex;
            }
            var shader = AssetDatabase.LoadAssetAtPath<Shader>(Root + "/Runtime/CampusTiledGround.shader")
                ?? Shader.Find("Hidden/HocKyDauTien/CampusTiledGround");
            result = new Material(shader)
            {
                name = "Tile_" + safeKey,
                mainTexture = tex,
                mainTextureScale = new Vector2(repeatX, repeatY),
                color = Hex(tintHex)
            };
            result = SaveAsset(result, Root + "/Generated/Tile_" + safeKey + ".mat");
            Materials[safeKey] = result;
            return result;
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
