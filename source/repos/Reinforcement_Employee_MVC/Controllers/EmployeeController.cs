using Business_Layer.Interface;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Model_Layer_Emp.Models;
using Repository_Layer_Emp.Interface;

namespace Reinforcement_Employee_MVC.Controllers
{
    [Authorize]
    public class EmployeeController : Controller
    {
        private readonly IEmployeeService _empService;
        private readonly IUserRepository _userRepo; // can be injected if we need user lookups

        public EmployeeController(IEmployeeService empService, IUserRepository userRepo)
        {
            _empService = empService;
            _userRepo = userRepo;
        }

        // Admin & HR see all
        [Authorize(Roles = "Admin,HR")]
        public IActionResult Index()
        {
            var list = _empService.GetAll();
            return View(list);
        }

        // Employee sees own profile (or Admin/HR can see any profile)
        [Authorize]
        public IActionResult Profile(int? id)
        {
            var currentUserId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier).Value);
            var role = User.FindFirst(ClaimTypes.Role).Value;

            Employee emp;
            if (role == "Employee")
            {
                emp = _empService.GetByUserId(currentUserId);
                if (emp == null) return Forbid();
            }
            else // Admin or HR see by id
            {
                if (id == null) return BadRequest();
                emp = _empService.GetById(id.Value);
            }
            return View(emp);
        }

        // Create - Admin & HR
        [Authorize(Roles = "Admin,HR")]
        public IActionResult Create() => View();

        [HttpPost, Authorize(Roles = "Admin,HR")]
        public IActionResult Create(Employee model)
        {
            if (!ModelState.IsValid) return View(model);
            _empService.Create(model);
            return RedirectToAction("Index");
        }

        // Edit - Admin & HR for others; Employee for their profile (but not Salary)
        [Authorize]
        public IActionResult Edit(int id)
        {
            var emp = _empService.GetById(id);
            if (emp == null) return NotFound();

            var currentUserId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier).Value);
            var role = User.FindFirst(ClaimTypes.Role).Value;

            if (role == "Employee" && emp.UserId != currentUserId) return Forbid();
            // Employee cannot edit Salary - hide in view or override on post

            return View(emp);
        }

        [HttpPost, Authorize]
        public IActionResult Edit(Employee model)
        {
            var currentUserId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier).Value);
            var role = User.FindFirst(ClaimTypes.Role).Value;

            var existing = _empService.GetById(model.Id);
            if (existing == null) return NotFound();

            if (role == "Employee")
            {
                if (existing.UserId != currentUserId) return Forbid();

                // Prevent salary or role edits by employee
                model.Salary = existing.Salary;
                model.UserId = existing.UserId;
            }
            else if (role == "HR")
            {
                // HR cannot modify Admin user data: fetch owning user role
                var ownerUser = _userRepo.GetById(existing.UserId);
                if (ownerUser != null && ownerUser.Role == "Admin") return Forbid("HR cannot edit Admin data");
            }
            // Admin can do everything

            _empService.Update(model);
            return RedirectToAction("Index");
        }

        // Delete - Admin & HR but HR cannot delete Admin data
        [Authorize(Roles = "Admin,HR")]
        public IActionResult Delete(int id)
        {
            var emp = _empService.GetById(id);
            if (emp == null) return NotFound();

            var ownerUser = _userRepo.GetById(emp.UserId);
            if (User.IsInRole("HR") && ownerUser != null && ownerUser.Role == "Admin")
                return Forbid("HR cannot delete Admin data");

            _empService.Delete(id);
            return RedirectToAction("Index");
        }
    }
}