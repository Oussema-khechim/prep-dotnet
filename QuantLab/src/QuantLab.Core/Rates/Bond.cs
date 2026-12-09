namespace QuantLab.Core.Rates;

/// <summary>
/// Obligation à taux fixe (in fine). Maturité en années, coupons versés `Frequency` fois par an.
/// Simplification : la maturité est un multiple de la période de coupon (pas de coupon couru).
/// </summary>
public sealed record FixedRateBond(double FaceValue, double CouponRate, double Maturity, int Frequency = 1)
{
    /// <summary>Échéancier (date en années, flux). IEnumerable + yield return ≈ un Iterator Java paresseux.</summary>
    public IEnumerable<(double Time, double CashFlow)> CashFlows()
    {
        int n = (int)Math.Round(Maturity * Frequency);
        double coupon = FaceValue * CouponRate / Frequency;
        for (int i = 1; i <= n; i++)
        {
            double t = (double)i / Frequency;
            yield return (t, i == n ? coupon + FaceValue : coupon);
        }
    }

    /// <summary>Prix à partir d'un rendement actuariel y (composé `Frequency` fois par an).</summary>
    public double PriceFromYield(double y) =>
        CashFlows().Sum(cf => cf.CashFlow / Math.Pow(1 + y / Frequency, cf.Time * Frequency));

    /// <summary>Prix actualisé sur une courbe de taux zéro-coupon.</summary>
    public double PriceFromCurve(YieldCurve curve) =>
        CashFlows().Sum(cf => cf.CashFlow * curve.DiscountFactor(cf.Time));

    /// <summary>Taux de rendement actuariel (YTM) : résolution par dichotomie, robuste et suffisante ici.</summary>
    public double YieldToMaturity(double price, double tolerance = 1e-10)
    {
        double lo = -0.5, hi = 1.0;   // le prix est décroissant en y
        for (int i = 0; i < 200; i++)
        {
            double mid = 0.5 * (lo + hi);
            if (PriceFromYield(mid) > price) lo = mid; else hi = mid;
            if (hi - lo < tolerance) break;
        }
        return 0.5 * (lo + hi);
    }

    /// <summary>Duration de Macaulay (années) : maturité moyenne pondérée par la valeur actuelle des flux.</summary>
    public double MacaulayDuration(double y)
    {
        double price = PriceFromYield(y);
        return CashFlows().Sum(cf => cf.Time * cf.CashFlow / Math.Pow(1 + y / Frequency, cf.Time * Frequency)) / price;
    }

    /// <summary>Duration modifiée : variation relative de prix pour +1 de taux. ΔP/P ≈ −D_mod·Δy</summary>
    public double ModifiedDuration(double y) => MacaulayDuration(y) / (1 + y / Frequency);

    /// <summary>DV01 : variation de prix pour +1 point de base (0,01 %).</summary>
    public double Dv01(double y) => ModifiedDuration(y) * PriceFromYield(y) * 0.0001;

    /// <summary>Convexité : ΔP/P ≈ −D_mod·Δy + ½·C·Δy²</summary>
    public double Convexity(double y)
    {
        double price = PriceFromYield(y);
        double f = Frequency;
        double sum = CashFlows().Sum(cf =>
        {
            double k = cf.Time * f;   // numéro de période
            return cf.CashFlow * k * (k + 1) / Math.Pow(1 + y / f, k + 2);
        });
        return sum / (price * f * f);
    }
}
