using Microsoft.Data.SqlClient;

const string C = @"Server=(localdb)\MSSQLLocalDB;Database=BookPointDB;Trusted_Connection=True;";

while (true)
{
    Console.WriteLine();
    Console.WriteLine("=== BookPoint ===");
    try
    {
        List();
    }
    catch (Exception ex)
    {
        Console.WriteLine("Нет связи с базой: " + ex.Message);
    }
    Console.WriteLine("1 - выдать  2 - вернуть  0 - выход");
    Console.Write("> ");
    string k = Console.ReadLine() ?? "";

    try
    {
        if (k == "1")
        {
            Console.Write("Номер читателя: ");
            int reader = int.Parse(Console.ReadLine() ?? "");
            Console.Write("Номер экземпляра: ");
            int copy = int.Parse(Console.ReadLine() ?? "");
            Exec("INSERT INTO loans (copy_id, reader_id, loan_date, return_due_date) " +
                 "VALUES (@p0, @p1, SYSDATETIME(), DATEADD(DAY, 28, SYSDATETIME())); " +
                 "UPDATE copies SET status = N'на руках' WHERE id = @p0;", copy, reader);
        }
        else if (k == "2")
        {
            Console.Write("Номер выдачи из списка: ");
            int id = int.Parse(Console.ReadLine() ?? "");
            Exec("DECLARE @cp INT = (SELECT copy_id FROM loans WHERE id = @p0 AND return_date IS NULL); " +
                 "IF @cp IS NULL THROW 51003, N'Выдача уже закрыта', 1; " +
                 "UPDATE loans SET return_date = SYSDATETIME() WHERE id = @p0; " +
                 "UPDATE copies SET status = N'в фонде' WHERE id = @cp;", id);
        }
        else if (k == "0") return;
    }
    catch (Exception ex) { Console.WriteLine("Ошибка: " + ex.Message); }
}

static void Exec(string sql, params object[] p)
{
    using var c = new SqlConnection(C);
    c.Open();
    using var cmd = new SqlCommand(sql, c);
    for (int i = 0; i < p.Length; i++)
        cmd.Parameters.AddWithValue("@p" + i, p[i]);
    cmd.ExecuteNonQuery();
}

static void List()
{
    using var c = new SqlConnection(C);
    c.Open();
    using var cmd = new SqlCommand(
        "SELECT l.id, r.full_name, b.title FROM loans l " +
        "JOIN readers r ON r.id = l.reader_id " +
        "JOIN copies cp ON cp.id = l.copy_id " +
        "JOIN books b ON b.id = cp.book_id WHERE l.return_date IS NULL", c);
    using var r = cmd.ExecuteReader();
    while (r.Read())
        Console.WriteLine("Выдача " + r.GetInt32(0) + ": " + r.GetString(1) + " — «" + r.GetString(2) + "»");
}
