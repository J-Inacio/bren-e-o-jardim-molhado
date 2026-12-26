using NUnit.Framework;
using UnityEngine;

public class BackdropBlendMathTests
{
    [Test]
    public void Passagem_SempreTemUmFundoInteiro()
    {
        for (int i = 0; i <= 40; i++)
        {
            BackdropBlendMath.Fade(i / 40f, out float first, out float second);
            Assert.AreEqual(1f, Mathf.Max(first, second), 1e-5f, $"t = {i / 40f}");
        }
    }

    [Test]
    public void Passagem_ComecaSoComAMata_ETerminaSoComOCampo()
    {
        BackdropBlendMath.Fade(0f, out float first, out float second);
        Assert.AreEqual(1f, first);
        Assert.AreEqual(0f, second);
        BackdropBlendMath.Fade(1f, out first, out second);
        Assert.AreEqual(0f, first);
        Assert.AreEqual(1f, second);
    }

    [Test]
    public void Tom_ClareiaDoComecoAoFim_ENaoPassaDasPontas()
    {
        Color a = new Color(0.7f, 0.7f, 0.8f), b = new Color(0.9f, 0.9f, 0.9f), c = Color.white;
        Assert.AreEqual(a, BackdropBlendMath.Tint(-50f, a, b, c, 0f, 100f, 200f));
        Assert.AreEqual(b, BackdropBlendMath.Tint(100f, a, b, c, 0f, 100f, 200f));
        Assert.AreEqual(c, BackdropBlendMath.Tint(999f, a, b, c, 0f, 100f, 200f));
        float last = 0f;
        for (int x = 0; x <= 200; x += 10)
        {
            float now = BackdropBlendMath.Tint(x, a, b, c, 0f, 100f, 200f).r;
            Assert.GreaterOrEqual(now, last);
            last = now;
        }
    }
}
