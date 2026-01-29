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
    [Authorize(Roles = "Driver")]
    public class DriverController : Controller
    {
        private readonly FleetDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public DriverController(FleetDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public async Task<IActionResult> driver_dashboard()
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var driver = await _context.Drivers
                .Include(d => d.User)
                .FirstOrDefaultAsync(d => d.UserId == user.Id);

            if (driver == null)
            {
                TempData["ErrorMessage"] = "Driver profile not found.";
                return RedirectToAction("Login", "Account");
            }

            var assignedTrips = await _context.Bookings
                .Include(b => b.Customer)
                    .ThenInclude(c => c.User)
                .Include(b => b.Vehicle)
                .Where(b => b.DriverID == driver.DriverID)
                .OrderByDescending(b => b.StartDate)
                .ToListAsync();

            var today = DateTime.Today;

            // ✅ Updated: Include "In Progress" trips in upcoming
            var upcomingTrips = assignedTrips
                .Where(b => b.StartDate >= today && (b.Status == "Confirmed" || b.Status == "In Progress"))
                .ToList();

            var completedTrips = assignedTrips
                .Where(b => b.EndDate < today || b.Status == "Completed")
                .ToList();

            // Provide completed vehicles list for maintenance reporting UI
            var completedVehicles = completedTrips
                .Select(b => b.Vehicle)
                .Where(v => v != null)
                .GroupBy(v => v.VehicleID)
                .Select(g => g.First())
                .ToList();

            ViewBag.DriverName = user.FullName;
            ViewBag.LicenseNumber = driver.LicenseNumber;
            ViewBag.PhoneNumber = user.PhoneNumber ?? "Not provided";
            ViewBag.Email = user.Email;
            ViewBag.Status = driver.Status.ToString();
            ViewBag.UpcomingTrips = upcomingTrips;
            ViewBag.CompletedTrips = completedTrips;
            ViewBag.TotalTripsAssigned = assignedTrips.Count;
            ViewBag.CompletedVehicles = completedVehicles;

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateStatus(string status)
        {
            try
            {
                var user = await _userManager.GetUserAsync(User);
                if (user == null)
                {
                    TempData["ErrorMessage"] = "User not found.";
                    return RedirectToAction("Login", "Account");
                }

                var driver = await _context.Drivers.FirstOrDefaultAsync(d => d.UserId == user.Id);

                if (driver == null)
                {
                    TempData["ErrorMessage"] = "Driver profile not found.";
                    return RedirectToAction("driver_dashboard");
                }

                driver.Status = status == "Available" ? DriverStatus.Available : DriverStatus.InActive;
                await _context.SaveChangesAsync();

                string statusText = driver.Status == DriverStatus.Available ? "On-Duty" : "Off-Duty";
                TempData["SuccessMessage"] = $"✅ Status updated to <strong>{statusText}</strong> successfully!";
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"❌ Failed to update status: {ex.Message}";
            }

            return RedirectToAction("driver_dashboard");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> StartTrip(int bookingId)
        {
            try
            {
                var booking = await _context.Bookings.FindAsync(bookingId);
                if (booking == null)
                {
                    TempData["ErrorMessage"] = "Booking not found.";
                    return RedirectToAction("driver_dashboard");
                }

                booking.Status = "In Progress";

                // Mark driver as Active if assigned
                if (booking.DriverID.HasValue)
                {
                    var driver = await _context.Drivers.FindAsync(booking.DriverID.Value);
                    if (driver != null)
                    {
                        driver.Status = DriverStatus.Active;
                    }
                }

                await _context.SaveChangesAsync();

                return RedirectToAction("driver_current_trip", new { bookingId = bookingId });
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"❌ Failed to start trip: {ex.Message}";
                return RedirectToAction("driver_dashboard");
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CompleteTrip(int bookingId, decimal liters, decimal fuelCost, double kilometers)
        {
            try
            {
                var user = await _userManager.GetUserAsync(User);
                if (user == null)
                {
                    TempData["ErrorMessage"] = "User not found.";
                    return RedirectToAction("Login", "Account");
                }

                var driver = await _context.Drivers.FirstOrDefaultAsync(d => d.UserId == user.Id);
                if (driver == null)
                {
                    TempData["ErrorMessage"] = "Driver profile not found.";
                    return RedirectToAction("driver_dashboard");
                }

                var booking = await _context.Bookings
                    .Include(b => b.Vehicle)
                    .FirstOrDefaultAsync(b => b.BookingID == bookingId);

                if (booking == null)
                {
                    TempData["ErrorMessage"] = "Booking not found.";
                    return RedirectToAction("driver_dashboard");
                }

                // Create FuelLog entry
                var fuelLog = new FuelLog
                {
                    VehicleID = booking.VehicleID,
                    BookingID = bookingId,
                    DriverID = driver.DriverID,
                    Liters = liters,
                    Price = fuelCost,
                    Kilometers = kilometers,
                    LogDate = DateTime.Now
                };

                _context.FuelLogs.Add(fuelLog);

                // Update booking status
                booking.Status = "Completed";

                // Release driver for new assignments
                driver.Status = DriverStatus.Available;

                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = $"✅ Trip #<strong>{bookingId}</strong> completed! Fuel log saved: ₹{fuelCost} for {liters}L, {kilometers} km.";
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"❌ Failed to complete trip: {ex.Message}";
            }

            return RedirectToAction("driver_dashboard");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ReportMaintenance(string vehicleReg, string issueType, string description)
        {
            try
            {
                var user = await _userManager.GetUserAsync(User);
                if (user == null)
                {
                    TempData["ErrorMessage"] = "User not found.";
                    return RedirectToAction("driver_dashboard");
                }

                var driver = await _context.Drivers.FirstOrDefaultAsync(d => d.UserId == user.Id);
                if (driver == null)
                {
                    TempData["ErrorMessage"] = "Driver profile not found.";
                    return RedirectToAction("driver_dashboard");
                }

                var vehicle = await _context.Vehicles.FirstOrDefaultAsync(v => v.RegistrationNumber == vehicleReg);
                if (vehicle == null)
                {
                    TempData["ErrorMessage"] = "Vehicle not found with that registration number.";
                    return RedirectToAction("driver_dashboard");
                }

                // Enforce: driver can only report maintenance for vehicles for which they have completed trips
                var hasCompletedTripForVehicle = await _context.Bookings
                    .Where(b => b.DriverID == driver.DriverID && b.VehicleID == vehicle.VehicleID)
                    .AnyAsync(b => b.Status == "Completed" || b.EndDate < DateTime.Today);

                if (!hasCompletedTripForVehicle)
                {
                    TempData["ErrorMessage"] = "You can only report maintenance for a vehicle after you have completed its trip.";
                    return RedirectToAction("driver_dashboard");
                }

                var maintenanceRequest = new MaintenanceRequest
                {
                    VehicleID = vehicle.VehicleID,
                    DriverID = driver.DriverID,
                    IssueType = issueType,
                    Description = description,
                    ReportedDate = DateTime.Now,
                    Status = "Pending",
                    IsUrgent = false
                };

                _context.MaintenanceRequests.Add(maintenanceRequest);

                // Ensure manager dashboard updates (your manager dashboard uses Vehicle.Status)
                vehicle.Status = "Maintenance";
                 
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = $"✅ Maintenance report submitted for <strong>{vehicleReg}</strong>.";
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"❌ Failed to submit report: {ex.Message}";
            }

            return RedirectToAction("driver_dashboard");
        }

        // ✅ FIXED: Updated to accept bookingId and load trip data
        public async Task<IActionResult> driver_current_trip(int bookingId)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var booking = await _context.Bookings
                .Include(b => b.Customer)
                    .ThenInclude(c => c.User)
                .Include(b => b.Vehicle)
                .Include(b => b.Driver)
                    .ThenInclude(d => d.User)
                .FirstOrDefaultAsync(b => b.BookingID == bookingId);

            if (booking == null)
            {
                TempData["ErrorMessage"] = "Trip not found.";
                return RedirectToAction("driver_dashboard");
            }

            ViewBag.Booking = booking;
            ViewBag.DriverName = user.FullName;

            return View();
        }
    }
}
