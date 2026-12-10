using Microsoft.Data.SqlClient;
using System;
using System.Collections.Generic;

namespace Tourist___Destination
{
    public static class SqlHelper
    {
        // Update Server= to match the Server Name you use in SSMS
        private const string ConnectionString =
            @"Server=.\SQLEXPRESS;Database=TouristDestinationDB;Trusted_Connection=True;TrustServerCertificate=True;";

        // ---------------- ADMIN LOGIN ----------------
        public static bool ValidateAdmin(string username, string password)
        {
            using var conn = new SqlConnection(ConnectionString);
            conn.Open();
            using var cmd = new SqlCommand(
                "SELECT COUNT(1) FROM Admins WHERE Username = @u AND PasswordHash = @p", conn);
            cmd.Parameters.AddWithValue("@u", username);
            cmd.Parameters.AddWithValue("@p", password);
            return (int)cmd.ExecuteScalar() > 0;
        }

        // ---------------- DESTINATIONS ----------------
        public static List<DestinationRow> GetDestinations()
        {
            var list = new List<DestinationRow>();
            using var conn = new SqlConnection(ConnectionString);
            conn.Open();
            using var cmd = new SqlCommand(
                "SELECT Id, Name, Location, Category, EntranceFee, Description, ImageUrl FROM Destinations ORDER BY Id", conn);
            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
                list.Add(new DestinationRow(
                    r.GetInt32(0),
                    r.GetString(1),
                    r.GetString(2),
                    r.GetString(3),
                    r.GetDecimal(4),
                    r.IsDBNull(5) ? "" : r.GetString(5),
                    r.IsDBNull(6) ? "" : r.GetString(6)
                ));
            }
            return list;
        }

