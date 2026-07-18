# DogBreeding Platform — тестове завдання

Міні-API для платформи кінологів: заводчик публікує картку виводка (`Litter`),
але лише після схвалення адміністратором і в межах ліміту безкоштовних публікацій.
Реалізовано два ендпоінти — публікація виводка (з транзакційним списанням бонусу
та аудитом) і список виводків заводчика з фільтрацією й пагінацією.

## Стек

- .NET 8 / ASP.NET Core Web API
- Entity Framework Core 8 + SQLite
- xUnit + Moq (unit-тести)
- Swagger (Swashbuckle) — доступний у Development
- React 18 + Vite (фронтенд)

## Структура проєкту

Clean Architecture, чотири шари. Залежності спрямовані всередину — до Domain.

```
src/
  DogBreeding.Domain/          сутності, enum, доменні винятки. Без зовнішніх залежностей
  DogBreeding.Application/     сервіси, DTO, інтерфейси репозиторіїв та UoW. Залежить лише від Domain
  DogBreeding.Infrastructure/  EF Core: DbContext, конфігурації, міграції, репозиторії, UoW,
                               ConsoleNotificationService. Залежить від Application
  DogBreeding.Api/             контролер, exception middleware, DI. Залежить від Application та Infrastructure
tests/
  DogBreeding.Tests/           unit-тести на сервіси та доменні сутності (Moq)
  DogBreeding.IntegrationTests/ integration-тест race condition на реальному SQLite
frontend/                      React + Vite, мінімальний UI над обома ендпоінтами
```

`Api → Infrastructure → Application → Domain`

Ключове: EF Core присутній **тільки** в Infrastructure. Інтерфейси репозиторіїв
(`ILitterRepository`, `IBreederBenefitRepository`, `IAuditLogRepository`) та `IUnitOfWork`
оголошені в Application, а реалізовані в Infrastructure — Application нічого не знає
про `DbContext`. Бізнес-логіка живе в сервісах, контролер лише делегує.

## Запуск

Потрібен **.NET SDK 8**. У корені є `global.json`, який фіксує версію `8.0.422`
з `rollForward: latestMinor` — тобто підійде будь-який встановлений 8.0.x SDK
не нижче за вказаний. Якщо у вас лише .NET 9+, встановіть SDK 8 або тимчасово
видаліть `global.json`.

```bash
git clone https://github.com/R3shotka/DogBreedingPlatform.git
cd DogBreedingPlatform
dotnet run --project src/DogBreeding.Api
```

Далі відкрийте Swagger: http://localhost:5259/swagger

База даних **створюється автоматично при першому старті**: у `Program.cs` викликається
`dbContext.Database.Migrate()`, який накатує міграції разом із seed-даними.
Жодних ручних кроків (`dotnet ef database update`) не потрібно. Файл `dogbreeding.db`
з'явиться в `src/DogBreeding.Api/` і навмисно не комітиться (він у `.gitignore`).

Щоб почати з чистої бази — просто видаліть `src/DogBreeding.Api/dogbreeding.db`
і запустіть застосунок знову.

## Фронтенд

Мінімальний React-інтерфейс над обома ендпоінтами: список виводків з фільтром за
статусом і пагінацією, кнопка публікації для виводків зі статусом `Approved`, поле
для введення Breeder Id. Стилі мінімальні й свідомо обмежені — UI поза скоупом
основного завдання (детальніше в `docs/features/frontend-basic/spec.md`).

Потрібен **Node.js 18+**.

```bash
cd frontend
npm install
npm run dev
```

Відкрийте: http://localhost:5173

**Бекенд і фронтенд — два незалежні процеси**, кожен запускається у своєму терміналі.
Зв'язок між ними через CORS (без Vite-проксі): бекенд на порту `5259` явно дозволяє
origin `http://localhost:5173`. Обидва мають бути запущені одночасно.

Щоб одразу побачити список виводків, вставте готовий Breeder Id із seed-даних:

```
11111111-1111-1111-1111-111111111111
```

## Seed data

Дані засіяні через `HasData` і лежать усередині міграцій.

**Заводчик** (`BreederBenefits`):

