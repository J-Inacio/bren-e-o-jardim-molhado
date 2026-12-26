using NUnit.Framework;

public class ResultGradesTests
{
    [TestCase(26, Grade.S)]
    [TestCase(25, Grade.A)]
    [TestCase(20, Grade.A)]
    [TestCase(19, Grade.B)]
    [TestCase(13, Grade.B)]
    [TestCase(12, Grade.C)]
    [TestCase(0, Grade.C)]
    public void VagaLumes_CadaFaixa(int caught, Grade expected)
        => Assert.AreEqual(expected, ResultGrades.ForFireflies(caught, 26));

    [Test] public void VagaLumes_SemTotal_NaoDaS()
        => Assert.AreEqual(Grade.C, ResultGrades.ForFireflies(0, 0));

    [TestCase(60f, Grade.S)]
    [TestCase(114f, Grade.S)]
    [TestCase(116f, Grade.A)]
    [TestCase(139f, Grade.A)]
    [TestCase(141f, Grade.B)]
    [TestCase(179f, Grade.B)]
    [TestCase(181f, Grade.C)]
    public void Tempo_CadaFaixa(float seconds, Grade expected)
        => Assert.AreEqual(expected, ResultGrades.ForTime(seconds, 100f, true));

    [Test] public void Tempo_SemTerminarOJogo_EhSempreC()
        => Assert.AreEqual(Grade.C, ResultGrades.ForTime(10f, 100f, false));

    [TestCase(Grade.S, 3)]
    [TestCase(Grade.A, 2)]
    [TestCase(Grade.B, 1)]
    [TestCase(Grade.C, 0)]
    public void Estrelas_PorNota(Grade grade, int stars)
        => Assert.AreEqual(stars, ResultGrades.Stars(grade));

    [TestCase(0f, "0:00")]
    [TestCase(59.9f, "0:59")]
    [TestCase(247f, "4:07")]
    [TestCase(3600f, "60:00")]
    public void Tempo_EmMinutosESegundos(float seconds, string text)
        => Assert.AreEqual(text, ResultGrades.FormatTime(seconds));

    [Test] public void Partida_SoContaComoTerminadaDepoisDoFinish()
    {
        var s = new PlayerStats();
        Assert.IsFalse(s.Finished);
        s.Finish();
        Assert.IsTrue(s.Finished);
        s.Reset();
        Assert.IsFalse(s.Finished, "partida nova começa do zero");
    }
}
