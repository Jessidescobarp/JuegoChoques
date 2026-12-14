using JuegoChoques.Core;
using Xunit;

public class DamageCalculatorTests
{
    [Fact]
    public void Un_roce_no_cuesta() => Assert.Equal(0, DamageCalculator.ImpactCost(2f, 30000));

    [Fact]
    public void Un_impacto_fuerte_cuesta_como_maximo_el_carro() =>
        Assert.Equal(30000, DamageCalculator.ImpactCost(100f, 30000));

    [Fact]
    public void El_dano_acumulado_no_supera_el_valor() =>
        Assert.Equal(30000, DamageCalculator.Accumulate(25000, 20000, 30000));

    [Fact]
    public void Menos_dano_da_mas_puntaje() =>
        Assert.True(DamageCalculator.Score(100, 0, 30000) > DamageCalculator.Score(100, 15000, 30000));
}
