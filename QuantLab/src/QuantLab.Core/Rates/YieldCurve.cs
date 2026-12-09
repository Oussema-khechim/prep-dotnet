namespace QuantLab.Core.Rates;

/// <summary>
/// Courbe de taux zéro-coupon (taux continus), interpolation linéaire des taux,
/// extrapolation plate aux extrémités. DF(t) = e^(−z(t)·t)
/// </summary>
public sealed class YieldCurve
{
    private readonly double[] _tenors;
    private readonly double[] _zeroRates;

    public YieldCurve(IReadOnlyList<double> tenors, IReadOnlyList<double> zeroRates)
    {
        if (tenors.Count != zeroRates.Count || tenors.Count == 0)
            throw new ArgumentException("Les ténors et les taux doivent avoir la même taille (non nulle).");
        _tenors = [.. tenors];        // "collection expression" + spread (C# 12) : copie défensive
        _zeroRates = [.. zeroRates];
        for (int i = 1; i < _tenors.Length; i++)
            if (_tenors[i] <= _tenors[i - 1]) throw new ArgumentException("Les ténors doivent être strictement croissants.");
    }

    public double ZeroRate(double t)
    {
        if (t <= _tenors[0]) return _zeroRates[0];
        if (t >= _tenors[^1]) return _zeroRates[^1];   // ^1 = dernier élément (index depuis la fin)

        int i = Array.BinarySearch(_tenors, t);   // ≈ Arrays.binarySearch
        if (i >= 0) return _zeroRates[i];
        i = ~i;                                    // point d'insertion
        double w = (t - _tenors[i - 1]) / (_tenors[i] - _tenors[i - 1]);
        return _zeroRates[i - 1] + w * (_zeroRates[i] - _zeroRates[i - 1]);
    }

    public double DiscountFactor(double t) => Math.Exp(-ZeroRate(t) * t);

    /// <summary>Taux forward continu entre t1 et t2 : f = (z2·t2 − z1·t1) / (t2 − t1)</summary>
    public double ForwardRate(double t1, double t2) =>
        (ZeroRate(t2) * t2 - ZeroRate(t1) * t1) / (t2 - t1);

    /// <summary>Déplacement parallèle de la courbe (scénario de stress, calcul de sensibilité).</summary>
    public YieldCurve Shift(double bp) => new(_tenors, _zeroRates.Select(z => z + bp / 10_000.0).ToArray());
}
