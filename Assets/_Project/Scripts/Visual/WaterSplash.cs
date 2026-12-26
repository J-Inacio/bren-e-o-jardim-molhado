using System;
using UnityEngine;

public class WaterSplash : MonoBehaviour
{
    const float FrameTime = 0.09f, Gravity = 32f;

    static readonly Vector2[] Launch =
    {
        new Vector2(-2.6f, 6.4f), new Vector2(2.9f, 6f), new Vector2(-4.6f, 4.4f),
        new Vector2(4.9f, 4.8f), new Vector2(-3.6f, 3.4f), new Vector2(3.8f, 5.6f),
    };

    SpriteRenderer splash;
    SpriteRenderer[] drops;
    Sprite[] frames;
    Action<WaterSplash> release;
    float time;
    int shown;

    public void Setup(Sprite[] splashFrames, Sprite bigDrop, Sprite smallDrop, int sortingOrder, Action<WaterSplash> releaseCallback)
    {
        frames = splashFrames;
        release = releaseCallback;
        splash = gameObject.AddComponent<SpriteRenderer>();
        splash.sortingOrder = sortingOrder;
        drops = new SpriteRenderer[Launch.Length];
        for (int i = 0; i < drops.Length; i++)
        {
            var go = new GameObject("Gota");
            go.transform.SetParent(transform, false);
            drops[i] = go.AddComponent<SpriteRenderer>();
            drops[i].sprite = i < 2 ? bigDrop : smallDrop;
            drops[i].sortingOrder = sortingOrder;
        }
    }

    public void Play(Vector2 ground)
    {
        transform.position = ground;
        time = 0f;
        shown = -1;
        Show();
    }

    void Update()
    {
        time += Time.deltaTime;
        if (time >= FrameTime * frames.Length) { release(this); return; }
        Show();
    }

    void Show()
    {
        int index = (int)(time / FrameTime);
        if (index != shown) { shown = index; splash.sprite = frames[index]; }
        for (int i = 0; i < drops.Length; i++)
        {
            float y = Launch[i].y * time - 0.5f * Gravity * time * time;
            drops[i].enabled = y >= 0f;
            drops[i].transform.localPosition = new Vector3(Launch[i].x * time, y, 0f);
        }
    }
}
