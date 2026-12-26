using NUnit.Framework;

public class PerformanceProfileTests
{
    [Test]
    public void IsWeak_MaquinaBoa_RetornaFalso()
    {
        Assert.IsFalse(PerformanceProfile.IsWeak(8192, 2048, 4));
    }

    [TestCase(4096, 2048, 4)]
    [TestCase(8192, 1024, 4)]
    [TestCase(8192, 2048, 2)]
    public void IsWeak_NoLimite_RetornaVerdadeiro(int ram, int vram, int cores)
    {
        Assert.IsTrue(PerformanceProfile.IsWeak(ram, vram, cores));
    }

    [TestCase(-1, true, true)]
    [TestCase(-1, false, false)]
    [TestCase(0, true, false)]
    [TestCase(1, false, true)]
    public void Resolve_EscolhaDoMenuVenceDeteccao(int choice, bool weak, bool expected)
    {
        Assert.AreEqual(expected, PerformanceProfile.Resolve(choice, weak));
    }
}
