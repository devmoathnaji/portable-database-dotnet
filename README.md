# Not married to the database

A small .NET shop that runs on **PostgreSQL** or **SQL Server**. You switch with one setting. The same tests run on both databases and must pass on both.

It is a proof of concept for one idea: you do not need to be able to change your database any day, but you should keep the cost of leaving small, and know exactly where you are tied.

## What it shows

| Practice | Where to see it |
|---|---|
| The business rules are in code, not in the database | `src/Shop.Core/Order.cs`, `Product.cs`. Stock check, discount and total are plain C# |
| One door to the data | `src/Shop.Core/Ports.cs`. Four small interfaces. Nothing else touches the database |
| The core does not know any database | `Shop.Core` has no database package. A test fails if someone adds one |
| One place decides the database | `src/Shop.Data/DataSetup.cs`. One `switch` |
| The part that is tied to a vendor is small and has a name | `src/Shop.Data/Vendor/`. Two files of about 20 lines |
| The proof | `tests/Shop.Tests/ShopContract.cs`. Written once, run on both databases |

## Run the tests

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download) and Docker. The tests start a real PostgreSQL and a real SQL Server in Docker and remove them at the end.

```
dotnet test
```

22 tests: 10 shop tests on each database, and 2 that need no database at all.

## Run the app

```
docker compose up -d
dotnet run --project src/Shop.Api
```

Open http://localhost:5192/api/products. The app is on PostgreSQL.

To switch, change one line in `src/Shop.Api/appsettings.json`:

```json
"Database": { "Provider": "SqlServer" }
```

Start it again. Same API, same answers, other database.

| Request | What it does |
|---|---|
| `GET /api/database` | Which database is in use |
| `GET /api/products?search=laptop` | Products, with search that ignores upper and lower case |
| `POST /api/orders` | Place an order: `{ "customerName": "Sara", "items": [{ "sku": "KEY-02", "quantity": 2 }] }` |
| `GET /api/orders/{id}` | One order with its lines |

## Where the two databases really differ

Most of the code never notices the database. These are the places where it mattered.

**1. Search that ignores case.** This is the one piece of vendor code.
PostgreSQL compares text exactly, so "laptop" does not find "Laptop". It needs `ILIKE`. SQL Server has no `ILIKE`; there the answer depends on the collation.
I tested the simple version, `Name.Contains(text)`, on both: it passed on SQL Server and failed on PostgreSQL. Without the second database in the tests, nobody would have known.
So search is behind the `IProductSearch` interface, with one small class per database.

**2. Ids.** Auto-number columns work differently in each database. Here the app creates the id itself (a GUID), so the database has nothing to decide.

**3. Two buyers, one item left.** A common answer is a lock hint or a stored procedure, and both are vendor code. Here each product has a `Version` number that goes up on every stock change. The second save sees that the number moved and is refused. Same behaviour on both databases, checked by a test.

**4. Time.** PostgreSQL keeps time to the microsecond, .NET and SQL Server a little finer. A value can come back slightly different from what was saved, so the test allows one millisecond.

**5. Money.** `decimal` with a stated precision (18 digits, 2 after the point) maps cleanly on both. A test checks that 3 × 0.10 is exactly 0.30.

## What this does not do

- **Migrations.** The tables are created with `EnsureCreated`, which is fine for a demo. A real project keeps one set of migrations per database.
- **Vendor features on purpose.** Sometimes a vendor feature is worth it (full-text search, JSON columns, special indexes). That is fine. Put it in the `Vendor` folder behind an interface, and you still know exactly where you are tied.
- **A promise that you should switch.** Most products never change their database. The goal is a low price for leaving, not leaving.
