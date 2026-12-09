using System.Diagnostics;
using System.Globalization;
using QuantLab.Core.Instruments;
using QuantLab.Core.Pricing;
using QuantLab.Core.Rates;
using QuantLab.Core.Risk;

// Point décimal quel que soit l'OS (sinon "10,45" en culture française)
CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;

var market = new MarketData(Spot: 100, Rate: 0.05, Volatility: 0.20, DividendYield: 0.0);
var call = new VanillaOption(OptionType.Call, Strike: 100, Maturity: 1.0);
var put = call with { Type = OptionType.Put };

Title("1. Black-Scholes : prix et Greeks (S=100, K=100, T=1an, r=5%, σ=20%)");
Console.WriteLine($"{"",-6}{"Prix",10}{"Delta",10}{"Gamma",10}{"Vega",10}{"Theta/j",10}{"Rho",10}");
foreach (var o in new[] { call, put })
{
    var g = BlackScholes.Greeks(o, market);
    Console.WriteLine($"{o.Type,-6}{BlackScholes.Price(o, market),10:F4}{g.Delta,10:F4}{g.Gamma,10:F4}{g.Vega,10:F4}{g.Theta,10:F4}{g.Rho,10:F4}");
}
double parity = BlackScholes.Price(call, market) - BlackScholes.Price(put, market)
                - (market.Spot - call.Strike * Math.Exp(-market.Rate * call.Maturity));
Console.WriteLine($"Parité call-put  C − P − (S − K·e^(−rT)) = {parity:E2}");

Title("2. Volatilité implicite (aller-retour)");
foreach (var marketPrice in new[] { 8.0, 10.4506, 15.0 })
    Console.WriteLine($"Call coté {marketPrice,8:F4}  →  σ implicite = {ImpliedVolatility.Solve(call, market, marketPrice):P3}");

Title("3. Monte Carlo vs formule fermée");
foreach (var parallel in new[] { false, true })
{
    var engine = new MonteCarloEngine(paths: 2_000_000, seed: 42, parallel: parallel);
    var sw = Stopwatch.StartNew();   // ≈ System.nanoTime()
    var mc = engine.PriceEuropean(call, market);
    sw.Stop();
    var (lo, hi) = mc.ConfidenceInterval95;
    Console.WriteLine($"{(parallel ? "Parallèle " : "Séquentiel")}: {mc.Price:F4} ± {1.96 * mc.StandardError:F4}  IC95=[{lo:F4}; {hi:F4}]  en {sw.ElapsedMilliseconds} ms");
}
Console.WriteLine($"Black-Scholes : {BlackScholes.Price(call, market):F4}");

var asian = new MonteCarloEngine(500_000).PriceAsian(call, market, fixings: 12);
Console.WriteLine($"Call asiatique (moyenne mensuelle) : {asian.Price:F4} ± {1.96 * asian.StandardError:F4}  (moins cher : la moyenne réduit la vol)");

Title("4. Options américaines (arbre binomial CRR)");
var marketDiv = market with { DividendYield = 0.03 };
foreach (var type in new[] { OptionType.Call, OptionType.Put })
{
    var eu = new VanillaOption(type, 100, 1.0);
    var am = eu with { Style = ExerciseStyle.American };
    double bs = BlackScholes.Price(eu, marketDiv), euTree = BinomialTree.Price(eu, marketDiv, 1000), amTree = BinomialTree.Price(am, marketDiv, 1000);
    Console.WriteLine($"{type,-5} q=3% : BS={bs:F4}  arbre EU={euTree:F4}  arbre US={amTree:F4}  prime d'exercice anticipé={amTree - euTree:F4}");
}

Title("5. Obligation 5 ans, coupon 4 % semestriel, nominal 100");
var bond = new FixedRateBond(FaceValue: 100, CouponRate: 0.04, Maturity: 5, Frequency: 2);
foreach (var y in new[] { 0.03, 0.04, 0.05 })
    Console.WriteLine($"y={y:P1}  prix={bond.PriceFromYield(y),8:F4}  D_mac={bond.MacaulayDuration(y):F3}  D_mod={bond.ModifiedDuration(y):F3}  convexité={bond.Convexity(y):F2}  DV01={bond.Dv01(y):F4}");
Console.WriteLine($"YTM pour un prix de 98.50 : {bond.YieldToMaturity(98.50):P4}");

var curve = new YieldCurve([0.5, 1, 2, 3, 5, 10], [0.030, 0.032, 0.035, 0.037, 0.040, 0.043]);
double pCurve = bond.PriceFromCurve(curve), pUp = bond.PriceFromCurve(curve.Shift(+1));
Console.WriteLine($"Prix sur courbe : {pCurve:F4}   après +1bp : {pUp:F4}   DV01 courbe : {pCurve - pUp:F4}");
Console.WriteLine($"Forward 1an dans 2ans : {curve.ForwardRate(2, 3):P3}");

Title("6. Risque d'un book d'options : Greeks agrégés et VaR 1 jour");
var book = new OptionPortfolio([
    new("Long 100 calls 100",      new VanillaOption(OptionType.Call, 100, 0.5),  100),
    new("Short 150 puts 90",       new VanillaOption(OptionType.Put,   90, 0.25), -150),
    new("Long 50 calls 110 1an",   new VanillaOption(OptionType.Call, 110, 1.0),   50),
]);
var bg = book.AggregatedGreeks(market);
Console.WriteLine($"Valeur du book : {book.MarketValue(market):F2}");
Console.WriteLine($"Delta={bg.Delta:F2}  Gamma={bg.Gamma:F4}  Vega={bg.Vega:F2}  Theta/j={bg.Theta:F2}");

var pnl = book.SimulateOneDayPnl(market, scenarios: 20_000);
double var99 = ValueAtRisk.Historical(pnl, 0.99);
Console.WriteLine($"VaR 99% 1j (full reval MC) : {var99:F2}   ES 99% : {ValueAtRisk.ExpectedShortfall(pnl, 0.99):F2}");
Console.WriteLine($"VaR 99% 1j (paramétrique)  : {ValueAtRisk.Parametric(pnl, 0.99):F2}   (écart attendu si le gamma domine : P&L non normal)");
Console.WriteLine($"VaR 99% 10j (√t)           : {ValueAtRisk.ScaleToHorizon(var99, 10):F2}");

static void Title(string s)
{
    Console.WriteLine();
    Console.WriteLine(s);
    Console.WriteLine(new string('─', s.Length));
}
