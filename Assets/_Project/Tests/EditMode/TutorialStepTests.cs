using NUnit.Framework;

public class TutorialStepTests
{
    static readonly TutorialStep[] Steps =
    {
        new TutorialStep { fromX = -100f, untilX = 30f },
        new TutorialStep { fromX = -100f, untilX = 45f },
        new TutorialStep { fromX = 21f, untilX = 34f },
    };

    [Test]
    public void NoEmpate_ValeAOrdemDaLista()
    {
        Assert.AreEqual(0, TutorialStep.Pick(Steps, 0, 2f));
        Assert.AreEqual(1, TutorialStep.Pick(Steps, 0b001, 2f));
    }

    [Test]
    public void DicaDoTrecho_PassaNaFrente_EDepoisAAnteriorVolta()
    {
        Assert.AreEqual(2, TutorialStep.Pick(Steps, 0, 25f));
        Assert.AreEqual(0, TutorialStep.Pick(Steps, 0b100, 25f));
        Assert.AreEqual(1, TutorialStep.Pick(Steps, 0, 40f));
    }

    [Test]
    public void TudoFeito_OuForaDoTrecho_NaoMostraNada()
    {
        Assert.AreEqual(-1, TutorialStep.Pick(Steps, 0b111, 25f));
        Assert.AreEqual(-1, TutorialStep.Pick(Steps, 0, 50f));
    }
}
