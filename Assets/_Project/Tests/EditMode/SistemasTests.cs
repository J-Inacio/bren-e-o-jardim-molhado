using NUnit.Framework;
using UnityEngine;

public class PlayerStatsTests
{
    [Test] public void ComecaCom3Vidas()
        => Assert.AreEqual(3, new PlayerStats().Lives);

    [Test] public void Biscoito_DevolveVidaPerdida_ENaoPassaDe3()
    {
        var s = new PlayerStats();
        Assert.IsFalse(s.AddLife(), "vida cheia: nada acontece");
        Assert.AreEqual(3, s.Lives);
        s.LoseLife();
        Assert.IsTrue(s.AddLife());
        Assert.AreEqual(3, s.Lives);
    }

    [Test] public void PerderVida_AvisaQuandoZera()
    {
        var s = new PlayerStats();
        Assert.IsTrue(s.LoseLife());
        Assert.IsTrue(s.LoseLife());
        Assert.IsFalse(s.LoseLife());
        Assert.AreEqual(0, s.Lives);
        s.LoseLife();
        Assert.AreEqual(0, s.Lives, "nunca fica negativo");
    }

    [Test] public void VagaLumes_ContamNaFaseENaPartida()
    {
        var s = new PlayerStats();
        s.StartLevel(4);
        s.AddFirefly();
        s.AddFirefly();
        Assert.AreEqual(2, s.LevelFireflies);
        Assert.AreEqual(4, s.LevelTotal);
        s.StartLevel(7);
        Assert.AreEqual(0, s.LevelFireflies, "fase nova começa do zero");
        Assert.AreEqual(7, s.LevelTotal);
        s.AddFirefly();
        Assert.AreEqual(3, s.Fireflies, "o total da partida continua");
    }

    [Test] public void Tempo_SomaESoZeraNoReset_SemAvisarOHud()
    {
        var s = new PlayerStats();
        int changes = 0;
        s.Changed += () => changes++;
        s.AddTime(1.5f);
        s.AddTime(0.5f);
        Assert.AreEqual(2f, s.PlaySeconds, 0.001f);
        Assert.AreEqual(0, changes);
        s.StartLevel(3);
        Assert.AreEqual(2f, s.PlaySeconds, 0.001f, "o tempo passa de fase");
        s.Reset();
        Assert.AreEqual(0f, s.PlaySeconds);
    }

    [Test] public void Reset_VoltaAoInicio_EAvisa()
    {
        var s = new PlayerStats();
        int changes = 0;
        s.Changed += () => changes++;
        s.AddFirefly();
        s.LoseLife();
        s.Reset();
        Assert.AreEqual(3, changes);
        Assert.AreEqual(3, s.Lives);
        Assert.AreEqual(0, s.Fireflies);
        Assert.AreEqual(0, s.LevelFireflies);
    }
}

public class ItemInventoryTests
{
    class Item { }

    [Test] public void GuardaAte3EUsaNaOrdemDeChegada()
    {
        var inv = new ItemInventory<Item>();
        var a = new Item(); var b = new Item(); var c = new Item(); var d = new Item();
        Assert.IsTrue(inv.TryAdd(a));
        Assert.IsTrue(inv.TryAdd(b));
        Assert.IsTrue(inv.TryAdd(c));
        Assert.IsFalse(inv.TryAdd(d), "cheio");
        Assert.AreSame(a, inv.TryUse());
        Assert.AreSame(b, inv.TryUse());
        Assert.IsTrue(inv.TryAdd(d), "liberou espaço");
        Assert.AreSame(c, inv.TryUse());
        Assert.AreSame(d, inv.TryUse());
        Assert.IsNull(inv.TryUse());
    }

    [Test] public void Get_ListaNaOrdemDeUso()
    {
        var inv = new ItemInventory<Item>();
        var a = new Item(); var b = new Item();
        inv.TryAdd(a); inv.TryAdd(b);
        Assert.AreSame(a, inv.Get(0));
        Assert.AreSame(b, inv.Get(1));
        Assert.IsNull(inv.Get(2));
        inv.TryUse();
        Assert.AreSame(b, inv.Get(0));
    }

