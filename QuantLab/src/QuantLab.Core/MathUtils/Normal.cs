namespace QuantLab.Core.MathUtils;

/// <summary>
/// Loi normale centrée réduite N(0,1). .NET n'a pas de fonction de répartition normale
/// dans la bibliothèque standard (pas plus que Java) : on l'implémente.
/// En production, on utiliserait une librairie (MathNet.Numerics ≈ Apache Commons Math).
/// </summary>
public static class Normal
{
    private const double InvSqrt2Pi = 0.398942280401432677940;

    /// <summary>Densité φ(x).</summary>
    public static double Pdf(double x) => InvSqrt2Pi * Math.Exp(-0.5 * x * x);

    /// <summary>
    /// Fonction de répartition N(x) : algorithme de Hart (1968) tel que présenté par
    /// G. West, "Better approximations to cumulative normal functions". Précision ≈ 1e-14.
    /// </summary>
    public static double Cdf(double x)
    {
        double xAbs = Math.Abs(x);
        double c;

        if (xAbs > 37.0)
        {
            c = 0.0;
        }
        else
        {
            double e = Math.Exp(-xAbs * xAbs / 2.0);
            if (xAbs < 7.07106781186547)
            {
                double b = 3.52624965998911e-02 * xAbs + 0.700383064443688;
                b = b * xAbs + 6.37396220353165;
                b = b * xAbs + 33.912866078383;
                b = b * xAbs + 112.079291497871;
                b = b * xAbs + 221.213596169931;
                b = b * xAbs + 220.206867912376;
                c = e * b;
                b = 8.83883476483184e-02 * xAbs + 1.75566716318264;
                b = b * xAbs + 16.064177579207;
                b = b * xAbs + 86.7807322029461;
                b = b * xAbs + 296.564248779674;
                b = b * xAbs + 637.333633378831;
                b = b * xAbs + 793.826512519948;
                b = b * xAbs + 440.413735824752;
                c /= b;
            }
            else
            {
                double b = xAbs + 0.65;
                b = xAbs + 4.0 / b;
                b = xAbs + 3.0 / b;
                b = xAbs + 2.0 / b;
                b = xAbs + 1.0 / b;
                c = e / b / 2.506628274631;
            }
        }

        return x > 0 ? 1.0 - c : c;
    }

    /// <summary>Quantile N⁻¹(p) : algorithme d'Acklam (précision ≈ 1e-9). Utilisé pour la VaR paramétrique.</summary>
    public static double InverseCdf(double p)
    {
        if (p is <= 0.0 or >= 1.0)
            throw new ArgumentOutOfRangeException(nameof(p), "p doit être dans ]0, 1[.");

        // Tableaux statiques en lecture seule (≈ private static final double[])
        ReadOnlySpan<double> a = [-3.969683028665376e+01, 2.209460984245205e+02, -2.759285104469687e+02,
                                   1.383577518672690e+02, -3.066479806614716e+01, 2.506628277459239e+00];
        ReadOnlySpan<double> b = [-5.447609879822406e+01, 1.615858368580409e+02, -1.556989798598866e+02,
                                   6.680131188771972e+01, -1.328068155288572e+01];
        ReadOnlySpan<double> c = [-7.784894002430293e-03, -3.223964580411365e-01, -2.400758277161838e+00,
                                  -2.549732539343734e+00, 4.374664141464968e+00, 2.938163982698783e+00];
        ReadOnlySpan<double> d = [7.784695709041462e-03, 3.224671290700398e-01, 2.445134137142996e+00,
                                  3.754408661907416e+00];
        const double pLow = 0.02425;

        if (p < pLow)
        {
            double q = Math.Sqrt(-2 * Math.Log(p));
            return (((((c[0] * q + c[1]) * q + c[2]) * q + c[3]) * q + c[4]) * q + c[5]) /
                   ((((d[0] * q + d[1]) * q + d[2]) * q + d[3]) * q + 1);
        }
        if (p > 1 - pLow)
        {
            double q = Math.Sqrt(-2 * Math.Log(1 - p));
            return -(((((c[0] * q + c[1]) * q + c[2]) * q + c[3]) * q + c[4]) * q + c[5]) /
                    ((((d[0] * q + d[1]) * q + d[2]) * q + d[3]) * q + 1);
        }

        double u = p - 0.5, r = u * u;
        return (((((a[0] * r + a[1]) * r + a[2]) * r + a[3]) * r + a[4]) * r + a[5]) * u /
               (((((b[0] * r + b[1]) * r + b[2]) * r + b[3]) * r + b[4]) * r + 1);
    }
}

/// <summary>
/// Générateur de N(0,1). System.Random n'a pas de NextGaussian() (contrairement à java.util.Random) :
/// méthode polaire de Marsaglia. Pas thread-safe : une instance par thread.
/// </summary>
public sealed class GaussianGenerator(int seed)
{
    private readonly Random _rng = new(seed);
    private double _spare;
    private bool _hasSpare;

    public double Next()
    {
        if (_hasSpare)
        {
            _hasSpare = false;
            return _spare;
        }

        double u, v, s;
        do
        {
            u = 2.0 * _rng.NextDouble() - 1.0;
            v = 2.0 * _rng.NextDouble() - 1.0;
            s = u * u + v * v;
        } while (s >= 1.0 || s == 0.0);

        double factor = Math.Sqrt(-2.0 * Math.Log(s) / s);
        _spare = v * factor;
        _hasSpare = true;
        return u * factor;
    }
}
