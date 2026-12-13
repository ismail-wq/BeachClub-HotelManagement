using Hotel.Domain.Entities;
using Hotel.Domain.Enums;
using Hotel.Infrastructure.Data;
using Hotel.Infrastructure.Services;
using Hotel.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace Hotel.Web.Controllers;

[Authorize(Roles = "Admin,Employee")]
public class AdminController(
    HotelDbContext db,
    IReservationService reservations,
    IReservationDocumentService documents,
    ICustomerService customerService,
    UserManager<ApplicationUser> users) : Controller
{
    public async Task<IActionResult> Index()
    {
        ViewBag.Rooms = await db.Rooms.CountAsync();
        ViewBag.ActiveRooms = await db.Rooms.CountAsync(r => r.IsActive);
        ViewBag.Reservations = await db.Reservations.CountAsync();
        ViewBag.Pending = await db.Reservations.CountAsync(r => r.Status == ReservationStatus.Pending);
        ViewBag.Confirmed = await db.Reservations.CountAsync(r => r.Status == ReservationStatus.Confirmed);
        ViewBag.Customers = await db.Customers.CountAsync();
        ViewBag.Revenue = await db.Payments
            .Where(p => p.Status == PaymentStatus.Paid)
            .SumAsync(p => (decimal?)p.Amount) ?? 0m;

        ViewBag.TodayArrivals = await db.Reservations
            .AsNoTracking()
            .Include(r => r.Customer)
            .Include(r => r.Room)
            .Where(r => r.CheckIn.Date == DateTime.Today && r.Status != ReservationStatus.Cancelled)
            .OrderBy(r => r.Room!.Number)
            .ToListAsync();

        return View();
    }

    public async Task<IActionResult> Reservations(string? search, string? status, int page = 1)
    {
        const int pageSize = 20;
        if (page < 1) page = 1;

        var q = db.Reservations
            .AsNoTracking()
            .Include(r => r.Room)
            .Include(r => r.Customer)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim();
            q = q.Where(r =>
                r.ConfirmationCode.Contains(s) ||
                (r.Customer != null && r.Customer.FullName.Contains(s)) ||
                (r.Room != null && r.Room.Number.Contains(s)));
        }

        if (!string.IsNullOrWhiteSpace(status) &&
            Enum.TryParse<ReservationStatus>(status, true, out var st))
        {
            q = q.Where(r => r.Status == st);
        }

        var total = await q.CountAsync();
        var items = await q
            .OrderByDescending(r => r.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        ViewBag.Search = search;
        ViewBag.Status = status;
        ViewBag.Page = page;
        ViewBag.TotalPages = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
        return View(items);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateStatus(int id, ReservationStatus status)
    {
        var (ok, error) = await reservations.ChangeStatusAsync(id, status);
        TempData[ok ? "Success" : "Error"] = ok ? $"Statut mis à jour : {ReservationStatusLabel(status)}" : error;
        return RedirectToAction(nameof(Reservations));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkPaid(int paymentId, PaymentMethod method, string? reference)
    {
        var (ok, error) = await reservations.MarkPaymentPaidAsync(paymentId, method, reference);
        TempData[ok ? "Success" : "Error"] = ok ? "Paiement enregistré." : error;
        var payment = await db.Payments.AsNoTracking().FirstOrDefaultAsync(p => p.Id == paymentId);
        if (payment is not null)
            return RedirectToAction(nameof(ReservationDetail), new { id = payment.ReservationId });
        return RedirectToAction(nameof(Reservations));
    }

    public async Task<IActionResult> ExportExcel()
    {
        var data = await LoadAllReservationsAsync();
        return File(documents.CreateExcel(data),
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"reservations-{DateTime.Today:yyyyMMdd}.xlsx");
    }

    public async Task<IActionResult> ExportCsv()
    {
        var data = await LoadAllReservationsAsync();
        return File(documents.CreateCsv(data), "text/csv",
            $"reservations-{DateTime.Today:yyyyMMdd}.csv");
    }

    private async Task<List<Reservation>> LoadAllReservationsAsync() =>
        await db.Reservations
            .AsNoTracking()
            .Include(r => r.Customer)
            .Include(r => r.Room)
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync();

    // --- Chambres CRUD ---
    public async Task<IActionResult> Rooms()
    {
        var rooms = await db.Rooms
            .AsNoTracking()
            .Include(r => r.RoomType)
            .OrderBy(r => r.Number)
            .ToListAsync();
        return View(rooms);
    }

    [HttpGet]
    public async Task<IActionResult> EditRoom(int? id)
    {
        ViewBag.RoomTypes = new SelectList(
            await db.RoomTypes.OrderBy(t => t.Name).ToListAsync(), "Id", "Name");

        if (id is null)
            return View(new RoomEditViewModel());

        var room = await db.Rooms.FindAsync(id.Value);
        if (room is null) return NotFound();

        return View(new RoomEditViewModel
        {
            Id = room.Id,
            Number = room.Number,
            Floor = room.Floor,
            RoomTypeId = room.RoomTypeId,
            IsActive = room.IsActive
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> EditRoom(RoomEditViewModel model)
    {
        ViewBag.RoomTypes = new SelectList(
            await db.RoomTypes.OrderBy(t => t.Name).ToListAsync(), "Id", "Name", model.RoomTypeId);

        if (!ModelState.IsValid)
            return View(model);

        var numberTaken = await db.Rooms.AnyAsync(r =>
            r.Number == model.Number && r.Id != model.Id);
        if (numberTaken)
        {
            ModelState.AddModelError(nameof(model.Number), "Ce numéro de chambre existe déjà.");
            return View(model);
        }

        if (model.Id == 0)
        {
            db.Rooms.Add(new Room
            {
                Number = model.Number.Trim(),
                Floor = model.Floor.Trim(),
                RoomTypeId = model.RoomTypeId,
                IsActive = model.IsActive
            });
        }
        else
        {
            var room = await db.Rooms.FindAsync(model.Id);
            if (room is null) return NotFound();
            room.Number = model.Number.Trim();
            room.Floor = model.Floor.Trim();
            room.RoomTypeId = model.RoomTypeId;
            room.IsActive = model.IsActive;
        }

        await db.SaveChangesAsync();
        TempData["Success"] = "Chambre enregistrée.";
        return RedirectToAction(nameof(Rooms));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleRoom(int id)
    {
        var room = await db.Rooms.FindAsync(id);
        if (room is null) return NotFound();
        room.IsActive = !room.IsActive;
        await db.SaveChangesAsync();
        return RedirectToAction(nameof(Rooms));
    }

    // --- Réservation par la réception ---
    [HttpGet]
    public async Task<IActionResult> CreateBooking()
    {
        await PopulateBookingListsAsync();
        return View(new AdminBookingViewModel());
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateBooking(AdminBookingViewModel model)
    {
        await PopulateBookingListsAsync();
        if (!ModelState.IsValid)
            return View(model);

        var result = await reservations.CreateAsync(new CreateReservationRequest(
            model.CustomerId, model.RoomId, model.CheckIn, model.CheckOut, model.Guests, model.Notes));

        if (!result.Success)
        {
            ModelState.AddModelError("", result.Error ?? "Erreur");
            return View(model);
        }

        TempData["Success"] = $"Réservation {result.Reservation!.ConfirmationCode} créée.";
        return RedirectToAction(nameof(Reservations));
    }

    private async Task PopulateBookingListsAsync()
    {
        ViewBag.Customers = new SelectList(
            await db.Customers.OrderBy(c => c.FullName).ToListAsync(), "Id", "FullName");
        ViewBag.Rooms = new SelectList(
            await db.Rooms.Where(r => r.IsActive).OrderBy(r => r.Number).ToListAsync(), "Id", "Number");
    }

    // --- Utilisateurs (Admin only) ---
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Users()
    {
        var list = users.Users.OrderBy(u => u.Email).ToList();
        var rows = new List<(ApplicationUser User, IList<string> Roles)>();
        foreach (var u in list)
            rows.Add((u, await users.GetRolesAsync(u)));
        return View(rows);
    }

    [Authorize(Roles = "Admin")]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SetRole(string userId, string role, bool add)
    {
        if (role is not ("Admin" or "Employee"))
        {
            TempData["Error"] = "Rôle invalide.";
            return RedirectToAction(nameof(Users));
        }

        var user = await users.FindByIdAsync(userId);
        if (user is null) return NotFound();

        if (add)
        {
            if (!await users.IsInRoleAsync(user, role))
                await users.AddToRoleAsync(user, role);
        }
        else
        {
            if (role == "Admin")
            {
                var admins = await users.GetUsersInRoleAsync("Admin");
                if (admins.Count <= 1 && await users.IsInRoleAsync(user, "Admin"))
                {
                    TempData["Error"] = "Impossible de retirer le dernier administrateur.";
                    return RedirectToAction(nameof(Users));
                }
            }
            if (await users.IsInRoleAsync(user, role))
                await users.RemoveFromRoleAsync(user, role);
        }

        TempData["Success"] = "Rôles mis à jour.";
        return RedirectToAction(nameof(Users));
    }

    // --- Clients de passage ---
    [HttpGet]
    public IActionResult CreateCustomer() => View(new WalkInCustomerViewModel());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateCustomer(WalkInCustomerViewModel model)
    {
        if (!ModelState.IsValid) return View(model);
        var c = await customerService.CreateWalkInAsync(model.FullName, model.Email, model.Phone, model.Address);
        TempData["Success"] = $"Client « {c.FullName} » créé (n° {c.Id}).";
        return RedirectToAction(nameof(CreateBooking));
    }

    public async Task<IActionResult> ReservationDetail(int id)
    {
        var item = await db.Reservations
            .AsNoTracking()
            .Include(r => r.Room)!.ThenInclude(x => x!.RoomType)
            .Include(r => r.Customer)
            .Include(r => r.Payments)
            .FirstOrDefaultAsync(r => r.Id == id);
        return item is null ? NotFound() : View(item);
    }
    private static string ReservationStatusLabel(ReservationStatus status) => status switch
    {
        ReservationStatus.Pending => "En attente",
        ReservationStatus.Confirmed => "Confirmée",
        ReservationStatus.CheckedIn => "Arrivée effectuée",
        ReservationStatus.CheckedOut => "Séjour terminé",
        ReservationStatus.Cancelled => "Annulée",
        _ => status.ToString()
    };

}

