# Purchase Request Management

Aplikasi ASP.NET Core MVC untuk mengelola Purchase Request internal perusahaan — mencakup workflow approval, dashboard monitoring, audit trail, export Excel/PDF, dan manajemen departemen.

---

## Tech Stack

| Teknologi | Versi |
|-----------|-------|
| ASP.NET Core | 8.0 |
| Entity Framework Core | 8.0 |
| PostgreSQL | 10+ |
| Bootstrap 5 | 5.x |
| DataTables | 1.13 |
| ClosedXML | 0.105 |
| Serilog | 4.x |
| xUnit + Moq | 2.x |

---

## Prerequisites

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- PostgreSQL 10+ (running on `localhost:5432`)
- Visual Studio 2022 (opsional)

---

## Setup

### 1. Clone / Buka Project

```
D:\Kerjaan\AI\Technical Assessment\
├── PurchaseRequest.sln
├── PurchaseRequest\          (ASP.NET Core MVC)
└── PurchaseRequest.Tests\    (xUnit Test Project)
```

### 2. Database

Database sudah harus tersedia dengan tabel berikut:

| Tabel |
|-------|
| `users` |
| `departments` |
| `purchase_requests` |
| `purchase_request_items` |
| `approvals` |
| `audit_logs` |

Aplikasi **tidak** menjalankan migration otomatis — langsung connect ke database yang sudah ada.

### 3. Konfigurasi Connection String

Edit `PurchaseRequest/appsettings.json`:

```json
"ConnectionStrings": {
  "DefaultConnection": "Host=localhost;Port=5432;Database=PurchaseRequest_db;Username=postgres;Password=P@ssw0rd"
}
```

### 4. Build & Run

```bash
cd PurchaseRequest
dotnet restore
dotnet build
dotnet run
```

Atau buka `PurchaseRequest.sln` di Visual Studio → **F5**.

### 5. Akses Aplikasi

```
http://localhost:5233
```

---

## Build

```bash
cd PurchaseRequest
dotnet build
```

---

## Unit Test

```bash
cd PurchaseRequest.Tests
dotnet test
```

Atau di Visual Studio: **Ctrl+R, A** / `Test` → `Run All Tests`

Coverage saat ini: **14 tests** — `AuditService`, `AuthFilter`, `DashboardController`, `PurchaseRequestController`.

---

## Role & Hak Akses

| Role | Menu | Keterangan |
|------|------|-----------|
| **Admin** | Departments, Audit Trail | Full CRUD + lihat log |
| **Finance** | Dashboard, PR, Approvals | Bisa approve/reject |
| **Staff / Manager / Director** | Dashboard, PR, Approvals | Read-only untuk approvals |

Password disimpan dalam format **MD5 hash** di kolom `users.password_hash`.

---

## Fitur

| Fitur | Deskripsi |
|-------|-----------|
| Purchase Request CRUD | Multiple items, grand total auto-calc, auto Request No |
| Budget Check | Grand total vs `departments.budget_limit` |
| Approval Workflow | Approve/Reject + notes + history |
| Dashboard | Total, Approved, Rejected, Pending |
| Department Management | Admin CRUD |
| Audit Trail | Login/Logout/Create/Update/Delete semua tercatat |
| Search Filter | Request No + Date Range di PR List & Approvals |
| Export Excel | ClosedXML — tersedia di semua list |
| Export PDF | WkHtmlToPdf — tombol PDF di halaman detail PR |
| DataTables | Server-side search, pagination, sorting |
| Serilog File Logging | `logs/log-YYYYMMDD.txt` — rolling harian, retain 30 hari |
| Session Auth | Login/logout, 4 jam timeout |
| Sidebar UI | Bootstrap 5 + Bootstrap Icons + DataTables |

---

## Struktur Project

```
PurchaseRequest/
├── Controllers/
│   ├── AccountController.cs
│   ├── ApprovalController.cs
│   ├── AuditTrailController.cs
│   ├── DashboardController.cs
│   ├── DepartmentController.cs
│   └── PurchaseRequestController.cs
├── Data/
│   └── AppDbContext.cs
├── Filters/
│   └── AuthFilter.cs
├── Models/
│   ├── Approval.cs
│   ├── AuditLog.cs
│   ├── Department.cs
│   ├── PurchaseRequest.cs
│   ├── PurchaseRequestItem.cs
│   ├── UserRole.cs
│   └── User.cs
├── Services/
│   ├── AuditService.cs
│   ├── ExportService.cs
│   ├── PdfService.cs
│   └── ViewRenderer.cs
├── ViewModels/
│   ├── ApprovalViewModel.cs
│   ├── DashboardViewModel.cs
│   ├── LoginViewModel.cs
│   └── PurchaseRequestViewModel.cs
├── Views/
│   ├── Account/Login.cshtml
│   ├── Approval/{Index,Process}.cshtml
│   ├── AuditTrail/Index.cshtml
│   ├── Dashboard/Index.cshtml
│   ├── Department/{Index,Create,Edit}.cshtml
│   ├── PurchaseRequest/{Index,Create,Edit,Details,Pdf}.cshtml
│   └── Shared/_Layout.cshtml
├── wwwroot/
│   ├── css/site.css
│   └── lib/
├── logs/                        (auto-generated, di .gitignore)
├── Program.cs
├── appsettings.json
└── PurchaseRequest.csproj
```

---

## Logging

Log file disimpan di `logs/log-YYYYMMDD.txt`:

- Rolling harian
- Auto-hapus setelah 30 hari
- Format: `2026-06-27 14:30:45.123 [ERR] Login error for: budi.mgr`
- Console output tetap berjalan untuk development

---

## Notes

- `appsettings.Development.json` override untuk environment Development
- `.gitignore` sudah meng-exclude `logs/`, `bin/`, `obj/`
- Password di database: MD5 hash — update kolom `password_hash` langsung via SQL
