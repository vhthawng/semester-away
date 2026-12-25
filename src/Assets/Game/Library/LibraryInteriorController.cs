using System;
using System.Collections.Generic;
using HocKyDauTien.Game.Chapter1;
using HocKyDauTien.Game.Character;
using HocKyDauTien.Game.Contracts;
using HocKyDauTien.Game.Core;
using HocKyDauTien.Game.Core.Survival;
using HocKyDauTien.Game.Exploration;
using HocKyDauTien.Game.Minigames.Common;
using HocKyDauTien.Game.Minigames.PersonA;
using HocKyDauTien.Game.Quests;
using TMPro;
using UnityEngine;

namespace HocKyDauTien.Game.Library
{
    public enum LibraryStationKind
    {
        LibrarianCounter = 0,
        Bookshelf = 1,
        StudyLaptopTable = 2,
        CourseRegPc = 3
    }

    public struct LibraryStudyTopic
    {
        public string subjectId;
        public string deweyCode;
        public string subjectName;
        public string bookTitle;
        public string librarianHint;
    }

    /// <summary>
    /// Manages the interactive study loop inside Thư viện KHTN (Tòa C):
    /// 1) Talk to Cô Thủ Thư at the counter to receive a Dewey shelf study topic (or browse any study shelf directly).
    /// 2) Walk through the steel Dewey bookshelves to pick up the matching textbook (visibly carried by the player).
    /// 3) Bring the textbook to an empty white study table with a laptop to launch RQ-01 (matched to that subject!).
    /// 4) Use the PC workstation corner to launch RQ-04 (Đăng ký tín chỉ) directly.
    /// </summary>
    public sealed class LibraryInteriorController : MonoBehaviour
    {
        public static readonly LibraryStudyTopic[] StudyTopics =
        {
            new LibraryStudyTopic
            {
                subjectId = "programming",
                deweyCode = "004 - 006",
                subjectName = "Lập trình C++ & Java",
                bookTitle = "Giáo trình Nhập môn Lập trình",
                librarianHint = "Hôm nay ôn Lập trình nhé!\nQua kệ 004 - 006 lấy sách."
            },
            new LibraryStudyTopic
            {
                subjectId = "dsa",
                deweyCode = "005 - 007",
                subjectName = "CTDL & Thuật toán",
                bookTitle = "Cấu trúc Dữ liệu & Giải thuật",
                librarianHint = "Ôn CTDL & Thuật toán nào!\nTìm kệ 005 - 007 nhé em."
            },
            new LibraryStudyTopic
            {
                subjectId = "math",
                deweyCode = "515 - 536",
                subjectName = "Giải tích & Vật lý",
                bookTitle = "Giải tích 1 & Đại số Tuyến tính",
                librarianHint = "Sắp kiểm tra Toán rồi!\nKệ 515 - 536 ở dãy trên nha."
            },
            new LibraryStudyTopic
            {
                subjectId = "network",
                deweyCode = "537 - 571",
                subjectName = "Mạng & Hệ thống",
                bookTitle = "Mạng Máy tính & Hệ điều hành",
                librarianHint = "Ôn bài Mạng & Hệ thống nhé!\nSách nằm ở kệ 537 - 571."
            },
            new LibraryStudyTopic
            {
                subjectId = "oop_db",
                deweyCode = "571 - 658",
                subjectName = "OOP & Cơ sở Dữ liệu",
                bookTitle = "Lập trình Hướng đối tượng & SQL",
                librarianHint = "Hôm nay luyện OOP & SQL!\nEm qua kệ 571 - 658 lấy sách."
            }
        };

        [SerializeField] Chapter1Controller chapter1;
        [SerializeField] Transform librarianAnchor;
        [SerializeField] Sprite bubbleSprite;
        [SerializeField] Sprite heldBookSprite;
        [SerializeField] TMP_FontAsset bubbleFont;

        readonly List<LibraryInteractableStation> stations = new List<LibraryInteractableStation>();

        int assignedTopicIndex = -1;
        int lastTopicIndex = -1;
        int carriedTopicIndex = -1;
        bool waitingStudyCompletion;

        PlayerExplorer activePlayer;
        GameObject carriedBookGo;
        SpriteRenderer carriedBookSr;

