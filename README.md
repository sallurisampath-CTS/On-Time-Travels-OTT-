**On Time Travels:**
FleetManagement is a .NET 8 web app for managing fleet vehicles, drivers, bookings, maintenance, and role-based workflows (Admin, Manager, Driver, Customer). It uses ASP.NET Core MVC/Razor views, Identity for auth, EF Core with SQL Server, and Bootstrap 5 UI.
**Key Features:**
•	Authentication and Roles: Admin, Manager, Driver, Customer via ASP.NET Core Identity.
•	Booking Lifecycle: Vehicle selection, payment, statuses (Pending → Confirmed → In Progress → Completed/Cancelled).
•	Driver Assignment: Managers can assign only on-duty/available drivers; overlap checks prevent conflicts.
•	Driver Portal: View upcoming/completed trips, start/complete trips, fuel logs, maintenance reports, duty toggles.
•	Manager Portal: Assign drivers, view fleet/driver status, fuel logs, maintenance queue, notifications.
•	Admin Portal: Manage vehicles, drivers, managers, and maintenance state.
•	Maintenance: Drivers report issues; managers schedule/complete maintenance; vehicle status maintained.
•	Payments: Simple payment capture tied to bookings.
•	Notifications/Contact: Basic notification and contact handling.
**Tech Stack:**
•	.NET 8, C# 12
•	ASP.NET Core MVC/Razor views
•	EF Core + SQL Server
•	ASP.NET Core Identity (ApplicationUser/ApplicationRole)
•	Bootstrap 5, Font Awesome
•	Swagger (development only)
**Getting Started:**
1.	Prerequisites: .NET 8 SDK, SQL Server.
2.	Configure: Set DefaultConnection in appsettings.json (and appsettings.Development.json).
3.	Database: dotnet ef database update
4.	Run: dotnet run --project FleetManagement/FleetManagement.csproj
•	Swagger UI available in Development at /swagger
•	Login path: /Account/Login
5.	Roles & Password Policy: Admin/Manager/Driver/Customer; min length 8, requires digit, uppercase, lowercase, non-alphanumeric.
**Key UI Routes:**
•	Account: /Account/Register, /Account/Login, /Account/Logout
•	Booking: /Booking/Index, /Booking/past_trips
•	Manager: /Manager/manager_dashboard
•	Driver: /Driver/driver_dashboard
•	Admin: /Admin/admin_dashboard
**Notable Behaviors:**
•	Assignment lists only on-duty (Available) drivers not already booked.
•	Start trip sets driver Active; complete trip sets driver Available and records fuel log.
•	Maintenance reports mark vehicle Maintenance; scheduling/completing returns vehicle to Available.
•	Bookings are Pending until driver assignment; then Confirmed → In Progress → Completed/Cancelled.
**Project Structure (high level):**
•	Controllers/: MVC controllers (Account, Booking, Manager, Driver, Admin, etc.)
•	Views/: Razor views (dashboards/pages)
•	Models/: Entities (Booking, Driver, Vehicle, FuelLog, MaintenanceRequest, etc.)
•	Models/Identity/: ApplicationUser, ApplicationRole
•	Data/: FleetDbContext
•	Migrations/: EF Core migrations
•	wwwroot/: Static assets
**Development Tips:**
•	Keep secrets (connection strings) out of source control.
•	Update migrations after model changes: dotnet ef migrations add <Name> then dotnet ef database update.
•	Swagger enabled only in Development.
