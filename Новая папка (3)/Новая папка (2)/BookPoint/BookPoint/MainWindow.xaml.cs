using System.Windows;
using Microsoft.Data.SqlClient;

namespace BookPoint;

public partial class MainWindow : Window
{
    const string Conn =
        @"Server=(localdb)\MSSQLLocalDB;Database=BookPointDB;Trusted_Connection=True;";

    public MainWindow()
    {
        InitializeComponent();
        Refresh();
    }

    void Refresh()
    {
        lb.Items.Clear();
        using var c = new SqlConnection(Conn);
        c.Open();
        using var cmd = new SqlCommand(
            "SELECT l.id, r.full_name, b.title, c.inventory_number " +
            "FROM loans l JOIN readers r ON r.id = l.reader_id " +
            "JOIN copies c ON c.id = l.copy_id JOIN books b ON b.id = c.book_id " +
            "WHERE l.return_date IS NULL", c);
        using var r = cmd.ExecuteReader();
        while (r.Read())
            lb.Items.Add($"Выдача {r.GetInt32(0)}: {r.GetString(1)} — «{r.GetString(2)}» ({r.GetString(3)})");
    }

    void BtnIssue_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            using var c = new SqlConnection(Conn);
            c.Open();
            using var cmd = new SqlCommand(
                "INSERT INTO loans (copy_id, reader_id, loan_date, return_due_date) " +
                "VALUES (@c, @r, SYSDATETIME(), DATEADD(DAY, 28, SYSDATETIME())); " +
                "UPDATE copies SET status = N'на руках' WHERE id = @c;", c);
            cmd.Parameters.AddWithValue("@c", int.Parse(tbCopy.Text));
            cmd.Parameters.AddWithValue("@r", int.Parse(tbReader.Text));
            cmd.ExecuteNonQuery();
            Refresh();
        }
        catch (Exception ex) { MessageBox.Show(ex.Message); }
    }

    void BtnReturn_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            using var c = new SqlConnection(Conn);
            c.Open();
            int id = int.Parse(tbCopy.Text); // сюда вводим номер выдачи
            using var cmd = new SqlCommand(
                "DECLARE @cp INT = (SELECT copy_id FROM loans WHERE id = @id AND return_date IS NULL); " +
                "IF @cp IS NULL THROW 51003, N'Выдача уже закрыта', 1; " +
                "UPDATE loans SET return_date = SYSDATETIME() WHERE id = @id; " +
                "UPDATE copies SET status = N'в фонде' WHERE id = @cp;", c);
            cmd.Parameters.AddWithValue("@id", id);
            cmd.ExecuteNonQuery();
            Refresh();
        }
        catch (Exception ex) { MessageBox.Show(ex.Message); }
    }
}