        // World-space pixel speech bubbles (one for Librarian, one following Player)
        WorldBubble librarianBubble;
        WorldBubble playerBubble;

        public bool HasAssignedTopic => assignedTopicIndex >= 0 && assignedTopicIndex < StudyTopics.Length;
        public bool IsCarryingBook => carriedTopicIndex >= 0 && carriedTopicIndex < StudyTopics.Length;
        public int AssignedTopicIndex => assignedTopicIndex;
        public int CarriedTopicIndex => carriedTopicIndex;

        public void Configure(
            Chapter1Controller ch1,
            Transform librarianTr,
            Sprite speechBubbleSp,
            Sprite bookSp,
            TMP_FontAsset font)
        {
            chapter1 = ch1;
            librarianAnchor = librarianTr;
            bubbleSprite = speechBubbleSp;
            heldBookSprite = bookSp;
            bubbleFont = font;
        }

        public void RegisterStation(LibraryInteractableStation station)
        {
            if (station != null && !stations.Contains(station))
                stations.Add(station);
        }

        void Start()
        {
            if (chapter1 == null) chapter1 = FindAnyObjectByType<Chapter1Controller>();
            if (heldBookSprite == null) heldBookSprite = Resources.Load<Sprite>("Library/lib-held-book");
            if (bubbleSprite == null) bubbleSprite = UiLayeredCharacterAvatar.DefaultBubbleSprite;

            // Auto-discover any serialized stations under this zone
            foreach (var st in GetComponentsInChildren<LibraryInteractableStation>(true))
                RegisterStation(st);

            RefreshStationHighlights();
        }

        void Update()
        {
            float dt = Time.deltaTime;
            librarianBubble?.Tick(dt);
            playerBubble?.Tick(dt);

            if (activePlayer != null)
            {
                // Auto-return book if player exits the Library back to Courtyard
                if (chapter1 != null && chapter1.CurrentZone != Chapter1Zone.LibraryInterior)
                {
                    if (IsCarryingBook || HasAssignedTopic)
                    {
                        bool hadBook = IsCarryingBook;
                        ClearStudyState();
                        if (hadBook)
                            GameEventManager.RaiseSystemToast("Bạn đã gửi lại giáo trình tại cửa Thư viện.", ToastSeverity.Info);
                    }
                    return;
                }

                UpdateCarriedBookVisual();
            }

            if (waitingStudyCompletion)
            {
                var mgr = RepeatableQuestManager.Instance;
                if (mgr == null || !mgr.IsAnyMinigameRunning)
                {
                    waitingStudyCompletion = false;
                    ClearStudyState();
                    if (librarianAnchor != null)
                        ShowLibrarianBubble("Học xong rồi nhớ giữ gìn\nsức khỏe nhé em!", 3.2f);
                }
            }
        }

        public void HandleStationInteract(LibraryInteractableStation station, PlayerExplorer player)
        {
            if (station == null) return;
            activePlayer = player;

            switch (station.Kind)
            {
                case LibraryStationKind.LibrarianCounter:
                    HandleLibrarianInteract();
                    break;
                case LibraryStationKind.Bookshelf:
                    HandleBookshelfInteract(station);
                    break;
                case LibraryStationKind.StudyLaptopTable:
                    HandleStudyTableInteract();
                    break;
                case LibraryStationKind.CourseRegPc:
                    HandleCourseRegPcInteract();
                    break;
            }
        }

        void HandleLibrarianInteract()
        {
            if (IsCarryingBook)
            {
                var t = StudyTopics[carriedTopicIndex];
                ShowLibrarianBubble($"Em đã cầm sách kệ {t.deweyCode} rồi!\nRa bàn laptop trống ngồi học đi.", 3.2f);
                return;
            }

            // Pick a fresh random Dewey study topic
            int next = UnityEngine.Random.Range(0, StudyTopics.Length);
            if (StudyTopics.Length > 1 && next == lastTopicIndex)
                next = (next + 1) % StudyTopics.Length;
            assignedTopicIndex = next;
            lastTopicIndex = next;

            var topic = StudyTopics[assignedTopicIndex];
            ShowLibrarianBubble(topic.librarianHint, 4.4f);
            RefreshStationHighlights();
        }

