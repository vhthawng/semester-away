using System;
using System.Collections.Generic;
using UnityEngine;

namespace HocKyDauTien.Game.Minigames.PersonA
{
    /// <summary>
    /// Zero-GC lightweight UI pool for spawning/recycling rhythm notes (Q3), floating popups,
    /// and particles inside minigame stages without repeated Instantiate/Destroy spikes.
    /// </summary>
    public sealed class LightweightUiPool<T> where T : Component
    {
        readonly Stack<T> inactive = new Stack<T>(32);
        readonly List<T> active = new List<T>(32);
        readonly Func<Transform, T> factory;
        readonly Transform container;

        public IReadOnlyList<T> ActiveItems => active;

        public LightweightUiPool(Transform parentContainer, Func<Transform, T> createFunc, int prewarmCount = 0)
        {
            container = parentContainer;
            factory = createFunc;
            for (int i = 0; i < prewarmCount; i++)
            {
                var item = factory(container);
                if (item != null)
                {
                    item.gameObject.SetActive(false);
                    inactive.Push(item);
                }
            }
        }

        public T Rent()
        {
            T item = inactive.Count > 0 ? inactive.Pop() : factory(container);
            if (item == null) return null;
            item.gameObject.SetActive(true);
            active.Add(item);
            return item;
        }

        public void Return(T item)
        {
            if (item == null) return;
            if (active.Remove(item))
            {
                item.gameObject.SetActive(false);
                inactive.Push(item);
            }
        }

        public void ReturnAll()
        {
            for (int i = active.Count - 1; i >= 0; i--)
            {
                var item = active[i];
                if (item != null)
                {
                    item.gameObject.SetActive(false);
                    inactive.Push(item);
                }
            }
            active.Clear();
        }
    }
}
