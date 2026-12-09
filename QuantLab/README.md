# QuantLab : bibliothèque de pricing et de risque en C#

Projet de préparation à un poste **IT Quant / Global Markets**. C'est une bibliothèque .NET 8 sans aucune dépendance externe. Elle couvre ce qu'on vous demandera d'expliquer, ou de coder, en entretien :

| Module | Contenu |
|---|---|
| `Pricing/BlackScholes.cs` | prix des calls/puts européens + **Greeks** analytiques (Δ, Γ, Vega, Θ, ρ) |
| `Pricing/ImpliedVolatility.cs` | **volatilité implicite** (Newton-Raphson + repli dichotomie) |
| `Pricing/MonteCarlo.cs` | **Monte Carlo** parallèle, variables antithétiques, erreur standard, option **asiatique** |
| `Pricing/BinomialTree.cs` | **arbre CRR**, exercice **américain** |
| `Rates/Bond.cs` | obligation à taux fixe : prix, **YTM**, **duration**, **convexité**, **DV01** |
| `Rates/YieldCurve.cs` | **courbe zéro-coupon**, facteurs d'actualisation, taux forward, choc parallèle |
| `Risk/ValueAtRisk.cs` | **VaR** historique et paramétrique, **Expected Shortfall** |
| `Risk/Portfolio.cs` | book d'options : Greeks agrégés, VaR Monte Carlo en *full revaluation* |
| `MathUtils/Normal.cs` | loi normale (N, N⁻¹, densité), générateur gaussien |

```
QuantLab.sln
├── src/QuantLab.Core    bibliothèque (classlib ≈ jar)
├── src/QuantLab.Demo    application console qui exerce tout
└── tests/QuantLab.Tests 33 tests xUnit (valeurs de référence Hull, parité, convergence…)
```

## Lancer

```bash
dotnet test
dotnet run --project src/QuantLab.Demo -c Release     # toujours mesurer les perfs en Release
```

Extrait de la sortie :
```
            Prix     Delta     Gamma      Vega   Theta/j       Rho
Call     10.4506    0.6368    0.0188    0.3752   -0.0176    0.5323
Put       5.5735   -0.3632    0.0188    0.3752   -0.0045   -0.4189
Put   q=3% : BS=6.7309  arbre EU=6.7290  arbre US=6.9719  prime d'exercice anticipé=0.2429
y=4.0 %  prix=100.0000  D_mac=4.581  D_mod=4.491  convexité=23.50  DV01=0.0449
VaR 99% 1j (full reval MC) : 239.78   ES 99% : 275.02
```

> Le projet cible `net8.0`. Pour passer à .NET 10 (LTS actuelle), mettez `net10.0` dans les `.csproj` : le code est inchangé.

---

## 1. Rappels de finance (ce qu'il faut savoir expliquer)

### Options et Black-Scholes
- **Call** : droit d'acheter au strike K à la maturité T. Payoff max(S_T − K, 0). **Put** : max(K − S_T, 0).
- **Européenne** : exercice à T seulement. **Américaine** : à tout moment jusqu'à T.
- Hypothèses BS : le sous-jacent suit un mouvement brownien géométrique, la volatilité et le taux sont constants, pas de frictions, couverture continue.
- **Pricing risque-neutre** : prix = e^(−rT)·E^Q[payoff]. Sous Q, le sous-jacent a pour drift r − q (et non son rendement réel). C'est ce qu'implémente le Monte Carlo.
- **Parité call-put** : C − P = S·e^(−qT) − K·e^(−rT). Elle ne dépend d'aucun modèle (c'est un argument d'arbitrage) et fait un excellent test unitaire.

### Les Greeks
| Greek | Définition | Intuition / usage desk |
|---|---|---|
| **Delta** Δ | ∂V/∂S | quantité de sous-jacent pour se couvrir (*delta hedge*). Call ∈ [0,1], put ∈ [−1,0] |
| **Gamma** Γ | ∂²V/∂S² | variation du delta : fréquence de re-couverture. Long option ⇒ Γ > 0 |
| **Vega** | ∂V/∂σ | exposition à la volatilité (ici pour +1 point de vol) |
| **Theta** Θ | ∂V/∂t | érosion temporelle (ici par jour). Long gamma ⇔ theta négatif |
| **Rho** ρ | ∂V/∂r | sensibilité au taux |

