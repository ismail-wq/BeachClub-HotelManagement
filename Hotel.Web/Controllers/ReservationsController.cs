using Hotel.Infrastructure.Data;
using Hotel.Infrastructure.Services;
using Hotel.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Hotel.Web.Controllers;

[Authorize]
public class ReservationsController(
    HotelDbContext db,
    UserManager<ApplicationUser> users,
    ICustomerService customers,
    IReservationService reservations,
    IEmailService email,
    IReservationDocumentService documents) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Create(int roomId, DateTime? checkIn, DateTime? checkOut, int? guests)
    {
        var room = await db.Rooms
            .AsNoTracking()
            .Include(x => x.RoomType)
            .FirstOrDefaultAsync(x => x.Id == roomId && x.IsActive);

        if (room is null) return NotFound();

        ViewBag.Room = room;
        var model = new BookingViewModel
        {
            RoomId = roomId,
            CheckIn = checkIn?.Date > DateTime.Today ? checkIn.Value.Date : DateTime.Today.AddDays(1),
            CheckOut = checkOut?.Date > (checkIn?.Date ?? DateTime.Today)
                ? checkOut.Value.Date
                : DateTime.Today.AddDays(2),
            Guests = guests is > 0 && guests.Value <= (room.RoomType?.Capacity ?? 1)
                ? guests.Value
                : 1
        };
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(BookingViewModel model)
    {
        var user = await users.GetUserAsync(User);
        if (user is null) return Challenge();

        var room = await db.Rooms
            .AsNoTracking()
            .Include(x => x.RoomType)
            .FirstOrDefaultAsync(x => x.Id == model.RoomId && x.IsActive);

        if (room is null) return NotFound();

        if (!ModelState.IsValid)
        {
            ViewBag.Room = room;
            return View(model);
        }

        var customer = await customers.GetOrCreateForUserAsync(
            user.Id, user.FullName ?? user.Email ?? "Client");

        var result = await reservations.CreateAsync(new CreateReservationRequest(
            customer.Id, model.RoomId, model.CheckIn, model.CheckOut, model.Guests, model.Notes));

        if (!result.Success)
        {
            ModelState.AddModelError("", result.Error ?? "Erreur de réservation.");
            ViewBag.Room = room;
            return View(model);
        }

        var reservation = result.Reservation!;
        if (!string.IsNullOrEmpty(user.Email))
        {
            await email.SendAsync(
                user.Email,
                $"Confirmation de réservation {reservation.ConfirmationCode}",
                $"""
                BEACH CLUB — CONFIRMATION DE SÉJOUR

                Bonjour {customer.FullName},

                Votre réservation est confirmée. Merci d'avoir choisi Beach Club.

                Référence : {reservation.ConfirmationCode}
                Chambre    : {reservation.Room?.Number} ({reservation.Room?.RoomType?.Name})
                Arrivée    : {reservation.CheckIn:dd/MM/yyyy}
                Départ     : {reservation.CheckOut:dd/MM/yyyy}
                Voyageurs  : {reservation.Guests}
                Montant    : {reservation.TotalAmount:0.00} €

                Merci de votre confiance.
                """);
        }

        return RedirectToAction(nameof(Details), new { id = reservation.Id });
    }

    public async Task<IActionResult> Details(int id)
    {
        var user = await users.GetUserAsync(User);
        if (user is null) return Challenge();

        var customer = await customers.GetByIdentityUserIdAsync(user.Id);
        if (customer is null) return NotFound();

        var item = await db.Reservations
            .AsNoTracking()
            .Include(r => r.Room)!.ThenInclude(x => x!.RoomType)
            .Include(r => r.Customer)
            .Include(r => r.Payments)
            .FirstOrDefaultAsync(r => r.Id == id && r.CustomerId == customer.Id);

        return item is null ? NotFound() : View(item);
    }

    public async Task<IActionResult> MyReservations()
    {
        var user = await users.GetUserAsync(User);
        if (user is null) return Challenge();

        var customer = await customers.GetByIdentityUserIdAsync(user.Id);
        if (customer is null)
            return View(Enumerable.Empty<Domain.Entities.Reservation>());

        var list = await db.Reservations
            .AsNoTracking()
            .Include(r => r.Room)!.ThenInclude(x => x!.RoomType)
            .Where(r => r.CustomerId == customer.Id)
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync();

        return View(list);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id)
    {
        var user = await users.GetUserAsync(User);
        if (user is null) return Challenge();

        var customer = await customers.GetByIdentityUserIdAsync(user.Id);
        if (customer is null) return NotFound();

        var (ok, error) = await reservations.CancelAsync(id, customer.Id);
        TempData[ok ? "Success" : "Error"] = ok ? "Réservation annulée." : error;
        return RedirectToAction(ok ? nameof(MyReservations) : nameof(Details), ok ? null : new { id });
    }

    public async Task<IActionResult> Pdf(int id)
    {
        var user = await users.GetUserAsync(User);
        if (user is null) return Challenge();

        var customer = await customers.GetByIdentityUserIdAsync(user.Id);
        if (customer is null) return NotFound();

        var item = await db.Reservations
            .AsNoTracking()
            .Include(r => r.Room)!.ThenInclude(x => x!.RoomType)
            .Include(r => r.Customer)
            .FirstOrDefaultAsync(r => r.Id == id && r.CustomerId == customer.Id);

        if (item is null) return NotFound();

        return File(documents.CreatePdf(item), "application/pdf",
            $"Reservation-{item.ConfirmationCode}.pdf");
    }
}
