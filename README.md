# Inventory & Order Management API

A layered ASP.NET Core Web API built with **Dapper** and **SQL Server**, demonstrating
production-style patterns: repository/service separation, transactional order
placement, JWT authentication, pagination/filtering, and consistent API responses.

## Tech Stack
- ASP.NET Core 8 Web API
- Dapper (micro-ORM, raw SQL control)
- SQL Server (via Docker or local instance)
- JWT Bearer Authentication
- FluentValidation
- Swagger / OpenAPI
- BCrypt.Net for password hashing

## Architecture

```
Controllers/     → thin, HTTP concerns only (routing, status codes)
Services/        → business rules, validation, orchestration
Repositories/    → Dapper queries, transactions, SQL
Models/          → domain entities (mirror DB tables)
DTOs/            → request/response contracts (never leak entities to clients)
Data/            → IDbConnectionFactory abstraction
Common/          → ApiResponse<T>, PagedResult<T>, exception middleware
Database/        → schema.sql, seed.sql, stored procedure
Validators/      → FluentValidation rules per DTO
```

Controllers never touch SQL. Services never touch `IDbConnection` directly.
Repositories never contain business rules. This separation is the main thing
worth pointing to in an interview.

## Key Dapper Techniques Demonstrated
- **Multi-mapping**: `OrderRepository.GetByIdAsync` joins `Orders` + `OrderItems`
  + `Products` in a single query and maps to a nested object graph.
- **QueryMultiple**: `ProductRepository.GetAllAsync` fetches total count and
  the paged rows in one round trip.
- **Transactions**: `OrderRepository.CreateOrderWithItemsAsync` validates stock
  with row locks, inserts the order + items, decrements inventory, and commits
  or rolls back atomically.
- **Stored procedure alternative**: `Database/schema.sql` includes
  `usp_PlaceOrder`, a T-SQL equivalent of the same transactional flow, for
  comparison.
- **Dynamic, injection-safe filtering**: search/category/sort parameters are
  built with `DynamicParameters` and a column whitelist (never string-concatenated
  into the SQL itself).

## Getting Started

### Option A — Docker (recommended)
```bash
docker compose up --build
```
This spins up SQL Server + the API together. Then run `Database/schema.sql`
and `Database/seed.sql` against `localhost,1433` (e.g. via Azure Data Studio
or `sqlcmd`).

### Option B — Local SQL Server + Visual Studio
1. Open `InventoryOrderAPI.sln` in Visual Studio 2022.
2. Update `appsettings.json` → `ConnectionStrings:DefaultConnection` to point
   at your local SQL Server instance.
3. Run `Database/schema.sql` then `Database/seed.sql` against your instance.
4. Set a real `Jwt:Key` (32+ random characters) in `appsettings.json` or user secrets.
5. `dotnet restore` then F5 to run — Swagger UI opens automatically in Development.

## Sample Requests

**Register**
```http
POST /api/auth/register
{
  "fullName": "Jane Doe",
  "email": "jane@example.com",
  "password": "SecurePass123!"
}
```

**Login**
```http
POST /api/auth/login
{
  "email": "jane@example.com",
  "password": "SecurePass123!"
}
```

**List products (filter + paginate)**
```http
GET /api/products?search=usb&categoryId=1&page=1&pageSize=10&sortBy=Price&descending=true
```

**Place an order** (requires `Authorization: Bearer <token>`)
```http
POST /api/orders
{
  "customerId": 2,
  "items": [
    { "productId": 1, "quantity": 2 },
    { "productId": 3, "quantity": 5 }
  ]
}
```

## Roadmap / Ideas to Extend
- Unit tests for the Service layer (mock repositories with Moq)
- Refresh tokens + token revocation
- Supplier entity with a Product↔Supplier many-to-many
- Rate limiting middleware
- Serilog structured logging + Seq/ELK sink

## License
MIT — use this freely as a learning project or portfolio piece.
