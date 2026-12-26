using NUnit.Framework;

public class HouseEndingTimingTests
{
    [Test] public void VilaoColado_BolhaFechaNaHora_EDepressa()
    {
        float arrival = HouseEndingTiming.Arrival(0.1f, 0.22f);
        Assert.AreEqual(0f, arrival, "ele já está na borda");
        Assert.IsTrue(HouseEndingTiming.BubbleStarts(0f, false, arrival), "não espera a porta");
        Assert.AreEqual(HouseEndingTiming.FastGrowSeconds, HouseEndingTiming.Grow(arrival));
    }

    [Test] public void VilaoPerto_BolhaFechaExatamenteQuandoEleChega()
    {
        float arrival = HouseEndingTiming.Arrival(1.72f, 0.22f), grow = HouseEndingTiming.Grow(arrival);
        Assert.AreEqual(1.5f, arrival, 0.001f);
        Assert.IsFalse(HouseEndingTiming.BubbleStarts(arrival - grow - 0.05f, false, arrival));
        Assert.IsTrue(HouseEndingTiming.BubbleStarts(arrival - grow + 0.001f, false, arrival));
    }

    [Test] public void VilaoLonge_AceleraParaNaoDeixarACenaParada()
    {
        float gap = 8f, inside = 0.22f, rate = HouseEndingTiming.RunRate(gap, inside);
        Assert.AreEqual(HouseEndingTiming.LatestArrival, HouseEndingTiming.Arrival(gap, inside));
        Assert.AreEqual(HouseEndingTiming.LatestArrival, (gap - inside) / rate, 0.001f);
        Assert.AreEqual(1f, HouseEndingTiming.RunRate(1f, inside), "perto, mantém o passo");
        Assert.IsTrue(HouseEndingTiming.BubbleStarts(1f, true, HouseEndingTiming.LatestArrival), "a porta fechou: a bolha nasce");
    }

    [Test] public void Quadro_ParaNoUltimo()
    {
        Assert.AreEqual(0, HouseEndingTiming.Frame(0f, 0.08f, 9));
        Assert.AreEqual(2, HouseEndingTiming.Frame(0.17f, 0.08f, 9));
        Assert.AreEqual(8, HouseEndingTiming.Frame(5f, 0.08f, 9));
    }

    [Test] public void Relogio_ParaNaChegada()
    {
        var s = new PlayerStats();
        s.AddTime(10f);
        s.Finish();
        s.AddTime(5f);
        Assert.AreEqual(10f, s.PlaySeconds);
        s.Reset();
        s.AddTime(1f);
        Assert.AreEqual(1f, s.PlaySeconds, "partida nova volta a contar");
    }
}
