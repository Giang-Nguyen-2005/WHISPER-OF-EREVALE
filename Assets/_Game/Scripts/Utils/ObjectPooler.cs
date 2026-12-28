using System.Collections.Generic;
using UnityEngine;

public class ObjectPooler : MonoBehaviour
{
    public static ObjectPooler Instance;
    [System.Serializable]
    public class Pool
    {
        public string tag;
        public GameObject prefab;
        [Min(0)] public int size;
        [Min(1)] public int maxSize = 256;
    }
    public List<Pool> pools;

    private readonly struct Entry
    {
        public readonly GameObject Object;
        public readonly IPoolable Callback;
        public Entry(GameObject obj)
        {
            Object = obj;
            Callback = obj.GetComponent<IPoolable>();
        }
    }

    private sealed class Bucket
    {
        public readonly Pool settings;
        public readonly List<Entry> objects;
        private int cursor;

        public Bucket(Pool pool)
        {
            settings = pool;
            objects = new List<Entry>(Mathf.Max(0, pool.size));
        }

        public Entry TakeInactive()
        {
            // A full sweep wraps once. Only a destroyed instance requires moving entries.
            for (int left = objects.Count; left > 0; left--)
            {
                if (cursor >= objects.Count) cursor = 0;
                Entry entry = objects[cursor];
                if (entry.Object == null) { objects.RemoveAt(cursor); continue; }
                cursor++;
                if (!entry.Object.activeSelf) return entry;
            }
            return default;
        }

        public void Grow(Entry entry)
        {
            // After a full sweep the new instance belongs at the back of the rotation.
            if (cursor == 0 || cursor >= objects.Count) { objects.Add(entry); cursor = 0; }
            else { objects.Insert(cursor, entry); cursor++; }
        }
    }
    private readonly Dictionary<string, Bucket> buckets = new Dictionary<string, Bucket>();
    private Transform inactiveRoot;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        var staging = new GameObject("Pool creation staging");
        staging.transform.SetParent(transform, false);
        staging.SetActive(false);
        inactiveRoot = staging.transform;
        foreach (Pool pool in pools)
        {
            if (string.IsNullOrEmpty(pool.tag) || pool.prefab == null || buckets.ContainsKey(pool.tag))
            {
                Debug.LogError("Pool needs a unique tag and a prefab.", this);
                continue;
            }
            var bucket = new Bucket(pool);
            buckets.Add(pool.tag, bucket);
            for (int i = 0; i < pool.size; i++) bucket.objects.Add(new Entry(CreateObject(pool)));
        }
    }

    private GameObject CreateObject(Pool pool)
    {
        // Staging under an inactive parent prevents premature OnEnable callbacks.
        GameObject obj = Instantiate(pool.prefab, inactiveRoot);
        obj.SetActive(false);
        obj.transform.SetParent(transform, false);
        return obj;
    }

    public GameObject GetFromPool(string tag, Vector3 position, Quaternion rotation)
    {
        if (string.IsNullOrEmpty(tag) || !buckets.TryGetValue(tag, out Bucket bucket))
        {
            Debug.LogError($"Unknown pool tag: {tag}", this);
            return null;
        }
        Entry entry = bucket.TakeInactive();
        if (entry.Object == null)
        {
            int limit = Mathf.Max(bucket.settings.size, bucket.settings.maxSize > 0 ? bucket.settings.maxSize : 256);
            if (bucket.objects.Count >= limit) return null;
            entry = new Entry(CreateObject(bucket.settings));
            bucket.Grow(entry);
        }
        GameObject available = entry.Object;
        available.transform.SetPositionAndRotation(position, rotation);
        available.SetActive(true); // Awake caches components on an instance's first activation.
        if (entry.Callback is Component component && component != null) entry.Callback.OnSpawn();
        else available.GetComponent<IPoolable>()?.OnSpawn();
        return available;
    }

    public int GetCapacity(string tag) => buckets.TryGetValue(tag, out Bucket b) ? b.objects.Count : 0;
    public int GetActiveCount(string tag)
    {
        if (!buckets.TryGetValue(tag, out Bucket bucket)) return 0;
        int count = 0;
        foreach (var entry in bucket.objects) if (entry.Object != null && entry.Object.activeSelf) count++;
        return count;
    }
    private void OnDestroy() { if (Instance == this) Instance = null; }
}
