# Personal Finance Application — Technical Architecture

This document describes the target technical architecture for a production-oriented personal income and expense management system. It aligns with the functional scope in **`Requirement.md`** and may extend with optional capabilities (recurring transactions, export, audit) per release planning.

---

## 1. Goals

- Record and classify income and expenses by category and source account.
- Support reporting by day, week, and month.
- Manage wallets (source accounts) with consistent balance updates.
- Enforce **Admin** vs **User** roles and per-user data isolation.
- Remain maintainable, testable, and suitable for incremental scaling.

---

## 2. Technology stack

| Layer | Choice |
|--------|--------|
| **Backend** | .NET 8, ASP.NET Core Web API |
| **ORM** | Entity Framework Core (Code First) |
| **Auth** | JWT (Bearer) + refresh tokens |
| **Frontend** | React, Tailwind CSS, Axios |
| **Database** | PostgreSQL |
| **Containerization** | Docker (API, database, optional reverse proxy) |

---

## 3. Solution structure (clean architecture)

```text
FinanceApp.sln

src/
 ├── FinanceApp.Domain
 ├── FinanceApp.Application
 ├── FinanceApp.Infrastructure
 └── FinanceApp.API

frontend/
 └── finance-app
```

### Dependency direction

```text
API → Application → Domain
        ↑
   Infrastructure → Application / Domain (via interfaces)
```

- **Domain:** Entities, value objects, domain rules (no infrastructure references).
- **Application:** Use cases, DTOs, validators, application services.
- **Infrastructure:** EF Core, external integrations, token services, email/SMS if added.
- **API:** Controllers/minimal APIs, middleware, DI composition.

---

## 4. Authentication and authorization

### 4.1 JWT flow

1. User authenticates → API returns **access token** and **refresh token**.
2. Client stores tokens (secure storage strategy per client; e.g. memory + refresh cookie for SPAs where applicable).
3. API requests send `Authorization: Bearer <access_token>`.
4. API validates signature, expiry, and authorization policies.

### 4.2 Suggested access token claims

```json
{
  "sub": "<userId>",
  "role": "Admin"
}
```

### 4.3 ASP.NET Core usage

- `[Authorize]` on protected endpoints.
- `[Authorize(Roles = "Admin")]` for administrative operations (e.g. system categories).

### 4.4 Token lifetimes (configurable)

| Token | Suggested TTL |
|--------|----------------|
| Access | ~2 hours |
| Refresh | ~7 days |

**Refresh flow:** On access token expiry, client calls `POST /api/auth/refresh` with a valid refresh token; API issues a new pair and rotates or invalidates the old refresh token per policy.

---

## 5. Roles and permissions (RBAC)

### 5.1 Roles

- **Admin**
- **User**

### 5.2 Example permission identifiers

```text
transaction.create
transaction.view
category.manage        # system categories; user categories scoped by ownership
user.manage            # optional admin module
```

Map permissions to roles in configuration or policy handlers; enforce at use-case or API layer.

---

## 6. Domain model (conceptual)

### 6.1 Source account (`accounts`)

| Column | Type | Notes |
|--------|------|--------|
| `id` | UUID | PK |
| `name` | VARCHAR | |
| `balance` | DECIMAL | Updated on transaction lifecycle |
| `user_id` | UUID | Nullable for system-wide default accounts if modeled that way |
| `is_system` | BOOLEAN | Distinguishes default vs user-created |
| `is_deleted` | BOOLEAN | Soft delete |
| `deleted_at` | TIMESTAMP | Optional |
| `created_at` | TIMESTAMP | |

**Balance rule:** Income increases balance; expense decreases balance. Adjustments on update/delete/restore must be transactional and idempotent where possible.

### 6.2 Category (`categories`)

Align with requirements: system (fixed) vs user-defined; link to `user_id` when user-defined. **Categories are neutral** — income vs expense is expressed **only on the transaction**, not on the category (the same category name may be used for both flows).

```csharp
public class Category
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public Guid? UserId { get; set; }
    public bool IsSystem { get; set; }
    public Guid? ParentId { get; set; }
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAt { get; set; }
}
```

### 6.2.1 User category budget (`user_category_budgets`)

Per-user, per-category **monthly expense cap** (calendar month, UTC). Unique `(user_id, category_id)`. Used only when comparing **expense** totals to allowances in reports.

| Column | Type | Notes |
|--------|------|-------|
| `id` | UUID | PK |
| `user_id` | UUID | FK → users |
| `category_id` | UUID | FK → categories |
| `monthly_expense_limit` | DECIMAL | > 0 when row exists |
| `created_at`, `updated_at` | TIMESTAMP | |

**Derived daily share:** `limit / DaysInMonth(year, month)` for each calendar day in that month. Weekly/monthly buckets in the budget report sum daily shares for days that fall inside both the bucket and the user-selected `from`–`to` range.

