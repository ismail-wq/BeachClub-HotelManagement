using Hotel.Infrastructure.Data;
using Hotel.Infrastructure.Services;
using Hotel.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace Hotel.Web.Controllers;

[Authorize]
public class AccountController(
    UserManager<ApplicationUser> users,
    ICustomerService customers) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Profile()
    {
        var user = await users.GetUserAsync(User);
        if (user is null) return Challenge();

        var customer = await customers.GetOrCreateForUserAsync(
            user.Id, user.FullName ?? user.Email ?? "Client");

        return View(new ProfileViewModel
        {
            FullName = customer.FullName,
            Phone = customer.Phone,
            Address = customer.Address,
            Email = user.Email
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Profile(ProfileViewModel model)
    {
        var user = await users.GetUserAsync(User);
        if (user is null) return Challenge();

        if (!ModelState.IsValid)
            return View(model);

        var customer = await customers.GetOrCreateForUserAsync(
            user.Id, user.FullName ?? user.Email ?? "Client");

        await customers.UpdateProfileAsync(customer.Id, model.FullName, model.Phone, model.Address);

        user.FullName = model.FullName;
        await users.UpdateAsync(user);

        TempData["Success"] = "Profil mis à jour.";
        return RedirectToAction(nameof(Profile));
    }
}
