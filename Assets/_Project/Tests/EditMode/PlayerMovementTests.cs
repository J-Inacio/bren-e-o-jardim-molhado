using NUnit.Framework;

public class PlayerMovementTests
{
    const float Dt = 0.02f;

    [Test]
    public void Approach_NaoUltrapassaOAlvo()
    {
        Assert.AreEqual(4f, PlayerMovementMath.Approach(3.9f, 4f, 1.2f), 1e-6f);
        Assert.AreEqual(-4f, PlayerMovementMath.Approach(-3.9f, -4f, 1.2f), 1e-6f);
    }

    [Test]
    public void Approach_AndaNaDirecaoDoAlvo()
    {
        Assert.AreEqual(1.2f, PlayerMovementMath.Approach(0f, 4f, 1.2f), 1e-6f);
        Assert.AreEqual(-1.2f, PlayerMovementMath.Approach(0f, -4f, 1.2f), 1e-6f);
        Assert.AreEqual(2.8f, PlayerMovementMath.Approach(4f, 0f, 1.2f), 1e-6f);
    }

    [Test]
    public void GravityScale_QuedaPesaMaisEEscadaZera()
    {
        Assert.AreEqual(4.5f, PlayerMovementMath.GravityScale(3f, false, 4.5f, 1.6f), 1e-6f);
        Assert.AreEqual(7.2f, PlayerMovementMath.GravityScale(-1f, false, 4.5f, 1.6f), 1e-6f);
        Assert.AreEqual(0f, PlayerMovementMath.GravityScale(-1f, true, 4.5f, 1.6f), 1e-6f);
    }

    [Test]
    public void CutJump_SoCortaSubindo()
    {
        Assert.AreEqual(8f, PlayerMovementMath.CutJump(16f, 0.5f), 1e-6f);
        Assert.AreEqual(-5f, PlayerMovementMath.CutJump(-5f, 0.5f), 1e-6f);
    }

    [Test]
    public void ClampFall_LimitaVelocidadeDeQueda()
    {
        Assert.AreEqual(-25f, PlayerMovementMath.ClampFall(-40f, 25f), 1e-6f);
        Assert.AreEqual(-10f, PlayerMovementMath.ClampFall(-10f, 25f), 1e-6f);
    }

    [Test]
    public void PickState_CobreTodosOsEstados()
    {
        Assert.AreEqual(PlayerState.Climb, PlayerMovementMath.PickState(true, false, 0f, 3f));
        Assert.AreEqual(PlayerState.Jump, PlayerMovementMath.PickState(false, false, 0f, 3f));
        Assert.AreEqual(PlayerState.Fall, PlayerMovementMath.PickState(false, false, 0f, -3f));
        Assert.AreEqual(PlayerState.Idle, PlayerMovementMath.PickState(false, true, 0.05f, 0f));
        Assert.AreEqual(PlayerState.Walk, PlayerMovementMath.PickState(false, true, 5.5f, 0f));
        Assert.AreEqual(PlayerState.Walk, PlayerMovementMath.PickState(false, true, -9f, 0f), "não existe mais corrida");
    }

    [Test]
    public void Pulo_NoChaoFunciona()
    {
        var t = new JumpTimers(0.1f, 0.1f);
        t.Tick(Dt, true, true);
        Assert.IsTrue(t.TryConsume(false));
        Assert.IsFalse(t.TryConsume(false), "o pulo só pode ser gasto uma vez");
    }

    [Test]
    public void Pulo_NoArSemToleranciaNaoFunciona()
    {
        var t = new JumpTimers(0.1f, 0.1f);
        t.Tick(Dt, false, true);
        Assert.IsFalse(t.TryConsume(false));
    }

    [Test]
    public void Coyote_PulaLogoAposSairDaBorda()
    {
        var t = new JumpTimers(0.1f, 0.1f);
        t.Tick(Dt, true, false);
        for (int i = 0; i < 3; i++) t.Tick(Dt, false, false);
        t.Tick(Dt, false, true);
        Assert.IsTrue(t.TryConsume(false));
    }

    [Test]
    public void Coyote_ExpiraDepoisDe0_1s()
    {
        var t = new JumpTimers(0.1f, 0.1f);
        t.Tick(Dt, true, false);
        for (int i = 0; i < 6; i++) t.Tick(Dt, false, false);
        t.Tick(Dt, false, true);
        Assert.IsFalse(t.TryConsume(false));
    }

    [Test]
    public void Buffer_PulaAoPousarSeApertouPoucoAntes()
    {
        var t = new JumpTimers(0.1f, 0.1f);
        t.Tick(Dt, false, true);
        t.Tick(Dt, false, false);
        t.Tick(Dt, false, false);
        Assert.IsFalse(t.TryConsume(false));
        t.Tick(Dt, true, false);
        Assert.IsTrue(t.TryConsume(false));
    }

    [Test]
    public void Buffer_ExpiraSeApertouMuitoAntes()
    {
        var t = new JumpTimers(0.1f, 0.1f);
        t.Tick(Dt, false, true);
        for (int i = 0; i < 6; i++) t.Tick(Dt, false, false);
        t.Tick(Dt, true, false);
        Assert.IsFalse(t.TryConsume(false));
    }

    [Test]
    public void Escada_PermitePularMesmoNoAr()
    {
        var t = new JumpTimers(0.1f, 0.1f);
        for (int i = 0; i < 10; i++) t.Tick(Dt, false, false);
        t.Tick(Dt, false, true);
        Assert.IsTrue(t.TryConsume(true));
    }

    [Test]
    public void Reset_ZeraOsContadores()
    {
        var t = new JumpTimers(0.1f, 0.1f);
        t.Tick(Dt, true, true);
        t.Reset();
        Assert.IsFalse(t.TryConsume(true));
    }

    [Test]
    public void Lama_AtrasaSoSemGalocha()
    {
        Assert.AreEqual(0.5f, PlayerMovementMath.MudMultiplier(true, false, 0.5f));
        Assert.AreEqual(1f, PlayerMovementMath.MudMultiplier(true, true, 0.5f), "de galocha anda normal");
        Assert.AreEqual(1f, PlayerMovementMath.MudMultiplier(false, false, 0.5f), "fora da lama");
    }
}