        public static int AddDestination(DestinationRow d)
        {
            using var conn = new SqlConnection(ConnectionString);
            conn.Open();
            using var cmd = new SqlCommand(
                @"INSERT INTO Destinations (Name, Location, Category, EntranceFee, Description, ImageUrl)
                  OUTPUT INSERTED.Id
                  VALUES (@Name, @Location, @Category, @Fee, @Desc, @Img)", conn);
            cmd.Parameters.AddWithValue("@Name", d.Name);
            cmd.Parameters.AddWithValue("@Location", d.Location);
            cmd.Parameters.AddWithValue("@Category", d.Category);
            cmd.Parameters.AddWithValue("@Fee", d.EntranceFee);
            cmd.Parameters.AddWithValue("@Desc", d.Description);
            cmd.Parameters.AddWithValue("@Img", d.ImageUrl);
            return (int)cmd.ExecuteScalar();
        }

        public static void UpdateDestination(DestinationRow d)
        {
            using var conn = new SqlConnection(ConnectionString);
            conn.Open();
            using var cmd = new SqlCommand(
                @"UPDATE Destinations
                  SET Name=@Name, Location=@Location, Category=@Category,
                      EntranceFee=@Fee, Description=@Desc, ImageUrl=@Img
                  WHERE Id=@Id", conn);
            cmd.Parameters.AddWithValue("@Id", d.Id);
            cmd.Parameters.AddWithValue("@Name", d.Name);
            cmd.Parameters.AddWithValue("@Location", d.Location);
            cmd.Parameters.AddWithValue("@Category", d.Category);
            cmd.Parameters.AddWithValue("@Fee", d.EntranceFee);
            cmd.Parameters.AddWithValue("@Desc", d.Description);
            cmd.Parameters.AddWithValue("@Img", d.ImageUrl);
            cmd.ExecuteNonQuery();
        }

        public static void DeleteDestination(int id)
        {
            using var conn = new SqlConnection(ConnectionString);
            conn.Open();
            using var cmd = new SqlCommand("DELETE FROM Destinations WHERE Id=@Id", conn);
            cmd.Parameters.AddWithValue("@Id", id);
            cmd.ExecuteNonQuery();
        }

        // ---------------- ACCOMMODATIONS ----------------
        public static List<AccommodationRow> GetAccommodations()
        {
            var list = new List<AccommodationRow>();
            using var conn = new SqlConnection(ConnectionString);
            conn.Open();
            using var cmd = new SqlCommand(
                "SELECT Id, Name, Destination, Type, NightlyRate, Rooms FROM Accommodations ORDER BY Id", conn);
            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
                list.Add(new AccommodationRow(
                    r.GetInt32(0), r.GetString(1), r.GetString(2),
                    r.GetString(3), r.GetDecimal(4), r.GetInt32(5)));
            }
            return list;
        }

        public static int AddAccommodation(AccommodationRow a)
        {
            using var conn = new SqlConnection(ConnectionString);
            conn.Open();
            using var cmd = new SqlCommand(
                @"INSERT INTO Accommodations (Name, Destination, Type, NightlyRate, Rooms)
                  OUTPUT INSERTED.Id
                  VALUES (@Name, @Dest, @Type, @Rate, @Rooms)", conn);
            cmd.Parameters.AddWithValue("@Name", a.Name);
            cmd.Parameters.AddWithValue("@Dest", a.Destination);
            cmd.Parameters.AddWithValue("@Type", a.Type);
            cmd.Parameters.AddWithValue("@Rate", a.NightlyRate);
            cmd.Parameters.AddWithValue("@Rooms", a.Rooms);
            return (int)cmd.ExecuteScalar();
        }

        public static void UpdateAccommodation(AccommodationRow a)
        {
            using var conn = new SqlConnection(ConnectionString);
            conn.Open();
            using var cmd = new SqlCommand(
                @"UPDATE Accommodations
                  SET Name=@Name, Destination=@Dest, Type=@Type, NightlyRate=@Rate, Rooms=@Rooms
                  WHERE Id=@Id", conn);
            cmd.Parameters.AddWithValue("@Id", a.Id);
            cmd.Parameters.AddWithValue("@Name", a.Name);
            cmd.Parameters.AddWithValue("@Dest", a.Destination);
            cmd.Parameters.AddWithValue("@Type", a.Type);
            cmd.Parameters.AddWithValue("@Rate", a.NightlyRate);
            cmd.Parameters.AddWithValue("@Rooms", a.Rooms);
            cmd.ExecuteNonQuery();
        }

        public static void DeleteAccommodation(int id)
        {
            using var conn = new SqlConnection(ConnectionString);
            conn.Open();
            using var cmd = new SqlCommand("DELETE FROM Accommodations WHERE Id=@Id", conn);
            cmd.Parameters.AddWithValue("@Id", id);
            cmd.ExecuteNonQuery();
        }

        // ---------------- BOOKINGS ----------------
        public static List<BookingRow> GetBookings()
        {
            var list = new List<BookingRow>();
            using var conn = new SqlConnection(ConnectionString);
            conn.Open();
            using var cmd = new SqlCommand(
                "SELECT Id, Guest, Host, Destination, Accommodation, CheckIn, CheckOut, Status, Total FROM Bookings ORDER BY Id DESC", conn);
            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
                list.Add(new BookingRow(
                    r.GetInt32(0), r.GetString(1), r.GetString(2),
                    r.GetString(3), r.GetString(4), r.GetDateTime(5),
                    r.GetDateTime(6), r.GetString(7), r.GetDecimal(8)));
            }
            return list;
        }

        public static void UpdateBookingStatus(int id, string status)
        {
            using var conn = new SqlConnection(ConnectionString);
            conn.Open();
            using var cmd = new SqlCommand("UPDATE Bookings SET Status=@Status WHERE Id=@Id", conn);
            cmd.Parameters.AddWithValue("@Id", id);
            cmd.Parameters.AddWithValue("@Status", status);
            cmd.ExecuteNonQuery();
        }

        public static void DeleteBooking(int id)
        {
            using var conn = new SqlConnection(ConnectionString);
            conn.Open();
            using var cmd = new SqlCommand("DELETE FROM Bookings WHERE Id=@Id", conn);
            cmd.Parameters.AddWithValue("@Id", id);
            cmd.ExecuteNonQuery();
        }
    }
}