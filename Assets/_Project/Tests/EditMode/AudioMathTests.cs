using NUnit.Framework;

public class AudioMathTests
{
    [TestCase(10f, 0f)]
    [TestCase(AudioMath.SafeGap, 0f)]
    [TestCase(2f, 0.5f)]
    [TestCase(AudioMath.CloseGap, 1f)]
    [TestCase(0f, 1f)]
    public void Perigo_CresceQuandoAVantagemDiminui(float gap, float expected)
    {
        Assert.AreEqual(expected, AudioMath.Danger(gap), 0.001f);
    }

    [TestCase(-1, 0f)]
    [TestCase(0, 0f)]
    [TestCase(5, 0.25f)]
    [TestCase(AudioMath.MaxVolume, 1f)]
    [TestCase(99, 1f)]
    public void Volume_VaiDoSilencioAoSomInteiro(int level, float expected)
    {
        Assert.AreEqual(expected, AudioMath.Gain(level), 0.001f);
    }

    [Test]
    public void Tensao_JaComecaAltaQuandoOVilaoChega()
    {
        Assert.AreEqual(AudioMath.ArrivalTension, AudioMath.Tension(10f), 0.001f, "longe, mas à vista: piso");
        Assert.AreEqual(1f, AudioMath.Tension(0f), 0.001f);
        Assert.Greater(AudioMath.Tension(1f), AudioMath.Tension(2.5f));
    }

    [Test]
    public void Coracao_AceleraComATensao()
    {
        Assert.AreEqual(70f / 60f, AudioMath.BeatsPerSecond(0f), 0.001f);
        Assert.AreEqual(150f / 60f, AudioMath.BeatsPerSecond(1f), 0.001f);
    }

    [Test]
    public void Pulso_BateNoComecoDaVoltaESome()
    {
        Assert.AreEqual(1f, AudioMath.BeatPulse(0f), 0.001f);
        Assert.AreEqual(1f, AudioMath.BeatPulse(3f), 0.001f, "toda volta tem uma batida");
        Assert.AreEqual(0.5f, AudioMath.BeatPulse(0.125f), 0.001f);
        Assert.AreEqual(0f, AudioMath.BeatPulse(0.6f), 0.001f);
    }

    [Test]
    public void Vinheta_PiscaLevementeSemPassarDoMaximo()
    {
        float calm = AudioMath.VignetteAlpha(AudioMath.ArrivalTension, 0f);
        float beat = AudioMath.VignetteAlpha(AudioMath.ArrivalTension, 1f);
        Assert.Greater(calm, 0.2f, "a chegada já escurece as bordas");
        Assert.Greater(beat, calm, "a batida pisca");
        Assert.Less(beat - calm, 0.15f, "piscar leve");
        Assert.LessOrEqual(AudioMath.VignetteAlpha(1f, 1f), 0.8f);
    }
}
