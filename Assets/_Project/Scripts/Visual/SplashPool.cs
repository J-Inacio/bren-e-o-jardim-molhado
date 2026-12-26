using System;
using UnityEngine;
using UnityEngine.Pool;

// Created once and reused so nothing is instantiated mid-level.
public class SplashPool : MonoBehaviour
{
    const int Warm = 3, Max = 6, SortingOrder = 3;

    [SerializeField] Sprite[] splashFrames;
    [SerializeField] Sprite bigDrop, smallDrop;

    ObjectPool<WaterSplash> pool;
    Action<WaterSplash> releaseCallback;

    void Awake()
    {
        if (splashFrames == null || splashFrames.Length == 0 || bigDrop == null || smallDrop == null)
        {
            Debug.LogError($"{name}: SplashPool sem os sprites do respingo.", this);
            enabled = false;
            return;
        }
        releaseCallback = s => pool.Release(s);
        pool = new ObjectPool<WaterSplash>(Create, s => s.gameObject.SetActive(true), s => s.gameObject.SetActive(false), DestroySplash, false, Warm, Max);
        var warm = new WaterSplash[Warm];
        for (int i = 0; i < Warm; i++) warm[i] = pool.Get();
        for (int i = 0; i < Warm; i++) pool.Release(warm[i]);
    }

    void OnDestroy() { pool?.Dispose(); }

    // On scene close the splashes are already destroyed: never touch dead objects.
    static void DestroySplash(WaterSplash s)
    {
        if (s != null) Destroy(s.gameObject);
    }

    WaterSplash Create()
    {
        var go = new GameObject("Respingo");
        go.SetActive(false);
        go.transform.SetParent(transform, false);
        var s = go.AddComponent<WaterSplash>();
        s.Setup(splashFrames, bigDrop, smallDrop, SortingOrder, releaseCallback);
        return s;
    }

    public void Play(Vector2 ground)
    {
        if (pool == null) return;
        pool.Get().Play(ground);
        if (AudioManager.Instance != null) AudioManager.Instance.Play(Sfx.Splash);
    }
}
