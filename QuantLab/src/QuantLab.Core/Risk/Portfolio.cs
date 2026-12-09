using QuantLab.Core.Instruments;
using QuantLab.Core.MathUtils;
using QuantLab.Core.Pricing;

namespace QuantLab.Core.Risk;

/// <summary>Position : quantité (négative = vente) d'une option sur un sous-jacent.</summary>
public sealed record OptionPosition(string Id, VanillaOption Option, double Quantity);

/// <summary>
/// Book d'options sur UN sous-jacent : valorisation, Greeks agrégés,
/// et VaR Monte Carlo en "full revaluation" (on re-price tout le book dans chaque scénario).
/// </summary>
public sealed class OptionPortfolio(IEnumerable<OptionPosition> positions)
{
    private readonly List<OptionPosition> _positions = positions.ToList();

    public IReadOnlyList<OptionPosition> Positions => _positions;

    public double MarketValue(MarketData m) =>
        _positions.Sum(p => p.Quantity * BlackScholes.Price(p.Option, m));

    public Greeks AggregatedGreeks(MarketData m) => _positions
        .Select(p => (p.Quantity, G: BlackScholes.Greeks(p.Option, m)))
        .Aggregate(new Greeks(0, 0, 0, 0, 0), (acc, x) => new Greeks(   // Aggregate ≈ Stream.reduce
            acc.Delta + x.Quantity * x.G.Delta,
            acc.Gamma + x.Quantity * x.G.Gamma,
            acc.Vega + x.Quantity * x.G.Vega,
            acc.Theta + x.Quantity * x.G.Theta,
            acc.Rho + x.Quantity * x.G.Rho));

    /// <summary>
    /// Génère des P&amp;L à 1 jour : on simule le spot du lendemain (GBM, vol réalisée = vol implicite),
    /// on re-price le book avec une maturité réduite d'un jour, P&amp;L = V(demain) − V(aujourd'hui).
    /// </summary>
    public double[] SimulateOneDayPnl(MarketData m, int scenarios = 10_000, int seed = 7)
    {
        const double oneDay = 1.0 / 365.0;
        double v0 = MarketValue(m);
        var gen = new GaussianGenerator(seed);
        double drift = (m.Rate - 0.5 * m.Volatility * m.Volatility) * oneDay;
        double vol = m.Volatility * Math.Sqrt(oneDay);

        // Positions "vieillies" d'un jour (expression "with" sur un record imbriqué)
        var aged = _positions
            .Select(p => p with { Option = p.Option with { Maturity = Math.Max(p.Option.Maturity - oneDay, 1e-6) } })
            .ToList();
        var agedBook = new OptionPortfolio(aged);

        var pnl = new double[scenarios];
        for (int i = 0; i < scenarios; i++)
        {
            var shocked = m with { Spot = m.Spot * Math.Exp(drift + vol * gen.Next()) };
            pnl[i] = agedBook.MarketValue(shocked) - v0;
        }
        return pnl;
    }
}
