using System;
using System.Globalization;
using MySql.Data.MySqlClient;

namespace Rendeles
{
    class Program
    {
        private const string ConnectionString =
            "Server=localhost;Database=clinicqueue;Uid=root;Pwd=;";

        [STAThread]
        public static void Main(string[] args)
        {
            if (args.Length > 0 && args[0] == "--stat")
            {
                RunStatMode();
            }
            else
            {
                App.Main();
            }
        }

        private static void RunStatMode()
        {
            try
            {
                using var conn = new MySqlConnection(ConnectionString);
                conn.Open();

                using (var cmd = new MySqlCommand("SELECT COUNT(*) FROM appointments WHERE status = 'booked';", conn))
                {
                    var count = Convert.ToInt32(cmd.ExecuteScalar(), CultureInfo.InvariantCulture);
                    Console.WriteLine($"Aktív időpontok száma: {count}");
                }

                using (var cmd = new MySqlCommand("""
                    SELECT
                        a.id,
                        a.patient_name,
                        d.name AS doctor_name,
                        d.specialty,
                        a.start_time,
                        a.status
                    FROM appointments a
                    INNER JOIN doctors d ON d.id = a.doctor_id
                    WHERE a.status = 'booked' AND a.start_time > NOW()
                    ORDER BY a.start_time
                    LIMIT 1;
                    """, conn))
                using (var reader = cmd.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        Console.WriteLine("Legközelebbi booked időpont:");
                        Console.WriteLine($"Id: {reader.GetInt32("id")}");
                        Console.WriteLine($"Páciens: {reader.GetString("patient_name")}");
                        Console.WriteLine($"Orvos: {reader.GetString("doctor_name")}");
                        Console.WriteLine($"Szakrendelés: {reader.GetString("specialty")}");
                        Console.WriteLine($"Kezdés: {reader.GetDateTime("start_time")}");
                        Console.WriteLine($"Státusz: {reader.GetString("status")}");
                    }
                    else
                    {
                        Console.WriteLine("Nincs jövőbeli booked időpont.");
                    }
                }
                Console.Write("Adjon meg egy orvosnevet: ");
                var doctorName = (Console.ReadLine() ?? string.Empty).Trim();

                using (var cmd = new MySqlCommand("""
                    SELECT EXISTS(
                        SELECT 1
                        FROM appointments a
                        INNER JOIN doctors d ON d.id = a.doctor_id
                        WHERE d.name = @name AND a.status = 'booked'
                    );
                    """, conn))
                {
                    cmd.Parameters.AddWithValue("@name", doctorName);

                    var exists = Convert.ToInt32(cmd.ExecuteScalar(), CultureInfo.InvariantCulture) == 1;
                    Console.WriteLine(exists ? "Van időpontja az orvosnak" : "Nincs időpontja az orvosnak");
                }
            }
            catch (Exception)
            {
                Console.WriteLine("Hiba történt a statisztika készítése közben.");
            }
        }
    }
}
