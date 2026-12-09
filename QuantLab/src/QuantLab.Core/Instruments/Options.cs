namespace QuantLab.Core.Instruments;

public enum OptionType { Call, Put }

public enum ExerciseStyle { European, American }

/// <summary>
/// Option vanille. "sealed record" : immuable, comparaison par valeur, non héritable.
/// Maturity en années (ex. 0.5 = 6 mois).
/// </summary>
public sealed record VanillaOption(OptionType Type, double Strike, double Maturity,
                                   ExerciseStyle Style = ExerciseStyle.European)
{
    // Validation à la construction (≈ compact constructor Java).
    // "init" : modifiable seulement à l'initialisation ou via "with" (copie).
    public double Strike { get; init; } = Strike > 0 ? Strike : throw new ArgumentOutOfRangeException(nameof(Strike));
    public double Maturity { get; init; } = Maturity > 0 ? Maturity : throw new ArgumentOutOfRangeException(nameof(Maturity));

    public double Payoff(double spot) => Type == OptionType.Call
        ? Math.Max(spot - Strike, 0.0)
        : Math.Max(Strike - spot, 0.0);
}

/// <summary>
/// Paramètres de marché (modèle de Black-Scholes) :
/// Spot S, taux sans risque r (continu), rendement du dividende q (continu), volatilité σ.
/// </summary>
public sealed record MarketData(double Spot, double Rate, double Volatility, double DividendYield = 0.0)
{
    // "with" crée une copie modifiée (≈ wither / toBuilder()). Utile pour les bumps de risque.
    public MarketData BumpSpot(double h) => this with { Spot = Spot + h };
    public MarketData BumpVol(double h) => this with { Volatility = Volatility + h };
    public MarketData BumpRate(double h) => this with { Rate = Rate + h };
}

/// <summary>
/// Sensibilités. "readonly record struct" : type valeur alloué sur la pile, pas de pression GC.
/// Conventions : Vega pour +1 point de vol (1 %), Theta par jour calendaire, Rho pour +1 % de taux.
/// </summary>
public readonly record struct Greeks(double Delta, double Gamma, double Vega, double Theta, double Rho);

/// <summary>Résultat d'un pricing Monte Carlo : prix + erreur standard (intervalle de confiance 95 % ≈ ±1.96·SE).</summary>
public readonly record struct MonteCarloResult(double Price, double StandardError, int Paths)
{
    public (double Low, double High) ConfidenceInterval95 => (Price - 1.96 * StandardError, Price + 1.96 * StandardError);
}
