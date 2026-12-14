# Smart Complaint Management System

A production-ready RESTful Web API built with **ASP.NET Core (.NET 10)** and **Entity Framework Core** for lodging, tracking, and managing customer/user complaints with role-based access control.

---

## Features

- **Authentication & Authorization:** Secure registration and login using JWT Bearer tokens and PBKDF2 password hashing, with rate limiting on auth endpoints.
- **Role-Based Access Control (RBAC):**
  - **User:** Submit complaints, view their own complaints, and delete their own complaints.
  - **Admin:** View all submitted complaints across users and update complaint statuses (`Pending`, `InProgress`, `Resolved`, `Rejected`).
- **Entity Framework Core:** Embedded SQLite database (`complaints.db`) with code-first migrations and relational mapping (`User` 1-to-many `Complaint`). No external database servers or installations required!
- **Global Error Handling:** Custom `ExceptionMiddleware` returning consistent JSON error responses.
- **Interactive API Documentation:** Swagger UI configured with JWT Bearer authentication.

---

## Getting Started

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- No database server needed: the app uses an embedded SQLite file (`complaints.db`), created by the migrations.

### Configuration

Non-secret settings live in `Complaint.API/appsettings.json`:

```json
{
  "ConnectionStrings": { "Default": "Data Source=complaints.db" },
  "Jwt": { "Issuer": "ComplaintAPI", "Audience": "ComplaintClient" }
}
```

The JWT signing key is a secret and is never committed:

- **Development:** store `Jwt:Key` in .NET user secrets (kept outside the project folder):
  ```bash
  dotnet user-secrets set "Jwt:Key" "<a random string of at least 32 characters>" --project Complaint.API
  ```
- **Production:** set the environment variable `Jwt__Key`.

The app refuses to start if the key is missing or shorter than 32 characters.

### Apply Database Migrations

```bash
dotnet tool restore
dotnet ef database update --project Complaint.API
```

### Run the Application

```bash
dotnet run --project Complaint.API
```

Swagger UI will be available at:
`http://localhost:<port>/swagger`

---

## API Endpoints

### 1. Authentication (`/api/auth`)

| Method | Endpoint | Description | Auth Required |
|---|---|---|---|
| `POST` | `/api/auth/register` | Register a new user (always the `User` role) | No |
| `POST` | `/api/auth/login` | Log in and receive a JWT token | No |

### 2. Complaints (`/api/complaint`)

| Method | Endpoint | Description | Auth Required |
|---|---|---|---|
| `GET` | `/api/complaint` | Get user complaints (or all if Admin) | Yes (User/Admin) |
| `GET` | `/api/complaint/{id}` | Get complaint by ID | Yes (Owner/Admin) |
| `POST` | `/api/complaint` | Create a new complaint | Yes (User/Admin) |
| `PATCH` | `/api/complaint/{id}/status` | Update complaint status | Yes (Admin only) |
| `DELETE` | `/api/complaint/{id}` | Delete complaint | Yes (Owner/Admin) |

