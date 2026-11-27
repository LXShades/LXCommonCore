using System;
using System.Collections.Generic;
using UnityEngine;
using System.Runtime.InteropServices;
using Unity.Scripting.LifecycleManagement;

namespace LX.Common.Core
{
    public class DisposableHashSet<T> : IDisposable
    {
        public HashSet<T> set = new();

        public static DisposableHashSet<T> Create() => DisposablePool<DisposableHashSet<T>>.RentNewOrExistingInstance<DisposableHashSet<T>>();

        public void Dispose()
        {
            set.Clear();
            DisposablePool<DisposableHashSet<T>>.NotifyInstanceDisposed(this);
        }
    }

    public class DisposableDictionary<TKey, TValue> : IDisposable
    {
        public Dictionary<TKey, TValue> dict = new();

        public static DisposableDictionary<TKey, TValue> Create() => DisposablePool<DisposableDictionary<TKey, TValue>>.RentNewOrExistingInstance<DisposableDictionary<TKey, TValue>>();

        public void Dispose()
        {
            dict.Clear();
            DisposablePool<DisposableDictionary<TKey, TValue>>.NotifyInstanceDisposed(this);
        }
    }

    public class DisposableList<T> : IDisposable
    {
        public List<T> list = new();

        public static DisposableList<T> Create()
        {
            DisposableList<T> list = DisposablePool<DisposableList<T>>.RentExistingInstance();
            if (list == null)
                return DisposablePool<DisposableList<T>>.RentNewInstance(new DisposableList<T>());
            return list;
        }

        public void Dispose()
        {
            list.Clear();
            DisposablePool<DisposableList<T>>.NotifyInstanceDisposed(this);
        }
    }

    public class DisposableArray
    {
    }

    [NoAutoStaticsCleanup]
    public class DisposableArray<T> : DisposableArray, IDisposable
    {
        protected static Dictionary<int, List<DisposableArray<T>>> arraysByTypeAndSize = new();

        private static List<GCHandle> arraysPendingDispose = new();

        private static StaticIniter staticIniter = new(() =>
        {
            arraysByTypeAndSize = new();
            arraysPendingDispose = new();
        });

        public readonly T[] value;

        private const int kDefaultPoolCapacity = 4;

        /// <summary>
        /// Retrieves an uninitialized array of the given size from the pool
        /// </summary>
        public static DisposableArray<T> Create(int size)
        {
            List<DisposableArray<T>> arrays;
            if (!arraysByTypeAndSize.TryGetValue(size, out arrays))
            {
                arrays = new List<DisposableArray<T>>();
                arrays.Capacity = kDefaultPoolCapacity;
                arraysByTypeAndSize.Add(size, arrays);
            }

            // Find an existing array first
            if (arrays.Count > 0)
            {
                DisposableArray<T> arrayToReturn = arrays[arrays.Count - 1];

                arrays.RemoveAt(arrays.Count - 1);

                GCHandle gcHandle = GCHandle.Alloc(arrayToReturn, GCHandleType.Weak);
                arraysPendingDispose.Add(gcHandle);
                return arrays[arrays.Count - 1];
            }

            // Create a new one if all pooled arrays are in use
            DisposableArray<T> newArray = new(size);
            WeakReference<DisposableArray<T>> newWeakRef = new(newArray);
            arrays.Add(newArray);
            return newArray;
        }

        internal DisposableArray(int size)
        {
            value = new T[size];
        }

        public void Dispose()
        {
            int undisposedInstances = arraysPendingDispose.FindIndex(x => x.IsAllocated == false);

            if (undisposedInstances >= 0)
            {
                Debug.LogError("A DisposableArray exists that was not properly disposed. You should use the 'using' statement when allocating a DisposableArray.");

                arraysPendingDispose.RemoveAll(x =>
                {
                    if (x.IsAllocated == false)
                    {
                        x.Free();
                        return true;
                    }
                    return false;
                });
            }

            using var removeThis = DisposablePredicate.Create((GCHandle x, DisposableArray<T> y) => x.Target == y, this);
            arraysPendingDispose.RemoveAll(removeThis);
            arraysByTypeAndSize[value.Length].Add(this);
        }
    }
}
