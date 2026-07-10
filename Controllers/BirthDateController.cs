using Microsoft.AspNetCore.Mvc;
using System;

namespace WebApiProject.Controllers
{
    [ApiController]
    [Route("[controller]")]
    public class BirthDateController : ControllerBase
    {
        private int CalculateAge(int years, int months, int days)
        {
            DateTime birthDate = new DateTime(years, months, days);
            DateTime today = DateTime.Today;
            int age = today.Year - birthDate.Year;
            if (birthDate.Date > today.AddYears(-age)) age--;
            return age;
        }

        // GET: /BirthDate?name=Ibrahim&years=2000&months=5&days=10 (Task 45)
        [HttpGet]
        public IActionResult GetFromQuery([FromQuery] string? name, [FromQuery] int? years, [FromQuery] int? months, [FromQuery] int? days)
        {
            try
            {
                string displayName = string.IsNullOrWhiteSpace(name) ? "anonymous" : name;

                if (years == null || months == null || days == null)
                {
                    return Ok($"Hello {displayName}, I can’t calculate your age without knowing your birthdate!");
                }

                int calculatedAge = CalculateAge(years.Value, months.Value, days.Value);
                return Ok($"Hello {displayName}, your age is {calculatedAge}");
            }
            catch (Exception ex)
            {
                return BadRequest($"Invalid date parameters: {ex.Message}");
            }
        }

        // POST: /BirthDate (Task 46 - FormData)
        [HttpPost]
        public IActionResult PostFromForm([FromForm] string? name, [FromForm] int? years, [FromForm] int? months, [FromForm] int? days)
        {
            try
            {
                string displayName = string.IsNullOrWhiteSpace(name) ? "anonymous" : name;

                if (years == null || months == null || days == null)
                {
                    return BadRequest($"Hello {displayName}, I can’t calculate your age without knowing your birthdate!");
                }

                int calculatedAge = CalculateAge(years.Value, months.Value, days.Value);
                return Ok($"Hello {displayName}, your age is {calculatedAge}");
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }
    }
}