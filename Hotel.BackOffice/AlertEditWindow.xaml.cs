using System.Windows;
using Hotel.Domain.Entities;

namespace Hotel.BackOffice;

public partial class AlertEditWindow : Window
{
    public HotelAlert? Result { get; private set; }

    public AlertEditWindow()
    {
        InitializeComponent();
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(TitleBox.Text))
        {
            System.Windows.MessageBox.Show("Le titre est obligatoire.");
            return;
        }

        Result = new HotelAlert
        {
            Title = TitleBox.Text.Trim(),
            Message = AlertMessageTextBox.Text.Trim(),
            CreatedAt = DateTime.UtcNow,
            IsRead = false
        };
        DialogResult = true;
        Close();
    }
}
