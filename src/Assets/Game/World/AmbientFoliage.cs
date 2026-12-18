using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HocKyDauTien.Game.World
{
    /// <summary>
    /// Làm cây ngoài trời lay nhẹ và thả lá, riêng phượng thả cánh đỏ. Chỉ là phần nhìn: không có
    /// va chạm, không lưu vào ô lưu. Ảnh lá và cánh hoa nạp từ Resources/Foliage; thiếu thì không rơi.
    /// </summary>
    public sealed class AmbientFoliage : MonoBehaviour
    {
        const string PhoenixPrefix = "cay-hoa-do";
        static readonly string[] TreePrefixes = { PhoenixPrefix, "cay-tan-rong", "cay-than-cao" };
        const float FallSeconds = 2.8f, RestSeconds = 2.2f, FadeSeconds = 0.8f;
        const int MaxPieces = 60;

        sealed class Tree { public SpriteRenderer renderer; public bool phoenix; public float next; }
        sealed class Piece { public SpriteRenderer renderer; public Vector3 from; public float drop, phase, age; }

        readonly List<Tree> trees = new List<Tree>();
        readonly List<Piece> pieces = new List<Piece>();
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
            var shader = Resources.Load<Shader>("Shaders/TreeSway");
            var material = shader != null ? new Material(shader) : null;

            foreach (var renderer in FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None))
            {
                if (renderer.sprite == null) continue;
                foreach (var prefix in TreePrefixes)
                {
                    if (!renderer.sprite.name.StartsWith(prefix)) continue;
                    if (material != null) renderer.sharedMaterial = material;
                    trees.Add(new Tree { renderer = renderer, phoenix = prefix == PhoenixPrefix, next = Random.Range(0f, 3f) });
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
