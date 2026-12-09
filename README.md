<div align="center">

# 🌍 Karnel Travel Guide

**A full-featured multi-role travel platform built with ASP.NET Core 8 MVC**

[![.NET](https://img.shields.io/badge/.NET-8.0-512BD4?style=flat-square&logo=dotnet&logoColor=white)](https://dotnet.microsoft.com)
[![C#](https://img.shields.io/badge/C%23-ASP.NET_Core_MVC-239120?style=flat-square&logo=csharp&logoColor=white)](https://learn.microsoft.com/en-us/aspnet/core)
[![SQL Server](https://img.shields.io/badge/SQL_Server-EF_Core_8-CC2927?style=flat-square&logo=microsoftsqlserver&logoColor=white)](https://www.microsoft.com/sql-server)
[![Bootstrap](https://img.shields.io/badge/Bootstrap-5-7952B3?style=flat-square&logo=bootstrap&logoColor=white)](https://getbootstrap.com)
[![License](https://img.shields.io/badge/License-MIT-22c55e?style=flat-square)](LICENSE)
[![Last Commit](https://img.shields.io/github/last-commit/sheikhmaazabdullah/karnel-travel-guide?style=flat-square&color=1A56A0)](https://github.com/sheikhmaazabdullah/karnel-travel-guide/commits)

**[📺 Demo Video](#demo-video) · [📸 Screenshots](#screenshots) · [🚀 Quick Start](#getting-started) · [📐 Architecture](#architecture)**

</div>

---

## 📋 Table of Contents

- [About](#about)
- [Features](#features)
- [Tech Stack](#tech-stack)
- [Screenshots](#screenshots)
- [Demo Video](#demo-video)
- [Architecture](#architecture)
- [Getting Started](#getting-started)
- [Configuration](#configuration)
- [User Roles & Access](#user-roles--access)
- [Database Setup](#database-setup)
- [Project Status](#project-status)
- [What I Learned](#what-i-learned)
- [License](#license)
- [Author](#author)

---

## About

Karnel Travel Guide is a full-stack web application that serves as a travel discovery
and booking platform. Users can explore tourist spots, hotels, restaurants, resorts,
and travel packages, then book directly through the platform.

The system supports **four distinct user roles** with dedicated dashboards: Admin,
Vendor (hospitality businesses), Guider (tour operators), and Customer. Each role
has scoped access and its own management interface.

Built as my third-semester project for the **Advanced Diploma in Software Engineering
at Aptech Learning**, this project was awarded **Project of the Month** at the semester
evaluation — it covers authentication, multi-role authorization, CRUD operations,
file uploads, email notifications, Google OAuth, and a mock payment flow.

---

## Features

### Public-Facing

- **Homepage** with destination highlights, featured packages, and search
- **Search** across tourist spots, hotels, restaurants, resorts, packages, and
  transportation services simultaneously
- **Detail Pages** for each listing with description, images, city/country info,
  and booking CTA
- **Contact Us** with email delivery to admin
- **Multi-role registration** with role selection at signup

### Customer

- Browse and book hotels, packages, and transportation services
- View booking history and manage active bookings
- Like tourist spots and manage a personal profile

### Vendor

- Register and manage hotels, restaurants, and resorts with image uploads
- View dashboard with listing analytics

### Guider

- Create and manage travel packages and transportation services
- Add and update tourist point listings

### Admin

- Full user management (approve, view, edit, deactivate)
- Country and city master data management
- Manage all tourist points across the platform
- Dashboard with platform-wide KPIs

### Authentication & Security

- ASP.NET Core Identity with email/password
- Google OAuth sign-in
- Role-based access control (RBAC) with route-level authorization
- Forgot password with email reset link
- Secure password requirements (uppercase, digit, special character)

---

## Tech Stack

| Layer           | Technology                               |
| --------------- | ---------------------------------------- |
| Framework       | ASP.NET Core 8.0 MVC                     |
| Language        | C# 12                                    |
| ORM             | Entity Framework Core 8                  |
| Database        | Microsoft SQL Server / SQLite            |
| Auth            | ASP.NET Core Identity + Google OAuth 2.0 |
| Email           | MailKit (SMTP)                           |
| Frontend        | Razor Views, Bootstrap 5, jQuery         |
| Admin UI        | Sneat Bootstrap Admin Template           |
| Dev Tools       | Visual Studio 2022, EF Core Migrations   |
| Version Control | Git / GitHub                             |

---

## Screenshots

### Public Pages

| Home Page                                  | Search                                    | Tourist Spots                                           |
| ------------------------------------------ | ----------------------------------------- | ------------------------------------------------------- |
| ![Home](docs/screenshots/01-home-page.jpg) | ![Search](docs/screenshots/02-search.jpg) | ![Tourist Spots](docs/screenshots/03-tourist-spots.jpg) |

### Listings

| Hotels                                           | Restaurants                                       | Resorts                                       |
| ------------------------------------------------ | ------------------------------------------------- | --------------------------------------------- |
| ![Hotels](docs/screenshots/04-hotel-listing.jpg) | ![Restaurants](docs/screenshots/05-restaurants.jpg) | ![Resorts](docs/screenshots/06-resorts.jpg)   |

| Packages                                      | Transportation                                  |
| --------------------------------------------- | ----------------------------------------------- |
| ![Packages](docs/screenshots/07-packages.jpg) | ![Transport](docs/screenshots/08-transport.jpg) |

### Dashboards

| Admin Dashboard                                   | Vendor Dashboard                                    | Customer Dashboard                                  |
| ------------------------------------------------- | --------------------------------------------------- | --------------------------------------------------- |
| ![Admin](docs/screenshots/09-admin-dashboard.jpg) | ![Vendor](docs/screenshots/10-vendor-dashboard.jpg) | ![User](docs/screenshots/11-user-dashboard.jpg)     |

### Auth Flows

| Login                                   | Register                                      | Role Selection                                   |
| --------------------------------------- | --------------------------------------------- | ------------------------------------------------ |
| ![Login](docs/screenshots/12-login.jpg) | ![Register](docs/screenshots/13-register.jpg) | ![Roles](docs/screenshots/14-role-selection.jpg) |

---

## Demo Video

[![Watch the Demo](https://img.shields.io/badge/▶_Watch_Demo-YouTube-FF0000?style=for-the-badge&logo=youtube)](https://youtu.be/YOUR_VIDEO_ID_HERE)

> A 4-minute walkthrough covering the public homepage, search flow,
> tourist spot detail, hotel booking, admin dashboard, and vendor listing management.

---

## Architecture

### System Architecture

The application follows the **MVC pattern** with a service layer for cross-cutting
concerns (email, payments). Entity Framework Core handles all data access through
a strongly-typed `DbContext`.
Browser
│
▼
ASP.NET Core Middleware Pipeline
│ (Authentication → Authorization → Routing)
▼
Controllers (15 controllers, role-scoped actions)
│
├──► Models (20+ EF Core entities)
│ │
│ ▼
│ KarnelTravelGuideContext (DbContext)
│ │
│ ▼
│ SQL Server Database
│
├──► Services
│ ├── EmailService (MailKit/SMTP)
│ └── MockPaymentService
│
└──► Views (Razor, Bootstrap 5)

### Database Schema

_Key entities: User → Booking → (Hotel | Package | TransportationService),
TouristPoint ← TouristPointLike, Package ↔ TouristPoint (many-to-many via PackageTouristPoint)_

### User Roles & Authorization

Admin → Full platform management, user approval, master data
Vendor → Manage own Hotels, Restaurants, Resorts
Guider → Manage own Packages, Transportation Services, Tourist Points
Customer → Browse, book, like, manage own profile
Public → Homepage, search, detail pages (read-only)

---

## Getting Started

### Prerequisites

- [.NET 8.0 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- [SQL Server](https://www.microsoft.com/sql-server) (Express is free) OR SQLite for local dev
- [Visual Studio 2022](https://visualstudio.microsoft.com/) or VS Code with C# extension
- A Gmail account with an [App Password](https://myaccount.google.com/apppasswords) for email features

### Installation

```bash
# 1. Clone the repository
git clone https://github.com/sheikhmaazabdullah/karnel-travel-guide.git
cd karnel-travel-guide

# 2. Create your local settings file (this file is gitignored — keep it local)
cp appsettings.Example.json appsettings.json
# Then open appsettings.json and fill in your own values (see Configuration section)

# 3. Restore NuGet packages
dotnet restore

# 4. Apply EF Core migrations to create the database
dotnet ef database update

# 5. (Optional) Run the SQL seed script for demo data
# Open DataBaseSetup/KarnelTravelGuideDataBaseSetup.sql in SSMS and execute it.
# This seeds countries, cities, tourist spots, hotels, packages, and demo accounts.

# 6. Run the application
dotnet run

# The app will be available at https://localhost:7xxx (check console output for exact port)
```

---

## Configuration

**Never commit `appsettings.json` with real values.** Use `appsettings.Example.json`
as a reference template. Create a local `appsettings.json` (gitignored) with your
own credentials.

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=YOUR_SERVER;Database=KarnelTravelGuide;Trusted_Connection=True;TrustServerCertificate=True"
  },
  "EmailSettings": {
    "SmtpServer": "smtp.gmail.com",
    "SmtpPort": "587",
    "Username": "YOUR_GMAIL_ADDRESS",
    "Password": "YOUR_GMAIL_APP_PASSWORD",
    "SenderEmail": "YOUR_GMAIL_ADDRESS",
    "SenderName": "Karnel Travel Guide",
    "AdminEmail": "YOUR_ADMIN_EMAIL"
  },
  "GoogleAuth": {
    "ClientId": "YOUR_GOOGLE_OAUTH_CLIENT_ID",
    "ClientSecret": "YOUR_GOOGLE_OAUTH_CLIENT_SECRET"
  },
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning"
    }
  },
  "AllowedHosts": "*"
}
```

**To get a Gmail App Password:**

1. Enable 2-Step Verification on your Google account
2. Go to myaccount.google.com → Security → App Passwords
3. Generate a password for "Mail" on "Windows Computer"

**To set up Google OAuth:**

1. Go to console.cloud.google.com
2. Create a new project
3. Enable the Google+ API
4. Create OAuth 2.0 credentials
5. Add `https://localhost:PORT/signin-google` as an authorized redirect URI

---

## Database Setup

### Option A — EF Core Migrations (Recommended for Development)

```bash
# This creates the database schema from your Migration files
dotnet ef database update
```

### Option B — SQL Script (For Demo Data)

Open `DataBaseSetup/KarnelTravelGuideDataBaseSetup.sql` in SQL Server Management
Studio (SSMS) and execute. This creates the schema AND seeds demo data including:

- 5 countries and 8 cities
- 6 tourist spots with images
- 3 hotels, 2 restaurants, 2 resorts
- 3 travel packages
- Demo admin account

### Demo Accounts (after running SQL seed)

| Role     | Email               | Password     |
| -------- | ------------------- | ------------ |
| Admin    | admin@karnel.com    | Admin@123    |
| Vendor   | vendor@karnel.com   | Vendor@123   |
| Guider   | guider@karnel.com   | Guider@123   |
| Customer | customer@karnel.com | Customer@123 |

---

## Project Status

**Status:** ✅ Completed (Aptech Semester Project — Awarded Project of the Month)

### Completed Features

- [x] Full multi-role authentication and authorization
- [x] Public website with search across all entities
- [x] Vendor portal (Hotels, Restaurants, Resorts CRUD)
- [x] Guider portal (Packages, Transportation, Tourist Points CRUD)
- [x] Admin portal (Users, Countries, Cities, Tourist Points)
- [x] Booking flow with mock payment
- [x] Email notifications (registration, booking confirmation, password reset)
- [x] Google OAuth sign-in
- [x] Image upload for all listing types
- [x] User profile management

### Potential Future Enhancements

- [ ] Real payment gateway integration (Stripe or PayFast)
- [ ] Real-time booking notifications via SignalR
- [ ] Review and rating system for tourist spots
- [ ] REST API layer for a future mobile app
- [ ] Docker containerization for deployment
- [ ] Deployment to Azure App Service with Azure SQL

---

## What I Learned

**Multi-role authorization in ASP.NET Core Identity:**
Implementing four distinct roles with scoped route access required understanding
`[Authorize(Roles = "Admin")]` decorators, `IAuthorizationService` for fine-grained
checks, and how `IdentityRole` integrates with the EF Core schema.

**Entity Framework Core relationships:**
The `Package ↔ TouristPoint` many-to-many relationship via a join entity
(`PackageTouristPoint`) was my first time implementing a many-to-many with a
payload (additional properties on the join table).

**OAuth 2.0 in practice:**
Configuring Google OAuth required understanding the authorization code flow,
callback URI registration, and how ASP.NET Core Identity maps the external login
to a local user identity.

**File upload handling:**
Managing image uploads for hotels, packages, and tourist spots — including unique
filename generation (GUID), wwwroot storage path management, and old file cleanup
on edit operations — taught me the practical complexity of binary data in web apps.

---

## License

MIT License — see [LICENSE](LICENSE) for details.

---

## Author

**Sheikh Maaz Abdullah** — Full Stack Developer

[![LinkedIn](https://img.shields.io/badge/LinkedIn-0A66C2?style=flat-square&logo=linkedin&logoColor=white)](https://linkedin.com/in/sheikhmaazabdullah)
[![GitHub](https://img.shields.io/badge/GitHub-181717?style=flat-square&logo=github&logoColor=white)](https://github.com/sheikhmaazabdullah)
[![Email](https://img.shields.io/badge/Email-D14836?style=flat-square&logo=gmail&logoColor=white)](mailto:sheikhmaazabdullah@gmail.com)

> This project was built during my Advanced Diploma in Software Engineering at
> Aptech Learning (2021–2023) and awarded Project of the Month at semester evaluation.
> It is preserved as part of my learning portfolio alongside my professional PHP/Laravel
> work in enterprise SaaS development.
