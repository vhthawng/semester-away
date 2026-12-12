using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

namespace HocKyDauTien.Prototype.Editor
{
    public static class CampusSceneBuilder
    {
        public const string ScenePath = "Assets/Scenes/CampusPrototype.unity";
        const string Root = "Assets/CampusPrototype";
        static readonly Dictionary<string, Material> Materials = new Dictionary<string, Material>();
        static readonly Dictionary<string, RectInt> VisibleRects = new Dictionary<string, RectInt>();
        static Mesh quad;
        static Sprite shadowSprite;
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
            EnsureFolder(Root + "/Generated/Tiles");
            EnsureFolder(Root + "/Generated/Animations");
            EnsureFolder("Assets/Scenes");
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            ReimportSeamlessTileCells();
            Materials.Clear(); VisibleRects.Clear();
            shadowSprite = AssetDatabase.LoadAssetAtPath<Sprite>(Root + "/Art/Tiles/shadow-soft-v1.png");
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
            Shadow(classroom, new Vector2(0, 0.25f), new Vector2(20.6f, 2.4f), 0.30f);
            var administration = Place("Nha dieu hanh", "toa-nha-dieu-hanh-v1", new Vector2(16, 7), 12, false);
            Box(administration, new Vector2(10.5f, 2.8f), new Vector2(0, 1.4f));
            Shadow(administration, new Vector2(0, 0.25f), new Vector2(12.6f, 2.2f), 0.30f);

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
            Shadow(gate, new Vector2(0, 0.05f), new Vector2(17.4f, 1.15f), 0.28f);
            var sign = Place("Bang hieu", "bang-hieu-truong-v1", new Vector2(-13.3f, -13.5f), 7.8f, false);
            Box(sign, new Vector2(7.6f, 0.7f), new Vector2(0, 0.35f));
            Shadow(sign, new Vector2(0, 0.05f), new Vector2(8.3f, 1.25f), 0.30f);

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
            {
                var bush = Place("Bui cay", "bui-cay-tron-v1", p, 1.2f, false);
                bush.transform.SetParent(plants, true);
                Shadow(bush, new Vector2(0, 0.05f), new Vector2(1.45f, 0.55f), 0.34f);
            }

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
            var avatar = Place("Sinh vien", "Player/student-down-0", new Vector2(0, -9), 2.25f, true);
            player = avatar.AddComponent<CampusPlayer>();
            player.visual = avatar.transform.Find("Sprite");
            player.characterRenderer = player.visual.GetComponent<SpriteRenderer>();
            var anim = player.visual.gameObject.AddComponent<Animator>();
            anim.runtimeAnimatorController = BuildStudentAnimator();
            player.animator = anim;
            var body = avatar.GetComponent<Rigidbody2D>();
            if (body == null) body = avatar.AddComponent<Rigidbody2D>();
            body.gravityScale = 0;
            body.freezeRotation = true;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            var feet = avatar.AddComponent<CircleCollider2D>();
            feet.radius = 0.30f; feet.offset = new Vector2(0, 0.30f);
            Shadow(avatar, new Vector2(0, 0.05f), new Vector2(1.25f, 0.46f), 0.42f, -8400);
            avatar.transform.SetParent(Group("00 - Nhan vat"), true);
        }

