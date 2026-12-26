using NUnit.Framework;

public class GuardaChuvaTests
{
    const float Dt = 0.02f;

    [Test]
    public void Planar_SoNaQuedaComBotaoSegurado()
    {
        Assert.IsTrue(PlayerMovementMath.IsGliding(true, false, false, -3f));
        Assert.IsFalse(PlayerMovementMath.IsGliding(true, false, false, 5f), "subindo é pulo, não planar");
        Assert.IsFalse(PlayerMovementMath.IsGliding(false, false, false, -3f), "sem segurar não plana");
        Assert.IsFalse(PlayerMovementMath.IsGliding(true, true, false, 0f), "no chão não plana");
        Assert.IsFalse(PlayerMovementMath.IsGliding(true, false, true, -3f), "na escada não plana");
    }

    [Test]
    public void Planar_TempoDeVoo_GastaSoPlanando_EVoltaNoChaoOuNaEscada()
    {
        Assert.AreEqual(1.48f, PlayerMovementMath.GlideLeft(1.5f, 1.5f, true, false, false, Dt), 1e-5f);
        Assert.AreEqual(1.5f, PlayerMovementMath.GlideLeft(1.5f, 1.5f, false, false, false, Dt), "no ar, antes de abrir, o voo está inteiro");
        Assert.AreEqual(0f, PlayerMovementMath.GlideLeft(0.7f, 1.5f, false, false, false, Dt), "fechou no ar: o resto se perde");
        Assert.AreEqual(0f, PlayerMovementMath.GlideLeft(0.01f, 1.5f, true, false, false, Dt), "não passa de zero");
        Assert.AreEqual(1.5f, PlayerMovementMath.GlideLeft(0f, 1.5f, false, true, false, Dt), "chão devolve");
        Assert.AreEqual(1.5f, PlayerMovementMath.GlideLeft(0f, 1.5f, false, false, true, Dt), "escada devolve");
    }

    [Test]
    public void Planar_LimitaAQuedaEMudaOEstado()
    {
        Assert.AreEqual(-2f, PlayerMovementMath.ClampFall(-20f, 2f), 1e-6f);
        Assert.AreEqual(PlayerState.Glide, PlayerMovementMath.PickState(false, false, 0f, -2f, true));
        Assert.AreEqual(PlayerState.Climb, PlayerMovementMath.PickState(true, false, 0f, -2f, true));
    }

    [Test]
    public void Golpe_MostraAPoseMesmoPlanando_MenosNaEscada()
    {
        // Old bug: attacking and then gliding left the wrong sprite.
        Assert.AreEqual(PlayerState.Attack, PlayerMovementMath.PickState(false, false, 0f, -2f, true, true));
        Assert.AreEqual(PlayerState.Attack, PlayerMovementMath.PickState(false, true, 3f, 0f, false, true));
        Assert.AreEqual(PlayerState.Glide, PlayerMovementMath.PickState(false, false, 0f, -2f, true, false), "a pose acaba e volta a planar");
        Assert.AreEqual(PlayerState.Climb, PlayerMovementMath.PickState(true, false, 0f, 0f, false, true));
    }

    [Test]
    public void EstadosAntigos_MantemOsNumeros()
    {
        // The Animator and the villain trail store the state as a number.
        Assert.AreEqual(5, (int)PlayerState.Climb);
        Assert.AreEqual(6, (int)PlayerState.Glide);
    }

    [Test]
    public void Golpe_FicaAtivoPorUmInstante()
    {
        var t = new AttackTimer(0.15f, 0.4f);
        Assert.IsTrue(t.TryStart());
        Assert.IsTrue(t.Active);
        for (int i = 0; i < 8; i++) t.Tick(Dt);
        Assert.IsFalse(t.Active);
    }

    [Test]
    public void Golpe_EsperaARecarga()
    {
        var t = new AttackTimer(0.15f, 0.4f);
        Assert.IsTrue(t.TryStart());
        for (int i = 0; i < 10; i++) t.Tick(Dt);
        Assert.IsFalse(t.TryStart(), "ainda em recarga");
        for (int i = 0; i < 11; i++) t.Tick(Dt);
        Assert.IsTrue(t.TryStart());
    }

    [Test]
    public void Golpe_ResetLiberaNaHora()
    {
        var t = new AttackTimer(0.15f, 0.4f);
        t.TryStart();
        t.Reset();
        Assert.IsFalse(t.Active);
        Assert.IsTrue(t.TryStart());
    }
}
