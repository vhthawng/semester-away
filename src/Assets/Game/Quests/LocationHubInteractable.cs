using HocKyDauTien.Game.Character;
using HocKyDauTien.Game.Exploration;
using UnityEngine;

namespace HocKyDauTien.Game.Quests
{
    /// <summary>
    /// Interactive location station (e.g. Canteen, Library, Pond, Parking, Street Tea Stall)
    /// combining repeatable quests and/or visual shop items into LocationHubModalUI,
    /// paired with a yellow "!" WorldQuestBeacon overhead.
    /// </summary>
    public sealed class LocationHubInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] string hubId = "HUB_DEFAULT";
        [SerializeField] string locationTitle = "Địa điểm";
        [SerializeField] string locationSubtitle = "";
        [SerializeField] string[] questIds;
        [SerializeField] LocationShopItemSpec[] shopItems;
        [SerializeField] LocationHubModalUI modalUi;
        [SerializeField] WorldQuestBeacon beacon;

        public string HubId => hubId;
        public string LocationTitle => locationTitle;
        public string LocationSubtitle => locationSubtitle;
        public string[] QuestIds => questIds;
        public LocationShopItemSpec[] ShopItems => shopItems;

        public string InteractableId => hubId;
        public Vector3 InteractionAnchor => transform.position;
        public bool CanInteract => gameObject.activeInHierarchy;

        public string PromptLabel
        {
            get
            {
                bool hasReadyQuest = beacon != null && beacon.HasAnyReadyQuest();
                bool hasShop = shopItems != null && shopItems.Length > 0;
                if (hasReadyQuest && hasShop)
                    return $"{locationTitle} · [!] Có Nhiệm vụ & Quầy đồ ăn (E / Click)";
                if (hasReadyQuest)
                    return $"{locationTitle} · [!] Có Nhiệm vụ (E / Click)";
                if (hasShop)
                    return $"{locationTitle} · Mua đồ & Xem Nhiệm vụ (E / Click)";
                return $"{locationTitle} (E / Click)";
            }
        }

        public void Configure(
            string id,
            string title,
            string subtitle,
            string[] quests,
            LocationShopItemSpec[] items,
            LocationHubModalUI modal,
            WorldQuestBeacon questBeacon)
        {
            hubId = id;
            locationTitle = title;
            locationSubtitle = subtitle;
            questIds = quests;
            shopItems = items;
            modalUi = modal;
            beacon = questBeacon;
        }

        public void Interact(PlayerExplorer player)
        {
            if (modalUi == null) modalUi = FindAnyObjectByType<LocationHubModalUI>();
            modalUi?.OpenHub(this);
        }
    }
}
