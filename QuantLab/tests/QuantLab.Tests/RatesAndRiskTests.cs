using QuantLab.Core.Instruments;
using QuantLab.Core.MathUtils;
using QuantLab.Core.Pricing;
using QuantLab.Core.Rates;
using QuantLab.Core.Risk;

namespace QuantLab.Tests;

public class RatesAndRiskTests
{
    private readonly FixedRateBond _bond = new(100, 0.04, 5, Frequency: 2);

    [Fact]
    public void Bond_priced_at_its_coupon_rate_is_at_par()
        => Assert.Equal(100.0, _bond.PriceFromYield(0.04), 1e-10);

    [Fact]
    public void Yield_to_maturity_roundtrips()
    {
        double price = _bond.PriceFromYield(0.0537);
        Assert.Equal(0.0537, _bond.YieldToMaturity(price), 1e-8);
    }

    [Fact]
    public void Zero_coupon_macaulay_duration_equals_maturity()
    {
        var zc = new FixedRateBond(100, 0.0, 7, Frequency: 1);
        Assert.Equal(7.0, zc.MacaulayDuration(0.03), 1e-10);
    }

    [Fact]
    public void Duration_and_convexity_predict_price_change()
    {
        double y = 0.04, dy = 0.01;
        double p0 = _bond.PriceFromYield(y);
        double actual = _bond.PriceFromYield(y + dy) - p0;
        double durationOnly = p0 * -_bond.ModifiedDuration(y) * dy;
        double withConvexity = durationOnly + p0 * 0.5 * _bond.Convexity(y) * dy * dy;

        Assert.Equal(actual, withConvexity, 5e-3);   // +100 bp : reste une erreur d'ordre 3 (~0,002)
        Assert.True(Math.Abs(actual - withConvexity) < Math.Abs(actual - durationOnly) / 10);   // la convexité corrige >90 % de l'erreur
    }

    [Fact]
    public void Yield_curve_interpolates_linearly_and_extrapolates_flat()
    {
        var curve = new YieldCurve([1, 2, 5], [0.02, 0.03, 0.04]);
        Assert.Equal(0.025, curve.ZeroRate(1.5), 1e-12);
        Assert.Equal(0.02, curve.ZeroRate(0.25), 1e-12);
        Assert.Equal(0.04, curve.ZeroRate(10), 1e-12);
        Assert.Equal(Math.Exp(-0.03 * 2), curve.DiscountFactor(2), 1e-12);
        Assert.Equal(0.04, curve.ForwardRate(1, 2), 1e-12);   // (0.03·2 − 0.02·1)/1
    }

    [Fact]
    public void Flat_curve_price_matches_continuous_yield_price()
    {
        var flat = new YieldCurve([1], [0.04]);
        double expected = _bond.CashFlows().Sum(cf => cf.CashFlow * Math.Exp(-0.04 * cf.Time));
        Assert.Equal(expected, _bond.PriceFromCurve(flat), 1e-10);
    }

    [Fact]
    public void Historical_var_on_known_series()
    {
        // 100 P&L : −1, −2, ..., −100 → VaR 99 % = 100 (1 seule obs. au-delà), VaR 95 % = 96
        var pnl = Enumerable.Range(1, 100).Select(i => -(double)i).ToArray();
        Assert.Equal(100.0, ValueAtRisk.Historical(pnl, 0.99));
        Assert.Equal(96.0, ValueAtRisk.Historical(pnl, 0.95));
        Assert.Equal(98.0, ValueAtRisk.ExpectedShortfall(pnl, 0.95));   // moyenne de 100, 99, 98, 97, 96
    }

    [Fact]
    public void Historical_and_parametric_var_agree_on_normal_data()
    {
        var gen = new GaussianGenerator(123);
        var pnl = Enumerable.Range(0, 200_000).Select(_ => 1_000 * gen.Next()).ToArray();

        Assert.Equal(2326.3, ValueAtRisk.Parametric(pnl, 0.99), 30.0);   // 2.3263 σ
        Assert.Equal(2326.3, ValueAtRisk.Historical(pnl, 0.99), 30.0);
        Assert.True(ValueAtRisk.ExpectedShortfall(pnl, 0.99) > ValueAtRisk.Historical(pnl, 0.99));
    }

    [Fact]
    public void Delta_hedged_book_has_near_zero_delta()
    {
        var market = new MarketData(100, 0.05, 0.2);
        var call = new VanillaOption(OptionType.Call, 100, 1);
        double delta = BlackScholes.Greeks(call, market).Delta;

        // Long 100 calls + short (100·delta) "calls de strike ~0" ≈ sous-jacent (delta 1)
        var book = new OptionPortfolio([
            new("calls", call, 100),
            new("hedge", new VanillaOption(OptionType.Call, 1e-6, 1), -100 * delta)
        ]);
        Assert.Equal(0.0, book.AggregatedGreeks(market).Delta, 1e-6);
    }

    [Fact]
    public void Short_gamma_book_has_fatter_loss_tail_than_gain_tail()
    {
        var market = new MarketData(100, 0.05, 0.3);
        var book = new OptionPortfolio([new("short straddle call", new VanillaOption(OptionType.Call, 100, 0.25), -100),
                                        new("short straddle put", new VanillaOption(OptionType.Put, 100, 0.25), -100)]);
        var pnl = book.SimulateOneDayPnl(market, 20_000);

        double worstLoss = ValueAtRisk.Historical(pnl, 0.99);                          // 1 % pire perte
        double bestGain = ValueAtRisk.Historical(pnl.Select(x => -x).ToArray(), 0.99); // 1 % meilleur gain
        Assert.True(book.AggregatedGreeks(market).Gamma < 0);
        Assert.True(worstLoss > bestGain);   // asymétrie : un vendeur de gamma perd plus qu'il ne gagne
    }
}
