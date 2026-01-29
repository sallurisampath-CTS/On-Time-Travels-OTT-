using FleetManagement.Data;
using FleetManagement.Models;
using FleetManagement.Models.Identity;
using FleetManagement.Models.Finance.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Globalization;

namespace FleetManagement.Controllers
{
    [Authorize]
    public class BookingController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly FleetDbContext _context;

        public BookingController(UserManager<ApplicationUser> userManager, FleetDbContext context)
        {
            _userManager = userManager;
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var user = await _userManager.GetUserAsync(User);
            ViewBag.UserFullName = user?.FullName ?? "Guest";
            return View("booking");
        }

        public async Task<IActionResult> booking()
        {
            var user = await _userManager.GetUserAsync(User);
            ViewBag.UserFullName = user?.FullName ?? "Guest";
            return View();
        }

        [HttpGet]
        public async Task<IActionResult> vehicle_selection(string source, string destination, DateTime start_date, DateTime end_date)
        {
            var user = await _userManager.GetUserAsync(User);
            ViewBag.UserFullName = user?.FullName ?? "Guest";

            ViewBag.Source = source;
            ViewBag.Destination = destination;
            ViewBag.StartDate = start_date.ToString("dd-MMM-yyyy");
            ViewBag.EndDate = end_date.ToString("dd-MMM-yyyy");

            TempData["Source"] = source;
            TempData["Destination"] = destination;
            TempData["StartDate"] = start_date.ToString("dd-MMM-yyyy");
            TempData["EndDate"] = end_date.ToString("dd-MMM-yyyy");

            return View();
        }

