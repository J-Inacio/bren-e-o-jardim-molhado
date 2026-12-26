using System;
using System.IO;
using UnityEditor;
using UnityEngine;

public static class SfxGenerator
{
    const int Rate = 22050;

    [MenuItem("Bren/Áudio/Gerar efeitos por código")]
    public static void Generate()
    {
        Write("golpe_erro", Whoosh());
        Write("golpe_acerto", Thump());
        Write("respingo", Splash());
        Write("passo", Peak(Step(), 0.22f));
        Write("escada", Peak(Rung(), 0.25f));
        Write("lama", Peak(Squelch(), 0.4f));
        Write("guarda_chuva", Peak(UmbrellaOpen(), 0.5f));
        Write("bueiro", Peak(DrainScrape(), 0.7f));
        Write("bolinhas", Peak(MarbleRoll(), 0.55f));
        Write("selecao", Peak(Tick(), 0.2f));
        Write("sapo", Peak(Croak(), 0.3f));
        Write("mergulho", Peak(DiveWind(), 0.4f));
        Write("folha", Peak(LeafLand(), 0.35f));
        Write("folha_afunda", Peak(LeafSink(), 0.4f));
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        Debug.Log("Áudio: 14 efeitos gerados.");
    }

    static float[] Whoosh()
    {
        var rng = new System.Random(7);
        int n = (int)(Rate * 0.16f);
        var s = new float[n];
        float low = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)n;
            float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
            float k = Mathf.Lerp(0.08f, 0.45f, t);
            low += k * (noise - low);
            float env = Mathf.Sin(Mathf.PI * t);
            s[i] = low * env * 0.9f;
        }
        return s;
    }

    static float[] Thump()
    {
        var rng = new System.Random(3);
        int n = (int)(Rate * 0.14f);
        var s = new float[n];
        double phase = 0.0;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)n;
            float freq = Mathf.Lerp(170f, 55f, t);
            phase += 2.0 * Math.PI * freq / Rate;
            float body = (float)Math.Sin(phase) * Mathf.Exp(-5f * t);
            float click = i < Rate * 0.012f ? (float)(rng.NextDouble() * 2.0 - 1.0) * (1f - i / (Rate * 0.012f)) : 0f;
            s[i] = Mathf.Clamp(body * 0.85f + click * 0.5f, -1f, 1f);
        }
        return s;
    }

    static float[] Splash()
    {
        var rng = new System.Random(11);
        int n = (int)(Rate * 0.42f);
        var s = new float[n];
        float low = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)Rate;
            low += 0.22f * ((float)(rng.NextDouble() * 2.0 - 1.0) - low);
            s[i] = low * Mathf.Min(1f, t / 0.008f) * Mathf.Exp(-14f * t) * 1.2f;
        }
        // The drops are what stands out over the rain, which is also a hiss.
        Drop(s, 0.02f, 380f, 0.6f);
        Drop(s, 0.14f, 620f, 0.5f);
        Drop(s, 0.25f, 840f, 0.4f);
        return s;
    }

    static void Drop(float[] s, float start, float freq, float volume)
    {
        double phase = 0.0;
        int first = (int)(start * Rate), length = (int)(0.09f * Rate);
        for (int i = 0; i < length && first + i < s.Length; i++)
        {
            float t = i / (float)length;
            phase += 2.0 * Math.PI * freq * (1f + 0.5f * t) / Rate;
            s[first + i] += (float)Math.Sin(phase) * Mathf.Sin(Mathf.PI * t) * volume;
        }
    }

    static float[] Seconds(float seconds) => new float[(int)(Rate * seconds)];
    static float Noise(System.Random rng) => (float)(rng.NextDouble() * 2.0 - 1.0);
    static float Sine(ref double phase, float freq)
    {
        phase += 2.0 * Math.PI * freq / Rate;
        return (float)Math.Sin(phase);
    }

    // Smoothed ends so the sound does not click.
    static float[] Peak(float[] s, float peak)
    {
        int edge = Rate / 500;
        float max = 0f;
        for (int i = 0; i < s.Length; i++)
        {
            s[i] *= Mathf.Min(1f, Mathf.Min(i, s.Length - 1 - i) / (float)edge);
            max = Mathf.Max(max, Mathf.Abs(s[i]));
        }
        for (int i = 0; i < s.Length; i++) s[i] *= peak / max;
        return s;
    }

    static float[] Step()
    {
        var rng = new System.Random(21);
        float[] s = Seconds(0.09f);
        double phase = 0.0;
        float low = 0f;
        for (int i = 0; i < s.Length; i++)
        {
            float t = i / (float)s.Length;
            low += 0.35f * (Noise(rng) - low);
            s[i] = Sine(ref phase, Mathf.Lerp(130f, 75f, t)) * Mathf.Exp(-6f * t) + low * Mathf.Exp(-9f * t) * 0.8f;
        }
        return s;
    }

    static float[] Rung()
    {
        float[] s = Seconds(0.08f);
        double a = 0.0, b = 0.0;
        for (int i = 0; i < s.Length; i++)
        {
            float t = i / (float)s.Length;
            s[i] = (Sine(ref a, 310f) + 0.5f * Sine(ref b, 745f)) * Mathf.Exp(-8f * t);
        }
        return s;
    }

    static float[] Squelch()
    {
        var rng = new System.Random(23);
        float[] s = Seconds(0.2f);
        double phase = 0.0;
        float low = 0f;
        for (int i = 0; i < s.Length; i++)
        {
            float t = i / (float)s.Length;
            low += 0.12f * (Noise(rng) - low);
            float bubble = 0.6f + 0.4f * Mathf.Sin(2f * Mathf.PI * 28f * t * 0.2f);
            s[i] = (low * 2f + 0.5f * Sine(ref phase, Mathf.Lerp(120f, 270f, t * t))) * bubble * Mathf.Sin(Mathf.PI * Mathf.Sqrt(t));
        }
        return s;
    }

    static float[] UmbrellaOpen()
    {
        var rng = new System.Random(24);
        float[] s = Seconds(0.22f);
        double phase = 0.0;
        float low = 0f;
        for (int i = 0; i < s.Length; i++)
        {
            float t = i / (float)Rate;
            low += Mathf.Lerp(0.1f, 0.5f, t / 0.07f) * (Noise(rng) - low);
            float cloth = t < 0.07f ? t / 0.07f * 0.5f : Mathf.Exp(-22f * (t - 0.07f));
            float pop = t < 0.07f ? 0f : Sine(ref phase, 150f - 300f * (t - 0.07f)) * Mathf.Exp(-26f * (t - 0.07f));
            s[i] = low * cloth + pop * 0.9f;
        }
        return s;
    }

    static float[] DrainScrape()
    {
        var rng = new System.Random(25);
        float[] s = Seconds(1f);
        float[] freqs = { 183f, 296f, 467f, 731f };   // Not multiples, so it sounds like metal instead of a note.
        var drag = new double[4];
        var clank = new double[4];
        float rough = 0f, low = 0f;
        for (int i = 0; i < s.Length; i++)
        {
            float t = i / (float)Rate;
            rough += 0.004f * (Noise(rng) - rough);
            low += 0.3f * (Noise(rng) - low);
            float grip = Mathf.Clamp01(0.35f + rough * 9f) * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 0.75f));
            float hit = t < 0.72f ? 0f : Mathf.Exp(-13f * (t - 0.72f));
            for (int k = 0; k < freqs.Length; k++)
            {
                s[i] += Sine(ref drag[k], freqs[k] * (1f + 0.04f * t)) * grip * 0.18f;
                if (hit > 0f) s[i] += Sine(ref clank[k], freqs[k] * 1.5f) * hit * 0.22f;
            }
            s[i] += low * grip * 0.5f;
        }
        return s;
    }

    static float[] MarbleRoll()
    {
        var rng = new System.Random(26);
        float[] s = Seconds(0.5f);
        float at = 0f, gap = 0.09f;
        for (int hit = 0; hit < 8; hit++)
        {
            float freq = 1700f + (float)rng.NextDouble() * 1300f, volume = 1f - hit * 0.09f;
            double phase = 0.0;
            for (int i = (int)(at * Rate); i < s.Length; i++)
            {
                float t = i / (float)Rate - at;
                if (t > 0.08f) break;
                s[i] += Sine(ref phase, freq) * Mathf.Exp(-65f * t) * volume;
            }
            at += gap;
            gap *= 0.82f;
        }
        return s;
    }

    static float[] Tick()
    {
        float[] s = Seconds(0.05f);
        double phase = 0.0;
        for (int i = 0; i < s.Length; i++)
        {
            float t = i / (float)s.Length;
            s[i] = Sine(ref phase, Mathf.Lerp(620f, 930f, t)) * Mathf.Exp(-4f * t);
        }
        return s;
    }

    static float[] Croak()
    {
        float[] s = Seconds(0.2f);
        double phase = 0.0;
        for (int i = 0; i < s.Length; i++)
        {
            float t = i / (float)Rate;
            bool second = t > 0.09f;
            float local = second ? (t - 0.09f) / 0.11f : t / 0.08f;
            float tone = Sine(ref phase, second ? 205f : 160f);
            float rattle = 0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * 48f * t);
            s[i] = Mathf.Clamp(tone * 2f, -1f, 1f) * rattle * Mathf.Sin(Mathf.PI * Mathf.Clamp01(local));
        }
        return s;
    }

    static float[] DiveWind()
    {
        var rng = new System.Random(29);
        float[] s = Seconds(0.32f);
        double phase = 0.0;
        float low = 0f;
        for (int i = 0; i < s.Length; i++)
        {
            float t = i / (float)s.Length;
            low += Mathf.Lerp(0.4f, 0.08f, t) * (Noise(rng) - low);
            s[i] = (low + 0.25f * Sine(ref phase, Mathf.Lerp(820f, 280f, t))) * Mathf.Sin(Mathf.PI * Mathf.Sqrt(t));
        }
        return s;
    }

    static float[] LeafLand()
    {
        float[] s = Seconds(0.28f);
        double phase = 0.0;
        for (int i = 0; i < s.Length; i++)
        {
            float t = i / (float)Rate;
            s[i] = Sine(ref phase, 190f - 260f * t) * Mathf.Exp(-20f * t);
        }
        Drop(s, 0.06f, 520f, 0.35f);
        Drop(s, 0.16f, 700f, 0.25f);
        return s;
    }

    static float[] LeafSink()
    {
        float[] s = Seconds(0.6f);
        for (int k = 0; k < 6; k++) Drop(s, 0.08f * k, 460f - 50f * k, 0.6f - 0.06f * k);
        return s;
    }

    static void Write(string name, float[] samples)
    {
        string path = $"{AudioImport.Folder}/{name}.wav";
        using (var w = new BinaryWriter(File.Create(path)))
        {
            int bytes = samples.Length * 2;
            w.Write(new[] { 'R', 'I', 'F', 'F' }); w.Write(36 + bytes);
            w.Write(new[] { 'W', 'A', 'V', 'E' });
            w.Write(new[] { 'f', 'm', 't', ' ' }); w.Write(16); w.Write((short)1); w.Write((short)1);
            w.Write(Rate); w.Write(Rate * 2); w.Write((short)2); w.Write((short)16);
            w.Write(new[] { 'd', 'a', 't', 'a' }); w.Write(bytes);
            foreach (float f in samples) w.Write((short)(Mathf.Clamp(f, -1f, 1f) * short.MaxValue));
        }
    }
}
