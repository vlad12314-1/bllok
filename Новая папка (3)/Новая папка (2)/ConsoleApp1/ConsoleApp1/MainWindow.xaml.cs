using System.Windows;
using Microsoft.Data.SqlClient;

namespace BookPoint
{
    public partial class MainWindow : Window
    {
        const string C = @"Server=(localdb)\MSSQLLocalDB;Database=BookPointDB;Trusted_Connection=True;";

        public MainWindow()
        {
            InitializeComponent();
            Load();
        }

        void Load()
        {
            lb.Items.Clear();
            using var c = new SqlConnection(C);
            c.Open();
            var cmd = new SqlCommand(
                "SELECT l.id, r.full_name, b.title FROM loans l " +
                "JOIN readers r ON r.id = l.reader_id " +
                "JOIN copies cp ON cp.id = l.copy_id " +
                "JOIN books b ON b.id = cp.book_id " +
                "WHERE l.return_date IS NULL", c);
            var r = cmd.ExecuteReader();
            while (r.Read()) lb.Items.Add(r.GetInt32(0) + ": " + r.GetString(1) + " — " + r.GetString(2));
        }

        void Issue(object s, RoutedEventArgs e)
        {
            var p = tb.Text.Split('-');
            using var c = new SqlConnection(C);
            c.Open();
            var cmd = new SqlCommand(
                "INSERT INTO loans (copy_id, reader_id, loan_date, return_due_date) " +
                "VALUES (@c, @r, SYSDATETIME(), DATEADD(DAY, 28, SYSDATETIME())); " +
                "UPDATE copies SET status = N'на руках' WHERE id = @c;", c);
            cmd.Parameters.AddWithValue("@c", int.Parse(p[1]));
            cmd.Parameters.AddWithValue("@r", int.Parse(p[0]));
            cmd.ExecuteNonQuery();
            Load();
        }

        void Back(object s, RoutedEventArgs e)
        {
            using var c = new SqlConnection(C);
            c.Open();
            var cmd = new SqlCommand(
                "DECLARE @cp INT = (SELECT copy_id FROM loans WHERE id = @i AND return_date IS NULL); " +
                "IF @cp IS NULL THROW 51003, N'Выдача уже закрыта', 1; " +
                "UPDATE loans SET return_date = SYSDATETIME() WHERE id = @i; " +
                "UPDATE copies SET status = N'в фонде' WHERE id = @cp;", c);
            cmd.Parameters.AddWithValue("@i", int.Parse(tb.Text));
            cmd.ExecuteNonQuery();
            Load();
        }
    }
}
