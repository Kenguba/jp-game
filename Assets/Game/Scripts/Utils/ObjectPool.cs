using System;
using System.Collections.Generic;
using UnityEngine;

namespace FDSGAME.Utils
{
    /// <summary>
    /// Minimal generic component pool (the popular convention: never
    /// Instantiate/Destroy per-shot objects in gameplay). Objects are created
    /// by the factory, parked under an inactive root, and toggled active.
    /// </summary>
    public class ObjectPool<T> where T : Component
    {
        private readonly Func<T> _factory;
        private readonly Transform _root;
        private readonly Stack<T> _free = new Stack<T>();

        public ObjectPool(Func<T> factory, Transform root)
        {
            _factory = factory;
            _root = root;
        }

        public int FreeCount => _free.Count;

        public void WarmUp(int count)
        {
            for (var i = 0; i < count; i++) Release(_factory());
        }

        public T Get()
        {
            var item = _free.Count > 0 ? _free.Pop() : _factory();
            item.gameObject.SetActive(true);
            return item;
        }

        public void Release(T item)
        {
            if (item == null) return;
            item.gameObject.SetActive(false);
            if (_root != null) item.transform.SetParent(_root, false);
            _free.Push(item);
        }
    }
}
