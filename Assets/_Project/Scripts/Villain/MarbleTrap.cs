using System;
using UnityEngine;

public class MarbleTrap : MonoBehaviour
{
    float factor = 0.7f;
    float duration = 2f;
    Action<MarbleTrap> release;

    public void Setup(float factor, float duration, Action<MarbleTrap> release)
    {
        this.factor = factor;
        this.duration = duration;
        this.release = release;
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.TryGetComponent(out EnemyHealth enemy))
        {
            if (enemy.Defeated) return;
            enemy.Defeat();
            release?.Invoke(this);
            return;
        }
        if (!other.TryGetComponent(out ShadowStalker stalker) || !stalker.IsHunting) return;
        stalker.ApplyEffect(factor, duration);
        release?.Invoke(this);
    }
}
