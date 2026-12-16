using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Security.Cryptography;
using System.Text;

namespace WindowsFormsApp1
{
    internal static class TaxDatabase
    {
        internal static readonly string ConnectionString = ConfigurationManager.ConnectionStrings["TaxOfficeDB"].ConnectionString;
        internal static SqlConnection OpenConnection()
        {
            var connection = new SqlConnection(ConnectionString);
            connection.Open();
            return connection;
        }
        internal static DataTable LoadTable(string table)
        {
            var allowed = new[] { "Taxpayers", "TaxTypes", "Declarations", "Payments", "Inspections", "Notes" };
            if (Array.IndexOf(allowed, table) < 0) throw new InvalidOperationException("Таблица не разрешена для редактирования.");
            using (var connection = OpenConnection())
            using (var adapter = new SqlDataAdapter("SELECT * FROM dbo.[" + table + "]", connection))
            {
                var result = new DataTable(table);
                adapter.Fill(result);
                return result;
            }
        }
        internal static string HashPassword(string password)
        {
            using (var sha = SHA256.Create())
            {
                var bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(password));
                var result = new StringBuilder();
                foreach (var b in bytes) result.Append(b.ToString("x2"));
                return result.ToString();
            }
        }

        internal static string RegisterFailedCaptchaAttempt(string login)
        {
            using (var connection = OpenConnection())
            using (var command = new SqlCommand(
                "UPDATE dbo.Accounts SET FailedAttempts=FailedAttempts+1, " +
                "LockedUntil=CASE WHEN FailedAttempts+1>=3 THEN DATEADD(minute,10,SYSDATETIME()) ELSE '19000101' END " +
                "OUTPUT inserted.FailedAttempts, inserted.LockedUntil " +
                "WHERE Login=@login AND (LockedUntil<='19000101' OR LockedUntil<=SYSDATETIME())", connection))
            {
                command.Parameters.Add("@login", SqlDbType.NVarChar, 50).Value = login;
                using (var reader = command.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        int attempts = reader.GetInt32(0);
                        DateTime lockedUntil = reader.GetDateTime(1);
                        if (lockedUntil > DateTime.Now)
                            return "Аккаунт заблокирован на 10 минут. Повторите попытку после " + lockedUntil.ToString("HH:mm:ss") + ".";
                        return "Капча не собрана. Неудачная попытка: " + attempts + " из 3.";
                    }
                }
            }

            using (var connection = OpenConnection())
            using (var command = new SqlCommand("SELECT LockedUntil FROM dbo.Accounts WHERE Login=@login", connection))
            {
                command.Parameters.Add("@login", SqlDbType.NVarChar, 50).Value = login;
                object value = command.ExecuteScalar();
                if (value == null || value == DBNull.Value) return "Аккаунт с таким логином не найден.";
                DateTime lockedUntil = (DateTime)value;
                if (lockedUntil > DateTime.Now)
                    return "Аккаунт заблокирован до " + lockedUntil.ToString("dd.MM.yyyy HH:mm") + ".";
                return "Не удалось записать попытку. Повтори проверку.";
            }
        }

        internal static bool Authenticate(string login, string password, out string message)
        {
            message = "Неверный логин или пароль.";
            using (var connection = OpenConnection())
            using (var command = new SqlCommand("SELECT AccountId, PasswordHash, DisplayName, LockedUntil FROM dbo.Accounts WHERE Login=@login", connection))
            {
                command.Parameters.Add("@login", SqlDbType.NVarChar, 50).Value = login;
                using (var reader = command.ExecuteReader())
                {
                    if (!reader.Read()) return false;
                    var id = reader.GetInt32(0);
                    var storedHash = reader.GetString(1).Trim();
                    var displayName = reader.GetString(2);
                    var lockedUntil = reader.GetDateTime(3);
                    reader.Close();
                    if (lockedUntil > DateTime.Now)
                    {
                        message = "Учетная запись заблокирована до " + lockedUntil.ToString("dd.MM.yyyy HH:mm") + ".";
                        return false;
                    }
                    if (String.Equals(storedHash, HashPassword(password), StringComparison.OrdinalIgnoreCase))
                    {
                        using (var reset = new SqlCommand("UPDATE dbo.Accounts SET FailedAttempts=0, LockedUntil='19000101' WHERE AccountId=@id", connection))
                        { reset.Parameters.Add("@id", SqlDbType.Int).Value = id; reset.ExecuteNonQuery(); }
                        message = displayName;
                        return true;
                    }
                    using (var fail = new SqlCommand("UPDATE dbo.Accounts SET FailedAttempts=FailedAttempts+1, LockedUntil=CASE WHEN FailedAttempts+1>=3 THEN DATEADD(minute,10,SYSDATETIME()) ELSE '19000101' END WHERE AccountId=@id", connection))
                    { fail.Parameters.Add("@id", SqlDbType.Int).Value = id; fail.ExecuteNonQuery(); }
                    message = "Неверный логин или пароль. После трёх ошибок доступ блокируется на 10 минут.";
                    return false;
                }
            }
        }
    }
}