        static AnimatorController BuildStudentAnimator()
        {
            string animDir = Root + "/Generated/Animations";
            Sprite[] LoadDir(string dir)
            {
                var arr = new Sprite[4];
                for (int i = 0; i < 4; i++)
                {
                    string p = $"{Root}/Art/Player/student-{dir}-{i}.png";
                    arr[i] = AssetDatabase.LoadAssetAtPath<Sprite>(p);
                    if (arr[i] == null) throw new InvalidOperationException("Missing player frame: " + p);
                }
                return arr;
            }
            var down = LoadDir("down");
            var up = LoadDir("up");
            var side = LoadDir("side");

            var idleDown = CreateSpriteClip(animDir + "/Student_Idle_Down.anim", new[] { down[0] }, 4f);
            var idleUp = CreateSpriteClip(animDir + "/Student_Idle_Up.anim", new[] { up[0] }, 4f);
            var idleSide = CreateSpriteClip(animDir + "/Student_Idle_Side.anim", new[] { side[0] }, 4f);
            var walkDown = CreateSpriteClip(animDir + "/Student_Walk_Down.anim", new[] { down[1], down[2], down[3], down[0] }, 8f);
            var walkUp = CreateSpriteClip(animDir + "/Student_Walk_Up.anim", new[] { up[1], up[2], up[3], up[0] }, 8f);
            var walkSide = CreateSpriteClip(animDir + "/Student_Walk_Side.anim", new[] { side[1], side[2], side[3], side[0] }, 8f);

            string controllerPath = animDir + "/StudentAnimator.controller";
            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath) != null)
                AssetDatabase.DeleteAsset(controllerPath);
            var controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
            controller.AddParameter("IsMoving", AnimatorControllerParameterType.Bool);
            controller.AddParameter("Facing", AnimatorControllerParameterType.Int);

            var sm = controller.layers[0].stateMachine;
            AnimatorState AddState(string name, AnimationClip clip, bool moving, int facing, bool isDefault = false)
            {
                var st = sm.AddState(name);
                st.motion = clip;
                if (isDefault) sm.defaultState = st;
                var t = sm.AddAnyStateTransition(st);
                t.hasExitTime = false;
                t.duration = 0f;
                t.canTransitionToSelf = false;
                t.AddCondition(moving ? AnimatorConditionMode.If : AnimatorConditionMode.IfNot, 0, "IsMoving");
                t.AddCondition(AnimatorConditionMode.Equals, facing, "Facing");
                return st;
            }

            AddState("Idle_Down", idleDown, false, 0, true);
            AddState("Idle_Up", idleUp, false, 1);
            AddState("Idle_Side", idleSide, false, 2);
            AddState("Walk_Down", walkDown, true, 0);
            AddState("Walk_Up", walkUp, true, 1);
            AddState("Walk_Side", walkSide, true, 2);
            EditorUtility.SetDirty(controller);
            return controller;
        }

        static AnimationClip CreateSpriteClip(string path, Sprite[] frames, float fps)
        {
            var clip = new AnimationClip { frameRate = fps };
            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = true;
            AnimationUtility.SetAnimationClipSettings(clip, settings);

            var binding = new EditorCurveBinding
            {
                type = typeof(SpriteRenderer),
                path = "",
                propertyName = "m_Sprite"
            };
            var keys = new ObjectReferenceKeyframe[frames.Length + 1];
            float step = 1f / fps;
            for (int i = 0; i < frames.Length; i++)
                keys[i] = new ObjectReferenceKeyframe { time = i * step, value = frames[i] };
            // Repeat last key right at end of loop for crisp uniform timing per frame
            keys[frames.Length] = new ObjectReferenceKeyframe { time = frames.Length * step, value = frames[0] };
            AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);
            return SaveAsset(clip, path);
        }

        static void ReimportSeamlessTileCells()
        {
            foreach (var prefix in new[] { "co", "betong" })
                for (int y = 0; y < 2; y++)
                    for (int x = 0; x < 2; x++)
                        AssetDatabase.ImportAsset($"{Root}/Art/Tiles/{prefix}-{x}_{y}.png", ImportAssetOptions.ForceUpdate);
        }

        static void Bench(string name, Vector2 position)
        {
            var obj = Place(name, "ghe-da-v1", position, 2.5f, false);
            Box(obj, new Vector2(2.18f, 0.52f), new Vector2(0, 0.26f));
            Shadow(obj, new Vector2(0, 0.08f), new Vector2(2.7f, 0.78f), 0.36f);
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
            float shadowW = sprite.Contains("cau") ? 2.4f : (sprite.Contains("than-cao") ? height * 0.48f : height * 0.85f);
            float shadowH = sprite.Contains("cau") ? 0.95f : (sprite.Contains("than-cao") ? height * 0.20f : height * 0.32f);
            Shadow(obj, new Vector2(0.18f, 0.12f), new Vector2(shadowW, shadowH), 0.36f);
        }

        static void Hedge(Vector2 position, float width)
        {
            var obj = Place("Hang rao xanh", "hang-rao-xanh-v1", position, width, false);
            obj.transform.SetParent(plants, true);
            Box(obj, new Vector2(width * 0.95f, 0.46f), new Vector2(0, 0.23f));
            Shadow(obj, new Vector2(0, 0.04f), new Vector2(width * 1.05f, 0.95f), 0.34f);
        }

        static void Shadow(GameObject parent, Vector2 offset, Vector2 size, float alpha, int sortingOrder = -8500)
        {
            if (shadowSprite == null) return;
            var obj = new GameObject("Shadow");
            obj.transform.SetParent(parent.transform, false);
            obj.transform.localPosition = new Vector3(offset.x, offset.y, 0);
            obj.transform.localScale = new Vector3(size.x, size.y, 1);
            var sr = obj.AddComponent<SpriteRenderer>();
            sr.sprite = shadowSprite;
            sr.color = new Color(1f, 1f, 1f, alpha);
            sr.sortingOrder = sortingOrder;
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
            // Outer campus border frame
            Rect("Duong vien ngoai", new Vector2(0, 0.5f), new Vector2(51, 36), "657D57", -10010);

            // Unity Grid + Tilemap layers for grass lawn & concrete roads/plaza
            var gridObj = new GameObject("CampusGrid");
            gridObj.transform.SetParent(ground, false);
            var grid = gridObj.AddComponent<Grid>();
            grid.cellSize = new Vector3(1, 1, 0);

            var grassMap = CreateTilemap(gridObj.transform, "Tilemap_CoSan", -10000);
            var roadMap = CreateTilemap(gridObj.transform, "Tilemap_DuongBeTong", -9000);

            var grassTiles = LoadTileSet2x2("co", "Co");
            var concreteTiles = LoadTileSet2x2("betong", "BeTong");
            var paverTiles = LoadTileSet2x2("gach", "GachSan");

            const int minX = -25, maxX = 24, minY = -17, maxY = 17;
            // 1. Paint full campus grass lawn
            PaintRect(grassMap, grassTiles, minX, maxX, minY, maxY);

            // 2. Track paved cells to generate crisp concrete curbs along grass borders
            var paved = new HashSet<Vector2Int>();
            void PaintPaved(CampusTile[,] set, int x0, int x1, int y0, int y1)
            {
                PaintRect(roadMap, set, x0, x1, y0, y1);
                for (int y = y0; y <= y1; y++)
                    for (int x = x0; x <= x1; x++)
                        paved.Add(new Vector2Int(x, y));
            }

            // Perimeter concrete walkway
            PaintPaved(concreteTiles, -24, 23, -16, -16);
            PaintPaved(concreteTiles, -24, 23, 16, 16);
            PaintPaved(concreteTiles, -24, -24, -16, 16);
            PaintPaved(concreteTiles, 23, 23, -16, 16);

            // Main concrete roads (matching KHTN campus photo)
            PaintPaved(concreteTiles, -23, 22, -14, -12); // Duong cong
            PaintPaved(concreteTiles, -13, -11, -11, 8);  // Loi tay
            PaintPaved(concreteTiles, 11, 13, -11, 8);    // Loi dong
            PaintPaved(concreteTiles, -23, 22, -1, 1);    // Duong ngang ho

            // Concrete courtyard pavers (central axis & building forecourt)
            PaintPaved(paverTiles, -2, 1, -11, 7);        // Truc cong
            PaintPaved(paverTiles, -23, 22, 6, 8);        // Hien giang duong & nha dieu hanh

            // 3. Concrete curbs (bo via be tong) along every road-to-grass edge
            var curbGroup = new GameObject("BoViaBeTong").transform;
            curbGroup.SetParent(ground, false);
            var curbMat = Material("CCC6B6");
            var curbShadeMat = Material("8A867A");
            foreach (var cell in paved)
            {
                if (cell.x <= -24 || cell.x >= 23 || cell.y <= -16 || cell.y >= 16) continue;
                float cx = cell.x + 0.5f, cy = cell.y + 0.5f;
                if (!paved.Contains(new Vector2Int(cell.x, cell.y + 1)))
                    CurbStrip(curbGroup, new Vector2(cx, cell.y + 1.04f), new Vector2(1.06f, 0.14f), curbMat, curbShadeMat, true);
                if (!paved.Contains(new Vector2Int(cell.x, cell.y - 1)))
                    CurbStrip(curbGroup, new Vector2(cx, cell.y - 0.04f), new Vector2(1.06f, 0.14f), curbMat, curbShadeMat, true);
                if (!paved.Contains(new Vector2Int(cell.x + 1, cell.y)))
                    CurbStrip(curbGroup, new Vector2(cell.x + 1.04f, cy), new Vector2(0.14f, 1.06f), curbMat, curbShadeMat, false);
                if (!paved.Contains(new Vector2Int(cell.x - 1, cell.y)))
                    CurbStrip(curbGroup, new Vector2(cell.x - 0.04f, cy), new Vector2(0.14f, 1.06f), curbMat, curbShadeMat, false);
            }

            // 4. Circular concrete paver walkway + outer curb ring around central pond (curb below road layer so walkways merge cleanly)
            Ring("Vien bo via quanh ho", new Vector2(0, 0.5f), new Vector2(6.16f, 5.16f), new Vector2(5.96f, 4.96f), Material("C8C2B2"), -9010, "PondCurb");
            var paverTex = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Art/Tiles/tile-gach-san-v1.png");
            Ring("Loi dao quanh ho", new Vector2(0, 0.5f), new Vector2(6.0f, 5.0f), new Vector2(4.25f, 3.70f), TexturedMaterial("Ground_PondPaver", paverTex), -8955, "PondWalkway");
        }

        static Tilemap CreateTilemap(Transform parent, string name, int sortingOrder)
        {
            var obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            var map = obj.AddComponent<Tilemap>();
            var renderer = obj.AddComponent<TilemapRenderer>();
            renderer.sortingOrder = sortingOrder;
            return map;
        }

        static CampusTile[,] LoadTileSet2x2(string filePrefix, string assetPrefix)
        {
            var tiles = new CampusTile[2, 2];
            for (int y = 0; y < 2; y++)
            {
                for (int x = 0; x < 2; x++)
                {
                    string spritePath = $"{Root}/Art/Tiles/{filePrefix}-{x}_{y}.png";
                    var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
                    if (sprite == null) throw new InvalidOperationException("Missing tile sprite: " + spritePath);
                    var tile = ScriptableObject.CreateInstance<CampusTile>();
                    tile.name = $"{assetPrefix}_{x}_{y}";
                    tile.sprite = sprite;
                    tile.color = Color.white;
                    tiles[x, y] = SaveAsset(tile, $"{Root}/Generated/Tiles/{assetPrefix}_{x}_{y}.asset");
                }
            }
            return tiles;
        }

        static void PaintRect(Tilemap map, CampusTile[,] tiles, int x0, int x1, int y0, int y1)
        {
            for (int y = y0; y <= y1; y++)
            {
                int ty = ((1 - (y % 2)) + 2) % 2;
                for (int x = x0; x <= x1; x++)
                {
                    int tx = ((x % 2) + 2) % 2;
                    map.SetTile(new Vector3Int(x, y, 0), tiles[tx, ty]);
                }
            }
        }

        static void CurbStrip(Transform parent, Vector2 center, Vector2 size, Material topMat, Material shadeMat, bool horizontal)
        {
            var shade = new GameObject("CurbShade");
            shade.transform.SetParent(parent, false);
            shade.transform.position = center + new Vector2(0, horizontal ? -0.05f : -0.04f);
            shade.transform.localScale = new Vector3(size.x + 0.04f, size.y + 0.05f, 1);
            shade.AddComponent<MeshFilter>().sharedMesh = quad;
            var sr = shade.AddComponent<MeshRenderer>(); sr.sharedMaterial = shadeMat; sr.sortingOrder = -8980;

            var top = new GameObject("Curb");
            top.transform.SetParent(parent, false);
            top.transform.position = center;
            top.transform.localScale = new Vector3(size.x, size.y, 1);
            top.AddComponent<MeshFilter>().sharedMesh = quad;
            var tr = top.AddComponent<MeshRenderer>(); tr.sharedMaterial = topMat; tr.sortingOrder = -8975;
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

        static void Ring(string name, Vector2 center, Vector2 outer, Vector2 inner, Material mat, int order, string assetName)
        {
            const int count = 96;
            var vertices = new Vector3[(count + 1) * 2];
            var uvs = new Vector2[(count + 1) * 2];
            var triangles = new int[count * 6];
            for (int i = 0; i <= count; i++)
            {
                float a = i * Mathf.PI * 2 / count;
                var vo = new Vector3(Mathf.Cos(a) * outer.x, Mathf.Sin(a) * outer.y);
                var vi = new Vector3(Mathf.Cos(a) * inner.x, Mathf.Sin(a) * inner.y);
                vertices[i * 2] = vo;
                vertices[i * 2 + 1] = vi;
                uvs[i * 2] = new Vector2((center.x + vo.x) * 0.5f, (center.y + vo.y) * 0.5f);
                uvs[i * 2 + 1] = new Vector2((center.x + vi.x) * 0.5f, (center.y + vi.y) * 0.5f);
                if (i == count) continue;
                int t = i * 6, v = i * 2;
                triangles[t] = v; triangles[t + 1] = v + 1; triangles[t + 2] = v + 2;
                triangles[t + 3] = v + 2; triangles[t + 4] = v + 1; triangles[t + 5] = v + 3;
            }
            var mesh = new Mesh { name = name, vertices = vertices, uv = uvs, triangles = triangles };
            mesh.RecalculateBounds();
            mesh = SaveAsset(mesh, Root + "/Generated/" + assetName + ".asset");
            var obj = new GameObject(name); obj.transform.SetParent(ground, false); obj.transform.position = center;
            obj.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = obj.AddComponent<MeshRenderer>(); renderer.sharedMaterial = mat; renderer.sortingOrder = order;
        }

        static Material TexturedMaterial(string assetName, Texture2D tex)
        {
            var result = new Material(Shader.Find("Sprites/Default")) { name = assetName, color = Color.white, mainTexture = tex };
            return SaveAsset(result, Root + "/Generated/" + assetName + ".mat");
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
