using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Hotel.Domain.Entities;
using Hotel.Domain.Enums;
using Hotel.Infrastructure.Data;
using Hotel.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Win32;

namespace Hotel.BackOffice;

public partial class MainWindow : Window
{
    private readonly string _connectionString;
    private readonly ReservationDocumentService _documents = new();

    public MainWindow()
    {
        InitializeComponent();

        var config = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.json", optional: false)
            .Build();

        _connectionString = config.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("Connection string manquante.");
        ShowDashboard();
    }

    private HotelDbContext CreateDb()
    {
        var options = new DbContextOptionsBuilder<HotelDbContext>()
            .UseSqlServer(_connectionString)
            .Options;
        return new HotelDbContext(options);
    }

    private ReservationService CreateReservationService(HotelDbContext db) =>
        new(db, NullLogger<ReservationService>.Instance);

    // ───────── Helpers UI ─────────

    private static Border StatCard(string text)
    {
        var accent = new Border
        {
            Width = 4,
            CornerRadius = new CornerRadius(2),
            Background = new SolidColorBrush(Color.FromRgb(23, 107, 135)),
            Margin = new Thickness(0, 0, 14, 0)
        };
        var label = new TextBlock
        {
            Text = text,
            FontSize = 15,
            FontWeight = FontWeights.SemiBold,
            Foreground = new SolidColorBrush(Color.FromRgb(24, 44, 61)),
            TextWrapping = TextWrapping.Wrap,
            VerticalAlignment = VerticalAlignment.Center
        };
        var content = new DockPanel { LastChildFill = true };
        DockPanel.SetDock(accent, Dock.Left);
        content.Children.Add(accent);
        content.Children.Add(label);

        return new Border
        {
            Background = Brushes.White,
            BorderBrush = new SolidColorBrush(Color.FromRgb(227, 235, 239)),
            BorderThickness = new Thickness(1),
            Padding = new Thickness(18, 15, 18, 15),
            Margin = new Thickness(0, 0, 0, 12),
            CornerRadius = new CornerRadius(12),
            Child = content
        };
    }

    private static DataGrid CreateGrid(object items, bool readOnly = true)
    {
        var g = new DataGrid
        {
            ItemsSource = (System.Collections.IEnumerable)items,
            IsReadOnly = readOnly,
            AutoGenerateColumns = true,
            CanUserAddRows = false,
            HeadersVisibility = DataGridHeadersVisibility.Column,
            GridLinesVisibility = DataGridGridLinesVisibility.Horizontal,
            AlternatingRowBackground = new SolidColorBrush(Color.FromRgb(245, 247, 250)),
            BorderThickness = new Thickness(0),
            RowHeight = 38,
            ColumnHeaderHeight = 40,
            SelectionMode = DataGridSelectionMode.Single,
            CanUserResizeRows = false,
            CanUserSortColumns = true,
            Margin = new Thickness(0, 4, 0, 0)
        };
        return g;
    }

    private static Button ActionBtn(string label, RoutedEventHandler click)
    {
        var b = new Button
        {
            Content = label,
            Margin = new Thickness(0, 0, 8, 0),
            Padding = new Thickness(12, 6, 12, 6),
            Background = new SolidColorBrush(Color.FromRgb(36, 59, 107)),
            Foreground = Brushes.White,
            BorderThickness = new Thickness(0),
            Cursor = System.Windows.Input.Cursors.Hand
        };
        b.Click += click;
        return b;
    }

