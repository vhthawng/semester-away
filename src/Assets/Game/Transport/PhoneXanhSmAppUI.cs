using System;
using System.Collections;
using HocKyDauTien.Game.Core;
using HocKyDauTien.Game.Core.Survival;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HocKyDauTien.Game.Transport
{
    /// <summary>
    /// Xanh SM Bike booking app inside the student smartphone overlay.
    /// Automatically binds to whichever XanhSmPickupController is active in the current scene.
    /// </summary>
    public sealed class PhoneXanhSmAppUI : MonoBehaviour
    {
        [SerializeField] TextMeshProUGUI pickupLabel;
        [SerializeField] TextMeshProUGUI destinationLabel;
        [SerializeField] TextMeshProUGUI fareLabel;
        [SerializeField] TextMeshProUGUI statusText;
        [SerializeField] Button bookButton;
        [SerializeField] TextMeshProUGUI bookButtonLabel;
        [SerializeField] GameObject driverCardRoot;
        [SerializeField] Image driverPortraitImage;
        [SerializeField] TextMeshProUGUI driverNameText;
        [SerializeField] TextMeshProUGUI driverDetailText;
        [SerializeField] Sprite defaultDriverPortrait;

        bool isSearching;
        Coroutine searchRoutine;

        public event Action OnClosePhoneRequested;

        public bool CanBookNow
        {
            get
            {
                var ctrl = XanhSmPickupController.ActiveInstance;
                return ctrl != null && ctrl.CanBookRideNow && !isSearching;
            }
        }

        public void WireReferences(
            TextMeshProUGUI pickup, TextMeshProUGUI dest, TextMeshProUGUI fare, TextMeshProUGUI status,
            Button bookBtn, TextMeshProUGUI bookBtnLbl,
            GameObject driverCard, Image driverImg, TextMeshProUGUI driverName, TextMeshProUGUI driverDetail,
            Sprite driverPortrait)
        {
            pickupLabel = pickup;
            destinationLabel = dest;
            fareLabel = fare;
            statusText = status;
            bookButton = bookBtn;
            bookButtonLabel = bookBtnLbl;
            driverCardRoot = driverCard;
            driverPortraitImage = driverImg;
            driverNameText = driverName;
            driverDetailText = driverDetail;
            defaultDriverPortrait = driverPortrait;
        }

        void Awake()
        {
            if (bookButton != null)
                bookButton.onClick.AddListener(HandleBookClicked);
        }

        void OnDisable()
        {
            if (searchRoutine != null)
            {
                StopCoroutine(searchRoutine);
                searchRoutine = null;
            }
            isSearching = false;
        }

        public void RefreshView()
        {
            var ctrl = XanhSmPickupController.ActiveInstance;
            if (driverPortraitImage != null && defaultDriverPortrait != null)
                driverPortraitImage.sprite = defaultDriverPortrait;
            if (driverNameText != null)
                driverNameText.text = "Anh Tý - Xanh SM";
            if (driverDetailText != null)
                driverDetailText.text = "59-X3 686.88 - 4.99/5 sao";

            if (ctrl == null)
            {
                if (pickupLabel != null) pickupLabel.text = "Điểm đón: Chưa vào khu đón Xanh SM";
                if (destinationLabel != null) destinationLabel.text = "Điểm đến: —";
                if (fareLabel != null) fareLabel.text = "Xanh SM Bike · Không khả dụng tại đây";
                if (statusText != null)
                    statusText.text = "Hãy tới Điểm đón Xanh SM tại Bến xe Miền Đông hoặc vỉa hè Xóm trọ (sau khi dọn xong Vali về quê) để đặt xe!";
                if (driverCardRoot != null) driverCardRoot.SetActive(false);
                SetBookButton(false, "CHƯA Ở ĐIỂM ĐÓN");
                return;
            }

            if (pickupLabel != null) pickupLabel.text = "Đón tại: " + ctrl.PickupDisplayName;
            if (destinationLabel != null) destinationLabel.text = "Đến: " + ctrl.DestinationDisplayName;
            if (fareLabel != null) fareLabel.text = ctrl.FareDisplayText;

            if (ctrl.IsDriverEnRoute || ctrl.IsDriverWaitingForPlayer)
            {
                if (driverCardRoot != null) driverCardRoot.SetActive(true);
                if (statusText != null)
                {
                    statusText.text = ctrl.IsDriverWaitingForPlayer
                        ? "Anh Tý đã dừng xe ngay trước lề đường! Đóng điện thoại rồi bấm [E] để lên xe."
                        : "Anh Tý đang chạy xe điện Xanh SM tới điểm đón của bạn...";
                }
                SetBookButton(true, "RA ĐÓN ANH TÝ NGAY");
                return;
            }

            if (!ctrl.CanBookRideNow)
            {
                if (driverCardRoot != null) driverCardRoot.SetActive(false);
                if (statusText != null) statusText.text = ctrl.BlockedReasonText;
                SetBookButton(false, "CHƯA ĐẶT ĐƯỢC");
                return;
            }

            if (driverCardRoot != null) driverCardRoot.SetActive(false);
            if (statusText != null)
                statusText.text = "Có tài xế Xanh SM Bike gần bạn (cách 120m). Bấm đặt xe để Anh Tý chạy vào đón ngay!";
            SetBookButton(true, "ĐẶT XANH SM NGAY");
        }

        public void TriggerBookingFromCode()
        {
            HandleBookClicked();
        }

        void HandleBookClicked()
        {
            var ctrl = XanhSmPickupController.ActiveInstance;
            if (ctrl == null) return;

            if (ctrl.IsDriverEnRoute || ctrl.IsDriverWaitingForPlayer)
            {
                OnClosePhoneRequested?.Invoke();
                return;
            }

            if (!ctrl.CanBookRideNow || isSearching) return;

            // Optional 15-coin fare on return trip; if student is low on coins, Anh Tý gives a student discount (0 Xu) so progression never soft-locks!
            if (ctrl.FareCoins > 0)
            {
                var stats = PlayerStatsManager.Instance;
                if (stats != null && stats.Coins >= ctrl.FareCoins)
                    stats.TrySpendCoins(ctrl.FareCoins, "Cước Xanh SM Bike", out _);
            }

            if (!gameObject.activeInHierarchy)
            {
                CompleteBookingImmediately(ctrl);
                return;
            }

            searchRoutine = StartCoroutine(CoFindAndDispatchDriver(ctrl));
        }

        IEnumerator CoFindAndDispatchDriver(XanhSmPickupController ctrl)
        {
            isSearching = true;
            SetBookButton(false, "ĐANG TÌM TÀI XẾ...");
            if (statusText != null)
                statusText.text = "Đang kết nối với tài xế Xanh SM Bike gần nhất...";

            yield return new WaitForSecondsRealtime(0.55f);

            isSearching = false;
            searchRoutine = null;
            if (driverCardRoot != null) driverCardRoot.SetActive(true);
            if (statusText != null)
                statusText.text = "Anh Tý đã nhận cuốc! Đang tấp xe vào điểm đón ngay trước mặt bạn...";
            SetBookButton(true, "RA ĐÓN ANH TÝ NGAY");

            ctrl.DispatchDriver();

            yield return new WaitForSecondsRealtime(0.95f);
            OnClosePhoneRequested?.Invoke();
        }

        void CompleteBookingImmediately(XanhSmPickupController ctrl)
        {
            isSearching = false;
            if (driverCardRoot != null) driverCardRoot.SetActive(true);
            ctrl.DispatchDriver();
            OnClosePhoneRequested?.Invoke();
        }

        void SetBookButton(bool interactable, string label)
        {
            if (bookButton != null) bookButton.interactable = interactable;
            if (bookButtonLabel != null) bookButtonLabel.text = label;
        }
    }
}
