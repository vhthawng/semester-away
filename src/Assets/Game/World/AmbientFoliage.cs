using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HocKyDauTien.Game.World
{
    /// <summary>
    /// Làm cây và bụi cây ngoài trời lay động bằng animation sprite frame-by-frame (4 frame)
    /// và thả lá hoặc cánh hoa phượng rơi xuống đất.
    /// </summary>
    public sealed class AmbientFoliage : MonoBehaviour
    {
        const string PhoenixPrefix = "cay-hoa-do";
        static readonly string[] TreePrefixes = { PhoenixPrefix, "cay-tan-rong", "cay-than-cao", "cay-cau-canh", "bui-cay-tron" };
        static readonly string[] FoliageDropPrefixes = { PhoenixPrefix, "cay-tan-rong", "cay-than-cao" };
        const float FallSeconds = 2.8f, RestSeconds = 2.2f, FadeSeconds = 0.8f;
        const float FrameIntervalMin = 0.50f, FrameIntervalMax = 0.64f;
        const int FrameCount = 4;
        const int MaxPieces = 60;

        sealed class Tree
        {
            public SpriteRenderer renderer;
            public Sprite[] frames;
            public int frameIndex;
            public float frameTimer;
            public float frameInterval;
            public bool phoenix;
            public bool dropsPieces;
            public float next;
        }
        sealed class Piece { public SpriteRenderer renderer; public Vector3 from; public float drop, phase, age; }

        readonly List<Tree> trees = new List<Tree>();
        readonly List<Piece> pieces = new List<Piece>();
        readonly Dictionary<string, Sprite[]> animSets = new Dictionary<string, Sprite[]>();
        Sprite leaf, petal;

        /// <summary>Trees found in the loaded scene, for verifiers.</summary>
        public int TreeCount => trees.Count;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Hook()
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            SceneManager.sceneLoaded += HandleSceneLoaded;
        }

        static void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
            => new GameObject("AmbientFoliage").AddComponent<AmbientFoliage>();

        void Start()
        {
            leaf = Resources.Load<Sprite>("Foliage/leaf");
            petal = Resources.Load<Sprite>("Foliage/petal");
            animSets.Clear();
            foreach (var prefix in TreePrefixes)
            {
                var frames = new Sprite[FrameCount];
                bool valid = true;
                for (int i = 0; i < FrameCount; i++)
                {
                    frames[i] = Resources.Load<Sprite>($"Foliage/Trees/{prefix}-{i}");
                    if (frames[i] == null) { valid = false; break; }
                }
                if (valid) animSets[prefix] = frames;
            }

            foreach (var renderer in FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None))
            {
                if (renderer.sprite == null) continue;
                foreach (var prefix in TreePrefixes)
                {
                    if (!renderer.sprite.name.StartsWith(prefix)) continue;
                    bool drops = System.Array.IndexOf(FoliageDropPrefixes, prefix) >= 0;
                    animSets.TryGetValue(prefix, out var frames);
                    int startFrame = frames != null ? Random.Range(0, frames.Length) : 0;
                    if (frames != null)
                    {
                        var oldSp = renderer.sprite;
                        var newSp = frames[startFrame];
                        if (oldSp != null && newSp != null)
                        {
                            // Preserve exact ground anchor if original sprite and animated frame ever differ in pivot/PPU
                            Vector2 oldPivotUnits = oldSp.pivot / Mathf.Max(1f, oldSp.pixelsPerUnit);
                            Vector2 newPivotUnits = newSp.pivot / Mathf.Max(1f, newSp.pixelsPerUnit);
                            Vector2 delta = newPivotUnits - oldPivotUnits;
                            if (delta.sqrMagnitude > 0.0001f)
                            {
                                var ls = renderer.transform.localScale;
                                renderer.transform.localPosition += new Vector3(delta.x * ls.x, delta.y * ls.y, 0f);
                            }
                        }
                        renderer.sprite = newSp;
                    }
                    float interval = Random.Range(FrameIntervalMin, FrameIntervalMax);
                    trees.Add(new Tree
                    {
                        renderer = renderer,
                        frames = frames,
                        frameIndex = startFrame,
                        frameTimer = Random.Range(0f, interval),
                        frameInterval = interval,
                        phoenix = prefix == PhoenixPrefix,
                        dropsPieces = drops,
                        next = Random.Range(0f, 3f)
                    });
                    break;
                }
            }
        }

        void Update()
        {
            float dt = Time.deltaTime;
            foreach (var tree in trees)
            {
                if (tree.renderer == null || !tree.renderer.isVisible) continue;
                if (tree.frames != null && tree.frames.Length > 0)
                {
                    tree.frameTimer += dt;
                    if (tree.frameTimer >= tree.frameInterval)
                    {
                        tree.frameTimer -= tree.frameInterval;
                        tree.frameIndex = (tree.frameIndex + 1) % tree.frames.Length;
                        tree.renderer.sprite = tree.frames[tree.frameIndex];
                    }
                }
                if (!tree.dropsPieces) continue;
                tree.next -= dt;
                if (tree.next > 0f) continue;
                tree.next = tree.phoenix ? Random.Range(0.7f, 1.5f) : Random.Range(2.5f, 5f);
                var sprite = tree.phoenix ? petal : leaf;
                if (sprite != null) Drop(tree, sprite);
            }

            foreach (var piece in pieces)
            {
                if (!piece.renderer.enabled) continue;
                piece.age += dt;
                float fall = Mathf.Clamp01(piece.age / FallSeconds);
                float sway = fall < 1f ? Mathf.Sin(piece.age * 3f + piece.phase) * 0.28f : 0f;
                if (fall < 1f)
                {
                    piece.renderer.transform.position = piece.from + new Vector3(sway, -piece.drop * fall, 0f);
                    piece.renderer.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Sin(piece.age * 4f + piece.phase) * 45f);
                }
                float fade = Mathf.Clamp01((piece.age - FallSeconds - RestSeconds) / FadeSeconds);
                piece.renderer.color = new Color(1f, 1f, 1f, 1f - fade);
                if (fade >= 1f) piece.renderer.enabled = false;
            }
        }

        void Drop(Tree tree, Sprite sprite)
        {
            var piece = pieces.Find(p => !p.renderer.enabled);
            if (piece == null)
            {
                if (pieces.Count >= MaxPieces) return;
                var go = new GameObject("FallingPiece");
                go.transform.SetParent(transform, false);
                piece = new Piece { renderer = go.AddComponent<SpriteRenderer>() };
                pieces.Add(piece);
            }

            var bounds = tree.renderer.bounds;
            float height = bounds.size.y;
            piece.from = new Vector3(bounds.center.x + Random.Range(-0.35f, 0.35f) * bounds.size.x,
                bounds.min.y + height * Random.Range(0.55f, 0.8f), 0f);
            piece.drop = piece.from.y - bounds.min.y + Random.Range(-0.3f, 0.3f);
            piece.phase = Random.value * 6.28f;
            piece.age = 0f;
            piece.renderer.sprite = sprite;
            piece.renderer.color = Color.white;
            piece.renderer.sortingLayerID = tree.renderer.sortingLayerID;
            piece.renderer.sortingOrder = tree.renderer.sortingOrder + 1;
            piece.renderer.transform.position = piece.from;
            piece.renderer.enabled = true;
        }
    }
}
