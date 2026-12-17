using HocKyDauTien.Game.Campus;
using HocKyDauTien.Game.Chapter1;
using HocKyDauTien.Game.Character;
using HocKyDauTien.Game.Dialogue;
using HocKyDauTien.Game.DormStreet;
using HocKyDauTien.Game.Exploration;
using HocKyDauTien.Game.Hometown;
using HocKyDauTien.Game.Quests;
using HocKyDauTien.Game.Story;
using TMPro;
using UnityEngine;

namespace HocKyDauTien.Game.Editor
{
    /// <summary>
    /// Adds the shared onboarding layer (TitleCardUI, InternalMonologueUI, guide beacon,
    /// StoryDirector) to a scene being built. StoryDirector itself stays per scene;
    /// it is not a cross-scene singleton.
    /// </summary>
    public static class StoryOnboardingBuilder
    {
        public static StoryDirector AttachHometown(HometownStationController ctrl,
            PlayerExplorer player, Camera cam, TMP_FontAsset font)
        {
            var director = CreateDirector(player, cam, font);
            director.ConfigureHometown(ctrl);
            return director;
        }

        public static StoryDirector AttachDormStreet(DormStreetController ctrl, PhoneOverlayUI phone,
            PlayerExplorer player, Camera cam, TMP_FontAsset font)
        {
            var director = CreateDirector(player, cam, font);
            director.ConfigureDormStreet(ctrl, phone);
            return director;
        }

        public static StoryDirector AttachCampus(Chapter1Controller chapter1,
            CampusExpansionController expansion, CampusMinimapHud minimap,
            PlayerExplorer player, Camera cam, TMP_FontAsset font)
        {
            var director = CreateDirector(player, cam, font);

            var runner = Object.FindAnyObjectByType<DialogueRunner>();
            var vyGo = GameObject.Find("NPC_Vy");
            var tuanGo = GameObject.Find("NPC_Tuan");
            var vy = vyGo != null ? vyGo.GetComponent<NpcInteractable>() : null;
            var tuan = tuanGo != null ? tuanGo.GetComponent<NpcInteractable>() : null;

            var flyover = director.gameObject.AddComponent<CampusFlyoverCamera>();
            flyover.SetFont(font);
            director.ConfigureCampus(chapter1, expansion, minimap, flyover, runner, vy, tuan);
            return director;
        }

        static StoryDirector CreateDirector(PlayerExplorer player, Camera cam, TMP_FontAsset font)
        {
            var go = new GameObject("StoryDirector");
            var card = go.AddComponent<TitleCardUI>();
            card.Initialize(font);
            var monologue = go.AddComponent<InternalMonologueUI>();
            monologue.Initialize(font);

            var beaconGo = new GameObject("StoryGuideBeacon");
            beaconGo.transform.SetParent(go.transform, false);
            var beacon = beaconGo.AddComponent<WorldQuestBeacon>();
            beacon.ConfigureAlwaysVisible(new Vector3(0f, 1.95f, -0.05f), font,
                DormStreetSceneBuilder.EnsureQuestBeaconDiscSprite());

            var director = go.AddComponent<StoryDirector>();
            director.ConfigureShared(player, cam, card, monologue, beacon, font);
            beaconGo.SetActive(false);
            return director;
        }
    }
}