    [Test] public void Peek_NaoRemove()
    {
        var inv = new ItemInventory<Item>();
        inv.TryAdd(new Item());
        Assert.IsNotNull(inv.Peek());
        Assert.AreEqual(1, inv.Count);
    }

    [Test] public void Changed_DisparaEmCadaMudanca()
    {
        var inv = new ItemInventory<Item>();
        int n = 0;
        inv.Changed += () => n++;
        inv.TryAdd(new Item());
        inv.TryUse();
        inv.TryUse();
        Assert.AreEqual(2, n);
    }

    [Test] public void Clear_EsvaziaTudo()
    {
        var inv = new ItemInventory<Item>();
        inv.TryAdd(new Item()); inv.TryAdd(new Item());
        inv.Clear();
        Assert.AreEqual(0, inv.Count);
        Assert.IsNull(inv.Peek());
    }

    [Test] public void RejeitaItemNulo()
        => Assert.IsFalse(new ItemInventory<Item>().TryAdd(null));
}

public class TimedMultiplierTests
{
    [Test] public void Inativo_ValeUm()
        => Assert.AreEqual(1f, new TimedMultiplier().Value);

    [Test] public void Ativo_ValeOMultiplicadorEVoltaA1NoFim()
    {
        var m = new TimedMultiplier();
        m.Activate(1.4f, 3f);
        Assert.AreEqual(1.4f, m.Value);
        for (int i = 0; i < 149; i++) m.Tick(0.02f);
        Assert.AreEqual(1.4f, m.Value, "ainda ativo aos 2,98 s");
        m.Tick(0.02f); m.Tick(0.02f);
        Assert.AreEqual(1f, m.Value);
        Assert.IsFalse(m.Active);
    }

    [Test] public void PegarDeNovo_ReiniciaSemSomar()
    {
        var m = new TimedMultiplier();
        m.Activate(1.4f, 3f);
        for (int i = 0; i < 100; i++) m.Tick(0.02f);
        m.Activate(1.4f, 3f);
        Assert.AreEqual(1.4f, m.Value, "não vira 1,96");
        Assert.AreEqual(3f, m.TimeLeft, 0.001f);
    }

    [Test] public void Cancelar_VoltaA1NaHora()
    {
        var m = new TimedMultiplier();
        m.Activate(1.2f, 5f);
        m.Cancel();
        Assert.AreEqual(1f, m.Value);
    }
}

public class DamageGateTests
{
    [Test] public void PrimeiroGolpeValeESegundoNoMesmoInstanteNao()
    {
        var g = new DamageGate();
        Assert.IsTrue(g.TryHit(1f));
        Assert.IsFalse(g.TryHit(1f), "não perde duas vidas no mesmo golpe");
    }

    [Test] public void Depois1sPodeLevarDanoDeNovo()
    {
        var g = new DamageGate();
        g.TryHit(1f);
        for (int i = 0; i < 49; i++) g.Tick(0.02f);
        Assert.IsFalse(g.CanBeHit);
        g.Tick(0.02f); g.Tick(0.02f);
        Assert.IsTrue(g.CanBeHit);
    }

    [Test] public void TravaAoRenascer_ImpedeDano()
    {
        var g = new DamageGate();
        g.Lock(0.5f);
        Assert.IsFalse(g.TryHit(1f));
        for (int i = 0; i < 26; i++) g.Tick(0.02f);
        Assert.IsTrue(g.TryHit(1f));
    }

    [Test] public void Reset_LiberaTudo()
    {
        var g = new DamageGate();
        g.TryHit(1f);
        g.Lock(1f);
        g.Reset();
        Assert.IsTrue(g.CanBeHit);
        Assert.IsFalse(g.IsInvulnerable);
    }
}

public class PatrolMathTests
{
    [Test] public void Anda_NaDirecaoAtual()
    {
        int dir = 1;
        float x = PatrolMath.Step(0f, ref dir, -2f, 2f, 1f, 0.5f, false);
        Assert.AreEqual(0.5f, x, 1e-5f);
        Assert.AreEqual(1, dir);
    }

