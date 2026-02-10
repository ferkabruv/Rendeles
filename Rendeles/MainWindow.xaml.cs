using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows;
using MySql.Data.MySqlClient;

namespace Rendeles
{
    public partial class MainWindow : Window
    {
        private const string ConnectionString =
            "Server=localhost;Database=clinicqueue;Uid=root;Pwd=;";

        public MainWindow()
        {
            InitializeComponent();
            Loaded += MainWindow_Loaded;
        }

        private async void MainWindow_Loaded(object sender, RoutedEventArgs e)
        {
            await LoadAppointmentsAsync();
        }

        private async Task LoadAppointmentsAsync()
        {
            var items = new List<AppointmentRow>();

            await using var conn = new MySqlConnection(ConnectionString);
            await conn.OpenAsync();

            const string sql = """
                SELECT
                    a.id AS appointment_id,
                    a.patient_name,
                    d.name AS doctor_name,
                    d.specialty,
                    a.start_time,
                    a.status
                FROM appointments a
                INNER JOIN doctors d ON d.id = a.doctor_id
                ORDER BY a.start_time;
                """;

            await using var cmd = new MySqlCommand(sql, conn);
            await using var reader = await cmd.ExecuteReaderAsync();

            int Col(string name) => reader.GetOrdinal(name);

            while (await reader.ReadAsync())
            {
                items.Add(new AppointmentRow(
                    AppointmentId: reader.GetInt32(Col("appointment_id")),
                    PatientName: reader.GetString(Col("patient_name")),
                    DoctorName: reader.GetString(Col("doctor_name")),
                    Specialty: reader.GetString(Col("specialty")),
                    StartTime: reader.GetDateTime(Col("start_time")),
                    Status: reader.GetString(Col("status"))
                ));
            }

            AppointmentsGrid.ItemsSource = items;
        }

        private async void DeleteButton_Click(object sender, RoutedEventArgs e)
        {
            if (AppointmentsGrid.SelectedItem is not AppointmentRow selected)
            {
                MessageBox.Show("Törléshez előbb válasszon ki időpontot");
                return;
            }

            var confirm = MessageBox.Show(
                "Biztos szeretné törölni a kiválasztott időpontot?",
                "Megerősítés",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (confirm != MessageBoxResult.Yes)
                return;

            var ok = await DeleteAppointmentAsync(selected.AppointmentId);

            if (ok)
            {
                MessageBox.Show("Sikeres törlés.");
                await LoadAppointmentsAsync();
            }
            else
            {
                MessageBox.Show("Sikertelen törlés.");
            }
        }

        private static async Task<bool> DeleteAppointmentAsync(int appointmentId)
        {
            try
            {
                await using var conn = new MySqlConnection(ConnectionString);
                await conn.OpenAsync();

                const string sql = "DELETE FROM appointments WHERE id = @id;";
                await using var cmd = new MySqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("@id", appointmentId);

                var affected = await cmd.ExecuteNonQueryAsync();
                return affected == 1;
            }
            catch
            {
                return false;
            }
        }

        public sealed record AppointmentRow(
            int AppointmentId,
            string PatientName,
            string DoctorName,
            string Specialty,
            DateTime StartTime,
            string Status
        );
    }
}