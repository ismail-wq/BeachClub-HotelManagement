using System.Globalization;
using System.Windows;
using Hotel.Domain.Entities;

namespace Hotel.BackOffice;

public partial class RoomTypeEditWindow : Window
{
    public RoomType? Result { get; private set; }

    public RoomTypeEditWindow(RoomType? existing)
    {
        InitializeComponent();
        if (existing is not null)
        {
            NameBox.Text = existing.Name;
            DescBox.Text = existing.Description;
            CapacityBox.Text = existing.Capacity.ToString();
            PriceBox.Text = existing.BasePricePerNight.ToString(CultureInfo.InvariantCulture);
            ImageBox.Text = existing.ImageUrl ?? "";
            Result = existing;
        }
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(NameBox.Text))
        {
            MessageBox.Show("Le nom est obligatoire.");
            return;
        }
        if (!int.TryParse(CapacityBox.Text, out var cap) || cap < 1)
        {
            MessageBox.Show("Capacité invalide.");
            return;
        }
        if (!decimal.TryParse(PriceBox.Text.Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out var price) || price < 0)
        {
            MessageBox.Show("Tarif invalide.");
            return;
        }

        Result ??= new RoomType();
        Result.Name = NameBox.Text.Trim();
        Result.Description = DescBox.Text.Trim();
        Result.Capacity = cap;
        Result.BasePricePerNight = price;
        Result.ImageUrl = string.IsNullOrWhiteSpace(ImageBox.Text) ? null : ImageBox.Text.Trim();
        DialogResult = true;
        Close();
    }
}
