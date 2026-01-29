using FleetManagement.Data;
using FleetManagement.Models;
using FleetManagement.Models.Finance.Enums;
using FleetManagement.Models.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace FleetManagement.Controllers.Api
{
    [Route("api/[controller]")]
    [ApiController]
    public class AccountApiController : ControllerBase
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly RoleManager<ApplicationRole> _roleManager;
        private readonly FleetDbContext _context;

        public AccountApiController(
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            RoleManager<ApplicationRole> roleManager,
            FleetDbContext context)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _roleManager = roleManager;
            _context = context;
        }

        // GET: api/AccountApi/verify-login?username=...&password=...
        [HttpGet("verify-login")]
        public async Task<IActionResult> VerifyUser([FromQuery] string username, [FromQuery] string password)
        {
            var user = await _userManager.FindByNameAsync(username);
            if (user == null) return NotFound(new { Message = "User not found." });

            var result = await _signInManager.CheckPasswordSignInAsync(user, password, false);
            if (result.Succeeded)
            {
                var roles = await _userManager.GetRolesAsync(user);
                return Ok(new { Message = "Success!", Roles = roles });
            }
            return Unauthorized(new { Message = "Invalid password." });
        }

        // POST: api/AccountApi/register
        [HttpPost("register")]
        public async Task<IActionResult> Register([FromQuery] string FullName, [FromQuery] string Email, [FromQuery] string UserName, [FromQuery] string Password)
        {
            var user = new ApplicationUser
            {
                UserName = UserName,
                Email = Email,
                FullName = FullName,
                CreatedOn = DateTime.UtcNow,
                EmailConfirmed = true
            };

            var result = await _userManager.CreateAsync(user, Password);

            if (result.Succeeded)
            {
                // 1. Ensure "Customer" role exists in the system
                if (!await _roleManager.RoleExistsAsync("Customer"))
                {
                    await _roleManager.CreateAsync(new ApplicationRole { Name = "Customer" });
                }

                // 2. Assign the role to the user so the dashboard check passes
                await _userManager.AddToRoleAsync(user, "Customer");

                // 3. Create the linked Customer profile record for the database
                var customerProfile = new Customer
                {
                    UserId = user.Id,
                    Status = CustomerStatus.Active
                };

                _context.Customers.Add(customerProfile);
                await _context.SaveChangesAsync();

                return Ok(new { Message = "Registration Successful! Role and Profile created." });
            }

            return BadRequest(result.Errors);
        }
    }
}