        [HttpGet]
        public async Task<IActionResult> trip_confirmation(int vehicleId, string source, string destination, string start_date, string end_date)
        {
            // Set default values first to avoid null errors
            ViewBag.VehicleId = vehicleId;
            ViewBag.VehicleName = "Loading...";
            ViewBag.Source = source ?? "Unknown";
            ViewBag.Destination = destination ?? "Unknown";
            ViewBag.StartDate = start_date ?? "N/A";
            ViewBag.EndDate = end_date ?? "N/A";
            ViewBag.Days = 0;
            ViewBag.PricePerDay = 0;
            ViewBag.Total = 0;

            try
            {
                var vehicle = await _context.Vehicles.FindAsync(vehicleId);
                
                if (vehicle == null)
                {
                    ViewBag.VehicleName = "Vehicle Not Found";
                    return View();
                }

                // Parse dates safely
                DateTime startDate = DateTime.Now;
                DateTime endDate = DateTime.Now;

                if (!DateTime.TryParseExact(start_date, "dd-MMM-yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out startDate))
                {
                    DateTime.TryParse(start_date, out startDate);
                }

                if (!DateTime.TryParseExact(end_date, "dd-MMM-yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out endDate))
                {
                    DateTime.TryParse(end_date, out endDate);
                }

                int days = Math.Max(1, (endDate - startDate).Days + 1);
                decimal total = vehicle.PricePerDay * days;

                // Update ViewBag with real data
                ViewBag.VehicleId = vehicleId;
                ViewBag.VehicleName = $"{vehicle.Make} {vehicle.Model}";
                ViewBag.Source = source;
                ViewBag.Destination = destination;
                ViewBag.StartDate = startDate.ToString("dd-MMM-yyyy");
                ViewBag.EndDate = endDate.ToString("dd-MMM-yyyy");
                ViewBag.Days = days;
                ViewBag.PricePerDay = vehicle.PricePerDay;
                ViewBag.Total = total;

                // Store in TempData for payment page
                TempData["VehicleId"] = vehicleId;
                TempData["Source"] = source;
                TempData["Destination"] = destination;
                TempData["StartDate"] = startDate.ToString("yyyy-MM-dd");
                TempData["EndDate"] = endDate.ToString("yyyy-MM-dd");

                return View();
            }
            catch
            {
                ViewBag.VehicleName = "Error Loading Vehicle";
                return View();
            }
        }

        [HttpGet]
        public IActionResult payment(decimal amount)
        {
            // Keep TempData values so they survive to ProcessPayment
            TempData.Keep("VehicleId");
            TempData.Keep("Source");
            TempData.Keep("Destination");
            TempData.Keep("StartDate");
            TempData.Keep("EndDate");
            
            ViewBag.Amount = amount;
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ProcessPayment(
            decimal amount, 
            string paymentMethod, 
            int? vehicleId,
            string source, 
            string destination, 
            string startDate, 
            string endDate)
        {
            try
            {
                var user = await _userManager.GetUserAsync(User);
                if (user == null)
                {
                    TempData["ErrorMessage"] = "Please login first.";
                    return RedirectToAction("Login", "Account");
                }

                var customer = await _context.Customers
                    .FirstOrDefaultAsync(c => c.UserId == user.Id);

                if (customer == null)
                {
                    TempData["ErrorMessage"] = "Customer profile not found.";
                    return RedirectToAction("booking");
                }

                if (!vehicleId.HasValue || vehicleId.Value <= 0)
                {
                    TempData["ErrorMessage"] = "Invalid vehicle selection.";
                    return RedirectToAction("booking");
                }

                if (string.IsNullOrWhiteSpace(startDate) || string.IsNullOrWhiteSpace(endDate))
                {
                    TempData["ErrorMessage"] = "Invalid dates.";
                    return RedirectToAction("booking");
                }

                if (!DateTime.TryParse(startDate, out DateTime startDateParsed))
                {
                    TempData["ErrorMessage"] = "Invalid start date format.";
                    return RedirectToAction("booking");
                }

                if (!DateTime.TryParse(endDate, out DateTime endDateParsed))
                {
                    TempData["ErrorMessage"] = "Invalid end date format.";
                    return RedirectToAction("booking");
                }

                // ✅ Create booking WITHOUT driver - manager will assign later
                var booking = new Booking
                {
                    CustomerID = customer.CustomerID,
                    VehicleID = vehicleId.Value,
                    DriverID = null, // ✅ No driver yet - manager assigns
                    StartDate = startDateParsed,
                    EndDate = endDateParsed,
                    Source = source ?? "N/A",
                    Destination = destination ?? "N/A",
                    TotalFare = amount,
                    Status = "Pending", // ✅ Pending until manager assigns driver
                    CreatedAt = DateTime.Now
                };

                _context.Bookings.Add(booking);
                await _context.SaveChangesAsync();

                var payment = new Payment
                {
                    BookingID = booking.BookingID,
                    Amount = amount,
                    PaidAt = DateTime.Now,
                    Method = paymentMethod ?? "Card",
                    PaymentStatus = "Completed"
                };

                _context.Payments.Add(payment);
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = $"✅ Payment successful! Booking ID: {booking.BookingID}. Manager will assign a driver soon.";
                return RedirectToAction("past_trips");
            }
            catch (Exception ex)
            {
                var innerMessage = ex.InnerException?.Message ?? ex.Message;
                TempData["ErrorMessage"] = $"❌ Payment failed: {innerMessage}";
                return RedirectToAction("booking");
            }
        }

        public async Task<IActionResult> past_trips()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var customer = await _context.Customers
                .FirstOrDefaultAsync(c => c.UserId == user.Id);

            if (customer == null)
            {
                ViewBag.UserFullName = user.FullName;
                ViewBag.Message = "Customer profile not found.";
                return View(new List<Booking>());
            }

            var bookings = await _context.Bookings
                .Include(b => b.Vehicle)
                .Include(b => b.Driver)
                .ThenInclude(d => d.User)
                .Where(b => b.CustomerID == customer.CustomerID)
                .OrderByDescending(b => b.StartDate)
                .ToListAsync();

            ViewBag.UserFullName = user.FullName;
            
            if (TempData["SuccessMessage"] != null)
            {
                ViewBag.SuccessMessage = TempData["SuccessMessage"];
            }

            return View(bookings);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CancelBooking(int bookingId)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var customer = await _context.Customers
                .FirstOrDefaultAsync(c => c.UserId == user.Id);

            if (customer == null)
            {
                TempData["ErrorMessage"] = "Customer profile not found.";
                return RedirectToAction("past_trips");
            }

            var booking = await _context.Bookings
                .FirstOrDefaultAsync(b => b.BookingID == bookingId && b.CustomerID == customer.CustomerID);

            if (booking == null)
            {
                TempData["ErrorMessage"] = "Booking not found.";
                return RedirectToAction("past_trips");
            }

            if (booking.Status == "Pending" || booking.Status == "Confirmed")
            {
                // If a driver was already assigned, release the driver for future assignments
                if (booking.DriverID.HasValue)
                {
                    var driver = await _context.Drivers.FindAsync(booking.DriverID.Value);
                    if (driver != null)
                    {
                        driver.Status = DriverStatus.Available;
                    }

                    // Unassign driver so manager can reassign driver to another booking later
                    booking.DriverID = null;
                }

                booking.Status = "Cancelled";
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Booking cancelled successfully.";
            }
            else
            {
                TempData["ErrorMessage"] = "This booking cannot be cancelled.";
            }

            return RedirectToAction("past_trips");
        }
    }
}