| BreederId | FreeLimit | UsedCount |
|---|---|---|
| `11111111-1111-1111-1111-111111111111` | 3 | 0 |

**Виводки** (`Litters`), усі належать заводчику вище:

14 записів з усіма чотирма статусами (4 × Draft, 3 × Submitted, 4 × Approved, 3 × Published),
дати `CreatedAt` — з `2026-07-01` по `2026-07-14`. Додані міграцією `AddMoreLitterSeedData`
для демонстрації пагінації та фільтрації у фронтенді.

Два оригінальні записи з першої міграції (`InitialCreate`):

| Id | Status | Примітка |
|---|---|---|
| `22222222-2222-2222-2222-222222222222` | `Approved` | можна опублікувати одразу |
| `33333333-3333-3333-3333-333333333333` | `Draft` | публікація неможлива |

## Авторизація

Справжньої автентифікації немає — згідно з умовою вона імітується HTTP-заголовком
`X-Breeder-Id`, який містить GUID поточного заводчика. Заголовок обов'язковий для
обох ендпоінтів.
Читання й валідація заголовка винесені з контролера в окремий
`BreederContextMiddleware`, а доступ до значення для сервісів — через абстракцію
`IBreederContext` (Application-інтерфейс, реалізація `HttpBreederContext` в Api-шарі).
Middleware перевіряє метадані endpoint'а (`[RequireBreederContext]`), тому Swagger UI
та інші службові маршрути не вимагають заголовка.

## Ендпоінти

### `POST /api/litters/{litterId}/publish`

Публікує виводок, списуючи одну безкоштовну публікацію.

Перевірки виконуються **в такому порядку** (порядок важливий — він визначає, яку
саме причину відмови отримає клієнт і що потрапить в `AuditLog`):

1. виводок існує — інакше `404`;
2. виводок належить заводчику з заголовка — інакше `403`;
3. статус виводка = `Approved` — інакше `400` (у т. ч. для вже опублікованого,
   що захищає від повторного списання бонусу);
4. для заводчика існує запис `BreederBenefit` — інакше `404`;
5. є вільний безкоштовний слот — інакше `400`.

**Якщо ліміт доступний:** резервування слоту виконується атомарно на рівні SQL
(`UPDATE BreederBenefits SET UsedCount = UsedCount + 1 WHERE BreederId = @id AND UsedCount < FreeLimit`,
через `ExecuteUpdateAsync`) — це унеможливлює race condition при паралельних
запитах одного заводчика. Резервування слоту, зміна статусу `Litter` на `Published`
і запис в `AuditLog` виконуються в **явній транзакції**
(`BeginTransactionAsync` → `SaveChangesAsync` → `CommitTransactionAsync`, з гарантованим
`RollbackTransactionAsync` у `finally` при будь-якому збої) — застосуються всі три
зміни, або жодна. Після успішного коміту (і тільки після нього) викликається
`INotificationService` — імітація email, яка пише повідомлення в консоль.

**Якщо ліміт вичерпано:** статус **не** змінюється, `UsedCount` **не** змінюється,
в `AuditLog` пишеться `"Publish attempt failed - limits exceeded"` (і зберігається
в БД), після чого повертається `400`. Нотифікація **не** відправляється.

Відповідь при успіху: `204 No Content`.

```bash
# успішна публікація (204)
curl -i -X POST http://localhost:5259/api/litters/22222222-2222-2222-2222-222222222222/publish \
  -H "X-Breeder-Id: 11111111-1111-1111-1111-111111111111"

# спроба опублікувати Draft (400)
curl -i -X POST http://localhost:5259/api/litters/33333333-3333-3333-3333-333333333333/publish \
  -H "X-Breeder-Id: 11111111-1111-1111-1111-111111111111"

# чужий виводок (403)
curl -i -X POST http://localhost:5259/api/litters/33333333-3333-3333-3333-333333333333/publish \
  -H "X-Breeder-Id: 99999999-9999-9999-9999-999999999999"

# неіснуючий виводок (404)
curl -i -X POST http://localhost:5259/api/litters/00000000-0000-0000-0000-000000000009/publish \
  -H "X-Breeder-Id: 11111111-1111-1111-1111-111111111111"
```