### 6.3 Transaction (`transactions`)

| Column | Type | Notes |
|--------|------|--------|
| `id` | UUID | |
| `amount` | DECIMAL | > 0 |
| `type` | VARCHAR | Income / expense (enum) |
| `user_id` | UUID | Owner |
| `account_id` | UUID | Source account |
| `category_id` | UUID | |
| `transaction_date` | TIMESTAMP (UTC) | |
| `location` | VARCHAR | Optional |
| `note` | TEXT | Optional |
| `is_deleted` | BOOLEAN | |
| `deleted_at` | TIMESTAMP | Optional |

```csharp
public class Transaction
{
    public Guid Id { get; set; }
    public decimal Amount { get; set; }
    public string Type { get; set; } = string.Empty;
    public Guid UserId { get; set; }
    public Guid AccountId { get; set; }
    public Guid CategoryId { get; set; }
    public DateTime TransactionDate { get; set; }
    public string? Location { get; set; }
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAt { get; set; }
}
```

### 6.4 User (`users`)

```csharp
public class User
{
    public Guid Id { get; set; }
    public string Username { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public string PasswordHash { get; set; } = string.Empty;
    public string Role { get; set; } = "User";
}
```

### 6.5 Recurring transactions (optional / backlog)

```csharp
public class RecurringTransaction
{
    public Guid Id { get; set; }
    public decimal Amount { get; set; }
    public string Frequency { get; set; } = string.Empty; // e.g. daily, monthly
    // Additional fields: next run, linked category/account, user_id, etc.
}
```

### 6.6 Audit log (optional / backlog)

| Column | Type |
|--------|------|
| `id` | UUID |
| `user_id` | UUID |
| `action` | VARCHAR |
| `entity_name` | VARCHAR |
| `entity_id` | UUID |
| `old_value` | TEXT |
| `new_value` | TEXT |
| `created_at` | TIMESTAMP |

### 6.7 Soft delete

- Prefer `is_deleted` plus optional `deleted_at` for filtering and compliance.
- Exclude soft-deleted rows from default queries; admin-only restore if required.

---

## 7. Database and EF Core

### 7.1 DbContext (illustrative)

```csharp
public class AppDbContext : DbContext
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Transaction> Transactions => Set<Transaction>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Account> Accounts => Set<Account>();
    // RecurringTransaction, AuditLog when in scope
}
```

### 7.2 Migrations

```bash
dotnet ef migrations add InitialCreate --project src/FinanceApp.Infrastructure
dotnet ef database update --project src/FinanceApp.Infrastructure
```

### 7.3 Indexing

```sql
CREATE INDEX idx_transaction_user_date
ON transactions (user_id, transaction_date)
WHERE is_deleted = false;
```

Adjust partial index syntax per PostgreSQL version and query patterns.

---

## 8. API design (baseline)

### 8.0 Path naming convention

- **Lowercase:** All URL path segments use **lowercase** ASCII letters (and digits where needed). Avoid `CamelCase` or `PascalCase` in paths.
- **Kebab-case:** When a segment consists of **multiple words**, separate them with a **hyphen** (`-`), e.g. `change-password`, `monthly-report` (not `changePassword` or `change_password`).
- **Consistency:** Apply the same rules to **controller route prefixes** and **action** segments so public URLs stay uniform (e.g. `/api/auth/change-password`, not `/api/Auth/changePassword`).

### 8.1 Authentication

| Method | Path | Description |
|--------|------|-------------|
| POST | `/api/auth/register` | Register a new user |
| POST | `/api/auth/login` | Issue tokens |
| POST | `/api/auth/refresh` | Rotate access token |
| GET | `/api/auth/profile` | Current user profile |
| PUT | `/api/auth/profile` | Update profile |
| POST | `/api/auth/change-password` | Change password (authenticated) |

### 8.2 Transactions

| Method | Path | Description |
|--------|------|-------------|
| GET | `/api/transactions` | Paginated list; filters: date range, account, category, type, **`search`** (note, location, category name, account name; case-insensitive) |
| GET | `/api/transactions/{id}` | Detail |
| POST | `/api/transactions` | Create |
| PUT | `/api/transactions/{id}` | Update |
| DELETE | `/api/transactions/{id}` | Soft delete |

### 8.3 Categories and accounts

REST resources under `/api/categories`, `/api/accounts` with role and ownership rules per **`Requirement.md`**.

| Method | Path | Description |
|--------|------|-------------|
| GET | `/api/category-budgets` | List `{ categoryId, categoryName, monthlyExpenseLimit }` for the current user |
| PUT | `/api/category-budgets/{categoryId}` | Body `{ monthlyExpenseLimit }` — upsert budget for a category the user may use |
| DELETE | `/api/category-budgets/{categoryId}` | Remove budget row for that category |

