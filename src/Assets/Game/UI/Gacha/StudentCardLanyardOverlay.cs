using HocKyDauTien.Game.Character;
using HocKyDauTien.Game.Contracts;
using HocKyDauTien.Game.Core;
using UnityEngine;
using UnityEngine.SceneManagement;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace HocKyDauTien.Game.UI.Gacha
{
    /// <summary>
    /// Renders the currently equipped Student ID Card lanyard (Plastic / Silver / Gold VIP)
    /// directly on the player's chest, matching every outfit in the game pixel-for-pixel.
    /// </summary>
    public sealed class StudentCardLanyardOverlay : MonoBehaviour
    {
        static StudentCardLanyardOverlay instance;

        SpriteRenderer lanyardSr;
        SpriteRenderer targetBodySr;
        Sprite plasticSp;
        Sprite silverSp;
        Sprite goldSp;
        string lastCardId = "";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AutoBootstrap()
        {
            if (instance != null) return;
            var go = new GameObject("StudentCardLanyardOverlay");
            instance = go.AddComponent<StudentCardLanyardOverlay>();
            DontDestroyOnLoad(go);
            instance.LoadSprites();
            SceneManager.sceneLoaded += instance.OnSceneLoaded;
        }

        void LoadSprites()
        {
#if UNITY_EDITOR
            plasticSp = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Game/Art/Gacha/Lanyards/lanyard-plastic.png");
            silverSp = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Game/Art/Gacha/Lanyards/lanyard-silver.png");
            goldSp = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Game/Art/Gacha/Lanyards/lanyard-gold.png");
#endif
        }

        void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            lanyardSr = null;
            targetBodySr = null;
            lastCardId = "";
        }

        void LateUpdate()
        {
            var slot = GameSession.Instance?.CurrentSlot;
            if (slot == null) return;

            if (targetBodySr == null || lanyardSr == null)
            {
                var player = FindAnyObjectByType<PlayerExplorer>();
                if (player == null || player.Visual == null) return;

                // Pick the actual Outfit/Body SpriteRenderer (never shadow, hair, or eyes)
                SpriteRenderer bodySr = null;
                foreach (var sr in player.Visual.GetComponentsInChildren<SpriteRenderer>(true))
                {
                    if (sr == null) continue;
                    string n = sr.gameObject.name;
                    if (n.Contains("Outfit") || n.Contains("Body"))
                    {
                        bodySr = sr;
                        break;
                    }
                    if (bodySr == null && !n.Contains("Shadow") && !n.Contains("Hair") && !n.Contains("Eye"))
                        bodySr = sr;
                }
                if (bodySr == null) return;
                targetBodySr = bodySr;

                var existing = bodySr.transform.Find("StudentCardLanyard");
                if (existing != null)
                    lanyardSr = existing.GetComponent<SpriteRenderer>();
                else
                {
                    var go = new GameObject("StudentCardLanyard");
                    go.transform.SetParent(bodySr.transform, false);
                    lanyardSr = go.AddComponent<SpriteRenderer>();
                }
            }

            string cardId = slot.equippedCardId ?? GameIds.ITEM_CARD_PLASTIC;
            if (cardId != lastCardId)
            {
                lastCardId = cardId;
                lanyardSr.sprite = cardId switch
                {
                    GameIds.ITEM_CARD_GOLD => goldSp,
                    GameIds.ITEM_CARD_SILVER => silverSp,
                    _ => plasticSp
                };
            }

            bool show = slot.hasStudentCard || !string.IsNullOrEmpty(slot.equippedCardId);
            // Hide only when facing UP (back view); always show when facing DOWN or IDLE
            if (targetBodySr.sprite != null && targetBodySr.sprite.name.StartsWith("up-"))
                show = false;

            lanyardSr.enabled = show && lanyardSr.sprite != null;
            if (!lanyardSr.enabled) return;

            lanyardSr.sortingLayerID = targetBodySr.sortingLayerID;
            lanyardSr.sortingOrder = targetBodySr.sortingOrder + 2;
            lanyardSr.flipX = targetBodySr.flipX;
            lanyardSr.transform.localPosition = Vector3.zero;
        }
    }
}
