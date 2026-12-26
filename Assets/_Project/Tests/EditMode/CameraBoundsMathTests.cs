using NUnit.Framework;

public class CameraBoundsMathTests
{
    [TestCase(50f, 50f)]
    [TestCase(2f, 14f)]
    [TestCase(131f, 118f)]
    public void Clamp_MantemATelaDentroDaFase(float x, float expected)
    {
        Assert.AreEqual(expected, CameraBoundsMath.Clamp(x, 15f, -1f, 133f), 0.001f);
    }

    [Test]
    public void Clamp_FaseMaisEstreitaQueATela_FicaNoMeio()
    {
        Assert.AreEqual(5f, CameraBoundsMath.Clamp(9f, 15f, 0f, 10f), 0.001f);
    }
}
