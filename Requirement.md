# Functional Requirements — Personal Expense Management

## 1. Purpose and scope

- **Purpose:** Enable users to record income and expenses, classify transactions by category and source account, track balances, and view time-based reports (day, week, month).
- **v1 scope:** Responsive web application; data isolated per user; role-based access for **Admin** and **User**.
- **Out of scope for v1 (candidate backlog):** Recurring transactions, Excel/CSV export, and detailed audit logging — promote to in-scope requirements when the release roadmap is confirmed.

---

## 2. Roles and permissions

| Role | Description |
|------|-------------|
| **User** | Full use of income/expense flows, user-defined categories and accounts, reports, and dashboard for their own data only. |
| **Admin** | Same as User, plus management of **system (fixed) categories** (and user administration if implemented per architecture). |

---

## 3. Global rules

### 3.1 Soft delete

- Applicable entities use **soft delete**: logical status only; **no physical removal** (aligns with `is_deleted` / `deleted_at` on the backend where used).
- **Status semantics:**
  - Active: record is usable in normal operations.
  - Soft-deleted: excluded from default lists and pickers.
- Soft-deleted records must **not** participate in default duplicate-name checks (unless a dedicated admin restore flow defines otherwise).

### 3.2 Data isolation

- Transactions, user-defined categories, and user-defined accounts: create / read / update / soft-delete **only** by the owning user, per policy.
- Reports and dashboard: aggregate **only** the authenticated user’s data.

---

## 4. Master data

### 4.1 Budget direction (transaction kind)

- **Income:** money in.
- **Expense:** money out.

*(Implementation may expose these as enums, e.g. `INCOME` / `EXPENSE` or domain-specific codes.)*

### 4.2 Categories

- **Minimum fields:** `Id`, `Name`, `UserId` (where applicable), `Status` (active / soft-deleted), and a discriminator for **system (fixed)** vs **user-defined**.
- **Neutral classification:** A category does **not** belong to “income” or “expense”. **Thu / chi** is determined **only on the transaction** (budget direction). The same category (e.g. “Lương”) may be used for a **thu** entry (e.g. salary received) or a **chi** entry (e.g. spending labeled under that group), per user practice.
- **System categories:** **Admin** only may create, update, or soft-delete. All users may **select** them when posting transactions.
- **User-defined categories:** Created and maintained by the user; visible and usable **only** by that user.

### 4.3 Source accounts (wallets)

- **System default:** Provisioned by the system or Admin; available to all users when posting.
- **User-defined:** Created and maintained by the user; visible and usable **only** by the creating user.

### 4.4 Monthly expense budget per category (optional)

- For each **category the user may use**, the user may set a **monthly expense limit** (hạn mức chi theo tháng, calendar month in UTC per technical spec).
- **Daily allowance (derived):** For budgeting and reports, the system treats the monthly limit as spread **evenly across calendar days** in that month: `daily_share = monthly_limit / number_of_days_in_that_month` (per calendar day, in the month the day belongs to).
- **Weekly / monthly views:** Weekly allowance in a report bucket is the **sum of daily shares** for each calendar day in that week that falls inside the selected report date range. Monthly buckets use the same daily-share sum over days in the month that fall inside the range (so a full month sums to the monthly limit).
- Budget rows apply only to **expense** transactions when comparing “spent vs allowance”; income does not consume the limit.
- User can **update or remove** the limit per category; limits are **per user** (not shared across users).

### 4.5 Balance rules

- **Income:** increase the balance of the selected source account.
- **Expense:** decrease the balance of the selected source account.
- Balances must remain **consistent** when transactions are created, updated, soft-deleted, or restored, per backend business rules (no ledger drift).
- **Visibility for control:** The product must surface **remaining balance per wallet** (số tiền còn lại trong từng ví) and **total remaining across all wallets the user may use** (tổng số dư toàn bộ ví), so the user can verify how much money is left in each account and in aggregate. These are **current ledger balances**, distinct from period-only totals (income/expense in a date range).

---

## 5. User account management

### 5.1 Login and registration (UX)

- The **login** screen must expose a clear path to **create a new account** (e.g. link, tab, toggle, or secondary panel such as “Sign up” / “Create account”) so users can register without a separate marketing landing page unless the product intentionally uses one.
- Registration uses the same identifiers and rules as **section 5.2** (below).

### 5.2 Account data and lifecycle

- **Registration:** Support registration with **phone number** and **email** (format, uniqueness, and optional OTP verification are defined at API/design time; minimum: valid, non-conflicting identifiers).
- **Default role:** New accounts are **User**.
- **Profile:** Minimum attributes include `Id`, `FullName`, `Email`, `Phone`, and other fields agreed for forms and APIs.
- **Profile updates:** Allowed subject to constraints that preserve login identity and security.
- **Password:** Change password after authentication; enforce length and complexity policy (e.g. minimum 6 characters unless superseded).