    [Test] public void NoLimite_ParaNoLimiteEVira()
    {
        int dir = 1;
        float x = PatrolMath.Step(1.9f, ref dir, -2f, 2f, 1f, 0.5f, false);
        Assert.AreEqual(2f, x, 1e-5f);
        Assert.AreEqual(-1, dir);
        x = PatrolMath.Step(-1.9f, ref dir, -2f, 2f, 1f, 0.5f, false);
        Assert.AreEqual(-2f, x, 1e-5f);
        Assert.AreEqual(1, dir);
    }

    [Test] public void Borda_ViraSemAndar()
    {
        int dir = 1;
        float x = PatrolMath.Step(0.3f, ref dir, -2f, 2f, 1f, 0.5f, true);
        Assert.AreEqual(0.3f, x, 1e-5f);
        Assert.AreEqual(-1, dir);
    }

    [Test] public void IdaEVolta_FicaDentroDosLimites()
    {
        int dir = 1;
        float x = 0f;
        int turns = 0;
        for (int i = 0; i < 500; i++)
        {
            int before = dir;
            x = PatrolMath.Step(x, ref dir, -1.5f, 1.5f, 1f, 0.02f, false);
            if (dir != before) turns++;
            Assert.That(x, Is.InRange(-1.5f, 1.5f));
        }
        Assert.GreaterOrEqual(turns, 2, "10 s a 1 bloco/s numa faixa de 3 blocos: vai e volta");
    }
}

public class BatBrainTests
{
    static BatBrain Make() => new BatBrain(new Vector2(0f, 3f));

    [Test] public void Patrulha_FicaPertoDaPosicaoInicial()
    {
        var b = Make();
        for (int i = 0; i < 500; i++)
        {
            b.Tick(0.02f, new Vector2(100f, 0f));
            Assert.That(Mathf.Abs(b.Position.x), Is.LessThanOrEqualTo(2.6f));
            Assert.That(b.Position.y, Is.InRange(2.4f, 3.6f));
        }
        Assert.AreEqual(BatBrain.Phase.Patrol, b.Current);
    }

    [Test] public void Mergulha_QuandoElaPassaPorBaixo_EVolta()
    {
        var b = Make();
        bool dived = false;
        float lowest = 99f;
        for (int i = 0; i < 1000; i++)
        {
            b.Tick(0.02f, new Vector2(b.Position.x, 0f));
            if (b.Current == BatBrain.Phase.Dive) dived = true;
            lowest = Mathf.Min(lowest, b.Position.y);
        }
        Assert.IsTrue(dived);
        Assert.Less(lowest, 0.8f, "chegou perto dos pés dela");
    }

    [Test] public void NaoMergulha_SeElaEstaAcima()
    {
        var b = Make();
        for (int i = 0; i < 500; i++)
        {
            b.Tick(0.02f, new Vector2(b.Position.x, 8f));
            Assert.AreEqual(BatBrain.Phase.Patrol, b.Current);
        }
    }
}

public class FrogHopTests
{
    const float Dt = 0.02f;

    static void Run(FrogHop f, float seconds, bool ground = true)
    {
        for (float t = 0f; t < seconds; t += Dt) f.Tick(Dt, ground);
    }

    [Test] public void Espera_DepoisPulaEmArcoECai()
    {
        var f = new FrogHop(0f, 2f);
        Run(f, 0.7f);
        Assert.IsFalse(f.Airborne, "ainda esperando");
        Assert.AreEqual(0f, f.X, 1e-4f);
        Run(f, 0.1f + 0.28f);
        Assert.IsTrue(f.Airborne);
        Assert.Greater(f.Height, 1f, "arco perto do topo");
        Run(f, 0.4f);
        Assert.IsFalse(f.Airborne);
        Assert.AreEqual(1.5f, f.X, 1e-3f);
        Assert.AreEqual(0f, f.Height);
    }

