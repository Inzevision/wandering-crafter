using System;
using UnityEngine;
using UnityEngine.Pool;

namespace WanderingCrafter.Common
{
    /// <summary>
    /// Generic MonoBehaviour pool wrapper around Unity 6's built-in ObjectPool.
    /// 
    /// Usage:
    ///   var pool = new GameObjectPool<DamageNumber>(prefab, parent, capacity: 20);
    ///   var obj  = pool.Get(position);
    ///   pool.Release(obj);
    /// </summary>
    public class GameObjectPool<T> where T : MonoBehaviour, IPoolable
    {
        private readonly ObjectPool<T> _pool;
        private readonly T             _prefab;
        private readonly Transform     _parent;

        public GameObjectPool(T prefab, Transform parent, int defaultCapacity = 10, int maxSize = 100)
        {
            _prefab = prefab;
            _parent = parent;

            _pool = new ObjectPool<T>(
                createFunc:      CreateInstance,
                actionOnGet:     OnGet,
                actionOnRelease: OnRelease,
                actionOnDestroy: OnDestroy,
                collectionCheck: false,
                defaultCapacity: defaultCapacity,
                maxSize:         maxSize
            );
        }

        public T Get(Vector3 position, Quaternion rotation = default)
        {
            var obj = _pool.Get();
            obj.transform.SetPositionAndRotation(position, rotation);
            return obj;
        }

        public void Release(T obj) => _pool.Release(obj);

        // ── Pool Callbacks ───────────────────────────────────────────────────────

        private T CreateInstance()
        {
            var obj = UnityEngine.Object.Instantiate(_prefab, _parent);
            obj.SetPool(() => Release(obj));
            return obj;
        }

        private static void OnGet(T obj)     => obj.gameObject.SetActive(true);
        private static void OnRelease(T obj) => obj.gameObject.SetActive(false);
        private static void OnDestroy(T obj) => UnityEngine.Object.Destroy(obj.gameObject);
    }

    /// <summary>
    /// Implement on any poolable MonoBehaviour to support auto-return.
    /// </summary>
    public interface IPoolable
    {
        void SetPool(Action releaseCallback);
    }
}
