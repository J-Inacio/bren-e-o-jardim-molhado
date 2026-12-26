using NUnit.Framework;

public class DrainEmergeTests
{
    const float Dt = 0.02f;

    static void Run(DrainEmerge e, float seconds)
    {
        for (int i = 0; i < (int)(seconds / Dt + 0.5f); i++) e.Tick(Dt);
    }

    [Test] public void PertoDoBueiro_ContinuaEscondido()
    {
        var e = new DrainEmerge();
        Assert.IsFalse(e.TryStart(0.3f, 1f, 3f));
        Run(e, 10f);
        Assert.AreEqual(DrainEmerge.Phase.Hidden, e.Current);
    }

    [Test] public void SoFicaForaQuandoOTempoDoClipeAcaba()
    {
        var e = new DrainEmerge();
        Assert.IsTrue(e.TryStart(1f, 1f, 3f));
        Run(e, 2.9f);
        Assert.AreEqual(DrainEmerge.Phase.Emerging, e.Current);
        Run(e, 0.2f);
        Assert.AreEqual(DrainEmerge.Phase.Out, e.Current);
    }

    [Test] public void ComecarDeNovo_NaoReiniciaASaida()
    {
        var e = new DrainEmerge();
        e.TryStart(2f, 1f, 3f);
        Run(e, 2f);
        Assert.IsFalse(e.TryStart(9f, 1f, 3f));
        Run(e, 1.1f);
        Assert.AreEqual(DrainEmerge.Phase.Out, e.Current);
    }

    [Test] public void TempoFora_SoContaDepoisDaSaida_EZeraNoReset()
    {
        var e = new DrainEmerge();
        e.TryStart(1f, 1f, 3f);
        Run(e, 2.9f);
        Assert.AreEqual(0f, e.OutTime, "saindo ainda não conta");
        Run(e, 1.1f);
        Assert.AreEqual(1f, e.OutTime, 0.05f);
        e.Reset();
        Assert.AreEqual(0f, e.OutTime);
    }

    [Test] public void Reset_NoMeioDaSaida_VoltaAoInicio()
    {
        var e = new DrainEmerge();
        e.TryStart(2f, 1f, 3f);
        Run(e, 1.5f);
        e.Reset();
        Assert.AreEqual(DrainEmerge.Phase.Hidden, e.Current);
        Assert.IsTrue(e.TryStart(2f, 1f, 3f));
        Run(e, 2.9f);
        Assert.AreEqual(DrainEmerge.Phase.Emerging, e.Current, "a saída nova dura o clipe inteiro");
    }
}