    [Test] public void VaiEVolta_SemSairDaPatrulha()
    {
        var f = new FrogHop(0f, 2f);
        float min = 0f, max = 0f;
        for (float t = 0f; t < 12f; t += Dt)
        {
            f.Tick(Dt, true);
            min = System.Math.Min(min, f.X);
            max = System.Math.Max(max, f.X);
        }
        Assert.AreEqual(1.5f, max, 1e-3f);
        Assert.AreEqual(-1.5f, min, 1e-3f);
    }

    [Test] public void SemChaoNaFrente_ViraSemPular()
    {
        var f = new FrogHop(0f, 5f);
        Run(f, 1f, false);
        Assert.IsFalse(f.Airborne);
        Assert.AreEqual(0f, f.X, 1e-4f);
        Assert.AreEqual(-1, f.Dir);
    }

    [Test] public void Reset_VoltaAoInicio()
    {
        var f = new FrogHop(3f, 2f);
        Run(f, 1.2f);
        f.Reset(3f);
        Assert.AreEqual(3f, f.X);
        Assert.IsFalse(f.Airborne);
        Assert.AreEqual(1, f.Dir);
    }

    [Test] public void Golpe_EmpurraSemSairDaPatrulha_EReiniciaAEspera()
    {
        var f = new FrogHop(0f, 2f);
        Run(f, 0.7f);
        f.Knock(1.2f);
        Assert.AreEqual(1.2f, f.X, 1e-4f);
        f.Knock(5f);
        Assert.AreEqual(2f, f.X, 1e-4f, "para no limite da patrulha");
        Run(f, 0.7f);
        Assert.IsFalse(f.Airborne, "o golpe recomeçou a espera");
    }

    [Test] public void Golpe_NoAr_EmpurraOPuloInteiro()
    {
        var f = new FrogHop(0f, 2f);
        Run(f, 0.9f);
        Assert.IsTrue(f.Airborne);
        float before = f.X;
        f.Knock(-0.5f);
        Assert.AreEqual(before - 0.5f, f.X, 1e-4f);
        Run(f, 1f);
        Assert.AreEqual(1f, f.X, 1e-3f, "cai meio bloco antes de onde cairia (1,5)");
    }
}

public class HitCounterTests
{
    [Test] public void Sapo_AgachaAntesDePular_SobeECai()
    {
        var hop = new FrogHop(0f, 2f);
        var seen = new System.Collections.Generic.List<FrogHop.Pose>();
        for (int i = 0; i < 75; i++)
        {
            if (seen.Count == 0 || seen[seen.Count - 1] != hop.CurrentPose) seen.Add(hop.CurrentPose);
            hop.Tick(0.02f, true);
        }
        CollectionAssert.AreEqual(new[] { FrogHop.Pose.Idle, FrogHop.Pose.Puff, FrogHop.Pose.Crouch, FrogHop.Pose.Rise, FrogHop.Pose.Fall, FrogHop.Pose.Idle }, seen);
    }

    [Test] public void SapoPrecisaDeDoisGolpes()
    {
        var h = new HitCounter(2, 0.2f);
        Assert.IsTrue(h.TryHit(0f));
        Assert.IsFalse(h.Dead);
        Assert.IsTrue(h.TryHit(0.5f));
        Assert.IsTrue(h.Dead);
        Assert.IsFalse(h.TryHit(1f), "morto não conta mais");
    }

    [Test] public void MesmoGolpeSoContaUmaVez()
    {
        var h = new HitCounter(3, 0.2f);
        Assert.IsTrue(h.TryHit(1f));
        Assert.IsFalse(h.TryHit(1.02f));
        Assert.IsFalse(h.TryHit(1.15f));
        Assert.AreEqual(2, h.Left);
        Assert.IsTrue(h.TryHit(1.4f), "o próximo golpe (recarga de 0,4 s) conta");
    }

    [Test] public void Reset_VoltaComAVidaCheia()
    {
        var h = new HitCounter(3, 0.2f);
        h.TryHit(0f); h.TryHit(1f);
        h.Reset();
        Assert.AreEqual(3, h.Left);
        Assert.IsTrue(h.TryHit(0f));
    }

    [Test] public void MenosDeUmGolpeViraUm()
    {
        Assert.AreEqual(1, new HitCounter(0, 0.2f).Left);
    }
}
