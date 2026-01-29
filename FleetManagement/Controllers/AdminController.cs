using FleetManagement.Data;
using FleetManagement.Models;
using FleetManagement.Models.Identity;
using FleetManagement.Models.Finance.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FleetManagement.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly FleetDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly RoleManager<ApplicationRole> _roleManager;
        private readonly IWebHostEnvironment _webHostEnvironment;

        public AdminController(
            FleetDbContext context,
            UserManager<ApplicationUser> userManager,
            RoleManager<ApplicationRole> roleManager,
            IWebHostEnvironment webHostEnvironment)
        {
            _context = context;
            _userManager = userManager;
            _roleManager = roleManager;
            _webHostEnvironment = webHostEnvironment;
        }

        public async Task<IActionResult> admin_dashboard()
        {
            // Fetch all vehicles
            var allVehicles = await _context.Vehicles
                .Include(v => v.Manager)
                    .ThenInclude(m => m.User)
                .OrderBy(v => v.RegistrationNumber)
                .ToListAsync();

            var totalVehicles = allVehicles.Count;
            var maintenanceVehicles = allVehicles.Count(v => v.Status == "Maintenance");
            var availableVehicles = allVehicles.Count(v => v.Status == "Available");

            // Fetch all drivers with user info
            var allDrivers = await _context.Drivers
                .Include(d => d.User)
                .OrderBy(d => d.User.FullName)
                .ToListAsync();

            var totalDrivers = allDrivers.Count;
            var activeDrivers = allDrivers.Count(d => d.Status == DriverStatus.Active || d.Status == DriverStatus.Available);
            var inactiveDrivers = allDrivers.Count(d => d.Status == DriverStatus.InActive);

            // Fetch all managers with user info
            var allManagers = await _context.Managers
                .Include(m => m.User)
                .OrderBy(m => m.User.FullName)
                .ToListAsync();

            var totalManagers = allManagers.Count;

            // Fetch maintenance requests (non-completed)
            var maintenanceRequests = await _context.MaintenanceRequests
                .Include(m => m.Vehicle)
                .Include(m => m.Driver)
                    .ThenInclude(d => d.User)
                .Where(m => m.Status != "Completed")
                .OrderByDescending(m => m.ReportedDate)
                .ToListAsync();

            // IMPORTANT: Count requests that require attention (any non-completed status).
            // Previously code counted only requests with Status == "Pending", which missed "In Progress".
            var pendingMaintenance = maintenanceRequests.Count;

            // Fetch fuel logs for consumption report
            var fuelLogs = await _context.FuelLogs
                .Include(f => f.Vehicle)
                .Include(f => f.Driver)
                    .ThenInclude(d => d.User)
                .Include(f => f.Booking)
                .OrderByDescending(f => f.LogDate)
                .Take(50)
                .ToListAsync();

            var totalFuelCost = fuelLogs.Sum(f => f.Price);
            var totalLiters = fuelLogs.Sum(f => f.Liters);
            var totalKilometers = fuelLogs.Sum(f => f.Kilometers);
            var avgEfficiency = totalLiters > 0 ? totalKilometers / (double)totalLiters : 0;

            // Pass data to ViewBag
            ViewBag.TotalVehicles = totalVehicles;
            ViewBag.MaintenanceVehicles = maintenanceVehicles;
            ViewBag.AvailableVehicles = availableVehicles;
            ViewBag.AllVehicles = allVehicles;

            ViewBag.TotalDrivers = totalDrivers;
            ViewBag.ActiveDrivers = activeDrivers;
            ViewBag.InactiveDrivers = inactiveDrivers;
            ViewBag.AllDrivers = allDrivers;

            ViewBag.TotalManagers = totalManagers;
            ViewBag.AllManagers = allManagers;

            ViewBag.PendingMaintenance = pendingMaintenance;
            ViewBag.MaintenanceRequests = maintenanceRequests;

            ViewBag.TotalFuelCost = totalFuelCost;
            ViewBag.TotalLiters = totalLiters;
            ViewBag.TotalKilometers = totalKilometers;
            ViewBag.AvgEfficiency = avgEfficiency;
            ViewBag.FuelLogs = fuelLogs;

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddManager(string fullName, string email)
        {
            try
            {
                // Validate inputs
                if (string.IsNullOrWhiteSpace(fullName) || string.IsNullOrWhiteSpace(email))
                {
                    TempData["ErrorMessage"] = "Full Name and Email are required.";
                    return RedirectToAction("admin_dashboard");
                }

                // Extract first name from full name
                string firstName = fullName.Split(' ')[0].Trim();
                
                // Generate username (lowercase first name)
                string username = firstName.ToLower();
                
                // Generate password (FirstName@123 with capital first letter)
                string password = char.ToUpper(firstName[0]) + firstName[1..].ToLower() + "@123";

                // Check if username already exists
                var existingUser = await _userManager.FindByNameAsync(username);
                if (existingUser != null)
                {
                    // If username exists, append a number
                    int counter = 1;
                    string newUsername = username;
                    while (await _userManager.FindByNameAsync(newUsername) != null)
                    {
                        newUsername = username + counter;
                        counter++;
                    }
                    username = newUsername;
                }

                // Check if email already exists
                var existingEmail = await _userManager.FindByEmailAsync(email);
                if (existingEmail != null)
                {
                    TempData["ErrorMessage"] = "Email is already registered.";
                    return RedirectToAction("admin_dashboard");
                }

                // Create ApplicationUser
                var managerUser = new ApplicationUser
                {
                    UserName = username,
                    Email = email,
                    NormalizedUserName = username.ToUpper(),
                    NormalizedEmail = email.ToUpper(),
                    FullName = fullName,
                    PhoneNumber = "",
                    EmailConfirmed = true,
                    CreatedOn = DateTime.UtcNow
                };

                // Create user with generated password
                var result = await _userManager.CreateAsync(managerUser, password);

                if (result.Succeeded)
                {
                    // Ensure Manager role exists
                    if (!await _roleManager.RoleExistsAsync("Manager"))
                    {
                        await _roleManager.CreateAsync(new ApplicationRole { Name = "Manager" });
                    }

                    // Assign Manager role
                    await _userManager.AddToRoleAsync(managerUser, "Manager");

                    // Create Manager profile without role
                    var managerProfile = new Manager
                    {
                        UserId = managerUser.Id
                    };

                    _context.Managers.Add(managerProfile);
                    await _context.SaveChangesAsync();

                    // Success message with credentials
                    TempData["SuccessMessage"] = $"Manager created successfully!<br><strong>Username:</strong> {username}<br><strong>Password:</strong> {password}<br><strong>Email:</strong> {email}";
                }
                else
                {
                    TempData["ErrorMessage"] = "Failed to create manager: " + string.Join(", ", result.Errors.Select(e => e.Description));
                }
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"An error occurred: {ex.Message}";
            }

            return RedirectToAction("admin_dashboard");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddDriver(string fullName, string licenseNumber, string phoneNumber)
        {
            try
            {
                // Validate inputs
                if (string.IsNullOrWhiteSpace(fullName) || string.IsNullOrWhiteSpace(licenseNumber))
                {
                    TempData["ErrorMessage"] = "Full Name and License Number are required.";
                    return RedirectToAction("admin_dashboard");
                }

                // Extract first name
                string firstName = fullName.Split(' ')[0].Trim();
                
                // Generate username and password
                string username = firstName.ToLower();
                string password = char.ToUpper(firstName[0]) + firstName[1..].ToLower() + "@123";
                
                // Generate email
                string email = $"{username}@fleetmanagement.com";

                // Check if username exists
                var existingUser = await _userManager.FindByNameAsync(username);
                if (existingUser != null)
                {
                    int counter = 1;
                    string newUsername = username;
                    while (await _userManager.FindByNameAsync(newUsername) != null)
                    {
                        newUsername = username + counter;
                        counter++;
                    }
                    username = newUsername;
                    email = $"{username}@fleetmanagement.com";
                }

                // Create ApplicationUser
                var driverUser = new ApplicationUser
                {
                    UserName = username,
                    Email = email,
                    NormalizedUserName = username.ToUpper(),
                    NormalizedEmail = email.ToUpper(),
                    FullName = fullName,
                    PhoneNumber = phoneNumber ?? "",
                    EmailConfirmed = true,
                    CreatedOn = DateTime.UtcNow
                };

                var result = await _userManager.CreateAsync(driverUser, password);

                if (result.Succeeded)
                {
                    // Ensure Driver role exists
                    if (!await _roleManager.RoleExistsAsync("Driver"))
                    {
                        await _roleManager.CreateAsync(new ApplicationRole { Name = "Driver" });
                    }

                    // Assign Driver role
                    await _userManager.AddToRoleAsync(driverUser, "Driver");

                    // Create Driver profile
                    var driverProfile = new Driver
                    {
                        UserId = driverUser.Id,
                        LicenseNumber = licenseNumber,
                        Status = DriverStatus.Available
                    };

                    _context.Drivers.Add(driverProfile);
                    await _context.SaveChangesAsync();

                    TempData["SuccessMessage"] = $"Driver created successfully!<br><strong>Username:</strong> {username}<br><strong>Password:</strong> {password}<br><strong>Email:</strong> {email}<br><strong>License:</strong> {licenseNumber}";
                }
                else
                {
                    TempData["ErrorMessage"] = "Failed to create driver: " + string.Join(", ", result.Errors.Select(e => e.Description));
                }
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"An error occurred: {ex.Message}";
            }

            return RedirectToAction("admin_dashboard");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteDriver(int driverId)
        {
            try
            {
                using var tx = await _context.Database.BeginTransactionAsync();

                var driver = await _context.Drivers
                    .Include(d => d.User)
                    .FirstOrDefaultAsync(d => d.DriverID == driverId);

                if (driver == null)
                {
                    TempData["ErrorMessage"] = "Driver not found.";
                    return RedirectToAction("admin_dashboard");
                }

                // Detach relationships that block delete
                var bookings = await _context.Bookings.Where(b => b.DriverID == driverId).ToListAsync();
                foreach (var b in bookings) b.DriverID = null;

                var fuelLogs = await _context.FuelLogs.Where(f => f.DriverID == driverId).ToListAsync();
                foreach (var f in fuelLogs) f.DriverID = null;

                var maint = await _context.MaintenanceRequests.Where(m => m.DriverID == driverId).ToListAsync();
                foreach (var m in maint) m.DriverID = null;

                await _context.SaveChangesAsync();

                // Remove driver + identity user
                _context.Drivers.Remove(driver);
                if (driver.User != null)
                {
                    _context.Users.Remove(driver.User);
                }

                await _context.SaveChangesAsync();
                await tx.CommitAsync();

                TempData["SuccessMessage"] = $"Driver #{driverId} deleted.";
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"Failed to delete driver: {ex.Message}";
            }

            return RedirectToAction("admin_dashboard");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteManager(int managerId)
        {
            try
            {
                using var tx = await _context.Database.BeginTransactionAsync();

                var manager = await _context.Managers
                    .Include(m => m.User)
                    .FirstOrDefaultAsync(m => m.ManagerID == managerId);

                if (manager == null)
                {
                    TempData["ErrorMessage"] = "Manager not found.";
                    return RedirectToAction("admin_dashboard");
                }

                // Block delete if manager owns vehicles
                var hasVehicles = await _context.Vehicles.AnyAsync(v => v.ManagerID == manager.ManagerID);
                if (hasVehicles)
                {
                    TempData["ErrorMessage"] = "Cannot delete manager while vehicles are assigned.";
                    return RedirectToAction("admin_dashboard");
                }

                _context.Managers.Remove(manager);
                if (manager.User != null)
                {
                    _context.Users.Remove(manager.User);
                }

                await _context.SaveChangesAsync();
                await tx.CommitAsync();

                TempData["SuccessMessage"] = $"Manager #{managerId} deleted.";
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"Failed to delete manager: {ex.Message}";
            }

            return RedirectToAction("admin_dashboard");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteVehicle(int vehicleId)
        {
            try
            {
                var vehicle = await _context.Vehicles.FindAsync(vehicleId);
                if (vehicle == null)
                {
                    TempData["ErrorMessage"] = "Vehicle not found.";
                    return RedirectToAction("admin_dashboard");
                }

                // Block delete if any bookings reference this vehicle
                var hasBookings = await _context.Bookings.AnyAsync(b => b.VehicleID == vehicleId);
                if (hasBookings)
                {
                    TempData["ErrorMessage"] = "Cannot delete: bookings exist for this vehicle.";
                    return RedirectToAction("admin_dashboard");
                }

                // Remove related maintenance requests and fuel logs (they use NoAction FKs)
                var maintenance = _context.MaintenanceRequests.Where(m => m.VehicleID == vehicleId);
                var fuelLogs = _context.FuelLogs.Where(f => f.VehicleID == vehicleId);
                _context.MaintenanceRequests.RemoveRange(maintenance);
                _context.FuelLogs.RemoveRange(fuelLogs);

                // Delete vehicle image file if present
                if (!string.IsNullOrWhiteSpace(vehicle.ImagePath))
                {
                    var wwwroot = _webHostEnvironment.WebRootPath;
                    var physicalPath = Path.Combine(wwwroot, vehicle.ImagePath.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
                    if (System.IO.File.Exists(physicalPath))
                    {
                        System.IO.File.Delete(physicalPath);
                    }
                }

                _context.Vehicles.Remove(vehicle);
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = $"Vehicle {vehicle.RegistrationNumber} deleted.";
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"Failed to delete vehicle: {ex.Message}";
            }

            return RedirectToAction("admin_dashboard");
        }
    }
}