        void HandleBookshelfInteract(LibraryInteractableStation shelf)
        {
            int idx = shelf.TopicIndex;

            // Easter egg shelf: TRUYỆN
            if (idx < 0 || idx >= StudyTopics.Length)
            {
                string[] comicLines =
                {
                    "Ủa kệ TRUYỆN toàn Conan...\nHọc xong rồi đọc sau nha!",
                    "Doraemon tập mới nè!\nNhưng phải ôn bài trước đã..."
                };
                ShowPlayerBubble(comicLines[UnityEngine.Random.Range(0, comicLines.Length)], 2.8f);
                return;
            }

            if (IsCarryingBook)
            {
                if (carriedTopicIndex == idx)
                {
                    ShowPlayerBubble("Đang cầm cuốn này rồi!\nTìm bàn laptop trống thôi.", 2.6f);
                }
                else
                {
                    // Allow swapping if not strictly assigned, otherwise remind
                    if (HasAssignedTopic && assignedTopicIndex != idx)
                    {
                        var assigned = StudyTopics[assignedTopicIndex];
                        ShowPlayerBubble($"Cô dặn lấy kệ {assigned.deweyCode} cơ!\nMang sách ra bàn học thôi.", 2.8f);
                    }
                    else
                    {
                        PickUpBook(idx);
                    }
                }
                return;
            }

            if (HasAssignedTopic && assignedTopicIndex != idx)
            {
                var wrong = StudyTopics[idx];
                var wanted = StudyTopics[assignedTopicIndex];
                ShowPlayerBubble($"Kệ {wrong.deweyCode} là {wrong.subjectName}!\nCô dặn tìm kệ {wanted.deweyCode} cơ.", 3.2f);
                return;
            }

            PickUpBook(idx);
        }

        void PickUpBook(int topicIndex)
        {
            carriedTopicIndex = topicIndex;
            assignedTopicIndex = topicIndex;
            var topic = StudyTopics[topicIndex];

            AttachCarriedBookToPlayer();
            ShowPlayerBubble($"Đã lấy sách kệ {topic.deweyCode}!\nRa bàn laptop trống ngồi học.", 3.2f);
            RefreshStationHighlights();
        }

        void HandleStudyTableInteract()
        {
            if (!IsCarryingBook)
            {
                if (HasAssignedTopic)
                {
                    var wanted = StudyTopics[assignedTopicIndex];
                    ShowPlayerBubble($"Qua kệ {wanted.deweyCode} lấy sách\ntrước khi ngồi vào bàn nhé!", 3.0f);
                }
                else
                {
                    ShowPlayerBubble("Qua Quầy Thủ thư hoặc kệ sách\nlấy giáo trình trước đã!", 3.0f);
                }
                return;
            }

            var topic = StudyTopics[carriedTopicIndex];
            RQ01_LibraryStudyMinigame.SetPendingBookContext(topic.subjectId, topic.deweyCode, topic.subjectName, topic.bookTitle);

            var mgr = RepeatableQuestManager.EnsureInstance();
            if (mgr.TryStartQuest(GameIds.RQ_01))
            {
                waitingStudyCompletion = true;
            }
            else
            {
                // Cooldown / low stamina / overthinking message already toasted by manager
                RQ01_LibraryStudyMinigame.ClearPendingBookContext();
            }
        }

        void HandleCourseRegPcInteract()
        {
            var mgr = RepeatableQuestManager.EnsureInstance();
            mgr.TryStartQuest(GameIds.RQ_04);
        }

        void AttachCarriedBookToPlayer()
        {
            if (activePlayer == null) return;
            if (carriedBookGo == null)
            {
                carriedBookGo = new GameObject("PlayerCarriedBook");
                carriedBookGo.transform.SetParent(activePlayer.transform, false);
                carriedBookSr = carriedBookGo.AddComponent<SpriteRenderer>();
                carriedBookSr.sprite = heldBookSprite;
            }
            carriedBookGo.SetActive(true);
            carriedBookGo.transform.localScale = new Vector3(0.95f, 0.95f, 1f);
            UpdateCarriedBookVisual();
        }

