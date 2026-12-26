using NUnit.Framework;

public class StepCounterTests
{
    [Test]
    public void UmPassoPorPassada_ComOPrimeiroNaMetade()
    {
        var steps = new StepCounter();
        int count = 0;
        for (int i = 0; i < 100; i++) if (steps.Tick(0.1f, 1.4f)) count++;
        Assert.AreEqual(7, count);
    }

    [Test]
    public void Parada_NaoFazPasso()
    {
        var steps = new StepCounter();
        for (int i = 0; i < 100; i++) Assert.IsFalse(steps.Tick(0f, 1.4f));
    }

    [Test]
    public void Teleporte_ContaUmPassoSo()
    {
        var steps = new StepCounter();
        Assert.IsTrue(steps.Tick(50f, 1.4f));
        Assert.IsFalse(steps.Tick(0.01f, 1.4f));
    }

    [Test]
    public void Reset_VoltaAoComeco()
    {
        var steps = new StepCounter();
        steps.Tick(0.6f, 1.4f);
        steps.Reset();
        Assert.IsFalse(steps.Tick(0.6f, 1.4f), "0,5 + 0,43 ainda não chega a um passo");
        Assert.IsTrue(steps.Tick(0.2f, 1.4f));
    }
}
