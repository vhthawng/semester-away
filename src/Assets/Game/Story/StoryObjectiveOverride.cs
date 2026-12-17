using System;
using UnityEngine;

namespace HocKyDauTien.Game.Story
{
    /// <summary>
    /// Single authoritative override for the objective banner during onboarding.
    /// Scene controllers keep writing their own banner text, but read this override first
    /// so three controllers never fight over the same label.
    /// </summary>
    public static class StoryObjectiveOverride
    {
        static string owner = "";
        static string title = "";
        static string detail = "";

        public static event Action Changed;

        public static bool HasOverride => !string.IsNullOrEmpty(owner);
        public static string Owner => owner;
        public static string Title => title;
        public static string Detail => detail;

        public static void Set(string ownerId, string titleText, string detailText)
        {
            if (string.IsNullOrEmpty(ownerId)) return;
            owner = ownerId;
            title = titleText ?? "";
            detail = detailText ?? "";
            Changed?.Invoke();
        }

        public static void Clear(string ownerId)
        {
            if (string.IsNullOrEmpty(ownerId) || owner != ownerId) return;
            ClearAll();
        }

        public static void ClearAll()
        {
            if (!HasOverride) return;
            owner = "";
            title = "";
            detail = "";
            Changed?.Invoke();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            owner = "";
            title = "";
            detail = "";
            Changed = null;
        }
    }
}