        void UpdateCarriedBookVisual()
        {
            if (carriedBookGo == null || !carriedBookGo.activeSelf || activePlayer == null) return;
            float bob = Mathf.Sin(Time.time * 6.5f) * 0.03f;
            carriedBookGo.transform.localPosition = new Vector3(0.0f, 0.50f + bob, -0.02f);
            if (carriedBookSr != null)
                carriedBookSr.sortingOrder = Mathf.RoundToInt(-activePlayer.transform.position.y * 100f) + 25;
        }

        void ClearStudyState()
        {
            assignedTopicIndex = -1;
            carriedTopicIndex = -1;
            if (carriedBookGo != null)
                carriedBookGo.SetActive(false);
            RQ01_LibraryStudyMinigame.ClearPendingBookContext();
            RefreshStationHighlights();
        }

        void RefreshStationHighlights()
        {
            for (int i = 0; i < stations.Count; i++)
            {
                var st = stations[i];
                if (st == null) continue;
                bool lit = false;
                if (st.Kind == LibraryStationKind.LibrarianCounter)
                    lit = !HasAssignedTopic && !IsCarryingBook;
                else if (st.Kind == LibraryStationKind.Bookshelf)
                    lit = HasAssignedTopic && !IsCarryingBook && st.TopicIndex == assignedTopicIndex;
                else if (st.Kind == LibraryStationKind.StudyLaptopTable)
                    lit = IsCarryingBook;
                st.SetTargetHighlight(lit);
            }
        }

        void ShowLibrarianBubble(string msg, float duration)
        {
            if (librarianAnchor == null) return;
            if (librarianBubble == null)
                librarianBubble = WorldBubble.Create("LibrarianSpeechBubble", librarianAnchor, new Vector3(0f, 2.22f, -0.08f), bubbleSprite, bubbleFont);
            librarianBubble.Show(msg, duration);
        }

        void ShowPlayerBubble(string msg, float duration)
        {
            if (activePlayer == null) return;
            if (playerBubble == null)
                playerBubble = WorldBubble.Create("PlayerLibraryBubble", activePlayer.transform, new Vector3(0f, 1.75f, -0.08f), bubbleSprite, bubbleFont);
            playerBubble.Show(msg, duration);
        }

        sealed class WorldBubble
        {
            readonly GameObject root;
            readonly TextMeshPro tmp;
            float timer;

            WorldBubble(GameObject go, TextMeshPro text)
            {
                root = go;
                tmp = text;
                root.SetActive(false);
            }

            public static WorldBubble Create(string name, Transform parent, Vector3 localOffset, Sprite bgSp, TMP_FontAsset font)
            {
                var go = new GameObject(name);
                go.transform.SetParent(parent, false);
                go.transform.localPosition = localOffset;

                const float sx = 1.65f;
                const float sy = 1.45f;
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = bgSp;
                sr.color = Color.white;
                sr.sortingOrder = 9600;
                go.transform.localScale = new Vector3(sx, sy, 1f);

                // Compute exact cream box center from sprite bounds (thinking-bubble-32bit has bottom-center pivot!)
                float boxCenterY = bgSp != null ? (bgSp.bounds.min.y + bgSp.bounds.size.y * 0.62f) : 0.65f;
                float boxWorldW = bgSp != null ? (bgSp.bounds.size.x * sx * 0.84f) : 3.8f;
                float boxWorldH = bgSp != null ? (bgSp.bounds.size.y * sy * 0.56f) : 0.95f;

                var txtGo = new GameObject("Text");
                txtGo.transform.SetParent(go.transform, false);
                txtGo.transform.localPosition = new Vector3(0f, boxCenterY, -0.01f);
                txtGo.transform.localScale = new Vector3(1f / sx, 1f / sy, 1f);
                var tmp = txtGo.AddComponent<TextMeshPro>();
                if (font != null) tmp.font = font;
                tmp.enableAutoSizing = true;
                tmp.fontSizeMin = 1.45f;
                tmp.fontSizeMax = 2.25f;
                tmp.alignment = TextAlignmentOptions.Center;
                tmp.color = new Color(0.14f, 0.16f, 0.22f, 1f);
                tmp.textWrappingMode = TextWrappingModes.Normal;
                tmp.rectTransform.sizeDelta = new Vector2(boxWorldW, boxWorldH);
                tmp.sortingOrder = 9605;

                return new WorldBubble(go, tmp);
            }

