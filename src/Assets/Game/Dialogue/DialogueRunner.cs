using System;
using System.Collections.Generic;
using HocKyDauTien.Game.Contracts;
using HocKyDauTien.Game.Core;
using HocKyDauTien.Game.Core.Survival;
using HocKyDauTien.Game.Journal;
using TMPro;
using HocKyDauTien.Game.UI;
using UnityEngine;
using UnityEngine.UI;

namespace HocKyDauTien.Game.Dialogue
{
    /// <summary>
    /// Runs JSON-authored branching dialogues with Cozy Wood UI, 2-step typewriter advance
    /// (1st Enter/Click finishes line, 2nd advances), portrait switching, idempotent relationship
    /// & memory grants committed ONLY when reaching the end of the dialogue, and auto-save.
    /// </summary>
    public sealed class DialogueRunner : MonoBehaviour
    {
        [SerializeField] MemoryCatalog catalog;
        [SerializeField] MemoryToastUI memoryToast;
        [SerializeField] GameObject dialogueRoot;
        [SerializeField] Image portraitImage;
        [SerializeField] GameObject portraitFrameRoot;
        [SerializeField] TextMeshProUGUI speakerNameText;
        [SerializeField] TextMeshProUGUI bodyText;
        [SerializeField] TextMeshProUGUI continueHintText;
        [SerializeField] Button advanceAreaButton;
        [SerializeField] GameObject choicesContainer;
        [SerializeField] Button[] choiceButtons;
        [SerializeField] TextMeshProUGUI[] choiceLabels;
        [SerializeField] float charsPerSecond = 52f;

        DialogueGraph activeGraph;
        DialogueNode currentNode;
        string fullLineText = "";
        float visibleChars;
        bool isTyping;

        readonly List<DialogueEffect> pendingEffects = new List<DialogueEffect>();

        public bool IsRunning => activeGraph != null && currentNode != null && dialogueRoot != null && dialogueRoot.activeSelf;
        public bool IsTyping => isTyping;
        public DialogueNode CurrentNode => currentNode;

        public event Action<string> OnDialogueCompleted;
        public event Action<string> OnDialogueCancelled;

        public void WireReferences(
            MemoryCatalog memoryCatalog, MemoryToastUI toast,
            GameObject root, Image portrait, GameObject portraitFrame,
            TextMeshProUGUI speakerTxt, TextMeshProUGUI bodyTxt, TextMeshProUGUI hintTxt,
            Button advanceBtn, GameObject choiceRoot, Button[] choiceBtns, TextMeshProUGUI[] choiceLbls)
        {
            catalog = memoryCatalog;
            memoryToast = toast;
            dialogueRoot = root;
            portraitImage = portrait;
            portraitFrameRoot = portraitFrame;
            speakerNameText = speakerTxt;
            bodyText = bodyTxt;
            continueHintText = hintTxt;
            advanceAreaButton = advanceBtn;
            choicesContainer = choiceRoot;
            choiceButtons = choiceBtns;
            choiceLabels = choiceLbls;
        }

        void Awake()
        {
            if (advanceAreaButton != null)
                advanceAreaButton.onClick.AddListener(AdvanceOrCompleteTyping);

            if (choiceButtons != null)
            {
                for (int i = 0; i < choiceButtons.Length; i++)
                {
                    int idx = i;
                    if (choiceButtons[i] != null)
                        choiceButtons[i].onClick.AddListener(() => SelectChoice(idx));
                }
            }

            if (dialogueRoot != null) dialogueRoot.SetActive(false);
        }

