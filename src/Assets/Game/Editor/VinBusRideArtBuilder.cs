using HocKyDauTien.Game.Story;
using UnityEditor;
using UnityEngine;

namespace HocKyDauTien.Game.Editor
{
    /// <summary>
    /// Creates/updates Resources/Cutscenes/VinBusRide/VinBusRideArt.asset that the VinBus 08 ride
    /// cutscene loads at runtime, after re-importing the 32-bit Hi-Bit layers with the project rules.
    /// </summary>
    public static class VinBusRideArtBuilder
    {
        const string RideFolder = "Assets/Game/Resources/Cutscenes/VinBusRide/";
        const string AssetPath = RideFolder + "VinBusRideArt.asset";
        const string DormArt = "Assets/Game/Art/DormStreet/";

        [MenuItem("Học Kỳ Đầu Tiên/14 - Build VinBus Ride Cutscene Art")]
        public static void BuildFromMenu() => Build();

        public static void BuildBatch()
        {
            bool ok = Build();
            EditorApplication.Exit(ok ? 0 : 1);
        }

        public static bool Build()
        {
            foreach (var file in new[]
            {
                "clouds", "skyline-far", "roadside-trees", "sidewalk", "road",
                "nvh-sinh-vien", "dh-nhan-van", "dh-bach-khoa", "dh-uit"
            })
            {
                AssetDatabase.ImportAsset(RideFolder + file + ".png", ImportAssetOptions.ForceUpdate);
            }
            AssetDatabase.ImportAsset("Assets/Game/Art/Campus/bus-shelter-hcmc-back.png", ImportAssetOptions.ForceUpdate);

            var set = AssetDatabase.LoadAssetAtPath<VinBusRideArtSet>(AssetPath);
            if (set == null)
            {
                set = ScriptableObject.CreateInstance<VinBusRideArtSet>();
                AssetDatabase.CreateAsset(set, AssetPath);
            }

            set.clouds = Load(RideFolder + "clouds.png");
            set.skyline = Load(RideFolder + "skyline-far.png");
            set.roadsideTrees = Load(RideFolder + "roadside-trees.png");
            set.sidewalk = Load(RideFolder + "sidewalk.png");
            set.road = Load(RideFolder + "road.png");
            set.nhaVanHoaSinhVien = Load(RideFolder + "nvh-sinh-vien.png");
            set.dhNhanVan = Load(RideFolder + "dh-nhan-van.png");
            set.dhBachKhoa = Load(RideFolder + "dh-bach-khoa.png");
            set.dhUit = Load(RideFolder + "dh-uit.png");
            set.campusGate = Load("Assets/CampusPrototype/Art/cong-truong-v1.png");
            set.dormHouse = Load(DormArt + "dorm-building-hcmc.png");
            set.busBody = Load(DormArt + "vinbus-body.png");
            set.busWheel = Load(DormArt + "vinbus-wheel.png");

            EditorUtility.SetDirty(set);
            AssetDatabase.SaveAssets();

            bool ok = set.IsComplete;
            Debug.Log(ok ? "VINBUS_RIDE_ART_OK" : "VINBUS_RIDE_ART_INCOMPLETE");
            return ok;
        }

        static Sprite Load(string path)
        {
            var sp = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sp == null) Debug.LogWarning("[VinBusRideArtBuilder] Missing sprite: " + path);
            return sp;
        }
    }
}