Щоб побачити вичерпання ліміту (`FreeLimit = 3`), опублікуйте три виводки —
або зменште ліміт у БД вручну.

### `GET /api/litters`

Повертає виводки **лише того заводчика**, чий GUID переданий у заголовку.

Query-параметри (усі опціональні):

| Параметр | За замовчуванням | Опис |
|---|---|---|
| `status` | — | фільтр за статусом: `Draft`, `Submitted`, `Approved`, `Published` |
| `pageNumber` | 1 | номер сторінки; значення < 1 приводяться до 1 |
| `pageSize` | 10 | розмір сторінки; < 1 → 10, > 100 → 100 (захист від надто важких запитів) |

Сортування — за `CreatedAt` спадно (нові першими).

```bash
# усі виводки заводчика
curl http://localhost:5259/api/litters \
  -H "X-Breeder-Id: 11111111-1111-1111-1111-111111111111"

# фільтр за статусом
curl "http://localhost:5259/api/litters?status=Draft" \
  -H "X-Breeder-Id: 11111111-1111-1111-1111-111111111111"

# пагінація
curl "http://localhost:5259/api/litters?pageNumber=1&pageSize=1" \
  -H "X-Breeder-Id: 11111111-1111-1111-1111-111111111111"
```

Приклад відповіді:

```json
{
  "items": [
    {
      "id": "33333333-3333-3333-3333-333333333333",
      "breederId": "11111111-1111-1111-1111-111111111111",
      "status": "Draft",
      "createdAt": "2026-07-02T00:00:00"
    }
  ],
  "pageNumber": 1,
  "pageSize": 10,
  "totalCount": 1,
  "totalPages": 1
}
```

Готові приклади запитів також лежать у `src/DogBreeding.Api/DogBreeding.Api.http`.

## Обробка помилок

Сервіси не повертають `BadRequest()`/`StatusCode()` — вони кидають доменні винятки.
`ExceptionHandlingMiddleware` (`src/DogBreeding.Api/Middleware/`) перехоплює їх
і перетворює на стандартизовану JSON-відповідь:

| Виняток | HTTP | Коли |
|---|---|---|
| `NotFoundException` | 404 | виводок або `BreederBenefit` не знайдено |
| `ForbiddenException` | 403 | спроба опублікувати чужий виводок |
| `DomainException` | 400 | порушення бізнес-правила (невірний статус, вичерпаний ліміт, відсутній заголовок) |
| будь-який інший | 500 | неочікувана помилка; деталі логуються, клієнту не віддаються |

Формат відповіді:

```json
{
  "statusCode": 400,
  "error": "BadRequest",
  "message": "Cannot publish litter with status 'Draft'. Only 'Approved' litters can be published."
}
```

## Тести

```bash
dotnet test
```

**22 тести** (21 unit + 1 integration). Усі зелені.

### Unit-тести (`tests/DogBreeding.Tests`)

**21 тест** (16 сценаріїв; `[Theory]` розгортається в кілька запусків), на моках (`Moq`).

- `LitterPublishServiceTests` — 8 сценаріїв на моках (`Moq`): виводок не знайдено,
  не власник, неприпустимий статус (`Draft`/`Submitted`/`Published`), відсутній
  `BreederBenefit`, успішна публікація (стан сутностей окремо від взаємодій),
  вичерпаний ліміт, і окремо — що нотифікація відправляється **після** коміту транзакції.
- `LitterQueryServiceTests` — 3 сценарії: мапінг у DTO, клампінг пагінації, прокидання фільтра.
- `BreederBenefitTests` / `LitterTests` — 5 сценаріїв на доменні інваріанти без моків,
  включно з граничним випадком `UsedCount == FreeLimit`.

### Integration-тест (`tests/DogBreeding.IntegrationTests`)

Окремий проєкт (навмисно, щоб unit-тести й далі не залежали від `Infrastructure`/EF Core)
з **1 тестом**, що перевіряє захист від race condition на реальному SQLite, а не на моках —
Moq не може перевірити атомарність SQL-запиту, бо підмінює сам механізм захисту.

