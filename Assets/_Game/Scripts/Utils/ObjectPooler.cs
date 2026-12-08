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

    private class Bucket
    {
        public Pool settings;
        public readonly Queue<GameObject> objects = new Queue<GameObject>();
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
            var bucket = new Bucket { settings = pool };
            buckets.Add(pool.tag, bucket);
            for (int i = 0; i < pool.size; i++) bucket.objects.Enqueue(CreateObject(pool));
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
        GameObject available = null;
        int count = bucket.objects.Count;
        for (int i = 0; i < count; i++)
        {
            GameObject candidate = bucket.objects.Dequeue();
            if (candidate == null) continue;
            bucket.objects.Enqueue(candidate);
            if (!candidate.activeSelf) { available = candidate; break; }
        }
        if (available == null)
        {
            int limit = Mathf.Max(bucket.settings.size, bucket.settings.maxSize > 0 ? bucket.settings.maxSize : 256);
            if (bucket.objects.Count >= limit) return null;
            available = CreateObject(bucket.settings);
            bucket.objects.Enqueue(available);
        }
        available.transform.SetPositionAndRotation(position, rotation);
        available.SetActive(true); // Awake caches components on an instance's first activation.
        available.GetComponent<IPoolable>()?.OnSpawn();
        return available;
    }

    public int GetCapacity(string tag) => buckets.TryGetValue(tag, out Bucket b) ? b.objects.Count : 0;
    public int GetActiveCount(string tag)
    {
        if (!buckets.TryGetValue(tag, out Bucket bucket)) return 0;
        int count = 0;
        foreach (GameObject obj in bucket.objects) if (obj != null && obj.activeSelf) count++;
        return count;
    }
    private void OnDestroy() { if (Instance == this) Instance = null; }
}
