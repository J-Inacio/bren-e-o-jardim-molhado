using NUnit.Framework;

public class LilyPadMotionTests
{
    const float Dt = 0.02f;
    const float Water = -0.4f;

    [Test]
    public void Pouso_BalancaParaBaixoEParaCima_SemTocarNaAgua()
    {
        var pad = new LilyPadMotion();
        pad.Push(25f);
        float min = 0f;
        int turns = 0;
        float last = 0f, lastStep = -1f;
        for (int i = 0; i < 75; i++)
        {
            pad.Tick(Dt, true);
            min = System.Math.Min(min, pad.Offset);
            float step = pad.Offset - last;
            if (step * lastStep < 0f) turns++;
            lastStep = step;
            last = pad.Offset;
        }
        Assert.Less(min, -0.2f, "desce bem visível");
        Assert.Greater(min, Water, "sem chegar à água");
        Assert.GreaterOrEqual(turns, 2, "volta a subir e a descer");
        Assert.AreEqual(LilyPadMotion.Phase.Floating, pad.State);
        Assert.IsTrue(pad.Warning, "já avisa que vai afundar");
    }

    [Test]
    public void Pisada_AfundaDepoisDoTempo_EVoltaSozinha()
    {
        var pad = new LilyPadMotion();
        float t = 0f;
        while (pad.State == LilyPadMotion.Phase.Floating && t < 5f) { pad.Tick(Dt, true); t += Dt; }
        Assert.AreEqual(LilyPadMotion.SinkAfter, t, 0.05f);
        while (pad.Offset > Water && t < 5f) { pad.Tick(Dt, true); t += Dt; }
        Assert.Less(pad.Offset, Water + 0.03f, "leva quem ficou até a água");
        while (pad.Solid && t < 5f) { pad.Tick(Dt, false); t += Dt; }
        Assert.IsFalse(pad.Solid, "submersa, não segura ninguém");
        while (!pad.AtRest && t < 12f) { pad.Tick(Dt, false); t += Dt; }
        Assert.IsTrue(pad.AtRest, "volta a boiar e para");
        Assert.Less(t, 9f);
    }

    [Test]
    public void PulandoLogo_ElaDescansa_ENaoAfunda()
    {
        var pad = new LilyPadMotion();
        for (int visit = 0; visit < 4; visit++)
        {
            for (int i = 0; i < 40; i++) pad.Tick(Dt, true);
            for (int i = 0; i < 60; i++) pad.Tick(Dt, false);
        }
        Assert.AreEqual(LilyPadMotion.Phase.Floating, pad.State);
    }
}