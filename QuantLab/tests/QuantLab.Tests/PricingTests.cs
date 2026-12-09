using QuantLab.Core.Instruments;
using QuantLab.Core.MathUtils;
using QuantLab.Core.Pricing;

namespace QuantLab.Tests;

public class PricingTests
{
    private static readonly MarketData Market = new(Spot: 100, Rate: 0.05, Volatility: 0.20);
    private static readonly VanillaOption Call = new(OptionType.Call, 100, 1.0);
    private static readonly VanillaOption Put = Call with { Type = OptionType.Put };

    [Theory]
    [InlineData(0.0, 0.5)]
    [InlineData(1.96, 0.9750021048517795)]
    [InlineData(-1.0, 0.15865525393145707)]
    public void Normal_cdf_matches_reference_values(double x, double expected)
        => Assert.Equal(expected, Normal.Cdf(x), 1e-12);

    [Theory]
    [InlineData(0.01)]
    [InlineData(0.5)]
    [InlineData(0.975)]
    public void Inverse_cdf_is_inverse_of_cdf(double p)
        => Assert.Equal(p, Normal.Cdf(Normal.InverseCdf(p)), 1e-8);

    [Fact]
    public void Black_scholes_matches_textbook_values()
    {
        // Valeurs de référence classiques : S=K=100, r=5%, σ=20%, T=1
        Assert.Equal(10.4506, BlackScholes.Price(Call, Market), 1e-4);
        Assert.Equal(5.5735, BlackScholes.Price(Put, Market), 1e-4);

        // Hull, Options Futures & Other Derivatives : S=42, K=40, r=10%, σ=20%, T=0.5 → C=4.76, P=0.81
        var hull = new MarketData(42, 0.10, 0.20);
        Assert.Equal(4.76, BlackScholes.Price(new VanillaOption(OptionType.Call, 40, 0.5), hull), 2e-3);
        Assert.Equal(0.81, BlackScholes.Price(new VanillaOption(OptionType.Put, 40, 0.5), hull), 2e-3);
    }

    [Theory]
    [InlineData(80, 0.0)]
    [InlineData(100, 0.02)]
    [InlineData(130, 0.05)]
    public void Put_call_parity_holds(double spot, double q)
    {
        var m = Market with { Spot = spot, DividendYield = q };
        double lhs = BlackScholes.Price(Call, m) - BlackScholes.Price(Put, m);
        double rhs = spot * Math.Exp(-q * 1.0) - 100 * Math.Exp(-0.05 * 1.0);
        Assert.Equal(rhs, lhs, 1e-10);
    }

    [Fact]
    public void Analytic_greeks_match_finite_differences()
    {
        const double h = 1e-3;
        double Price(MarketData m) => BlackScholes.Price(Call, m);
        var g = BlackScholes.Greeks(Call, Market);

        double fdDelta = (Price(Market.BumpSpot(h)) - Price(Market.BumpSpot(-h))) / (2 * h);
        double fdGamma = (Price(Market.BumpSpot(h)) - 2 * Price(Market) + Price(Market.BumpSpot(-h))) / (h * h);
        double fdVega = (Price(Market.BumpVol(h)) - Price(Market.BumpVol(-h))) / (2 * h) / 100;
        double fdRho = (Price(Market.BumpRate(h)) - Price(Market.BumpRate(-h))) / (2 * h) / 100;

        Assert.Equal(fdDelta, g.Delta, 1e-6);
        Assert.Equal(fdGamma, g.Gamma, 1e-4);
        Assert.Equal(fdVega, g.Vega, 1e-6);
        Assert.Equal(fdRho, g.Rho, 1e-6);
    }

    [Theory]
    [InlineData(0.10)]
    [InlineData(0.35)]
    [InlineData(0.80)]
    public void Implied_vol_recovers_input_vol(double sigma)
    {
        var m = Market with { Volatility = sigma };
        foreach (var o in new[] { Call, Put, Call with { Strike = 130 } })
        {
            double price = BlackScholes.Price(o, m);
            Assert.Equal(sigma, ImpliedVolatility.Solve(o, Market, price), 1e-6);
        }
    }

    [Fact]
    public void Implied_vol_rejects_price_below_intrinsic()
    {
        Assert.Throws<ArgumentException>(() => ImpliedVolatility.Solve(Call with { Strike = 50 }, Market, 1.0));
    }

    [Fact]
    public void Monte_carlo_converges_to_black_scholes()
    {
        var mc = new MonteCarloEngine(paths: 400_000, seed: 1).PriceEuropean(Call, Market);
        double bs = BlackScholes.Price(Call, Market);

        Assert.InRange(bs, mc.Price - 4 * mc.StandardError, mc.Price + 4 * mc.StandardError);
        Assert.True(mc.StandardError < 0.02);
    }

    [Fact]
    public void Monte_carlo_is_reproducible_and_parallel_equals_sequential()
    {
        var a = new MonteCarloEngine(100_000, seed: 9, parallel: true).PriceEuropean(Put, Market);
        var b = new MonteCarloEngine(100_000, seed: 9, parallel: false).PriceEuropean(Put, Market);
        Assert.Equal(a.Price, b.Price, 1e-12);
    }

    [Fact]
    public void Asian_call_is_cheaper_than_european_call()
    {
        var asian = new MonteCarloEngine(200_000).PriceAsian(Call, Market, fixings: 12);
        Assert.True(asian.Price < BlackScholes.Price(Call, Market));
        Assert.True(asian.Price > 0);
    }

    [Fact]
    public void Binomial_tree_converges_to_black_scholes_for_european()
    {
        Assert.Equal(BlackScholes.Price(Call, Market), BinomialTree.Price(Call, Market, 2000), 2e-3);
        Assert.Equal(BlackScholes.Price(Put, Market), BinomialTree.Price(Put, Market, 2000), 2e-3);
    }

    [Fact]
    public void American_put_matches_hull_five_step_example()
    {
        // Hull : S=50, K=50, r=10%, σ=40%, T=5 mois, 5 pas → 4.49
        var m = new MarketData(50, 0.10, 0.40);
        var amPut = new VanillaOption(OptionType.Put, 50, 5.0 / 12, ExerciseStyle.American);
        Assert.Equal(4.49, BinomialTree.Price(amPut, m, 5), 5e-3);
    }

    [Fact]
    public void American_call_without_dividend_equals_european()
    {
        // Sans dividende, exercer un call américain avant l'échéance n'est jamais optimal
        double eu = BinomialTree.Price(Call, Market, 500);
        double am = BinomialTree.Price(Call with { Style = ExerciseStyle.American }, Market, 500);
        Assert.Equal(eu, am, 1e-10);
    }

    [Fact]
    public void American_put_is_worth_more_than_european_put()
    {
        double eu = BinomialTree.Price(Put, Market, 500);
        double am = BinomialTree.Price(Put with { Style = ExerciseStyle.American }, Market, 500);
        Assert.True(am > eu);
    }

    [Fact]
    public void Black_scholes_rejects_american_options()
        => Assert.Throws<NotSupportedException>(() => BlackScholes.Price(Put with { Style = ExerciseStyle.American }, Market));
}
