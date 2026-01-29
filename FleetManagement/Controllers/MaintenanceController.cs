using FleetManagement.Data;
using FleetManagement.Models;
using Microsoft.AspNetCore.Mvc;

namespace FleetManagement.Controllers
{
    public class MaintenanceController : Controller
    {
        private readonly FleetDbContext _context;

        public MaintenanceController(FleetDbContext context)
        {
            _context = context;
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ReportIssue(int vehicleId, int? driverId, string issueType, string description, bool isUrgent)
        {
            if (ModelState.IsValid)
            {
                var report = new MaintenanceRequest
                {
                    VehicleID = vehicleId,
                    DriverID = driverId, // ✅ Can now be null
                    IssueType = issueType,
                    Description = description,
                    IsUrgent = isUrgent,
                    ReportedDate = DateTime.Now,
                    Status = "Pending"
                };

                _context.MaintenanceRequests.Add(report);
                await _context.SaveChangesAsync();

                return Json(new { success = true, message = "Report submitted successfully!" });
            }

            return Json(new { success = false, message = "Failed to submit report." });
        }
    }
}