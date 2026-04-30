# API Routes for UI Integration

## Base information

- Base URL (Development): `http://localhost:5133`
- Swagger UI: `http://localhost:5133/docs`
- Auth scheme: `Authorization: Bearer <jwt_token>`
- Date format: `yyyy-MM-dd`

## Auth flow for UI

1. `POST /auth/register` to create account.
2. `POST /auth/login` to receive JWT token.
3. Save token in client storage.
4. Attach `Authorization` header for protected routes.
5. Optional: `GET /auth/me` to fetch current user summary.

## Response convention (practical)

- Success list/detail: `200 OK` + JSON body.
- Create success: `201 Created` + JSON body.
- Update/delete success: `204 No Content`.
- Validation/domain error: `400 Bad Request` + `{ "message": "..." }`.
- Unauthorized token: `401 Unauthorized` + `{ "message": "Invalid token." }`.
- Not found: `404 Not Found` + `{ "message": "..." }`.
- Conflict (transaction category duplicate): `409 Conflict`.

---

## Auth routes

### `POST /auth/register` (public)

- Body required: `username`, `email`, `password`, `userPhone`
- Body optional: `avatar`

Request sample:

```json
{
    "username": "alice",
    "email": "alice@example.com",
    "password": "123456",
    "avatar": null,
    "userPhone": "0912345678"
}
```

Response sample (`201`):

```json
{
    "userId": 1,
    "username": "alice",
    "email": "alice@example.com",
    "avatar": null,
    "userPhone": "0912345678",
    "token": "<jwt>"
}
```

### `POST /auth/login` (public)

- Body required: `login`, `password`

Request sample:

```json
{
    "login": "alice@example.com",
    "password": "123456"
}
```

### `GET /auth/me` (protected)

Response sample (`200`):

```json
{
    "userId": 1,
    "username": "alice",
    "email": "alice@example.com"
}
```

---

## Users routes (protected)

- `GET /users`
- `GET /users/{id}`
- `PUT /users/{id}/password`
- `PUT /users/{id}/contact`
- `PUT /users/{id}/avatar`
- `DELETE /users/{id}`

Body notes:

- `PUT /users/{id}/password`: `{ "newPassword": "..." }`
- `PUT /users/{id}/contact`: `{ "email": "...", "userPhone": "..." }`
- `PUT /users/{id}/avatar`: `{ "avatar": "..." }` (nullable)

---

## Accounts routes (protected)

- `GET /accounts`
- `GET /accounts/{id}`
- `POST /accounts`
- `PUT /accounts/{id}`
- `DELETE /accounts/{id}`

`POST/PUT /accounts` body:

```json
{
    "accountName": "Wallet",
    "accTypeId": 1
}
```

---

## Transactions routes (protected)

- `GET /transactions`
- `GET /transactions/{id}`
- `POST /transactions`
- `PUT /transactions/{id}`
- `DELETE /transactions/{id}`
- `GET /transactions/{transactionId}/categories`
- `POST /transactions/{transactionId}/categories/{cateTypeId}`
- `DELETE /transactions/{transactionId}/categories/{cateTypeId}`

`POST/PUT /transactions` body:

```json
{
    "note": "Lunch",
    "amount": 50000,
    "date": "2026-04-25",
    "transType": "expense",
    "accountId": 1
}
```

Validation highlights:

- `amount > 0`
- `accountId > 0`
- `transType` must be `income` or `expense`

---

## Groups routes (protected)

- `GET /groups`
- `GET /groups/{id}`
- `POST /groups`
- `PUT /groups/{id}`
- `DELETE /groups/{id}`
- `POST /groups/{id}/join`
- `DELETE /groups/{id}/join`
- `GET /groups/{id}/members`

`POST/PUT /groups` body:

```json
{
    "groupName": "Trip Da Nang",
    "description": "Summer 2026"
}
```

---

## Categories routes (protected)

- `GET /categories`
- `GET /categories/{id}`
- `POST /categories`
- `PUT /categories/{id}`
- `DELETE /categories/{id}`
- `GET /categories/{id}/types`
- `POST /categories/{id}/types`
- `PUT /categories/types/{cateTypeId}`
- `DELETE /categories/types/{cateTypeId}`

