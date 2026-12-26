using NUnit.Framework;
using UnityEngine;

public class TrailBufferTests
{
    const float Dt = 0.02f;

    static TrailBuffer WithGap(float seconds)
    {
        var trail = new TrailBuffer();
        while (trail.Gap < seconds) trail.Record(new TrailSample { cost = Dt });
        return trail;
    }

    static float TimeToCatch(float effort, out int maxCount)
    {
        var trail = WithGap(2.5f);
        float time = 0f;
        maxCount = trail.Count;
        while (trail.Gap > 0f && time < 120f)
        {
            trail.Record(new TrailSample { cost = Dt * effort });
            trail.Advance(Dt * 1.05f);
            time += Dt;
            if (trail.Count > maxCount) maxCount = trail.Count;
        }
        return time;
    }

    [Test] public void Parada_NaoCriaRastro()
    {
        var trail = new TrailBuffer();
        trail.Record(new TrailSample { cost = 0f });
        Assert.AreEqual(0, trail.Count);
    }

    [Test] public void Parada_EhAlcancadaEmCercaDe2s()
        => Assert.AreEqual(2.4f, TimeToCatch(0f, out _), 0.1f);

    [Test] public void Correndo_EhAlcancadaEmCercaDe50s()
        => Assert.AreEqual(50f, TimeToCatch(1f, out _), 2f);

    [Test] public void Fila_NaoCresceSemLimite()
    {
        TimeToCatch(1f, out int maxCount);
        Assert.Less(maxCount, 1024);
    }

    [Test] public void AvancarAlemDoFim_ZeraVantagemSemErro()
    {
        var trail = WithGap(0.5f);
        trail.Advance(10f);
        Assert.AreEqual(0f, trail.Gap);
        Assert.AreEqual(0, trail.Count);
    }

    [Test] public void Limpar_RemoveRastroAntigo()
    {
        var trail = WithGap(2f);
        trail.Clear();
        Assert.AreEqual(0f, trail.Gap);
        Assert.AreEqual(0, trail.Count);
    }

    [Test] public void Fila_TemLimiteDuroMesmoSeOVilaoNaoConsome()
    {
        var trail = new TrailBuffer();
        for (int i = 0; i < TrailBuffer.MaxSamples * 3; i++)
            trail.Record(new TrailSample { cost = Dt, position = new Vector2(i, 0) });
        Assert.AreEqual(TrailBuffer.MaxSamples, trail.Count);
        Assert.AreEqual(TrailBuffer.MaxSamples * Dt, trail.Gap, 0.05f);
    }

    static void Walk(TrailBuffer trail, float fromX, float toX, float step)
    {
        float dir = Mathf.Sign(toX - fromX);
        for (float x = fromX; dir * (toX - x) > 0f; x += dir * step)
            trail.Record(new TrailSample { cost = Dt, position = new Vector2(x, 0) });
    }

    [Test] public void AndarParaTras_NaoEntraNoRastro()
    {
        var trail = new TrailBuffer();
        Walk(trail, 0f, 10f, 0.1f);
        float gapAtFrente = trail.Gap;
        int countAtFrente = trail.Count;
        Walk(trail, 9.8f, 5f, 0.1f);
        Assert.AreEqual(gapAtFrente, trail.Gap, 1e-5f, "recuar não dá vantagem nem rastro novo");
        Assert.AreEqual(countAtFrente, trail.Count);
        Assert.AreEqual(9.9f, trail.At(trail.Count - 1).position.x, 0.01f, "a ponta continua no ponto mais à frente");
    }

    [Test] public void VaiEVolta_DeixaRastroSoDoProgresso()
    {
        var trail = new TrailBuffer();
        Walk(trail, 0f, 10f, 0.1f);
        Walk(trail, 10f, 6f, 0.1f);
        Walk(trail, 6f, 12f, 0.1f);
        float reto = 12f / 0.1f * Dt;
        Assert.AreEqual(reto, trail.Gap, reto * 0.03f, "vai-e-volta vale como um caminho reto");
        for (int i = 1; i < trail.Count; i++)
            Assert.GreaterOrEqual(trail.At(i).position.x, trail.At(i - 1).position.x - TrailBuffer.BackTolerance, "o vilão nunca anda para trás");
    }

    [Test] public void PuloParaTras_NaoEntraNoRastro()
    {
        var trail = new TrailBuffer();
        Walk(trail, 0f, 5f, 0.1f);
        int count = trail.Count;
        for (int i = 1; i <= 20; i++)
            trail.Record(new TrailSample { cost = Dt, position = new Vector2(4.9f - i * 0.1f, Mathf.Sin(i / 20f * Mathf.PI) * 2f) });
        Assert.AreEqual(count, trail.Count);
    }

    [Test] public void SubirNoMesmoLugar_EntraNoRastro()
    {
        var trail = new TrailBuffer();
        Walk(trail, 0f, 2f, 0.1f);
        for (int i = 1; i <= 30; i++)
            trail.Record(new TrailSample { cost = Dt, position = new Vector2(1.9f, i * 0.1f) });
        Assert.AreEqual(3f, trail.At(trail.Count - 1).position.y, 0.01f, "o vilão sobe a escada atrás dela");
    }

    [Test] public void ComecaNoBueiro_IgnoraOQueFicaAtras()
    {
        var trail = new TrailBuffer();
        trail.StartAt(3f);
        Walk(trail, 0f, 6f, 0.1f);
        Assert.GreaterOrEqual(trail.At(0).position.x, 3f - TrailBuffer.BackTolerance, "o rastro começa no bueiro");
        Assert.AreEqual(3f, trail.Gap / Dt * 0.1f, 0.15f, "só os 3 blocos depois do bueiro contam");
    }

    [Test] public void Limpar_EsqueceOBueiro()
    {
        var trail = new TrailBuffer();
        trail.StartAt(10f);
        trail.Clear();
        Walk(trail, 0f, 1f, 0.1f);
        Assert.Greater(trail.Count, 0);
    }

    [Test] public void Vilao_SegueAsPosicoesNaOrdemGravada()
    {
        var trail = new TrailBuffer();
        for (int i = 0; i < 10; i++) trail.Record(new TrailSample { cost = Dt, position = new Vector2(i, 0) });
        trail.Advance(Dt * 0.5f);
        Assert.AreEqual(0f, trail.Current.position.x, "ainda no primeiro trecho");
        trail.Advance(Dt * 3f);
        Assert.AreEqual(2f, trail.Current.position.x, "3 trechos inteiros consumidos, 0,5 do quarto");
    }

    [Test] public void Limpar_ZeraPosicaoAtual()
    {
        var trail = WithGap(1f);
        trail.Advance(0.5f);
        trail.Clear();
        Assert.AreEqual(Vector2.zero, trail.Current.position);
    }

    [Test] public void Vilao_NasceNoPrimeiroPontoMesmoComTrechoLongo()
    {
        var trail = new TrailBuffer();
        trail.Record(new TrailSample { cost = 0.5f, position = new Vector2(7f, 1f) });
        trail.Advance(Dt);
        Assert.AreEqual(new Vector2(7f, 1f), trail.Current.position);
    }
}