### 5.3 Seeded administrator (development / first deploy)

- On an empty database, the system seeds **one** built-in **Admin** account for initial access:
  - **Username:** `finananceadmin`
  - **Password:** `Admin@123$`
- The password may be overridden per environment via configuration (e.g. `Seed:AdminPassword` in the API settings). **Rotate** this credential before any production use; do not rely on defaults in live environments.

---

## 6. Income and expense transactions

### 6.1 Recorded data

- Associations: budget direction (income/expense), **category**, **source account**, owning **user**.
- **Timestamp:** User-selected; precision **date + time** (display format e.g. `dd/MM/yyyy HH:mm` or locale-equivalent).
- **Location:** Optional.
- **Amount:** Positive; single currency per deployment (e.g. VND) unless multi-currency is explicitly scoped later.

### 6.2 Permissions

- Users may create, read, update, and soft-delete **only their own** transactions.

### 6.3 Business validation (minimum)

- Amount > 0.
- Budget direction (income/expense), category, and source account must be valid and **active** (not soft-deleted).
- Category and account must be **usable** by the user (system/shared vs correct ownership for user-defined entities). **No** requirement that category type matches transaction type — categories are not typed as income/expense.

### 6.4 Transaction list (UI & API)

- **Search:** The transaction list supports **text search** over the user’s own transactions (minimum: **note**, **location**, **category name**, **account/wallet name**), combined with existing filters and pagination.
- **Date filters:** Filter-by-date controls use the **native browser date picker** (control value in **ISO 8601 calendar date form `yyyy-MM-dd`**; the browser may render labels per user locale — not a free-text `dd/MM/yyyy` field).
- **Defaults:** On opening the transaction list, the **from** and **to** date filters **default to the current calendar day** (today, user’s local timezone). The user may widen or clear the range.
- **New transaction datetime:** When creating a transaction, the default **date and time** in the picker is **now** (user’s local timezone). Display of saved timestamps elsewhere may remain **locale** (e.g. `dd/MM/yyyy HH:mm`).

---

## 7. Reports

- **Date range controls:** Same as transactions — native date inputs with `yyyy-MM-dd` values; **default range on open** is the **current calendar day** (from = to = today, local), unless the product defines a different preset later.
- **Time granularity:** Day, week, and month (user-selected range or presets — consistent UX).
- **Data:** Authenticated user only.
- **Presentation:** Charts plus tabular breakdowns where applicable.
- **Minimum views:**
  - Period totals for **income** and **expense**.
  - Income/expense by **category**.
  - Income/expense by **source account**, with optional filter or breakdown by **category**.
- **Wallet balances (control):** Alongside period figures, show **current balance per wallet** and **total balance across all usable wallets** (point-in-time when the report is loaded), so the user can reconcile period flows with how much remains in each account.
- **Budget usage (optional):** If the user has set **monthly expense limits** per category (**section 4.4**), the product must offer a report that compares **expense only** against the **derived allowance** for the selected range, with the same three granularities as other reports: **by day**, **by week**, and **by month** (user-chosen). For each bucket, show at least **spent**, **allowance**, **remaining**, and **percent used** where applicable.

---

## 8. Dashboard

- Summary or charts for **income vs expense** for the **current day** and **current week** (calendar definition per product).
- **Remaining money in wallets:** Show **each usable wallet’s current balance** and the **sum across all such wallets** (tổng số dư), not only period income/expense.
- **Aggregate balance** (per account and rolled-up total — consistent UX labels, e.g. “Số dư còn lại”).
- Clear indication of **negative balance** when any wallet or the aggregate total is negative.
- Data scoped to the **authenticated user** only.

---

## 9. Non-functional requirements (summary)

- **UI:** Responsive layouts for mobile, tablet, and desktop; usable on small screens.
- **Time:** Persist timestamps in **UTC**; display in the user’s timezone or an application default (documented in technical specs).
- **Performance:** Paginate transaction lists and constrain report ranges to avoid oversized payloads.
- **Security:** Token-based authentication (e.g. JWT) with **refresh tokens** if adopted; strong password hashing; reasonable **rate limiting** on failed login attempts.
- **Errors:** API responses expose a **machine-readable code** and a **clear message** (including validation failures).

---

## 10. Seed data and operations

- **Seed:** One **Admin** user (`finananceadmin` / default password per **section 5.3**), plus default **system categories** and a **system source account** where applicable, for demos and first deploy.
- **Health:** A **health check** endpoint for deployment monitoring.

---

## 11. Alignment with technical architecture

- Suggested stack: .NET 8 Web API, EF Core Code First, PostgreSQL; React with Tailwind CSS; Docker for environments — see **`Architecture.md`**.
- **Recurring transactions**, **file export**, and **full audit logging** are tracked as **architectural extensions** until explicitly added to a release’s functional scope.
