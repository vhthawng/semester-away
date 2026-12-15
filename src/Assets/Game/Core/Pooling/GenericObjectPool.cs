using System;
using System.Collections.Generic;
using UnityEngine;

namespace HocKyDauTien.Game.Core.Pooling
{
    /// <summary>
    /// Reusable Component Object Pool avoiding runtime Instantiate/Destroy GC spikes
    /// across minigames (Q3 rhythm notes, Q5/Q6 student crowds, Q7 bus obstacles, VFX).
    /// </summary>
    public sealed class GenericObjectPool<T> where T : Component
    {
        readonly Func<T> factory;
        readonly Transform container;
        readonly Action<T> onGet;
        readonly Action<T> onRelease;
        readonly Stack<T> inactive = new Stack<T>();
        readonly HashSet<T> active = new HashSet<T>();

        public int ActiveCount => active.Count;
        public int InactiveCount => inactive.Count;
        public int TotalCount => active.Count + inactive.Count;

        public GenericObjectPool(
            Func<T> factory,
            Transform container = null,
            int prewarmCount = 0,
            Action<T> onGet = null,
            Action<T> onRelease = null)
        {
            this.factory = factory ?? throw new ArgumentNullException(nameof(factory));
            this.container = container;
            this.onGet = onGet;
            this.onRelease = onRelease;

            if (prewarmCount > 0)
                Prewarm(prewarmCount);
        }

        public GenericObjectPool(
            T prefab,
            Transform container = null,
            int prewarmCount = 0,
            Action<T> onGet = null,
            Action<T> onRelease = null)
        {
            if (prefab == null) throw new ArgumentNullException(nameof(prefab));
            this.container = container;
            this.onGet = onGet;
            this.onRelease = onRelease;
            factory = () => UnityEngine.Object.Instantiate(prefab, container);

            if (prewarmCount > 0)
                Prewarm(prewarmCount);
        }

        public void Prewarm(int count)
        {
            for (int i = 0; i < count; i++)
            {
                var item = CreateInstance();
                if (item != null)
                    inactive.Push(item);
            }
        }

        public T Get()
        {
            T item = null;
            while (inactive.Count > 0)
            {
                var candidate = inactive.Pop();
                if (candidate != null)
                {
                    item = candidate;
                    break;
                }
            }

            if (item == null)
                item = CreateInstance();

            if (item == null) return null;

            active.Add(item);
            item.gameObject.SetActive(true);
            onGet?.Invoke(item);
            return item;
        }

        public void Release(T item)
        {
            if (item == null) return;
            if (!active.Remove(item)) return;

            onRelease?.Invoke(item);
            item.gameObject.SetActive(false);
            if (container != null && item.transform.parent != container)
                item.transform.SetParent(container, false);
            inactive.Push(item);
        }

        public void ReleaseAll()
        {
            if (active.Count == 0) return;
            var snapshot = new List<T>(active);
            for (int i = 0; i < snapshot.Count; i++)
                Release(snapshot[i]);
        }

        public void Clear()
        {
            foreach (var item in active)
                DestroySafely(item);
            active.Clear();

            while (inactive.Count > 0)
                DestroySafely(inactive.Pop());
        }

        T CreateInstance()
        {
            var item = factory();
            if (item == null) return null;

            if (container != null && item.transform.parent != container)
                item.transform.SetParent(container, false);
            item.gameObject.SetActive(false);
            return item;
        }

        static void DestroySafely(T item)
        {
            if (item == null) return;
            if (Application.isPlaying)
                UnityEngine.Object.Destroy(item.gameObject);
            else
                UnityEngine.Object.DestroyImmediate(item.gameObject);
        }
    }
}
