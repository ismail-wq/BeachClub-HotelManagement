using System.Windows;
using Hotel.Domain.Entities;

namespace Hotel.BackOffice;

public partial class CustomerEditWindow : Window
{
    public Customer? Result { get; private set; }

    public CustomerEditWindow(Customer? existing)
    {
        InitializeComponent();
        if (existing is not null)
        {
            NameBox.Text = existing.FullName;
            EmailBox.Text = existing.Email ?? "";
            PhoneBox.Text = existing.Phone ?? "";
            AddressBox.Text = existing.Address ?? "";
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

        Result ??= new Customer();
        Result.FullName = NameBox.Text.Trim();
        Result.Email = string.IsNullOrWhiteSpace(EmailBox.Text) ? null : EmailBox.Text.Trim();
        Result.Phone = string.IsNullOrWhiteSpace(PhoneBox.Text) ? null : PhoneBox.Text.Trim();
        Result.Address = string.IsNullOrWhiteSpace(AddressBox.Text) ? null : AddressBox.Text.Trim();
        DialogResult = true;
        Close();
    }
}
