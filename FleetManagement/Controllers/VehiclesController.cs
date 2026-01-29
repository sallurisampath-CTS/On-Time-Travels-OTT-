using FleetManagement.Data;
using FleetManagement.Models.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FleetManagement.Controllers
{
    [Authorize]
    public class VehiclesController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly FleetDbContext _context;

        public VehiclesController(UserManager<ApplicationUser> userManager, FleetDbContext context)
        {
            _userManager = userManager;
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> car_options()
        {
            var user = await _userManager.GetUserAsync(User);
            ViewBag.UserFullName = user?.FullName ?? "Guest";

            // Get trip details from TempData and format dates
            ViewBag.Source = TempData.Peek("Source")?.ToString() ?? "Not specified";
            ViewBag.Destination = TempData.Peek("Destination")?.ToString() ?? "Not specified";
            
            var startDateStr = TempData.Peek("StartDate")?.ToString();
            var endDateStr = TempData.Peek("EndDate")?.ToString();
            
            ViewBag.StartDate = DateTime.TryParse(startDateStr, out var startDate) 
                ? startDate.ToString("dd-MMM-yyyy") 
                : "";
            ViewBag.EndDate = DateTime.TryParse(endDateStr, out var endDate) 
                ? endDate.ToString("dd-MMM-yyyy") 
                : "";

            // Base query: available cars
            var vehiclesQuery = _context.Vehicles
                .Where(v => v.Type == "Car" && v.Status == "Available");

            // If dates are provided, exclude vehicles that already have an assigned driver for overlapping bookings
            if (DateTime.TryParse(startDateStr, out var s) && DateTime.TryParse(endDateStr, out var e))
            {
                var start = s.Date;
                var end = e.Date;

                vehiclesQuery = vehiclesQuery.Where(v =>
                    !_context.Bookings.Any(b =>
                        b.VehicleID == v.VehicleID &&
                        b.DriverID != null && // only consider bookings where a driver has been assigned
                        b.Status != "Completed" &&
                        b.Status != "Cancelled" &&
                        // overlap check: NOT (existing ends before requested start OR existing starts after requested end)
                        !(b.EndDate < start || b.StartDate > end)
                    )
                );
            }

            var cars = await vehiclesQuery.ToListAsync();

            return View(cars);
        }

        [HttpGet]
        public async Task<IActionResult> van_options()
        {
            var user = await _userManager.GetUserAsync(User);
            ViewBag.UserFullName = user?.FullName ?? "Guest";

            ViewBag.Source = TempData.Peek("Source")?.ToString() ?? "Not specified";
            ViewBag.Destination = TempData.Peek("Destination")?.ToString() ?? "Not specified";
            
            var startDateStr = TempData.Peek("StartDate")?.ToString();
            var endDateStr = TempData.Peek("EndDate")?.ToString();
            
            ViewBag.StartDate = DateTime.TryParse(startDateStr, out var startDate) 
                ? startDate.ToString("dd-MMM-yyyy") 
                : "";
            ViewBag.EndDate = DateTime.TryParse(endDateStr, out var endDate) 
                ? endDate.ToString("dd-MMM-yyyy") 
                : "";

            var vehiclesQuery = _context.Vehicles
                .Where(v => v.Type == "Van" && v.Status == "Available");

            if (DateTime.TryParse(startDateStr, out var s) && DateTime.TryParse(endDateStr, out var e))
            {
                var start = s.Date;
                var end = e.Date;

                vehiclesQuery = vehiclesQuery.Where(v =>
                    !_context.Bookings.Any(b =>
                        b.VehicleID == v.VehicleID &&
                        b.DriverID != null &&
                        b.Status != "Completed" &&
                        b.Status != "Cancelled" &&
                        !(b.EndDate < start || b.StartDate > end)
                    )
                );
            }

            var vans = await vehiclesQuery.ToListAsync();

            return View(vans);
        }

        [HttpGet]
        public async Task<IActionResult> bus_options()
        {
            var user = await _userManager.GetUserAsync(User);
            ViewBag.UserFullName = user?.FullName ?? "Guest";

                ViewBag.Source = TempData.Peek("Source")?.ToString() ?? "Not specified";
            ViewBag.Destination = TempData.Peek("Destination")?.ToString() ?? "Not specified";
            
            var startDateStr = TempData.Peek("StartDate")?.ToString();
            var endDateStr = TempData.Peek("EndDate")?.ToString();
            
            ViewBag.StartDate = DateTime.TryParse(startDateStr, out var startDate) 
                ? startDate.ToString("dd-MMM-yyyy") 
                : "";
            ViewBag.EndDate = DateTime.TryParse(endDateStr, out var endDate) 
                ? endDate.ToString("dd-MMM-yyyy") 
                : "";

            var vehiclesQuery = _context.Vehicles
                .Where(v => v.Type == "Bus" && v.Status == "Available");

            if (DateTime.TryParse(startDateStr, out var s) && DateTime.TryParse(endDateStr, out var e))
            {
                var start = s.Date;
                var end = e.Date;

                vehiclesQuery = vehiclesQuery.Where(v =>
                    !_context.Bookings.Any(b =>
                        b.VehicleID == v.VehicleID &&
                        b.DriverID != null &&
                        b.Status != "Completed" &&
                        b.Status != "Cancelled" &&
                        !(b.EndDate < start || b.StartDate > end)
                    )
                );
            }

            var buses = await vehiclesQuery.ToListAsync();

            return View(buses);
        }
    }
}