            public void Show(string message, float duration)
            {
                if (tmp != null) tmp.text = message;
                timer = duration;
                if (root != null) root.SetActive(true);
            }

            public void Tick(float dt)
            {
                if (timer <= 0f) return;
                timer -= dt;
                if (timer <= 0f && root != null)
                    root.SetActive(false);
            }
        }
    }

    /// <summary>
    /// Interactable hotspot inside Thư viện KHTN (Quầy Thủ thư, Kệ sách Dewey, Bàn tự học Laptop, Máy tính ĐKTC).
    /// </summary>
    public sealed class LibraryInteractableStation : MonoBehaviour, IInteractable
    {
        [SerializeField] string stationId = "LIB_STATION";
        [SerializeField] string promptTitle = "Tương tác";
        [SerializeField] LibraryStationKind kind = LibraryStationKind.Bookshelf;
        [SerializeField] int topicIndex = -1;
        [SerializeField] LibraryInteriorController controller;
        [SerializeField] GameObject highlightMarker;

        Vector3 markerBasePos;

        public string InteractableId => stationId;
        public Vector3 InteractionAnchor => transform.position;
        public bool CanInteract => gameObject.activeInHierarchy;
        public LibraryStationKind Kind => kind;
        public int TopicIndex => topicIndex;

        public string PromptLabel
        {
            get
            {
                if (kind == LibraryStationKind.LibrarianCounter)
                    return "Hỏi Cô Thủ Thư mã kệ ôn bài (E / Click)";
                if (kind == LibraryStationKind.Bookshelf)
                    return $"{promptTitle} — Lấy sách (E / Click)";
                if (kind == LibraryStationKind.StudyLaptopTable)
                {
                    if (controller != null && controller.IsCarryingBook)
                        return "Ngồi bàn laptop bắt đầu học RQ-01 (E / Click)";
                    return "Bàn tự học trống (Cần lấy sách trước)";
                }
                if (kind == LibraryStationKind.CourseRegPc)
                {
                    var mgr = RepeatableQuestManager.Instance;
                    if (mgr != null && mgr.IsOnCooldown(GameIds.RQ_04))
                        return $"Máy tính ĐKTC (Hồi chiêu {RepeatableQuestManager.FormatCooldown(mgr.GetRemainingCooldown(GameIds.RQ_04))})";
                    return "Máy tính Đăng Ký Tín Chỉ · RQ-04 (E / Click)";
                }
                return $"{promptTitle} (E / Click)";
            }
        }

        public void Configure(
            string id,
            string title,
            LibraryStationKind stationKind,
            int topicIdx,
            LibraryInteriorController ctrl,
            GameObject targetMarker = null)
        {
            stationId = id;
            promptTitle = title;
            kind = stationKind;
            topicIndex = topicIdx;
            controller = ctrl;
            highlightMarker = targetMarker;
            if (highlightMarker != null)
                markerBasePos = highlightMarker.transform.localPosition;
        }

        public void SetTargetHighlight(bool active)
        {
            if (highlightMarker != null)
                highlightMarker.SetActive(active);
        }

        void Awake()
        {
            if (highlightMarker != null)
                markerBasePos = highlightMarker.transform.localPosition;
        }

        void Update()
        {
            if (highlightMarker != null && highlightMarker.activeSelf)
            {
                float bob = Mathf.Sin(Time.time * 4.5f) * 0.12f;
                highlightMarker.transform.localPosition = markerBasePos + new Vector3(0f, bob, 0f);
            }
        }

        public void Interact(PlayerExplorer player)
        {
            if (controller == null) controller = GetComponentInParent<LibraryInteriorController>();
            controller?.HandleStationInteract(this, player);
        }
    }

    /// <summary>
    /// Subtle living idle animation for seated students studying on laptops inside the Library.
    /// </summary>
    public sealed class LibrarySeatedStudentIdle : MonoBehaviour
    {
        [SerializeField] float phase;
        Vector3 basePos;

        public void Configure(float phaseOffset) => phase = phaseOffset;

        void Start() => basePos = transform.localPosition;

        void Update()
        {
            float breathe = Mathf.Sin(Time.time * 2.4f + phase) * 0.025f;
            transform.localPosition = basePos + new Vector3(0f, breathe, 0f);
        }
    }
}