    private static StackPanel Toolbar(params UIElement[] children)
    {
        var p = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 12) };
        foreach (var c in children) p.Children.Add(c);
        return p;
    }

    private static DockPanel Page(UIElement toolbar, UIElement content)
    {
        var d = new DockPanel();
        DockPanel.SetDock(toolbar, Dock.Top);
        d.Children.Add(toolbar);
        d.Children.Add(content);
        return d;
    }

    private void ShowError(Exception ex)
    {
        MainContent.Content = new TextBlock
        {
            Text = $"Erreur : {ex.Message}",
            Foreground = Brushes.DarkRed,
            TextWrapping = TextWrapping.Wrap
        };
    }

    private static string StatusLabel(ReservationStatus status) => status switch
    {
        ReservationStatus.Pending => "En attente",
        ReservationStatus.Confirmed => "Confirmée",
        ReservationStatus.CheckedIn => "Arrivée effectuée",
        ReservationStatus.CheckedOut => "Séjour terminé",
        ReservationStatus.Cancelled => "Annulée",
        _ => status.ToString()
    };

    private static string PaymentLabel(PaymentStatus status) => status switch
    {
        PaymentStatus.Pending => "En attente",
        PaymentStatus.Paid => "Payé",
        PaymentStatus.Refunded => "Remboursé",
        PaymentStatus.Failed => "Échoué",
        _ => status.ToString()
    };

    private void ShowInfo(string message) =>
        MessageBox.Show(message, "Beach Club", MessageBoxButton.OK, MessageBoxImage.Information);

    private bool Confirm(string message) =>
        MessageBox.Show(message, "Confirmation", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes;

    // ───────── Dashboard ─────────

    private void Dashboard_Click(object sender, RoutedEventArgs e) => ShowDashboard();

    private async void ShowDashboard()
    {
        PageTitle.Text = "Tableau de bord";
        try
        {
            await using var db = CreateDb();
            var rooms = await db.Rooms.CountAsync();
            var active = await db.Rooms.CountAsync(r => r.IsActive);
            var bookings = await db.Reservations.CountAsync();
            var confirmed = await db.Reservations.CountAsync(r => r.Status == ReservationStatus.Confirmed);
            var pending = await db.Reservations.CountAsync(r => r.Status == ReservationStatus.Pending);
            var customers = await db.Customers.CountAsync();
            var revenue = await db.Payments
                .Where(p => p.Status == PaymentStatus.Paid)
                .SumAsync(p => (decimal?)p.Amount) ?? 0m;
            var unreadAlerts = await db.Alerts.CountAsync(a => !a.IsRead);

            var panel = new StackPanel { Margin = new Thickness(0, 10, 0, 0) };
            panel.Children.Add(StatCard($"Chambres : {rooms} ({active} actives)"));
            panel.Children.Add(StatCard($"Réservations : {bookings} — {confirmed} confirmées, {pending} en attente"));
            panel.Children.Add(StatCard($"Clients : {customers}"));
            panel.Children.Add(StatCard($"Recettes encaissées : {revenue:0.00} €"));
            if (unreadAlerts > 0)
                panel.Children.Add(StatCard($"Alertes non lues : {unreadAlerts}"));
            MainContent.Content = panel;
        }
        catch (Exception ex) { ShowError(ex); }
    }

    // ───────── Types de chambres (CRUD) ─────────

    private async void RoomTypes_Click(object sender, RoutedEventArgs e)
    {
        PageTitle.Text = "Types de chambres";
        await LoadRoomTypesAsync();
    }

    private async Task LoadRoomTypesAsync()
    {
        try
        {
            await using var db = CreateDb();
            var list = await db.RoomTypes.AsNoTracking().OrderBy(t => t.Name).ToListAsync();
            var grid = CreateGrid(list.Select(t => new
            {
                t.Id,
                Nom = t.Name,
                Description = t.Description,
                Capacité = t.Capacity,
                Tarif = t.BasePricePerNight,
                Image = t.ImageUrl
            }).ToList());

            var bar = Toolbar(
                ActionBtn("Ajouter", async (_, _) =>
                {
                    var dlg = new RoomTypeEditWindow(null);
                    if (dlg.ShowDialog() == true)
                    {
                        await using var d = CreateDb();
                        d.RoomTypes.Add(dlg.Result!);
                        await d.SaveChangesAsync();
                        ShowInfo("Type de chambre créé.");
                        await LoadRoomTypesAsync();
                    }
                }),
                ActionBtn("Modifier", async (_, _) =>
                {
                    if (grid.SelectedItem is null) { ShowInfo("Sélectionnez une ligne."); return; }
                    var id = (int)grid.SelectedItem.GetType().GetProperty("Id")!.GetValue(grid.SelectedItem)!;
                    await using var d = CreateDb();
                    var entity = await d.RoomTypes.FindAsync(id);
                    if (entity is null) return;
                    var dlg = new RoomTypeEditWindow(entity);
                    if (dlg.ShowDialog() == true)
                    {
                        entity.Name = dlg.Result!.Name;
                        entity.Description = dlg.Result.Description;
                        entity.Capacity = dlg.Result.Capacity;
                        entity.BasePricePerNight = dlg.Result.BasePricePerNight;
                        entity.ImageUrl = dlg.Result.ImageUrl;
                        await d.SaveChangesAsync();
                        ShowInfo("Type mis à jour.");
                        await LoadRoomTypesAsync();
                    }
                }),
                ActionBtn("Supprimer", async (_, _) =>
                {
                    if (grid.SelectedItem is null) { ShowInfo("Sélectionnez une ligne."); return; }
                    var id = (int)grid.SelectedItem.GetType().GetProperty("Id")!.GetValue(grid.SelectedItem)!;
                    if (!Confirm("Supprimer ce type de chambre ?")) return;
                    await using var d = CreateDb();
                    var entity = await d.RoomTypes.Include(t => t.Rooms).FirstOrDefaultAsync(t => t.Id == id);
                    if (entity is null) return;
                    if (entity.Rooms.Count > 0)
                    {
                        ShowInfo("Impossible : des chambres utilisent ce type.");
                        return;
                    }
                    d.RoomTypes.Remove(entity);
                    await d.SaveChangesAsync();
                    ShowInfo("Type supprimé.");
                    await LoadRoomTypesAsync();
                })
            );
            MainContent.Content = Page(bar, grid);
        }
        catch (Exception ex) { ShowError(ex); }
    }

    // ───────── Chambres (CRUD) ─────────

    private async void Rooms_Click(object sender, RoutedEventArgs e)
    {
        PageTitle.Text = "Gestion des chambres";
        await LoadRoomsAsync();
    }

    private async Task LoadRoomsAsync()
    {
        try
        {
            await using var db = CreateDb();
            var list = await db.Rooms.AsNoTracking()
                .Include(r => r.RoomType)
                .OrderBy(r => r.Number)
                .ToListAsync();

            var grid = CreateGrid(list.Select(r => new
            {
                r.Id,
                Numéro = r.Number,
                Étage = r.Floor,
                Type = r.RoomType?.Name,
                Capacité = r.RoomType?.Capacity,
                Tarif = r.RoomType?.BasePricePerNight,
                Active = r.IsActive ? "Oui" : "Non"
            }).ToList());

            var bar = Toolbar(
                ActionBtn("Ajouter", async (_, _) =>
                {
                    await using var d = CreateDb();
                    var types = await d.RoomTypes.OrderBy(t => t.Name).ToListAsync();
                    if (types.Count == 0) { ShowInfo("Créez d'abord un type de chambre."); return; }
                    var dlg = new RoomEditWindow(null, types);
                    if (dlg.ShowDialog() == true)
                    {
                        d.Rooms.Add(dlg.Result!);
                        await d.SaveChangesAsync();
                        ShowInfo("Chambre créée.");
                        await LoadRoomsAsync();
                    }
                }),
                ActionBtn("Modifier", async (_, _) =>
                {
                    if (grid.SelectedItem is null) { ShowInfo("Sélectionnez une ligne."); return; }
                    var id = (int)grid.SelectedItem.GetType().GetProperty("Id")!.GetValue(grid.SelectedItem)!;
                    await using var d = CreateDb();
                    var entity = await d.Rooms.FindAsync(id);
                    if (entity is null) return;
                    var types = await d.RoomTypes.OrderBy(t => t.Name).ToListAsync();
                    var dlg = new RoomEditWindow(entity, types);
                    if (dlg.ShowDialog() == true)
                    {
                        entity.Number = dlg.Result!.Number;
                        entity.Floor = dlg.Result.Floor;
                        entity.RoomTypeId = dlg.Result.RoomTypeId;
                        entity.IsActive = dlg.Result.IsActive;
                        await d.SaveChangesAsync();
                        ShowInfo("Chambre mise à jour.");
                        await LoadRoomsAsync();
                    }
                }),
                ActionBtn("Activer / Désactiver", async (_, _) =>
                {
                    if (grid.SelectedItem is null) { ShowInfo("Sélectionnez une ligne."); return; }
                    var id = (int)grid.SelectedItem.GetType().GetProperty("Id")!.GetValue(grid.SelectedItem)!;
                    await using var d = CreateDb();
                    var entity = await d.Rooms.FindAsync(id);
                    if (entity is null) return;
                    entity.IsActive = !entity.IsActive;
                    await d.SaveChangesAsync();
                    await LoadRoomsAsync();
                }),
                ActionBtn("Supprimer", async (_, _) =>
                {
                    if (grid.SelectedItem is null) { ShowInfo("Sélectionnez une ligne."); return; }
                    var id = (int)grid.SelectedItem.GetType().GetProperty("Id")!.GetValue(grid.SelectedItem)!;
                    if (!Confirm("Supprimer cette chambre ?")) return;
                    await using var d = CreateDb();
                    var entity = await d.Rooms.Include(r => r.Reservations).FirstOrDefaultAsync(r => r.Id == id);
                    if (entity is null) return;
                    if (entity.Reservations.Any(x => x.Status != ReservationStatus.Cancelled && x.Status != ReservationStatus.CheckedOut))
                    {
                        ShowInfo("Impossible : des réservations actives existent.");
                        return;
                    }
                    d.Rooms.Remove(entity);
                    await d.SaveChangesAsync();
                    ShowInfo("Chambre supprimée.");
                    await LoadRoomsAsync();
                })
            );
            MainContent.Content = Page(bar, grid);
        }
        catch (Exception ex) { ShowError(ex); }
    }

    // ───────── Clients (CRUD) ─────────

    private async void Customers_Click(object sender, RoutedEventArgs e)
    {
        PageTitle.Text = "Clients";
        await LoadCustomersAsync();
    }

    private async Task LoadCustomersAsync()
    {
        try
        {
            await using var db = CreateDb();
            var list = await db.Customers.AsNoTracking().OrderBy(c => c.FullName).ToListAsync();
            var grid = CreateGrid(list.Select(c => new
            {
                c.Id,
                Nom = c.FullName,
                Email = c.Email,
                Téléphone = c.Phone,
                Adresse = c.Address,
                Créé = c.CreatedAt.ToString("dd/MM/yyyy")
            }).ToList());

            var bar = Toolbar(
                ActionBtn("Ajouter", async (_, _) =>
                {
                    var dlg = new CustomerEditWindow(null);
                    if (dlg.ShowDialog() == true)
                    {
                        await using var d = CreateDb();
                        d.Customers.Add(dlg.Result!);
                        await d.SaveChangesAsync();
                        ShowInfo("Client créé.");
                        await LoadCustomersAsync();
                    }
                }),
                ActionBtn("Modifier", async (_, _) =>
                {
                    if (grid.SelectedItem is null) { ShowInfo("Sélectionnez une ligne."); return; }
                    var id = (int)grid.SelectedItem.GetType().GetProperty("Id")!.GetValue(grid.SelectedItem)!;
                    await using var d = CreateDb();
                    var entity = await d.Customers.FindAsync(id);
                    if (entity is null) return;
                    var dlg = new CustomerEditWindow(entity);
                    if (dlg.ShowDialog() == true)
                    {
                        entity.FullName = dlg.Result!.FullName;
                        entity.Email = dlg.Result.Email;
                        entity.Phone = dlg.Result.Phone;
                        entity.Address = dlg.Result.Address;
                        await d.SaveChangesAsync();
                        ShowInfo("Client mis à jour.");
                        await LoadCustomersAsync();
                    }
                })
            );
            MainContent.Content = Page(bar, grid);
        }
        catch (Exception ex) { ShowError(ex); }
    }

    // ───────── Réservations ─────────

    private async void Reservations_Click(object sender, RoutedEventArgs e)
    {
        PageTitle.Text = "Suivi des réservations";
        await LoadReservationsAsync();
    }

    private async Task LoadReservationsAsync()
    {
        try
        {
            await using var db = CreateDb();
            var list = await db.Reservations.AsNoTracking()
                .Include(r => r.Room).Include(r => r.Customer).Include(r => r.Payments)
                .OrderByDescending(r => r.CreatedAt)
                .Take(200)
                .ToListAsync();

            var grid = CreateGrid(list.Select(r => new
            {
                r.Id,
                Référence = r.ConfirmationCode,
                Client = r.Customer?.FullName,
                Chambre = r.Room?.Number,
                Arrivée = r.CheckIn.ToString("dd/MM/yyyy"),
                Départ = r.CheckOut.ToString("dd/MM/yyyy"),
                Montant = r.TotalAmount,
                Statut = StatusLabel(r.Status),
                Paiement = r.Payments.FirstOrDefault() is { } payment ? PaymentLabel(payment.Status) : "—"
            }).ToList());

            var statusBox = new ComboBox
            {
                Width = 140,
                Margin = new Thickness(0, 0, 8, 0),
                ItemsSource = Enum.GetValues<ReservationStatus>()
                    .Select(status => new { Value = status, Label = StatusLabel(status) })
                    .ToList(),
                DisplayMemberPath = "Label",
                SelectedValuePath = "Value",
                SelectedIndex = 0
            };

            var bar = Toolbar(
                ActionBtn("Changer statut", async (_, _) =>
                {
                    if (grid.SelectedItem is null) { ShowInfo("Sélectionnez une réservation."); return; }
                    var id = (int)grid.SelectedItem.GetType().GetProperty("Id")!.GetValue(grid.SelectedItem)!;
                    var newStatus = (ReservationStatus)statusBox.SelectedValue!;
                    await using var d = CreateDb();
                    var svc = CreateReservationService(d);
                    var (ok, error) = await svc.ChangeStatusAsync(id, newStatus);
                    ShowInfo(ok ? $"Statut mis à jour : {StatusLabel(newStatus)}" : (error ?? "Erreur"));
                    if (ok) await LoadReservationsAsync();
                }),
                statusBox,
                ActionBtn("Marquer payé", async (_, _) =>
                {
                    if (grid.SelectedItem is null) { ShowInfo("Sélectionnez une réservation."); return; }
                    var id = (int)grid.SelectedItem.GetType().GetProperty("Id")!.GetValue(grid.SelectedItem)!;
                    await using var d = CreateDb();
                    var payment = await d.Payments.FirstOrDefaultAsync(p => p.ReservationId == id);
                    if (payment is null) { ShowInfo("Aucun paiement trouvé."); return; }
                    var svc = CreateReservationService(d);
                    var (ok, error) = await svc.MarkPaymentPaidAsync(payment.Id, PaymentMethod.Cash, null);
                    ShowInfo(ok ? "Paiement enregistré." : (error ?? "Erreur"));
                    if (ok) await LoadReservationsAsync();
                }),
                ActionBtn("PDF + QR", async (_, _) =>
                {
                    if (grid.SelectedItem is null) { ShowInfo("Sélectionnez une réservation."); return; }
                    var id = (int)grid.SelectedItem.GetType().GetProperty("Id")!.GetValue(grid.SelectedItem)!;
                    await using var d = CreateDb();
                    var item = await d.Reservations
                        .Include(r => r.Room)!.ThenInclude(x => x!.RoomType)
                        .Include(r => r.Customer)
                        .FirstOrDefaultAsync(r => r.Id == id);
                    if (item is null) return;
                    var bytes = _documents.CreatePdf(item);
                    var dlg = new SaveFileDialog
                    {
                        Filter = "PDF (*.pdf)|*.pdf",
                        FileName = $"Reservation-{item.ConfirmationCode}.pdf"
                    };
                    if (dlg.ShowDialog() == true)
                    {
                        await File.WriteAllBytesAsync(dlg.FileName, bytes);
                        ShowInfo("PDF généré avec QR Code.");
                    }
                })
            );
            MainContent.Content = Page(bar, grid);
        }
        catch (Exception ex) { ShowError(ex); }
    }

    // ───────── Arrivées ─────────

    private async void Arrivals_Click(object sender, RoutedEventArgs e)
    {
        PageTitle.Text = "Arrivées du jour";
        try
        {
            await using var db = CreateDb();
            var today = DateTime.Today;
            var rows = await db.Reservations.AsNoTracking()
                .Include(r => r.Room).Include(r => r.Customer)
                .Where(r => r.CheckIn.Date == today && r.Status != ReservationStatus.Cancelled)
                .OrderBy(r => r.Room!.Number)
                .Select(r => new
                {
                    Référence = r.ConfirmationCode,
                    Client = r.Customer!.FullName,
                    Chambre = r.Room!.Number,
                    Voyageurs = r.Guests,
                    Statut = StatusLabel(r.Status)
                }).ToListAsync();

            MainContent.Content = rows.Count == 0
                ? new TextBlock { Text = "Aucune arrivée prévue aujourd'hui.", FontSize = 16, Foreground = Brushes.Gray }
                : CreateGrid(rows);
        }
        catch (Exception ex) { ShowError(ex); }
    }

    // ───────── Alertes ─────────

    private async void Alerts_Click(object sender, RoutedEventArgs e)
    {
        PageTitle.Text = "Alertes";
        await LoadAlertsAsync();
    }

    private async Task LoadAlertsAsync()
    {
        try
        {
            await using var db = CreateDb();
            var list = await db.Alerts.AsNoTracking()
                .OrderByDescending(a => a.CreatedAt)
                .Take(100)
                .ToListAsync();

            var grid = CreateGrid(list.Select(a => new
            {
                a.Id,
                Titre = a.Title,
                Message = a.Message,
                Créé = a.CreatedAt.ToString("dd/MM/yyyy HH:mm"),
                Lu = a.IsRead ? "Oui" : "Non"
            }).ToList());

            var bar = Toolbar(
                ActionBtn("Nouvelle alerte", async (_, _) =>
                {
                    var dlg = new AlertEditWindow();
                    if (dlg.ShowDialog() == true)
                    {
                        await using var d = CreateDb();
                        d.Alerts.Add(dlg.Result!);
                        await d.SaveChangesAsync();
                        ShowInfo("Alerte créée.");
                        await LoadAlertsAsync();
                    }
                }),
                ActionBtn("Marquer lue", async (_, _) =>
                {
                    if (grid.SelectedItem is null) { ShowInfo("Sélectionnez une alerte."); return; }
                    var id = (int)grid.SelectedItem.GetType().GetProperty("Id")!.GetValue(grid.SelectedItem)!;
                    await using var d = CreateDb();
                    var entity = await d.Alerts.FindAsync(id);
                    if (entity is null) return;
                    entity.IsRead = true;
                    await d.SaveChangesAsync();
                    await LoadAlertsAsync();
                }),
                ActionBtn("Supprimer", async (_, _) =>
                {
                    if (grid.SelectedItem is null) { ShowInfo("Sélectionnez une alerte."); return; }
                    var id = (int)grid.SelectedItem.GetType().GetProperty("Id")!.GetValue(grid.SelectedItem)!;
                    if (!Confirm("Supprimer cette alerte ?")) return;
                    await using var d = CreateDb();
                    var entity = await d.Alerts.FindAsync(id);
                    if (entity is null) return;
                    d.Alerts.Remove(entity);
                    await d.SaveChangesAsync();
                    await LoadAlertsAsync();
                })
            );
            MainContent.Content = Page(bar, grid);
        }
        catch (Exception ex) { ShowError(ex); }
    }

    // ───────── Export / Import ─────────

    private async void ExportImport_Click(object sender, RoutedEventArgs e)
    {
        PageTitle.Text = "Export / Import";
        var panel = new StackPanel { Margin = new Thickness(0, 10, 0, 0) };

        panel.Children.Add(new TextBlock
        {
            Text = "Exporter les réservations",
            FontSize = 16,
            FontWeight = FontWeights.SemiBold,
            Margin = new Thickness(0, 0, 0, 12)
        });

        panel.Children.Add(ActionBtn("Exporter Excel", async (_, _) =>
        {
            try
            {
                await using var db = CreateDb();
                var data = await db.Reservations.AsNoTracking()
                    .Include(r => r.Customer).Include(r => r.Room)
                    .OrderByDescending(r => r.CreatedAt)
                    .ToListAsync();
                var bytes = _documents.CreateExcel(data);
                var dlg = new SaveFileDialog
                {
                    Filter = "Excel (*.xlsx)|*.xlsx",
                    FileName = $"reservations-{DateTime.Today:yyyyMMdd}.xlsx"
                };
                if (dlg.ShowDialog() == true)
                {
                    await File.WriteAllBytesAsync(dlg.FileName, bytes);
                    ShowInfo($"Export Excel : {data.Count} réservations.");
                }
            }
            catch (Exception ex) { ShowError(ex); }
        }));

        panel.Children.Add(new Border { Height = 8 });

        panel.Children.Add(ActionBtn("Exporter CSV", async (_, _) =>
        {
            try
            {
                await using var db = CreateDb();
                var data = await db.Reservations.AsNoTracking()
                    .Include(r => r.Customer).Include(r => r.Room)
                    .OrderByDescending(r => r.CreatedAt)
                    .ToListAsync();
                var bytes = _documents.CreateCsv(data);
                var dlg = new SaveFileDialog
                {
                    Filter = "CSV (*.csv)|*.csv",
                    FileName = $"reservations-{DateTime.Today:yyyyMMdd}.csv"
                };
                if (dlg.ShowDialog() == true)
                {
                    await File.WriteAllBytesAsync(dlg.FileName, bytes);
                    ShowInfo($"Export CSV : {data.Count} réservations.");
                }
            }
            catch (Exception ex) { ShowError(ex); }
        }));

        panel.Children.Add(new TextBlock
        {
            Text = "\nImporter des clients (CSV)",
            FontSize = 16,
            FontWeight = FontWeights.SemiBold,
            Margin = new Thickness(0, 16, 0, 8)
        });
        panel.Children.Add(new TextBlock
        {
            Text = "Format attendu : FullName;Email;Phone;Address (séparateur ;, première ligne = en-tête optionnel)",
            Foreground = Brushes.Gray,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 0, 0, 12)
        });

        panel.Children.Add(ActionBtn("Importer clients CSV", async (_, _) =>
        {
            try
            {
                var open = new OpenFileDialog { Filter = "CSV (*.csv)|*.csv" };
                if (open.ShowDialog() != true) return;

                var lines = await File.ReadAllLinesAsync(open.FileName);
                var imported = 0;
                await using var db = CreateDb();

                foreach (var line in lines)
                {
                    if (string.IsNullOrWhiteSpace(line)) continue;
                    var parts = line.Split(';');
                    if (parts.Length < 1) continue;
                    var name = parts[0].Trim();
                    if (string.IsNullOrWhiteSpace(name) ||
                        name.Equals("FullName", StringComparison.OrdinalIgnoreCase) ||
                        name.Equals("Nom", StringComparison.OrdinalIgnoreCase))
                        continue;

                    db.Customers.Add(new Customer
                    {
                        FullName = name,
                        Email = parts.Length > 1 && !string.IsNullOrWhiteSpace(parts[1]) ? parts[1].Trim() : null,
                        Phone = parts.Length > 2 && !string.IsNullOrWhiteSpace(parts[2]) ? parts[2].Trim() : null,
                        Address = parts.Length > 3 && !string.IsNullOrWhiteSpace(parts[3]) ? parts[3].Trim() : null
                    });
                    imported++;
                }

                await db.SaveChangesAsync();
                ShowInfo($"{imported} client(s) importé(s).");
            }
            catch (Exception ex) { ShowError(ex); }
        }));

        MainContent.Content = panel;
    }
}
