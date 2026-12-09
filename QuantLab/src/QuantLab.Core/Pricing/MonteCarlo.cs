using QuantLab.Core.Instruments;
using QuantLab.Core.MathUtils;

namespace QuantLab.Core.Pricing;

/// <summary>
/// Pricer Monte Carlo sous mouvement brownien géométrique (GBM) risque-neutre :
///   S(t+Δt) = S(t) · exp((r − q − σ²/2)·Δt + σ·√Δt·Z),   Z ~ N(0,1)
/// - Variables antithétiques (Z et −Z) pour réduire la variance.
/// - Parallélisation sur tous les cœurs (Parallel.For ≈ parallel streams / ForkJoinPool).
/// - Reproductible : chaque bloc a sa propre graine dérivée de la graine globale.
/// </summary>
public sealed class MonteCarloEngine(int paths = 200_000, int seed = 42, bool parallel = true)
{
    private const int BlockSize = 10_000;

    /// <summary>Option européenne : une seule étape suffit (on simule directement S(T)).</summary>
    public MonteCarloResult PriceEuropean(VanillaOption option, MarketData m)
    {
        double drift = (m.Rate - m.DividendYield - 0.5 * m.Volatility * m.Volatility) * option.Maturity;
        double volT = m.Volatility * Math.Sqrt(option.Maturity);

        return Run(option.Maturity, m.Rate, (gen, _) =>
        {
            double z = gen.Next();
            double up = option.Payoff(m.Spot * Math.Exp(drift + volT * z));
            double down = option.Payoff(m.Spot * Math.Exp(drift - volT * z));
            return 0.5 * (up + down);   // estimateur antithétique
        });
    }

    /// <summary>
    /// Option asiatique à moyenne arithmétique (pas de formule fermée → Monte Carlo indispensable).
    /// Payoff call : max(moyenne(S) − K, 0) sur `fixings` dates équidistantes.
    /// </summary>
    public MonteCarloResult PriceAsian(VanillaOption option, MarketData m, int fixings = 12)
    {
        double dt = option.Maturity / fixings;
        double drift = (m.Rate - m.DividendYield - 0.5 * m.Volatility * m.Volatility) * dt;
        double volDt = m.Volatility * Math.Sqrt(dt);

        return Run(option.Maturity, m.Rate, (gen, _) =>
        {
            double sUp = m.Spot, sDown = m.Spot, sumUp = 0, sumDown = 0;
            for (int k = 0; k < fixings; k++)
            {
                double z = gen.Next();
                sUp *= Math.Exp(drift + volDt * z);
                sDown *= Math.Exp(drift - volDt * z);
                sumUp += sUp;
                sumDown += sDown;
            }
            return 0.5 * (option.Payoff(sumUp / fixings) + option.Payoff(sumDown / fixings));
        });
    }

    /// <summary>
    /// Boucle générique : `samplePayoff` renvoie un payoff (non actualisé) par tirage.
    /// Func&lt;T1,T2,TResult&gt; ≈ BiFunction en Java.
    /// </summary>
    private MonteCarloResult Run(double maturity, double rate, Func<GaussianGenerator, int, double> samplePayoff)
    {
        int blocks = (paths + BlockSize - 1) / BlockSize;
        var sums = new double[blocks];
        var sumSquares = new double[blocks];

        void RunBlock(int b)   // fonction locale (n'existe pas en Java)
        {
            var gen = new GaussianGenerator(HashCode.Combine(seed, b));   // un générateur par bloc → thread-safe
            int count = Math.Min(BlockSize, paths - b * BlockSize);
            double s = 0, s2 = 0;
            for (int i = 0; i < count; i++)
            {
                double x = samplePayoff(gen, i);
                s += x;
                s2 += x * x;
            }
            sums[b] = s;            // chaque bloc écrit dans sa propre case : pas de verrou
            sumSquares[b] = s2;
        }

        if (parallel) Parallel.For(0, blocks, RunBlock);
        else for (int b = 0; b < blocks; b++) RunBlock(b);

        double mean = sums.Sum() / paths;
        double variance = (sumSquares.Sum() / paths - mean * mean) * paths / (paths - 1);
        double df = Math.Exp(-rate * maturity);

        return new MonteCarloResult(df * mean, df * Math.Sqrt(variance / paths), paths);
    }
}
