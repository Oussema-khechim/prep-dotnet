using QuantLab.Core.Instruments;
using QuantLab.Core.MathUtils;

namespace QuantLab.Core.Pricing;

/// <summary>
/// Formules fermées de Black-Scholes-Merton (options européennes, dividende continu q).
///   d1 = [ln(S/K) + (r − q + σ²/2)·T] / (σ√T),   d2 = d1 − σ√T
///   Call = S·e^(−qT)·N(d1) − K·e^(−rT)·N(d2)
///   Put  = K·e^(−rT)·N(−d2) − S·e^(−qT)·N(−d1)
/// </summary>
public static class BlackScholes
{
    public static double Price(VanillaOption option, MarketData m)
    {
        EnsureEuropean(option);
        var (d1, d2) = D1D2(option, m);
        double dfR = Math.Exp(-m.Rate * option.Maturity);
        double dfQ = Math.Exp(-m.DividendYield * option.Maturity);

        return option.Type switch
        {
            OptionType.Call => m.Spot * dfQ * Normal.Cdf(d1) - option.Strike * dfR * Normal.Cdf(d2),
            OptionType.Put => option.Strike * dfR * Normal.Cdf(-d2) - m.Spot * dfQ * Normal.Cdf(-d1),
            _ => throw new ArgumentOutOfRangeException(nameof(option))
        };
    }

    public static Greeks Greeks(VanillaOption option, MarketData m)
    {
        EnsureEuropean(option);
        var (d1, d2) = D1D2(option, m);
        double T = option.Maturity, S = m.Spot, K = option.Strike, r = m.Rate, q = m.DividendYield, sigma = m.Volatility;
        double sqrtT = Math.Sqrt(T);
        double dfR = Math.Exp(-r * T), dfQ = Math.Exp(-q * T);
        double pdfD1 = Normal.Pdf(d1);

        // Identiques pour call et put
        double gamma = dfQ * pdfD1 / (S * sigma * sqrtT);
        double vega = S * dfQ * pdfD1 * sqrtT;
        double thetaCommon = -S * dfQ * pdfD1 * sigma / (2 * sqrtT);

        double delta, theta, rho;
        if (option.Type == OptionType.Call)
        {
            delta = dfQ * Normal.Cdf(d1);
            theta = thetaCommon - r * K * dfR * Normal.Cdf(d2) + q * S * dfQ * Normal.Cdf(d1);
            rho = K * T * dfR * Normal.Cdf(d2);
        }
        else
        {
            delta = dfQ * (Normal.Cdf(d1) - 1);
            theta = thetaCommon + r * K * dfR * Normal.Cdf(-d2) - q * S * dfQ * Normal.Cdf(-d1);
            rho = -K * T * dfR * Normal.Cdf(-d2);
        }

        // Conventions de desk : vega/rho pour 1 %, theta par jour
        return new Greeks(delta, gamma, vega / 100.0, theta / 365.0, rho / 100.0);
    }

    // Tuple nommé en retour (pas d'équivalent direct en Java, qui demanderait un record/une classe)
    private static (double D1, double D2) D1D2(VanillaOption o, MarketData m)
    {
        double volSqrtT = m.Volatility * Math.Sqrt(o.Maturity);
        double d1 = (Math.Log(m.Spot / o.Strike) + (m.Rate - m.DividendYield + 0.5 * m.Volatility * m.Volatility) * o.Maturity) / volSqrtT;
        return (d1, d1 - volSqrtT);
    }

    private static void EnsureEuropean(VanillaOption o)
    {
        if (o.Style != ExerciseStyle.European)
            throw new NotSupportedException("Black-Scholes ne price que les options européennes. Utilisez BinomialTree.");
    }
}
