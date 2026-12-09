using QuantLab.Core.Instruments;

namespace QuantLab.Core.Pricing;

/// <summary>
/// Arbre binomial de Cox-Ross-Rubinstein. Gère l'exercice américain
/// (à chaque nœud : max(valeur de continuation, valeur d'exercice immédiat)).
///   u = e^(σ√Δt), d = 1/u, p = (e^((r−q)Δt) − d) / (u − d)
/// </summary>
public static class BinomialTree
{
    public static double Price(VanillaOption option, MarketData m, int steps = 500)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(steps, 1);

        double dt = option.Maturity / steps;
        double u = Math.Exp(m.Volatility * Math.Sqrt(dt));
        double d = 1.0 / u;
        double p = (Math.Exp((m.Rate - m.DividendYield) * dt) - d) / (u - d);
        double disc = Math.Exp(-m.Rate * dt);
        bool american = option.Style == ExerciseStyle.American;

        if (p is <= 0 or >= 1)
            throw new ArgumentException("Probabilité risque-neutre hors de ]0,1[ : augmentez le nombre de pas.");

        // Un seul tableau réutilisé à chaque étape (O(n) mémoire au lieu de O(n²))
        var values = new double[steps + 1];
        for (int i = 0; i <= steps; i++)
        {
            double spotAtMaturity = m.Spot * Math.Pow(u, steps - i) * Math.Pow(d, i);
            values[i] = option.Payoff(spotAtMaturity);
        }

        // Remontée de l'arbre (backward induction)
        for (int step = steps - 1; step >= 0; step--)
        {
            for (int i = 0; i <= step; i++)
            {
                double continuation = disc * (p * values[i] + (1 - p) * values[i + 1]);
                if (american)
                {
                    double spot = m.Spot * Math.Pow(u, step - i) * Math.Pow(d, i);
                    values[i] = Math.Max(continuation, option.Payoff(spot));
                }
                else
                {
                    values[i] = continuation;
                }
            }
        }

        return values[0];
    }
}
