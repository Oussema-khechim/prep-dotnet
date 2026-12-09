using QuantLab.Core.MathUtils;

namespace QuantLab.Core.Risk;

/// <summary>
/// Value at Risk et Expected Shortfall sur une série de P&amp;L (pertes négatives).
/// Convention : les résultats sont renvoyés en POSITIF (montant de perte).
/// VaR 99 % 1 jour = perte qui n'est dépassée que 1 jour sur 100.
/// ES (CVaR) = perte moyenne au-delà de la VaR (mesure retenue par FRTB / Bâle III).
/// </summary>
public static class ValueAtRisk
{
    /// <summary>VaR historique : quantile empirique des P&amp;L.</summary>
    public static double Historical(IReadOnlyList<double> pnl, double confidence = 0.99)
    {
        Validate(pnl, confidence);
        var sorted = pnl.Order().ToArray();   // tri croissant : les pires pertes en premier
        return -sorted[TailCount(sorted.Length, confidence) - 1];   // k-ième pire perte
    }

    /// <summary>Expected Shortfall historique : moyenne des pertes au-delà de la VaR.</summary>
    public static double ExpectedShortfall(IReadOnlyList<double> pnl, double confidence = 0.99)
    {
        Validate(pnl, confidence);
        var sorted = pnl.Order().ToArray();
        return -sorted.Take(TailCount(sorted.Length, confidence)).Average();
    }

    /// <summary>VaR paramétrique (variance-covariance) : P&amp;L supposé normal. VaR = −(μ + σ·N⁻¹(1−α))</summary>
    public static double Parametric(IReadOnlyList<double> pnl, double confidence = 0.99)
    {
        Validate(pnl, confidence);
        double mean = pnl.Average();
        double sd = Math.Sqrt(pnl.Sum(x => (x - mean) * (x - mean)) / (pnl.Count - 1));
        return -(mean + sd * Normal.InverseCdf(1 - confidence));
    }

    /// <summary>Mise à l'échelle sur un horizon de h jours (règle de la racine du temps, hypothèse i.i.d.).</summary>
    public static double ScaleToHorizon(double oneDayVar, int days) => oneDayVar * Math.Sqrt(days);

    /// <summary>
    /// Nombre d'observations dans la queue : k = ⌈n·(1−α)⌉ (ex. 250 jours à 99 % → 3).
    /// Le −1e-9 neutralise les erreurs d'arrondi binaire ((1−0.99)·100 = 1.0000000000000009).
    /// </summary>
    private static int TailCount(int n, double confidence) =>
        Math.Max(1, (int)Math.Ceiling((1 - confidence) * n - 1e-9));

    private static void Validate(IReadOnlyList<double> pnl, double confidence)
    {
        if (pnl.Count < 2) throw new ArgumentException("Il faut au moins 2 observations.", nameof(pnl));
        if (confidence is <= 0.5 or >= 1) throw new ArgumentOutOfRangeException(nameof(confidence));
    }
}
