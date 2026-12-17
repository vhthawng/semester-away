using System;
using UnityEngine;

namespace HocKyDauTien.Game.Core
{
    public enum InputContext
    {
        Exploration,
        Dialogue,
        Journal,
        Pause,
        MinigameMove,
        MinigameUI,
        TextInput,
        Cutscene
    }

    /// <summary>
    /// Coordinates active input context so UI overlays (Dialogue, Journal, Pause, TextInput)
    /// cleanly block world movement and interaction bleed-through.
    /// </summary>
    public static class InputContextManager
    {
        static InputContext current = InputContext.Exploration;

        public static InputContext Current => current;
        public static int LastChangedFrame { get; private set; } = -1;

        public static bool CanMove => current == InputContext.Exploration || current == InputContext.MinigameMove;
        public static bool CanInteract => current == InputContext.Exploration;
        public static bool CanToggleJournal => current == InputContext.Exploration || current == InputContext.Journal;

        public static event Action<InputContext, InputContext> OnContextChanged;

        public static void SetContext(InputContext next)
        {
            if (current == next) return;
            var prev = current;
            current = next;
            LastChangedFrame = Time.frameCount;
            OnContextChanged?.Invoke(prev, next);
        }

        public static void ResetToExploration()
        {
            SetContext(InputContext.Exploration);
        }
    }
}
