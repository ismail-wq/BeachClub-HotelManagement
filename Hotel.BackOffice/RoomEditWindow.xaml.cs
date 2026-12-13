using System.Windows;
using Hotel.Domain.Entities;

namespace Hotel.BackOffice;

public partial class RoomEditWindow : Window
{
    public Room? Result { get; private set; }
    private readonly List<RoomType> _types;

    public RoomEditWindow(Room? existing, List<RoomType> types)
    {
        InitializeComponent();
        _types = types;
        TypeBox.ItemsSource = types;

        if (existing is not null)
        {
            NumberBox.Text = existing.Number;
            FloorBox.Text = existing.Floor;
            TypeBox.SelectedValue = existing.RoomTypeId;
            ActiveBox.IsChecked = existing.IsActive;
            Result = existing;
        }
        else if (types.Count > 0)
        {
            TypeBox.SelectedIndex = 0;
        }
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(NumberBox.Text))
        {
            MessageBox.Show("Le numéro est obligatoire.");
            return;
        }
        if (TypeBox.SelectedValue is null)
        {
            MessageBox.Show("Sélectionnez un type.");
            return;
        }

        Result ??= new Room();
        Result.Number = NumberBox.Text.Trim();
        Result.Floor = string.IsNullOrWhiteSpace(FloorBox.Text) ? "1" : FloorBox.Text.Trim();
        Result.RoomTypeId = (int)TypeBox.SelectedValue;
        Result.IsActive = ActiveBox.IsChecked == true;
        DialogResult = true;
        Close();
    }
}