`ConcurrentPublishTests` — 4 паралельні `publish`-запити (кожен зі своїм `DbContext`,
синхронізовані через `Barrier`) на заводчика з `FreeLimit = 2`. Перевіряє, що успішно
публікується рівно `FreeLimit` виводків, решта коректно отримують `DomainException`,
а фінальний `UsedCount` у БД точно дорівнює ліміту — без "загублених" чи "зайвих" інкрементів.

Свідомо не покривалися: HTTP-шар (middleware, контролер) — перевірявся вручну через
Swagger/curl; поведінка з кількома заводчиками одночасно; відмовостійкість при обриві
з'єднання посеред транзакції.

## Відомі обмеження

Усі пункти нижче позначені `// TODO:` у відповідних місцях коду.

**1. Міграції застосовуються автоматично при старті (`Program.cs`)**
`Database.Migrate()` викликається на старті, щоб застосунок працював одразу після
`git clone` без ручних кроків з боку перевіряючого — цього прямо вимагає умова завдання.
*У production:* накатування міграцій виносять в окремий контрольований крок деплою
(CI/CD), бо одночасний старт кількох інстансів може призвести до конфліктів при
спробі застосувати одну й ту саму міграцію.

**2. Авторизація імітована заголовком `X-Breeder-Id` (`LittersController`)**
Так вимагає умова завдання. Заголовок не перевіряється ні на що, окрім формату GUID
і непорожності — тобто будь-хто може видати себе за будь-якого заводчика.
*У production:* `[Authorize]` + JWT, а `breederId` брався б із claims токена, а не
з заголовка, який контролює клієнт.

Додатково — свідомі спрощення, не позначені TODO:

- **Відсутній заголовок повертає 400, а не 401.** Семантично коректніше було б `401 Unauthorized`,
  але оскільки автентифікація тут імітована, окремий `UnauthorizedException` не вводився.
- **Невалідне значення `status`** (наприклад `?status=Banana`) обробляється вбудованою
  валідацією `[ApiController]` і повертає стандартний `ProblemDetails` (RFC 7807), а не
  формат middleware. Тобто в API співіснують два формати помилок.

## Changelog

### Третя ітерація — React-фронтенд

- **Додано React + Vite фронтенд** (`frontend/`): список виводків з фільтром за
  статусом і пагінацією (`GET /api/litters`), кнопка Publish для виводків зі
  статусом `Approved` (`POST /api/litters/{id}/publish`), поле Breeder Id зі
  збереженням у `localStorage`.
- **CORS-конфігурація на бекенді** (`Program.cs`): policy `FrontendPolicy` дозволяє
  origin `http://localhost:5173`, методи `GET/POST/OPTIONS`, заголовки
  `Content-Type` та `X-Breeder-Id`. `UseCors()` поставлено після `UseRouting()`,
  але до `BreederContextMiddleware` — інакше браузерний OPTIONS preflight (без
  `X-Breeder-Id`) отримував би 400 ще до того, як CORS встигає відповісти.
- **Нова міграція `AddMoreLitterSeedData`**: 12 додаткових виводків (усього 14)
  з усіма чотирма статусами — для демонстрації пагінації і фільтрації.

### Друга ітерація — після фідбеку рецензентів

- **Race condition виправлено.** Списання ліміту тепер атомарне на рівні SQL
  (`ExecuteUpdateAsync` з умовою `WHERE UsedCount < FreeLimit`) замість read-check-write
  через EF-трекер.
- **Явна транзакція.** Publish-флоу (резервування слоту + зміна статусу litter +
  AuditLog) обгорнутий у явний `BeginTransaction`/`Commit`/`Rollback`, а не покладається
  на неявну поведінку одного `SaveChanges()`.
- **X-Breeder-Id винесено з контролера.** Читання й валідація заголовка тепер у
  `BreederContextMiddleware`, доступ для сервісів — через `IBreederContext`.
- **Доданий integration-тест** (`ConcurrentPublishTests`), що реально відтворює
  паралельні publish-запити на живому SQLite і перевіряє відсутність lost update —
  на відміну від Moq-тестів, які мокають сам механізм захисту і не можуть це перевірити.