        void Update()
        {
            if (!IsRunning) return;

            if (isTyping)
            {
                visibleChars += charsPerSecond * Time.unscaledDeltaTime;
                int count = Mathf.Min(fullLineText.Length, Mathf.FloorToInt(visibleChars));
                if (bodyText != null) bodyText.maxVisibleCharacters = count;
                if (count >= fullLineText.Length)
                    FinishTypingCurrentLine();
            }

            if (Input.GetKeyDown(KeyCode.Escape))
            {
                CancelDialogue();
                return;
            }

            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Space))
            {
                if (isTyping || !HasActiveChoices())
                    AdvanceOrCompleteTyping();
            }
        }

        public bool StartDialogueFromResource(string resourcePath)
        {
            if (string.IsNullOrEmpty(resourcePath)) return false;
            var asset = Resources.Load<TextAsset>(resourcePath);
            if (asset == null)
            {
                Debug.LogWarning($"[DialogueRunner] Dialogue resource not found: {resourcePath}");
                return false;
            }
            var graph = JsonUtility.FromJson<DialogueGraph>(asset.text);
            return StartDialogue(graph);
        }

        public bool StartDialogue(DialogueGraph graph)
        {
            if (graph == null || graph.nodes == null || graph.nodes.Count == 0) return false;
            var startNode = string.IsNullOrEmpty(graph.startNodeId)
                ? graph.nodes[0]
                : graph.FindNode(graph.startNodeId);
            if (startNode == null) return false;

            activeGraph = graph;
            pendingEffects.Clear();
            UiModal.BringToFront(dialogueRoot);
            if (dialogueRoot != null) dialogueRoot.SetActive(true);
            InputContextManager.SetContext(InputContext.Dialogue);
            ShowNode(startNode);
            return true;
        }

        void ShowNode(DialogueNode node)
        {
            currentNode = node;
            fullLineText = FormatTokens(node.text ?? "");
            visibleChars = 0f;
            isTyping = true;

            // Spotlight the mentioned HUD readout for as long as this line is on screen;
            // an empty key clears whatever the previous line highlighted.
            string spotlightKey = node.onFinishEffect != null ? node.onFinishEffect.highlightHudKey : "";
            GameEventManager.RaiseHudSpotlightChanged(spotlightKey, 0f);

            if (speakerNameText != null)
                speakerNameText.text = FormatTokens(node.speakerName ?? "");

            // Resolve portrait from MemoryCatalog if speakerId matches FAM-01 or NPC-01 / NPC-02
            Sprite sp = null;
            if (catalog != null && !string.IsNullOrEmpty(node.speakerId))
            {
                if (node.speakerId == GameIds.FAM_01)
                {
                    sp = catalog.momPortrait;
                }
                else if (node.speakerId == GameIds.NPC_LECTURER)
                {
                    sp = catalog.lecturerPortrait;
                }
                else
                {
                    var npc = catalog.FindNpc(node.speakerId);
                    if (npc != null) sp = npc.portrait;
                }
            }
            if (portraitFrameRoot != null) portraitFrameRoot.SetActive(sp != null);
            if (portraitImage != null && sp != null) portraitImage.sprite = sp;

            if (bodyText != null)
            {
                bodyText.text = fullLineText;
                bodyText.maxVisibleCharacters = 0;
            }

            HideChoices();
            if (continueHintText != null) continueHintText.text = "Enter / Click để hiện trọn câu";
        }

        void FinishTypingCurrentLine()
        {
            isTyping = false;
            if (bodyText != null) bodyText.maxVisibleCharacters = int.MaxValue;

            if (HasActiveChoices())
            {
                ShowChoices();
                if (continueHintText != null) continueHintText.text = "Chọn một câu trả lời phía trên";
            }
            else
            {
                bool isEnd = string.IsNullOrEmpty(currentNode.nextNodeId);
                if (continueHintText != null)
                    continueHintText.text = isEnd ? "Enter / Click để kết thúc" : "Enter / Click để tiếp tục ▸";
            }
        }

        public void AdvanceOrCompleteTyping()
        {
            if (!IsRunning) return;

            if (isTyping)
            {
                FinishTypingCurrentLine();
                return;
            }

            if (HasActiveChoices()) return;

            if (currentNode.onFinishEffect != null)
                pendingEffects.Add(currentNode.onFinishEffect);

            if (!string.IsNullOrEmpty(currentNode.nextNodeId))
            {
                var next = activeGraph.FindNode(currentNode.nextNodeId);
                if (next != null)
                {
                    ShowNode(next);
                    return;
                }
            }

            CompleteDialogue();
        }

        public void SelectChoice(int choiceIndex)
        {
            if (!IsRunning || isTyping || !HasActiveChoices()) return;
            if (choiceIndex < 0 || choiceIndex >= currentNode.choices.Count) return;

            var choice = currentNode.choices[choiceIndex];
            if (choice.effect != null)
                pendingEffects.Add(choice.effect);

            if (currentNode.onFinishEffect != null)
                pendingEffects.Add(currentNode.onFinishEffect);

            if (!string.IsNullOrEmpty(choice.nextNodeId))
            {
                var next = activeGraph.FindNode(choice.nextNodeId);
                if (next != null)
                {
                    ShowNode(next);
                    return;
                }
            }

            CompleteDialogue();
        }

        public void CancelDialogue()
        {
            if (!IsRunning) return;
            string cancelledId = activeGraph != null ? activeGraph.dialogueId : "";
            pendingEffects.Clear();
            activeGraph = null;
            currentNode = null;
            isTyping = false;
            HideChoices();
            GameEventManager.RaiseHudSpotlightChanged("", 0f);
            if (dialogueRoot != null) dialogueRoot.SetActive(false);
            if (InputContextManager.Current == InputContext.Dialogue)
                InputContextManager.SetContext(InputContext.Exploration);
            OnDialogueCancelled?.Invoke(cancelledId);
        }

        void CompleteDialogue()
        {
            string completedId = activeGraph != null ? activeGraph.dialogueId : "";
            var slot = GameSession.Instance.CurrentSlot;
            bool stateChanged = false;
            string newlyUnlockedMemoryId = null;

            if (slot != null)
            {
                for (int i = 0; i < pendingEffects.Count; i++)
                {
                    var ef = pendingEffects[i];
                    if (ef == null) continue;

                    if (!string.IsNullOrEmpty(ef.setFlag) && !slot.storyFlags.Contains(ef.setFlag))
                    {
                        slot.storyFlags.Add(ef.setFlag);
                        stateChanged = true;
                    }

                    if (!string.IsNullOrEmpty(ef.relationshipEventId) && !string.IsNullOrEmpty(ef.relationshipNpcId) && ef.relationshipDelta != 0)
                    {
                        if (slot.TryApplyRelationshipEvent(ef.relationshipEventId, ef.relationshipNpcId, ef.relationshipDelta))
                            stateChanged = true;
                    }

                    if (!string.IsNullOrEmpty(ef.unlockMemoryId))
                    {
                        if (slot.TryUnlockMemory(ef.unlockMemoryId))
                        {
                            newlyUnlockedMemoryId = ef.unlockMemoryId;
                            stateChanged = true;
                        }
                    }

                    if (!string.IsNullOrEmpty(ef.completeQuestId))
                    {
                        if (slot.CompleteQuest(ef.completeQuestId))
                            stateChanged = true;
                    }
                }

                if (stateChanged)
                    GameSession.Instance.SaveCurrentSlot();
            }

            pendingEffects.Clear();
            activeGraph = null;
            currentNode = null;
            isTyping = false;
            HideChoices();
            GameEventManager.RaiseHudSpotlightChanged("", 0f);
            if (dialogueRoot != null) dialogueRoot.SetActive(false);
            if (InputContextManager.Current == InputContext.Dialogue)
                InputContextManager.SetContext(InputContext.Exploration);

            if (!string.IsNullOrEmpty(newlyUnlockedMemoryId) && memoryToast != null && catalog != null)
            {
                var mem = catalog.FindMemory(newlyUnlockedMemoryId);
                if (mem != null) memoryToast.Show(mem);
            }

            OnDialogueCompleted?.Invoke(completedId);
        }

        bool HasActiveChoices() => currentNode != null && currentNode.choices != null && currentNode.choices.Count > 0;

        void ShowChoices()
        {
            if (choicesContainer == null || choiceButtons == null) return;
            choicesContainer.SetActive(true);
            int count = currentNode.choices.Count;
            for (int i = 0; i < choiceButtons.Length; i++)
            {
                bool active = i < count;
                if (choiceButtons[i] != null) choiceButtons[i].gameObject.SetActive(active);
                if (active && choiceLabels != null && i < choiceLabels.Length && choiceLabels[i] != null)
                    choiceLabels[i].text = FormatTokens(currentNode.choices[i].text);
            }
        }

        void HideChoices()
        {
            if (choicesContainer != null) choicesContainer.SetActive(false);
        }

        static string FormatTokens(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return "";
            var slot = GameSession.Instance.CurrentSlot;
            string name = slot != null && !string.IsNullOrWhiteSpace(slot.profile.playerName)
                ? slot.profile.playerName
                : "bạn";
            string hometown = slot != null && slot.profile.hometown == HometownId.QuangNgai
                ? "Quảng Ngãi"
                : "Bình Định";
            return raw.Replace("{playerName}", name).Replace("{hometown}", hometown);
        }
    }
}
