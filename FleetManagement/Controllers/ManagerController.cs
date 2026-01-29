using FleetManagement.Data;
using FleetManagement.Models;
using FleetManagement.Models.Identity;
using FleetManagement.Models.Finance.Enums;
using FleetManagement.Models.Support;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FleetManagement.Controllers
{
    [Authorize(Roles = "Manager")]
    public class ManagerController : Controller
    {
        private readonly FleetDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly RoleManager<ApplicationRole> _roleManager;
        private readonly IWebHostEnvironment _webHostEnvironment;

        public ManagerController(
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

        public async Task<IActionResult> manager_dashboard()
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
            {
                return RedirectToAction("Login", "Account");
            }

            // Existing code for pending bookings, drivers, etc...
            var pendingBookings = await _context.Bookings
                .Include(b => b.Customer).ThenInclude(c => c.User)
                .Include(b => b.Vehicle)
                .Where(b => b.DriverID == null && b.Status == "Pending")
                .OrderBy(b => b.StartDate)
                .ToListAsync();

            var today = DateTime.Today;

            var driversWithActiveTrips = await _context.Bookings
                .Where(b => b.DriverID != null && b.EndDate >= today &&
                            (b.Status == "Confirmed" || b.Status == "Pending" || b.Status == "In Progress"))
                .Select(b => b.DriverID.Value)
                .Distinct()
                .ToListAsync();

            var availableDrivers = await _context.Drivers
                .Include(d => d.User)
                .Where(d => d.Status == DriverStatus.Available && !driversWithActiveTrips.Contains(d.DriverID))
                .OrderBy(d => d.User.FullName)
                .ToListAsync();

            var driverAssignments = await _context.Bookings
                .Include(b => b.Driver).ThenInclude(d => d.User)
                .Include(b => b.Vehicle)
                .Include(b => b.Customer).ThenInclude(c => c.User)
                .Where(b => b.DriverID != null && (b.Status == "Confirmed" || b.Status == "In Progress") && b.EndDate >= today)
                .OrderBy(b => b.StartDate)
                .Take(10)
                .ToListAsync();

            // ✅ NEW: Fetch fuel log data - completed trips with fuel costs
            var fuelLogs = await _context.FuelLogs
                .Include(f => f.Booking)
                    .ThenInclude(b => b.Customer)
                        .ThenInclude(c => c.User)
                .Include(f => f.Driver)
                    .ThenInclude(d => d.User)
                .Include(f => f.Vehicle)
                .Where(f => f.BookingID != null && f.Booking.Status == "Completed")
                .OrderByDescending(f => f.LogDate)
                .Take(20)
                .Select(f => new
                {
                    BookingID = f.BookingID,
                    DriverID = f.DriverID,
                    DriverName = f.Driver.User.FullName,
                    DriverLicense = f.Driver.LicenseNumber,
                    VehicleReg = f.Vehicle.RegistrationNumber,
                    VehicleName = f.Vehicle.Make + " " + f.Vehicle.Model,
                    Source = f.Booking.Source,
                    Destination = f.Booking.Destination,
                    StartDate = f.Booking.StartDate,
                    EndDate = f.Booking.EndDate,
                    TotalFare = f.Booking.TotalFare,
                    FuelCost = f.Price,
                    Liters = f.Liters,
                    Kilometers = f.Kilometers,
                    LogDate = f.LogDate,
                    CustomerName = f.Booking.Customer.User.FullName,
                    FuelEfficiency = f.Kilometers / (double)f.Liters // km/L
                })
                .ToListAsync();

            // Calculate actual average fuel efficiency
            var avgFuelEfficiency = fuelLogs.Any()
                ? (decimal)fuelLogs.Average(f => f.FuelEfficiency)
                : 0m;

            var totalVehicles = await _context.Vehicles.CountAsync();
            var availableVehicles = await _context.Vehicles.CountAsync(v => v.Status == "Available");
            var maintenanceVehiclesCount = await _context.Vehicles.CountAsync(v => v.Status == "Maintenance");

            var totalDrivers = await _context.Drivers.CountAsync();
            var availableDriversCount = await _context.Drivers.CountAsync(d => d.Status == DriverStatus.Available);
            var activeDriversCount = await _context.Drivers.CountAsync(d => d.Status == DriverStatus.Active);

            // Pass data to view
            ViewBag.PendingBookings = pendingBookings;
            ViewBag.AvailableDrivers = availableDrivers;
            ViewBag.DriverAssignments = driverAssignments;
            ViewBag.FuelLogs = fuelLogs; // ✅ NEW
            ViewBag.ManagerName = user.FullName;

            // Stats
            ViewBag.TotalVehicles = totalVehicles;
            ViewBag.AvailableVehicles = availableVehicles;
            ViewBag.MaintenanceVehicles = maintenanceVehiclesCount;
            ViewBag.FleetReady = $"{availableVehicles} / {totalVehicles}";

            ViewBag.TotalDrivers = totalDrivers;
            ViewBag.AvailableDriversCount = availableDriversCount;
            ViewBag.ActiveDriversCount = activeDriversCount;

            ViewBag.AvgFuelEfficiency = avgFuelEfficiency; // ✅ NEW

            // ✅ Fetch ALL vehicles
            var allVehicles = await _context.Vehicles
                .OrderBy(v => v.RegistrationNumber)
                .ToListAsync();

            // ✅ Fetch ALL drivers
            var allDrivers = await _context.Drivers
                .Include(d => d.User)
                .OrderBy(d => d.User.FullName)
                .ToListAsync();

            // ✅ Fetch maintenance vehicles
            var maintenanceVehiclesList = await _context.Vehicles
                .Where(v => v.Status == "Maintenance")
                .OrderBy(v => v.RegistrationNumber)
                .ToListAsync();

            // ✅ Pass detail view data to ViewBag
            ViewBag.AllVehicles = allVehicles;
            ViewBag.AllDrivers = allDrivers;
            ViewBag.MaintenanceVehiclesList = maintenanceVehiclesList;

            // ✅ NEW: Fetch maintenance requests for vehicles in maintenance
            var maintenanceRequests = await _context.MaintenanceRequests
                .Include(m => m.Vehicle)
                .Include(m => m.Driver)
                    .ThenInclude(d => d.User)
                .Where(m => m.Status != "Completed")
                .OrderByDescending(m => m.IsUrgent)
                .ThenByDescending(m => m.ReportedDate)
                .ToListAsync();

            ViewBag.MaintenanceRequests = maintenanceRequests;

            // Compute per-vehicle minimum schedule date: if vehicle has an active trip, min = trip end date, else today
            var maintenanceMinDates = new Dictionary<int, string>();
            foreach (var vehicle in maintenanceVehiclesList)
            {
                var activeBooking = await _context.Bookings
                    .Where(b => b.VehicleID == vehicle.VehicleID && (b.Status == "In Progress" || b.EndDate >= today))
                    .OrderByDescending(b => b.EndDate)
                    .FirstOrDefaultAsync();

                if (activeBooking != null)
                {
                    // scheduled date must be on or after trip completion date
                    maintenanceMinDates[vehicle.VehicleID] = activeBooking.EndDate.ToString("yyyy-MM-dd");
                }
                else
                {
                    maintenanceMinDates[vehicle.VehicleID] = DateTime.Now.ToString("yyyy-MM-dd");
                }
            }

            ViewBag.MaintenanceMinDates = maintenanceMinDates;

            // Drivers list for assignment dropdown (all drivers)
            var assignableDrivers = await _context.Drivers
                .Include(d => d.User)
                .Where(d => d.Status == DriverStatus.Available && !driversWithActiveTrips.Contains(d.DriverID))
                .OrderBy(d => d.User.FullName)
                .ToListAsync();

            ViewBag.AssignableDrivers = assignableDrivers;

            return View();
        }

        // ✅ NEW: Get unread notification count
        [HttpGet]
        public async Task<IActionResult> GetNotificationCount()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return Json(new { count = 0 });
            }

            var unreadCount = await _context.Notifications
                .Where(n => n.UserId == user.Id && !n.IsRead)
                .CountAsync();

            return Json(new { count = unreadCount });
        }

        // ✅ NEW: Get notifications
        [HttpGet]
        public async Task<IActionResult> GetNotifications()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return Json(new { notifications = new List<object>() });
            }

            var notifications = await _context.Notifications
                .Where(n => n.UserId == user.Id)
                .OrderByDescending(n => n.CreatedOn)
                .Take(10)
                .Select(n => new
                {
                    id = n.Id,
                    message = n.Message,
                    createdOn = n.CreatedOn,
                    isRead = n.IsRead
                })
                .ToListAsync();

            return Json(new { notifications });
        }

        // ✅ NEW: Mark notification as read
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkNotificationRead(int id)
        {
            try
            {
                var notification = await _context.Notifications.FindAsync(id);
                if (notification != null)
                {
                    notification.IsRead = true;
                    await _context.SaveChangesAsync();
                    return Json(new { success = true });
                }
                return Json(new { success = false });
            }
            catch
            {
                return Json(new { success = false });
            }
        }

        // ✅ NEW: Delete notification
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteNotification(int id)
        {
            try
            {
                var user = await _userManager.GetUserAsync(User);
                if (user == null)
                {
                    return Json(new { success = false, message = "User not found" });
                }

                var notification = await _context.Notifications
                    .FirstOrDefaultAsync(n => n.Id == id && n.UserId == user.Id);

                if (notification != null)
                {
                    _context.Notifications.Remove(notification);
                    await _context.SaveChangesAsync();
                    return Json(new { success = true });
                }
                return Json(new { success = false, message = "Notification not found" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        // ✅ NEW: View contact messages
        public async Task<IActionResult> ViewContactMessages()
        {
            var messages = await _context.ContactMessages
                .OrderByDescending(m => m.CreatedOn)
                .ToListAsync();

            return View(messages);
        }

        // Add this action to handle driver assignment
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AssignDriver(int bookingId, int driverId)
        {
            try
            {
                var booking = await _context.Bookings.FindAsync(bookingId);
                if (booking == null)
                {
                    TempData["ErrorMessage"] = "Booking not found.";
                    return RedirectToAction("manager_dashboard");
                }

                var driver = await _context.Drivers
                    .Include(d => d.User)
                    .FirstOrDefaultAsync(d => d.DriverID == driverId);

                if (driver == null)
                {
                    TempData["ErrorMessage"] = "Driver not found.";
                    return RedirectToAction("manager_dashboard");
                }

                // Only allow assignment to drivers who are explicitly On-Duty (Available)
                if (driver.Status != DriverStatus.Available)
                {
                    TempData["ErrorMessage"] = $"Driver {driver.User.FullName} is not on duty. Please select an on-duty driver.";
                    return RedirectToAction("manager_dashboard");
                }

                // Prevent assigning a driver who already has an overlapping assignment
                var hasOverlap = await _context.Bookings
                    .Where(b => b.DriverID == driverId && b.BookingID != bookingId &&
                                (b.Status == "Confirmed" || b.Status == "In Progress" || b.Status == "Pending"))
                    .AnyAsync(b => !(b.EndDate < booking.StartDate || b.StartDate > booking.EndDate));

                if (hasOverlap)
                {
                    TempData["ErrorMessage"] = $"Driver {driver.User.FullName} is already assigned to another trip that overlaps with this booking dates. Please choose a different driver.";
                    return RedirectToAction("manager_dashboard");
                }

                // Assign driver and update booking status to Confirmed.
                // Do NOT mark driver as Active here — drivers should become Active only when they start the trip.
                booking.DriverID = driverId;
                booking.Status = "Confirmed";

                // Optional: keep driver as Available (on-duty) so they can see assigned trips and start them
                driver.Status = DriverStatus.Available;

                // Create an in-app notification so the driver is aware of the assignment
                if (driver.User != null)
                {
                    var notification = new Notification
                    {
                        UserId = driver.User.Id,
                        Message = $"You have been assigned to Booking #{bookingId} ({booking.Source} → {booking.Destination}) starting {booking.StartDate:dd-MMM-yyyy}.",
                        IsRead = false,
                        CreatedOn = DateTime.UtcNow
                    };
                    _context.Notifications.Add(notification);
                }

                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = $"✅ Driver <strong>{driver.User.FullName}</strong> assigned to Booking #{bookingId}. Status updated to Confirmed.";
                return RedirectToAction("manager_dashboard");
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"❌ Failed to assign driver: {ex.Message}";
                return RedirectToAction("manager_dashboard");
            }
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
                    return RedirectToAction("manager_dashboard");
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

            return RedirectToAction("manager_dashboard");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddVehicle(
            string vehicleType,
            string registrationNumber,
            string make,
            string model,
            int capacity,
            string fuelType,
            decimal pricePerDay,
            int? year,
            string? color,
            IFormFile? vehicleImage)
        {
            try
            {
                // Validate required fields
                if (string.IsNullOrWhiteSpace(vehicleType) ||
                    string.IsNullOrWhiteSpace(registrationNumber) ||
                    string.IsNullOrWhiteSpace(make) ||
                    string.IsNullOrWhiteSpace(model))
                {
                    TempData["ErrorMessage"] = "Vehicle Type, Registration Number, Make, and Model are required.";
                    return RedirectToAction("manager_dashboard");
                }

                // Check if registration number already exists
                var existingVehicle = await _context.Vehicles
                    .FirstOrDefaultAsync(v => v.RegistrationNumber == registrationNumber);

                if (existingVehicle != null)
                {
                    TempData["ErrorMessage"] = "A vehicle with this registration number already exists.";
                    return RedirectToAction("manager_dashboard");
                }

                // Handle image upload to ASSETS folder
                string? imagePath = null;
                if (vehicleImage != null && vehicleImage.Length > 0)
                {
                    // Validate image file
                    var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".gif" };
                    var extension = Path.GetExtension(vehicleImage.FileName).ToLowerInvariant();

                    if (!allowedExtensions.Contains(extension))
                    {
                        TempData["ErrorMessage"] = "Only image files (JPG, PNG, GIF) are allowed.";
                        return RedirectToAction("manager_dashboard");
                    }

                    // Validate file size (5MB max)
                    if (vehicleImage.Length > 5 * 1024 * 1024)
                    {
                        TempData["ErrorMessage"] = "Image file size must be less than 5MB.";
                        return RedirectToAction("manager_dashboard");
                    }

                    // Save to wwwroot/assets folder
                    string assetsFolder = Path.Combine(_webHostEnvironment.WebRootPath, "assets");

                    // Ensure assets folder exists
                    if (!Directory.Exists(assetsFolder))
                    {
                        Directory.CreateDirectory(assetsFolder);
                    }

                    // Create unique filename
                    string uniqueFileName = $"{Guid.NewGuid()}{extension}";
                    string filePath = Path.Combine(assetsFolder, uniqueFileName);

                    // Save file
                    using (var fileStream = new FileStream(filePath, FileMode.Create))
                    {
                        await vehicleImage.CopyToAsync(fileStream);
                    }

                    imagePath = $"/assets/{uniqueFileName}";
                }

                // Get current manager's ID
                var currentUser = await _userManager.GetUserAsync(User);
                var manager = await _context.Managers.FirstOrDefaultAsync(m => m.UserId == currentUser!.Id);

                if (manager == null)
                {
                    TempData["ErrorMessage"] = "Manager profile not found. Please contact administrator.";
                    return RedirectToAction("manager_dashboard");
                }

                // Create vehicle
                var vehicle = new Vehicle
                {
                    Type = vehicleType,
                    RegistrationNumber = registrationNumber.ToUpper(),
                    Make = make,
                    Model = model,
                    Capacity = capacity,
                    FuelType = fuelType,
                    PricePerDay = pricePerDay,
                    Year = year,
                    Color = color,
                    ImagePath = imagePath,
                    Status = "Available",
                    ManagerID = manager.ManagerID,
                    AddedDate = DateTime.Now
                };

                _context.Vehicles.Add(vehicle);
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = $"Vehicle added successfully!<br><strong>Type:</strong> {vehicleType}<br><strong>Registration:</strong> {registrationNumber}<br><strong>Model:</strong> {make} {model}<br><strong>Status:</strong> Available";
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"An error occurred: {ex.Message}";
            }

            return RedirectToAction("manager_dashboard");
        }

        // 2. Schedule maintenance - Status: "In Progress" - FIXED VERSION
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ScheduleMaintenance(int vehicleId, DateTime scheduledDate, string description)
        {
            try
            {
                // Validate inputs
                if (string.IsNullOrWhiteSpace(description))
                {
                    TempData["ErrorMessage"] = "❌ Description is required.";
                    return RedirectToAction("manager_dashboard");
                }

                var vehicle = await _context.Vehicles.FindAsync(vehicleId);

                if (vehicle == null)
                {
                    TempData["ErrorMessage"] = "❌ Vehicle not found.";
                    return RedirectToAction("manager_dashboard");
                }

                var currentUser = await _userManager.GetUserAsync(User);

                if (currentUser == null)
                {
                    TempData["ErrorMessage"] = "❌ User not authenticated.";
                    return RedirectToAction("Login", "Account");
                }

                var today = DateTime.Today;

                // If vehicle currently has an active trip, enforce scheduledDate >= trip end date
                var activeBooking = await _context.Bookings
                    .Where(b => b.VehicleID == vehicleId && (b.Status == "In Progress" || b.EndDate >= today))
                    .OrderByDescending(b => b.EndDate)
                    .FirstOrDefaultAsync();

                if (activeBooking != null)
                {
                    // scheduled date must be on or after trip completion date
                    if (scheduledDate.Date < activeBooking.EndDate.Date)
                    {
                        TempData["ErrorMessage"] = $"❌ Scheduled date must be on or after trip completion date ({activeBooking.EndDate:dd-MMM-yyyy}).";
                        return RedirectToAction("manager_dashboard");
                    }
                }

                // Ensure vehicle status is Maintenance
                vehicle.Status = "Maintenance";

                // Check if maintenance request already exists (from driver report)
                var existingRequest = await _context.MaintenanceRequests
                    .Where(m => m.VehicleID == vehicleId && m.Status != "Completed")
                    .FirstOrDefaultAsync();

                if (existingRequest != null)
                {
                    // Update existing driver-reported request to "In Progress"
                    existingRequest.ScheduledDate = scheduledDate;
                    existingRequest.Description = description.Trim();
                    existingRequest.Status = "In Progress";

                    // Ensure required fields are not null
                    if (string.IsNullOrWhiteSpace(existingRequest.Priority))
                    {
                        existingRequest.Priority = "Medium";
                    }
                    if (string.IsNullOrWhiteSpace(existingRequest.IssueType))
                    {
                        existingRequest.IssueType = "Regular Maintenance";
                    }
                }
                else
                {
                    // This should rarely happen (maintenance should be reported by driver first)
                    // But create a new request if none exists
                    var maintenanceRequest = new MaintenanceRequest
                    {
                        VehicleID = vehicleId,
                        DriverID = null,
                        RequestedBy = currentUser.Id,
                        ReportedDate = DateTime.Now,
                        ScheduledDate = scheduledDate,
                        IssueType = "Regular Maintenance",
                        Description = description.Trim(),
                        Status = "In Progress",
                        Priority = "Medium",
                        IsUrgent = false
                    };

                    _context.MaintenanceRequests.Add(maintenanceRequest);
                }

                // Save changes
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = $"✅ Maintenance work started for <strong>{vehicle.RegistrationNumber}</strong> on <strong>{scheduledDate:MMM dd, yyyy}</strong>. Status: <strong>In Progress</strong>.";
            }
            catch (DbUpdateException dbEx)
            {
                // Get the detailed error
                var innerMessage = dbEx.InnerException?.Message ?? dbEx.Message;
                TempData["ErrorMessage"] = $"❌ Database Error: {innerMessage}";

            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"❌ Error: {ex.Message}";
            }

            return RedirectToAction("manager_dashboard");
        }

        // 3. Complete maintenance - Status: "Completed", Vehicle: "Available"
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CompleteMaintenance(int vehicleId)
        {
            try
            {
                var vehicle = await _context.Vehicles.FindAsync(vehicleId);

                if (vehicle == null)
                {
                    TempData["ErrorMessage"] = "❌ Vehicle not found.";
                    return RedirectToAction("manager_dashboard");
                }

                var currentUser = await _userManager.GetUserAsync(User);

                // ✅ Change vehicle status back to Available
                vehicle.Status = "Available";

                // Update maintenance request status to Completed
                var maintenanceRequest = await _context.MaintenanceRequests
                    .Where(m => m.VehicleID == vehicleId && m.Status != "Completed")
                    .FirstOrDefaultAsync();

                if (maintenanceRequest != null)
                {
                    maintenanceRequest.Status = "Completed";
                    maintenanceRequest.CompletionDate = DateTime.Now;
                    maintenanceRequest.CompletedBy = currentUser?.Id;
                }

                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = $"✅ Maintenance completed for <strong>{vehicle.RegistrationNumber}</strong>. Vehicle is now <strong>Available</strong> for bookings!";
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"❌ Error completing maintenance: {ex.Message}";
            }

            return RedirectToAction("manager_dashboard");
        }
    }
}