### 8.4 Reports and dashboard

| Method | Path | Description |
|--------|------|-------------|
| GET | `/api/reports/daily` | Daily aggregates |
| GET | `/api/reports/weekly` | Weekly aggregates |
| GET | `/api/reports/monthly` | Monthly aggregates |
| GET | `/api/reports/budget-usage` | Query: `from`, `to`, `granularity` = `daily` \| `weekly` \| `monthly` — expense vs derived allowance per category with buckets |
| GET | `/api/dashboard/summary` | Day/week income & expense; **total + per-wallet current balances** (`walletBalances`, `totalBalance`) |

Query parameters: `from`, `to`, timezone offset or IANA id as agreed.

### 8.5 Pagination (standard envelope)

```json
{
  "data": [],
  "total": 100,
  "page": 1,
  "pageSize": 20
}
```

### 8.6 Report logic (server-side)

- Sum income and expense for the requested window.
- Group by category and by source account.
- Support combined dimensions (e.g. account + category) per product rules.
- **Budget usage:** Load the user’s category budgets; for each category and each time bucket (day / week / month — same calendar rules as other reports), sum **expense** transactions in range; compute **allowance** as the sum of daily shares (`monthlyLimit / daysInMonth`) for each calendar day in the bucket intersected with `[from..to]`; return spent, allowance, remaining, and optional percent used.

---

## 9. Validation (server-side)

- `amount > 0`
- Category and account required; must be active and authorized for user
- Transaction `type` must be Income or Expense; **categories are not** income/expense-typed (any usable category may be attached to either direction).
- Username / email uniqueness on registration
- Password minimum length (e.g. ≥ 6) and complexity policy

---

## 10. Error contract

```json
{
  "code": "VALIDATION_ERROR",
  "message": "Amount must be greater than zero",
  "details": []
}
```

Use consistent HTTP status codes (400 validation, 401 unauthorized, 403 forbidden, 404 not found, 409 conflict).

---

## 11. Time zones

- **Store:** UTC in the database.
- **Display:** Convert using user or application default timezone in the API response or client.

---

## 12. Security

- Hash passwords with **BCrypt** (or Argon2 if policy upgrades).
- Rate-limit login and refresh endpoints.
- Configure **CORS** explicitly for known origins.
- Validate and sanitize all inputs; use parameterized queries via EF.

---

## 13. Frontend (React)

### 13.1 Suggested layout

```text
src/
 ├── api/
 ├── pages/
 ├── components/
 ├── routes/
 └── hooks/
```

### 13.2 Responsive breakpoints

| Breakpoint | Width |
|------------|--------|
| Mobile | < 768px |
| Tablet | 768px – 1024px |
| Desktop | > 1024px |

- Desktop: sidebar + main content.
- Mobile: drawer navigation, card-based lists.

### 13.3 Axios interceptor (illustrative)

```javascript
axios.interceptors.request.use((config) => {
  const token = localStorage.getItem("access_token");
  if (token) {
    config.headers.Authorization = `Bearer ${token}`;
  }
  return config;
});
```

Pair with refresh-token handling (queue failed requests, refresh, retry).

### 13.4 Charts

- **Recharts** or **Chart.js** with `ResponsiveContainer` for fluid layouts.

---

## 14. Export (backlog)

- Excel and CSV export for transactions and reports when prioritized.

---

## 15. Seed data

- Admin user: username `finananceadmin`; password from `Seed:AdminPassword` in API configuration (default matches **Requirement.md**, section 5.3). Override in production; never ship default secrets to live environments.
- Default system categories and optional default accounts for new tenants/users.

---

## 16. Observability

- **Serilog** (or equivalent) for structured logging: requests, correlation ids, errors.
- **Health check:** `GET /health` (liveness/readiness as needed for orchestration).

---

## 17. Docker (example)

```yaml
services:
  postgres:
    image: postgres:15
    ports:
      - "5432:5432"
    environment:
      POSTGRES_USER: finance
      POSTGRES_PASSWORD: <secret>
      POSTGRES_DB: finance
```

Compose the API service with connection strings via environment variables.

---

## 18. Local execution

| Component | Command |
|-----------|---------|
| Backend | `dotnet run --project src/FinanceApp.API` |
| Frontend | `npm run dev` (from `frontend/finance-app`) |

---

## 19. Future enhancements

- CQRS with MediatR for complex read/write paths.
- Multi-tenant isolation if offering SaaS.
- Spend insights (rules or ML).
- Native mobile clients.

---

## 20. Summary

The system targets **clean architecture**, **EF Core Code First**, **JWT with refresh**, **PostgreSQL**, a **responsive React** client, and operational basics (**logging**, **health checks**, **Docker**). Scope for recurring transactions, export, and audit trails is **explicitly optional** until reflected in **`Requirement.md`**.