Relation clé (P&L d'un book delta-neutre sur dt) : **P&L ≈ ½·Γ·(ΔS)² + Θ·dt**. Celui qui est long gamma "paie" le theta et gagne sur les grands mouvements.

### Volatilité implicite
On ne l'observe pas, on l'*inverse* : c'est la σ qui fait coller BS au prix de marché. Tracée par strike et par maturité, elle forme le **smile** ou **skew** et la **nappe de vol**. Newton converge en quelques itérations grâce à la vega. Il faut un repli (la dichotomie) quand la vega est quasi nulle, c'est-à-dire pour les options très en dehors ou très dans la monnaie.

### Monte Carlo
- Erreur standard ∝ 1/√N : pour diviser l'erreur par 10, il faut 100 fois plus de trajectoires.
- Réduction de variance : **antithétiques** (implémenté), variables de contrôle, quasi-aléatoire (Sobol), importance sampling.
- Indispensable pour les payoffs **dépendant du chemin** (asiatiques, barrières, lookback) et pour les problèmes de grande dimension (paniers).
- Américaines en MC : algorithme de **Longstaff-Schwartz** (régression), voir les exercices.

### Arbres binomiaux
Ils discrétisent le sous-jacent en hausses et baisses. On remonte l'arbre depuis la maturité en prenant, à chaque nœud, **max(continuation, exercice)** : c'est ce qui permet de traiter l'exercice américain. Un **call américain sans dividende vaut le call européen** (il n'est jamais optimal de l'exercer tôt), et le test le vérifie. Le put américain, lui, vaut plus.

### Taux et obligations
- **YTM** : le taux unique qui égalise la somme des flux actualisés et le prix.
- **Duration modifiée** : ΔP/P ≈ −D·Δy. **Convexité** : terme correctif ½·C·Δy². La duration d'un zéro-coupon est égale à sa maturité.
- **DV01 / PV01** : variation de prix pour 1 point de base. C'est la mesure de risque de taux des desks.
- **Courbe zéro-coupon** : on la construit par **bootstrapping** à partir des instruments cotés (dépôts, futures, swaps), et on en tire les facteurs d'actualisation DF(t) = e^(−z·t) et les taux forward.

### Risque de marché
- **VaR α à h jours** : la perte qui n'est dépassée qu'avec une probabilité 1 − α. Elle se calcule de trois façons :
  - *historique* : on rejoue les rendements passés ;
  - *paramétrique* : on suppose une loi normale, VaR = −(μ + σ·N⁻¹(1−α)) ;
  - *Monte Carlo* : on simule des scénarios et on re-price le book.
- La VaR **n'est pas sous-additive**, donc pas cohérente au sens d'Artzner. L'**Expected Shortfall**, moyenne des pertes au-delà de la VaR, l'est : c'est la mesure retenue par **FRTB** (Bâle III), à 97,5 %.
- La VaR paramétrique en delta ignore le gamma. Pour un book d'options, on fait de la **full revaluation** (implémentée) ou on passe par l'approximation **delta-gamma**.
- Règle de la racine du temps : VaR_h ≈ VaR_1j·√h. Elle n'est valable que si les rendements sont i.i.d.

---

## 2. C# et performance : ce qu'on attend en IT Quant

| Sujet | Dans le code | À savoir dire en entretien |
|---|---|---|
| `double` vs `decimal` | `double` partout dans le pricing | `double` (IEEE 754, rapide) pour les calculs ; `decimal` (base 10, exact, ~10× plus lent) pour les montants comptables et les règlements. ≈ `double` vs `BigDecimal` |
| Types valeur | `readonly record struct Greeks` | les `struct` sont alloués sur la pile ou en ligne dans les tableaux, sans pression sur le GC. Java n'a pas d'équivalent (en attendant Valhalla) |
| `Span<T>` / `stackalloc` | `ReadOnlySpan<double>` dans `Normal.InverseCdf` | vue sur une zone mémoire, sans allocation ni copie |
| Parallélisme | `Parallel.For` dans `MonteCarloEngine` | un générateur aléatoire par bloc (`Random` n'est pas thread-safe) ; chaque bloc écrit dans sa propre case, donc pas de verrou ; résultats **reproductibles** en parallèle comme en séquentiel (c'est testé) |
| Immutabilité | `record`, expressions `with` | données de marché partageables entre threads sans risque ; bumps de risque via `market with { Spot = ... }` |
| Mesure | `Stopwatch`, build `Release` | pour un benchmark sérieux : **BenchmarkDotNet** (≈ JMH) |
| Culture | `CultureInfo.InvariantCulture` dans la démo | sinon "10,45" sur un poste français, ce qui casse les CSV et les parsers |
| Async vs parallèle | — | `async/await` pour les **E/S** (accès au marché, base de données) ; `Parallel`/`Task.Run` pour le **calcul**. Ne pas confondre |

Les écosystèmes que vous croiserez en salle de marché : **Excel-DNA** (fonctions C# exposées dans Excel, très répandu), **QuantLib** (C++, avec des bindings .NET), **MathNet.Numerics**, des bus de messages (Kafka, Solace), et du WPF ou Blazor pour les outils internes.

---

## 3. Questions d'entretien IT Quant

1. Démontrez la parité call-put sans modèle.
2. Pourquoi le gamma d'un call est-il maximal à la monnaie et proche de l'échéance ?
3. Un trader est long 1 000 calls. Comment se couvre-t-il en delta ? Que se passe-t-il quand le spot bouge ?
4. Pourquoi un call américain sans dividende vaut-il le call européen ? Et le put ?
5. Comment trouver la volatilité implicite ? Que faire si Newton diverge ?
6. Comment réduire la variance d'un Monte Carlo ? Comment pricer une américaine en Monte Carlo ?
7. Quelle est la différence entre VaR et Expected Shortfall ? Pourquoi le régulateur est-il passé à l'ES ?
8. Pourquoi la VaR paramétrique sous-estime-t-elle le risque d'un vendeur d'options ?
9. Qu'est-ce que la duration d'un zéro-coupon ? Pourquoi la convexité est-elle "désirable" ?
10. Comment construire une courbe de taux à partir de swaps ?
11. *(code)* Écrivez N(x), puis un pricer BS, puis un Monte Carlo, en 30 minutes. Les tests de ce projet font une bonne liste de contrôle.
12. *(.NET)* `struct` ou `class` ? `double` ou `decimal` ? Comment paralléliser un Monte Carlo de façon reproductible ?

## 4. Exercices pour aller plus loin

1. **Options à barrière** (knock-out) en Monte Carlo, puis comparez avec la formule fermée de Reiner-Rubinstein.
2. **Variable de contrôle** : pricez l'asiatique arithmétique en utilisant l'asiatique géométrique, qui a une formule fermée, comme contrôle. Mesurez le gain de variance.
3. **Longstaff-Schwartz** pour le put américain, à comparer avec l'arbre binomial.
4. **Bootstrapping** d'une courbe à partir de taux de dépôts et de taux de swaps au pair.
5. **Smile** : générez des prix pour plusieurs strikes, calculez la volatilité implicite de chacun, exportez en CSV et tracez.
6. **Benchmark** avec BenchmarkDotNet : `class` contre `struct`, `Math.Pow` contre la multiplication itérative dans l'arbre, `Parallel.For` contre une boucle simple.
7. **VaR historique multi-actifs** : chargez un CSV de cours (`File.ReadLines` + LINQ), calculez les rendements et la VaR d'un portefeuille actions.
8. **Exposez la bibliothèque** dans une API ASP.NET Core (cf. projet TicketDesk), par exemple `POST /api/price` → prix et Greeks.
