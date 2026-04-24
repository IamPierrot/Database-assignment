# AI Agent Handoff README

## Mục tiêu repo

- Đây là bài tập Database + ASP.NET Core Web API cho app quản lý chi tiêu cá nhân và theo group.
- Workspace chính gồm `database/` (schema, trigger, procedure, seed) và `server/` (.NET 9 API).

## Cách chạy nhanh

- Build server: `dotnet build server/server.csproj`
- Chạy server: `dotnet run --project server/server.csproj`
- Swagger: `http://localhost:5133/docs` (khi chạy môi trường Development)
- Route docs cho UI: `docs/API_ROUTES_UI.md`

## Kiến trúc server

- Entry point: `server/Program.cs`
- Auth: JWT Bearer, claim user id lấy từ `NameIdentifier` hoặc `sub`.
- Pattern: Controller mỏng, nghiệp vụ + truy vấn nằm trong Service.
- Service hiện có:
    - `AuthService`
    - `AccountService`
    - `TransactionService`
    - `GroupService`
    - `CategoryService`
    - `SpendingService`

## Domain đã có endpoint

- User/Auth
- Account/Transaction
- Group
- Category + CategoryType
- Expense + ExpenseSplit
- Debt
- Settlement

## Quy ước nghiệp vụ quan trọng

- Không cập nhật trực tiếp `account.balance` từ server; balance là giá trị dẫn xuất theo trigger DB.
- `expense_split` hỗ trợ nhập nhiều dòng theo batch.
- `POST /expenses` hỗ trợ payload có `splits` để tạo expense + split trong cùng transaction.
- Khi thay logic split, luôn kiểm tra tổng split khớp `expense.total_amount`.

## Database notes

- File schema/chính: `database/cau_1.sql`
- File procedure/triggers bổ sung: `database/cau_2-(1,2).sql`
- File query/function: `database/cau_2-(3,4).sql`
- Seed data: `database/sample_data.sql`
- Procedure phục vụ server: `database/server_procedures.sql`

## Checklist trước khi merge thay đổi

- Build server pass.
- Không phá route cũ (nhất là Auth, Account, Transaction, Expense).
- Không duplicate business rule đã có ở DB trigger/procedure.
- Nếu thay trigger/procedure, cập nhật seed tương ứng.

## Việc còn mở (ưu tiên)

- Chuẩn hóa thêm stored procedure cho các module mới (group/category/expense/debt/settlement) để đồng nhất với account/transaction.
- Thêm test tích hợp cho flow tạo expense có splits.
- Cân nhắc tạo endpoint report dùng lại procedure trong `cau_2-(3,4).sql`.