`POST/PUT /categories` body:

```json
{
    "categoryName": "Food",
    "icon": "utensils",
    "budgetId": null
}
```

`POST/PUT type` body:

```json
{
    "typeName": "Lunch",
    "description": "Midday meal"
}
```

---

## Budgets routes (protected)

- `GET /budgets`
- `GET /budgets/{id}`
- `POST /budgets`
- `PUT /budgets/{id}`
- `DELETE /budgets/{id}`

`POST/PUT /budgets` body:

```json
{
    "limitAmount": 5000000,
    "period": "monthly"
}
```

---

## Expenses routes (protected)

- `GET /expenses`
- `GET /expenses/{id}`
- `POST /expenses`
- `PUT /expenses/{id}`
- `DELETE /expenses/{id}`
- `GET /expenses/{id}/splits`
- `PUT /expenses/{id}/splits`

`POST /expenses` body:

```json
{
    "title": "Dinner",
    "note": "Seafood",
    "date": "2026-04-25",
    "totalAmount": 300000,
    "groupId": 2,
    "payerId": 1,
    "splits": [
        { "userId": 1, "amount": 150000 },
        { "userId": 2, "amount": 150000 }
    ]
}
```

`PUT /expenses/{id}/splits` body:

```json
[
    { "userId": 1, "amount": 100000 },
    { "userId": 2, "amount": 200000 }
]
```

Validation highlights:

- `title` required
- `totalAmount > 0`
- `groupId > 0`, `payerId > 0`
- Split list must be non-empty when sent

---

## Debts routes (protected)

- `GET /debts`
- `GET /debts/{id}`
- `POST /debts`
- `PUT /debts/{id}`
- `DELETE /debts/{id}`
- `GET /debts/{id}/settlements`

`POST/PUT /debts` body:

```json
{
    "name": "Debt dinner",
    "amount": 150000,
    "expenseId": 10,
    "creditorId": 1,
    "debtorId": 2
}
```

---

## Settlements routes (protected)

- `POST /settlements`
- `PUT /settlements/{id}`
- `DELETE /settlements/{id}`

`POST/PUT /settlements` body:

```json
{
    "date": "2026-04-25",
    "amount": 50000,
    "note": "first payment",
    "debtId": 10
}
```

Validation highlights:

- `amount > 0`
- `debtId > 0`

---

## Reports routes (protected)

These routes are backed by procedures in `database/cau_2-(3,4).sql`.

### `GET /reports/expense-splits`

Query params:

- `groupId` (int, required, > 0)
- `fromDate` (date, required)
- `toDate` (date, required)

Example:

`/reports/expense-splits?groupId=2&fromDate=2026-04-01&toDate=2026-04-30`

Response item shape:

```json
{
    "userId": 1,
    "username": "alice",
    "groupId": 2,
    "groupName": "Trip Da Nang",
    "expenseId": 11,
    "expenseTitle": "Dinner",
    "expenseDate": "2026-04-15T00:00:00",
    "totalAmount": 300000,
    "payerName": "alice",
    "splitAmount": 150000
}
```

### `GET /reports/debt-summary`

Query params:

- `minRemainingAmount` (decimal, required, >= 0)
- `fromDate` (date, required)
- `toDate` (date, required)

Example:

`/reports/debt-summary?minRemainingAmount=100000&fromDate=2026-04-01&toDate=2026-04-30`

Response item shape:

```json
{
    "creditorId": 1,
    "creditorName": "alice",
    "debtorId": 2,
    "debtorName": "bob",
    "totalDebtRecords": 3,
    "totalOriginalAmount": 500000,
    "totalPaidAmount": 150000,
    "totalRemainingAmount": 350000
}
```

---

## UI implementation checklist

1. Add API client interceptor to include JWT automatically.
2. Handle `401` by redirecting to login.
3. Handle standard `{ "message": "..." }` for `400/404/409`.
4. Normalize date pickers to `yyyy-MM-dd` for query/body fields.
5. For pages that mutate data, refresh list after `201/204`.
