# TicketDesk : remise à niveau .NET pour développeur Java

Une petite API REST de **gestion de tickets de support IT** en ASP.NET Core 8.
Elle reprend tout ce qu'on attend d'un projet .NET d'entreprise : contrôleurs, injection de dépendances, services, repository, EF Core, validation, gestion d'erreurs globale et tests unitaires.
Chaque fichier est commenté avec l'**équivalent Java/Spring**.

---

## 1. Démarrer

Prérequis : [SDK .NET](https://dotnet.microsoft.com/download) 8 ou plus récent (`dotnet --version`).

> Le projet cible `net8.0`. La version LTS actuelle est **.NET 10** (le support de .NET 8 s'est terminé en novembre 2026) : pour passer en .NET 10, mettez `<TargetFramework>net10.0</TargetFramework>` dans les deux `.csproj` et les paquets `Microsoft.EntityFrameworkCore.*` en version 10.x. Le code ne change pas.

```bash
dotnet restore                       # ≈ mvn dependency:resolve
dotnet build                         # ≈ mvn compile
dotnet test                          # ≈ mvn test
dotnet run --project src/TicketDesk.Api   # ≈ mvn spring-boot:run
```

Ouvrez ensuite `http://localhost:5xxx/swagger` (le port s'affiche dans la console).
Pour utiliser SQLite plutôt que la mémoire : dans `appsettings.json`, mettez `"Storage": "Sqlite"`.

Exemples :
```bash
curl -X POST localhost:5000/api/tickets -H "Content-Type: application/json" \
     -d '{"title":"Imprimante HS","priority":"High"}'
curl -X PUT  localhost:5000/api/tickets/1/assign -H "Content-Type: application/json" -d '{"technician":"alice"}'
curl -X PUT  localhost:5000/api/tickets/1/status -H "Content-Type: application/json" -d '{"status":"Resolved"}'
curl localhost:5000/api/tickets/stats
```

## 2. Structure ↔ Spring Boot

| Fichier | Rôle | Équivalent Spring |
|---|---|---|
| `TicketDesk.sln` | regroupe les projets | pom parent multi-modules |
| `*.csproj` | dépendances, version | `pom.xml` |
| `Program.cs` | démarrage + config DI + pipeline | `@SpringBootApplication` + `@Configuration` |
| `appsettings.json` | configuration | `application.yml` |
| `Controllers/TicketsController.cs` | endpoints REST | `@RestController` |
| `Services/TicketService.cs` | logique métier | `@Service` |
| `Repositories/*` | accès aux données | `@Repository` / `JpaRepository` |
| `Data/AppDbContext.cs` | ORM | `EntityManager` (JPA/Hibernate) |
| `Models/Ticket.cs` | entité | `@Entity` |
| `Dtos/TicketDtos.cs` | objets d'API | DTO / records |
| `Middleware/ExceptionHandlingMiddleware.cs` | erreurs globales | `@RestControllerAdvice` |
| `tests/` | tests xUnit | JUnit 5 |

## 3. Fiche Java → C#

| Java | C# |
|---|---|
| `package a.b;` | `namespace A.B;` |
| `import x.y.*;` | `using X.Y;` |
| `final` (champ) / `static final` | `readonly` / `const` |
| `String`, `boolean`, `Integer` | `string`, `bool`, `int?` |
| getter/setter | propriété `public int Id { get; set; }` |
| `record Point(int x, int y)` | `record Point(int X, int Y);` |
| `Optional<T>` | `T?` + `??` (`a ?? b`), `?.` (`user?.Name`) |
| `List<T>` / `ArrayList` | `List<T>` ; lecture seule : `IReadOnlyList<T>` |
| `Map<K,V>` / `HashMap` | `Dictionary<K,V>` |
| `stream().filter().map().collect(toList())` | `.Where().Select().ToList()` (LINQ) |
| `anyMatch` / `allMatch` / `findFirst` | `Any` / `All` / `FirstOrDefault` |
| `Collectors.groupingBy` | `GroupBy(...)` |
| lambda `x -> x * 2` | `x => x * 2` |
| `Function<T,R>`, `Supplier<T>`, `Consumer<T>` | `Func<T,R>`, `Func<T>`, `Action<T>` |
| `CompletableFuture<T>` | `Task<T>` + `async`/`await` |
| try-with-resources | `using var x = ...;` |
| `AutoCloseable` | `IDisposable` |
| `instanceof` + cast | `if (o is Ticket t)` |
| `switch` (Java 21) | switch expression `x switch { ... }` |
| `"Total: " + n` / `String.format` | `$"Total: {n}"` |
| `throws IOException` | rien : aucune exception "checked" |
| `extends` / `implements` | `:` pour les deux |
| `@Override` | `override` (la méthode parente doit être `virtual` ou `abstract`) |
| méthodes non finales par défaut | méthodes **non virtuelles** par défaut |
| `@Annotation` | `[Attribute]` |
| `equals()` / `==` sur String | `==` compare le contenu des `string` |
| generics effacés à l'exécution | generics **conservés** (`typeof(T)` fonctionne) |
| `int`/`Integer` (boxing) | `struct` = type valeur (`int`, `DateTime`, vos `struct`) |
| méthodes d'extension : n'existent pas | `static` + `this` : `public static bool IsBlank(this string s)` |

**Pièges courants pour un développeur Java**
- Convention de nommage : méthodes et propriétés en **PascalCase** (`GetById`), champs privés en `_camelCase`.
- Méthodes non virtuelles par défaut : pour la redéfinir, déclarez la méthode parente `virtual`.
- `async void` : à éviter (sauf pour les event handlers). Renvoyez `Task`.
- Ne bloquez pas sur un `Task` avec `.Result` ou `.Wait()` : utilisez `await` (sinon risque de deadlock).
- LINQ sur `IQueryable` (EF) est traduit en SQL ; sur `IEnumerable`, il s'exécute en mémoire. Exécution différée tant qu'on n'appelle pas `ToList()`/`Count()`...
- Durée de vie DI : n'injectez pas un service `Scoped` (ex. `DbContext`) dans un `Singleton`.

## 4. Commandes CLI utiles

```bash
dotnet new list                         # modèles disponibles (webapi, console, xunit, classlib...)
dotnet new webapi --use-controllers -n MonApi
dotnet add package Microsoft.EntityFrameworkCore.SqlServer
dotnet add reference ../MonLib          # ≈ dépendance vers un autre module
dotnet ef migrations add Init           # (outil : dotnet tool install -g dotnet-ef) ≈ Flyway
dotnet ef database update
dotnet watch run                        # rechargement à chaud ≈ spring-boot-devtools
dotnet publish -c Release               # ≈ mvn package
```

## 5. Exercices pour aller plus loin

1. Ajouter un champ `Category` (Matériel, Logiciel, Réseau) et un filtre `?category=`.
2. Ajouter la pagination (`?page=1&size=20`) avec `Skip()`/`Take()`.
3. Passer en SQLite, puis remplacer `EnsureCreated()` par des **migrations EF**.
4. Écrire un test avec **Moq** (`Mock<ITicketRepository>`) au lieu du repository en mémoire.
5. Écrire un test d'intégration avec `WebApplicationFactory<Program>` (paquet `Microsoft.AspNetCore.Mvc.Testing`, ≈ `@SpringBootTest` + `MockMvc`).
6. Ajouter l'authentification JWT (`AddAuthentication().AddJwtBearer()` + `[Authorize]`, ≈ Spring Security).
7. Réécrire un endpoint en **Minimal API** : `app.MapGet("/api/ping", () => "pong");`.

## 6. Questions d'entretien fréquentes

- Différence entre `.NET Framework`, `.NET Core` et `.NET 5+` ? (*.NET Framework = Windows uniquement, ancien ; .NET 5+ = l'unification multiplateforme, versions LTS : .NET 8, puis .NET 10 (actuelle).*)
- `class` vs `struct` vs `record` ?
- `IEnumerable` vs `IQueryable` ?
- `Singleton` / `Scoped` / `Transient` ?
- Comment fonctionne `async`/`await` ? Que se passe-t-il avec `.Result` ?
- Qu'est-ce qu'un middleware et pourquoi l'ordre compte-t-il ?
- `abstract class` vs `interface` (les interfaces C# peuvent avoir des méthodes par défaut, comme Java 8) ?
- Garbage collector : générations 0/1/2, `IDisposable` et `using`.
