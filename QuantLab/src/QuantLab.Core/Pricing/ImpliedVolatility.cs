using QuantLab.Core.Instruments;

namespace QuantLab.Core.Pricing;

/// <summary>
/// Volatilité implicite : la σ telle que BS(σ) = prix de marché.
/// Newton-Raphson (rapide, utilise la vega) avec repli sur la dichotomie si la vega est trop faible
/// ou si Newton sort de l'intervalle. C'est ce qui sert à construire une nappe de volatilité.
/// </summary>
public static class ImpliedVolatility
{
    public static double Solve(VanillaOption option, MarketData market, double marketPrice,
                               double tolerance = 1e-8, int maxIterations = 100)
    {
        double lo = 1e-4, hi = 5.0;   // vol entre 0,01 % et 500 %
        double priceLo = BlackScholes.Price(option, market with { Volatility = lo });
        double priceHi = BlackScholes.Price(option, market with { Volatility = hi });
        if (marketPrice < priceLo || marketPrice > priceHi)
            throw new ArgumentException($"Prix {marketPrice} hors des bornes d'arbitrage [{priceLo:F6}, {priceHi:F6}].");

        double sigma = 0.2;   // point de départ classique
        for (int i = 0; i < maxIterations; i++)
        {
            var m = market with { Volatility = sigma };
            double diff = BlackScholes.Price(option, m) - marketPrice;
            if (Math.Abs(diff) < tolerance) return sigma;

            // Resserre l'intervalle [lo, hi] : le prix est croissant en σ
            if (diff > 0) hi = sigma; else lo = sigma;

            double vega = BlackScholes.Greeks(option, m).Vega * 100;   // vega "brute" (pour 1.00 de vol)
            double next = vega > 1e-10 ? sigma - diff / vega : double.NaN;

            // Repli dichotomie si Newton diverge
            sigma = next > lo && next < hi ? next : 0.5 * (lo + hi);
        }

        throw new InvalidOperationException("La volatilité implicite n'a pas convergé.");
    }
}
