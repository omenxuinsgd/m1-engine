using System.Collections.Generic;
using System.Text.Json.Nodes;
using M_One_IO.Model;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace M_One_IO
{


    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options){

        }

        public DbSet<FaceRecognition> FaceRecognition { get; set; }
        public DbSet<FingerPrint> FingerPrint { get; set; }
        public DbSet<PalmVein> PalmVein { get; set; }
        public DbSet<Registration> Registration { get; set; }
        public DbSet<Signature> Signature { get; set; }
        public static byte[] FloatArrayToByteArray(float[] floats){
            byte[] bytes = new byte[floats.Length * sizeof(float)];
            Buffer.BlockCopy(floats, 0, bytes, 0, bytes.Length);
            return bytes;
        }
        public static float[] ByteArrayToFloatArray(byte[] bytes)
        {
            float[] floats = new float[bytes.Length / sizeof(float)];
            Buffer.BlockCopy(bytes, 0, floats, 0, bytes.Length);
            return floats;
        }

        public static void InitializeDatabase()
        {
            using var connection = new SqliteConnection("Data Source=M_ONE_AIO.db");
            connection.Open();

            var command = connection.CreateCommand();
            command.CommandText = @"CREATE TABLE IF NOT EXISTS FaceRecognition (
                                        Id INTEGER PRIMARY KEY AUTOINCREMENT,
                                        UserID INTEGER,
                                        Image BLOB,
                                        Image_data BLOB,
                                        Date TEXT
                                    )";
            command.ExecuteNonQuery();

            var command1 = connection.CreateCommand();
            command1.CommandText = @"CREATE TABLE IF NOT EXISTS FingerPrint (
                                        Id INTEGER PRIMARY KEY AUTOINCREMENT,
                                        UserID INTEGER,
                                        ImageTemplate BLOB,
                                        Image BLOB,
                                        FingerIndex BLOB,
                                        Date TEXT
                                    )";
            command1.ExecuteNonQuery();

            var command2 = connection.CreateCommand();
            command2.CommandText = @"CREATE TABLE IF NOT EXISTS PalmVein (
                                        Id INTEGER PRIMARY KEY AUTOINCREMENT,
                                        UserID INTEGER,
                                        Image_ir BLOB,
                                        Image_rgb BLOB,
                                        Ir_data BLOB,
                                        Rgb_data BLOB,
                                        Date TEXT
                                    )";
            command2.ExecuteNonQuery();

            var command3 = connection.CreateCommand();
            command3.CommandText = @"CREATE TABLE IF NOT EXISTS Registration (
                                        Id INTEGER PRIMARY KEY AUTOINCREMENT,
                                        UserID INTEGER,
                                        Name TEXT,
                                        Address TEXT,
                                        IDCard TEXT,
                                        Date TEXT
                                    )";
            command3.ExecuteNonQuery();

            var command4 = connection.CreateCommand();
            command4.CommandText = @"CREATE TABLE IF NOT EXISTS Signature (
                                        Id INTEGER PRIMARY KEY AUTOINCREMENT,
                                        UserID INTEGER,
                                        Image BLOB,
                                        Date TEXT
                                    )";
            command4.ExecuteNonQuery();
        }
        public static object GetDashboardCounts()
        {
            using var connection = new SqliteConnection("Data Source=M_ONE_AIO.db");
            connection.Open();

            int face = GetCount(connection, "FaceRecognition");
            int finger = GetCount(connection, "FingerPrint");
            int palm = GetCount(connection, "PalmVein");
            int sign = GetCount(connection, "Signature");
            int reg = GetCount(connection, "Registration");

            return new
            {
                Face = face,
                FingerPrint = finger,
                PalmVein = palm,
                Signature = sign,
                Registration = reg
            };
        }

        private static int GetCount(SqliteConnection connection, string table)
        {
            var cmd = connection.CreateCommand();
            cmd.CommandText = $"SELECT COUNT(*) FROM {table}";
            return Convert.ToInt32(cmd.ExecuteScalar());
        }


        public static void InsertFaceRecognition(int userId,byte[] image,float[] imageData, string date)
        {
            using var connection = new SqliteConnection("Data Source=M_ONE_AIO.db");
            connection.Open();

            byte[] imageDataBytes = FloatArrayToByteArray(imageData);

            using var command = connection.CreateCommand();
            command.CommandText = @"INSERT INTO FaceRecognition (UserID, Image, Image_data, Date)
                                    VALUES (@UserID, @Image, @ImageData, @Date); ";
            command.Parameters.AddWithValue("@UserID", userId);
            command.Parameters.AddWithValue("@Image", image);
            command.Parameters.AddWithValue("@ImageData", imageDataBytes);
            command.Parameters.AddWithValue("@Date", date);
            command.ExecuteNonQuery();
        }
        public static void InsertFingerPrint( int userId, byte[] left, byte[] right,int thumb,string date) {
            using var connection = new SqliteConnection("Data Source=M_ONE_AIO.db");
            connection.Open();

            using var command = connection.CreateCommand();
            command.CommandText = @"INSERT INTO FingerPrint 
                                    (UserID, ImageTemplate, Image, FingerIndex, Date)
                                    VALUES 
                                    (@UserID, @Left, @Right, @Thumb, @Date);";
            command.Parameters.AddWithValue("@UserID", userId);
            command.Parameters.AddWithValue("@Left", left);
            command.Parameters.AddWithValue("@Right", right);
            command.Parameters.AddWithValue("@Thumb", thumb);
            command.Parameters.AddWithValue("@Date", date);
            command.ExecuteNonQuery();
        }
        public static void InsertPalmVein(int userId, byte[] image, byte[] imageData, byte[] rgbdata, byte[] irdata, string date)
        {
            using var connection = new SqliteConnection("Data Source=M_ONE_AIO.db");
            connection.Open();

            using var command = connection.CreateCommand();
            command.CommandText = @"INSERT INTO PalmVein (UserID, Image_ir, Image_rgb,Ir_data,Rgb_data, Date)
                                    VALUES (@UserID, @Image_ir, @Image_rgb,@Ir_data,@Rgb_data, @Date); ";
            command.Parameters.AddWithValue("@UserID", userId);
            command.Parameters.AddWithValue("@Image_ir", image);
            command.Parameters.AddWithValue("@Image_rgb", imageData);
            command.Parameters.AddWithValue("@Ir_data", irdata);
            command.Parameters.AddWithValue("@Rgb_data", rgbdata);
            command.Parameters.AddWithValue("@Date", date);
            command.ExecuteNonQuery();
        }
        public static void InsertRegistration(int userId,string name,string address,string idCard,string date){
            using var connection = new SqliteConnection("Data Source=M_ONE_AIO.db");
            connection.Open();

            using var command = connection.CreateCommand();
            command.CommandText = @"INSERT INTO Registration 
                                    (UserID, Name, Address, IDCard, Date)
                                    VALUES 
                                    (@UserID, @Name, @Address, @IDCard, @Date);";
            command.Parameters.AddWithValue("@UserID", userId);
            command.Parameters.AddWithValue("@Name", name);
            command.Parameters.AddWithValue("@Address", address);
            command.Parameters.AddWithValue("@IDCard", idCard);
            command.Parameters.AddWithValue("@Date", date);
            command.ExecuteNonQuery();
        }
        public static bool InsertRegistration_check(int userId,string name,string address,string idCard,string date) {
            using var connection = new SqliteConnection("Data Source=M_ONE_AIO.db");
            connection.Open();

            using var checkCmd = connection.CreateCommand();
            checkCmd.CommandText = @"SELECT COUNT(*)  FROM Registration WHERE UserID = @UserID OR Name = @Name;";
            checkCmd.Parameters.AddWithValue("@UserID", userId);
            checkCmd.Parameters.AddWithValue("@Name", name);

            long count = (long) checkCmd.ExecuteScalar();

            if (count > 0) {
                return false;
            }

            using var command = connection.CreateCommand();
            command.CommandText = @" INSERT INTO Registration (UserID, Name, Address, IDCard, Date) VALUES (@UserID, @Name, @Address, @IDCard, @Date);";

            command.Parameters.AddWithValue("@UserID", userId);
            command.Parameters.AddWithValue("@Name", name);
            command.Parameters.AddWithValue("@Address", address);
            command.Parameters.AddWithValue("@IDCard", idCard);
            command.Parameters.AddWithValue("@Date", date);
            command.ExecuteNonQuery();
            return true;
        }

        public static void InsertSignature(int userId, byte[] image, string date)
        {
            using var connection = new SqliteConnection("Data Source=M_ONE_AIO.db");
            connection.Open();

            using var command = connection.CreateCommand();
            command.CommandText = @"INSERT INTO Signature (UserID, Image, Date)
                                    VALUES (@UserID, @Image, @Date); ";
            command.Parameters.AddWithValue("@UserID", userId);
            command.Parameters.AddWithValue("@Image", image);
            command.Parameters.AddWithValue("@Date", date);
            command.ExecuteNonQuery();
        }
        public static void DeleteFaceRecognition(int id)
        {
            using var connection = new SqliteConnection("Data Source=M_ONE_AIO.db");
            connection.Open();

            using var command = connection.CreateCommand();
            command.CommandText = "DELETE FROM FaceRecognition WHERE UserID = @Id";
            command.Parameters.AddWithValue("@Id", id);

            command.ExecuteNonQuery();
        }
        public static void DeleteFingerPrint(int id)
        {
            using var connection = new SqliteConnection("Data Source=M_ONE_AIO.db");
            connection.Open();

            using var command = connection.CreateCommand();
            command.CommandText = "DELETE FROM FingerPrint WHERE UserID = @Id";
            command.Parameters.AddWithValue("@Id", id);

            command.ExecuteNonQuery();
        }
        public static void DeletePalmVein(int id)
        {
            using var connection = new SqliteConnection("Data Source=M_ONE_AIO.db");
            connection.Open();

            using var command = connection.CreateCommand();
            command.CommandText = "DELETE FROM PalmVein WHERE UserID = @Id";
            command.Parameters.AddWithValue("@Id", id);

            command.ExecuteNonQuery();
        }
        public static void DeleteByUserId(int userId)
        {
            using var connection = new SqliteConnection("Data Source=M_ONE_AIO.db");
            connection.Open();

            using var transaction = connection.BeginTransaction();

            try
            {
                var tables = new[] { "FaceRecognition", "FingerPrint", "PalmVein", "Registration", "Signature" };

                foreach (var table in tables)
                {
                    using var command = connection.CreateCommand();
                    command.CommandText = $"DELETE FROM {table} WHERE UserID = @UserID";
                    command.Parameters.AddWithValue("@UserID", userId);
                    command.ExecuteNonQuery();
                }

                transaction.Commit();
            }
            catch
            {
                transaction.Rollback();
                throw;
            }
        }
        public static void DeleteSignature(int id)
        {
            using var connection = new SqliteConnection("Data Source=M_ONE_AIO.db");
            connection.Open();

            using var command = connection.CreateCommand();
            command.CommandText = "DELETE FROM Signature WHERE UserID = @Id";
            command.Parameters.AddWithValue("@Id", id);

            command.ExecuteNonQuery();
        }
        public static void ClearAllData()
        {
            using var connection = new SqliteConnection("Data Source=M_ONE_AIO.db");
            connection.Open();

            using var command = connection.CreateCommand();
            command.CommandText = "DELETE FROM FaceRecognition";
            command.ExecuteNonQuery();

            using var command1 = connection.CreateCommand();
            command1.CommandText = "DELETE FROM FingerPrint";
            command1.ExecuteNonQuery();

            using var command2 = connection.CreateCommand();
            command2.CommandText = "DELETE FROM PalmVein";
            command2.ExecuteNonQuery();

            using var command3 = connection.CreateCommand();
            command3.CommandText = "DELETE FROM Registration";
            command3.ExecuteNonQuery();

            using var command4 = connection.CreateCommand();
            command4.CommandText = "DELETE FROM Signature";
            command4.ExecuteNonQuery();
        }
        public static void DeleteAllByUserId(int userId)
        {
            using var connection = new SqliteConnection("Data Source=M_ONE_AIO.db");
            connection.Open();

            using var transaction = connection.BeginTransaction(); // 🔥 important (safe delete)

            try
            {
                void ExecuteDelete(string table)
                {
                    using var cmd = connection.CreateCommand();
                    cmd.CommandText = $"DELETE FROM {table} WHERE UserID = @UserID";
                    cmd.Parameters.AddWithValue("@UserID", userId);
                    cmd.ExecuteNonQuery();
                }

                ExecuteDelete("FaceRecognition");
                ExecuteDelete("FingerPrint");
                ExecuteDelete("PalmVein");
                ExecuteDelete("Registration");
                ExecuteDelete("Signature");

                transaction.Commit();
            }
            catch
            {
                transaction.Rollback();
                throw;
            }
        }
        public static bool UpdateFaceRecognition(int id,byte[] image,float[] imageData,string date){
            using var connection = new SqliteConnection("Data Source=M_ONE_AIO.db");
            connection.Open();

            byte[] imageDataBytes = FloatArrayToByteArray(imageData);

            using var command = connection.CreateCommand();
            command.CommandText = @"UPDATE FaceRecognition
                                    SET Image = @Image,
                                        Image_data = @ImageData,
                                        Date = @Date
                                    WHERE Id = @Id";

            command.Parameters.AddWithValue("@Image", image);
            command.Parameters.AddWithValue("@ImageData", imageDataBytes);
            command.Parameters.AddWithValue("@Date", date);
            command.Parameters.AddWithValue("@Id", id);

            int rows = command.ExecuteNonQuery();
            return rows > 0; // true if updated
        }
        public static bool UpdateFingerPrint(int id, byte[] imageFourLeft,byte[] imageFourRight,int imageTwoThumb,string date){
            using var connection = new SqliteConnection("Data Source=M_ONE_AIO.db");
            connection.Open();

            using var command = connection.CreateCommand();
            command.CommandText = @"UPDATE FingerPrint
                                    SET ImageTemplate = @Left,
                                        Image = @Right,
                                        FingerIndex = @Thumb,
                                        Date = @Date
                                    WHERE Id = @Id";

            command.Parameters.AddWithValue("@Left", imageFourLeft);
            command.Parameters.AddWithValue("@Right", imageFourRight);
            command.Parameters.AddWithValue("@Thumb", imageTwoThumb);
            command.Parameters.AddWithValue("@Date", date);
            command.Parameters.AddWithValue("@Id", id);

            return command.ExecuteNonQuery() > 0;
        }
        public static bool UpdatePalmVein(int id, byte[] imageIr,byte[] imageRgb, byte[] rgbdata, byte[] irdata, string date){
            using var connection = new SqliteConnection("Data Source=M_ONE_AIO.db");
            connection.Open();

            using var command = connection.CreateCommand();
            command.CommandText = @"UPDATE PalmVein
                                    SET Image_ir = @Ir,
                                        Image_rgb = @Rgb,
                                        Ir_data = @ir_data,
                                        Rgb_data = @rgb_data,
                                        Date = @Date
                                    WHERE Id = @Id";

            command.Parameters.AddWithValue("@Ir", imageIr);
            command.Parameters.AddWithValue("@Rgb", imageRgb);
            command.Parameters.AddWithValue("@ir_data", irdata);
            command.Parameters.AddWithValue("@rgb_data", rgbdata);
            command.Parameters.AddWithValue("@Date", date);
            command.Parameters.AddWithValue("@Id", id);

            return command.ExecuteNonQuery() > 0;
        }

        public static bool UpdateRegistration(int id, string name,string address,string idCard,string date){
            using var connection = new SqliteConnection("Data Source=M_ONE_AIO.db");
            connection.Open();

            using var command = connection.CreateCommand();
            command.CommandText = @"UPDATE Registration
                                    SET Name = @Name,
                                        Address = @Address,
                                        IDCard = @IDCard,
                                        Date = @Date
                                    WHERE Id = @Id";

            command.Parameters.AddWithValue("@Name", name);
            command.Parameters.AddWithValue("@Address", address);
            command.Parameters.AddWithValue("@IDCard", idCard);
            command.Parameters.AddWithValue("@Date", date);
            command.Parameters.AddWithValue("@Id", id);

            int rows = command.ExecuteNonQuery();
            return rows > 0;
        }

        public static bool UpdateSignature(int id, byte[] image, string date)
        {
            using var connection = new SqliteConnection("Data Source=M_ONE_AIO.db");
            connection.Open();

            using var command = connection.CreateCommand();
            command.CommandText = @"UPDATE Signature
                                    SET Image = @image,
                                        Date = @Date
                                    WHERE Id = @Id";

            command.Parameters.AddWithValue("@image", image);
            command.Parameters.AddWithValue("@Date", date);
            command.Parameters.AddWithValue("@Id", id);

            return command.ExecuteNonQuery() > 0;
        }

        public static List<FaceRecognition> GetFaceByUserId(int userId)
        {
            var list = new List<FaceRecognition>();
            using var connection = new SqliteConnection("Data Source=M_ONE_AIO.db");
            connection.Open();

            var command = connection.CreateCommand();
            command.CommandText = @"SELECT Id, UserID, Image, Image_data, Date
                            FROM FaceRecognition
                            WHERE UserID = @userId";

            command.Parameters.AddWithValue("@userId", userId);
            using var reader = command.ExecuteReader();

            while (reader.Read())
            {
                list.Add(new FaceRecognition
                {
                    Id = reader.GetInt32(0),
                    UserID = reader.GetInt32(1),
                    Image = reader.GetFieldValue<byte[]>(2),
                    Image_datas = ByteArrayToFloatArray(reader.GetFieldValue<byte[]>(3)),
                    Date = reader.GetString(4)
                });
            }

            return list;
        }
        public static List<Registration> GetRegistration()
        {
            var list = new List<Registration>();
            using var connection = new SqliteConnection("Data Source=M_ONE_AIO.db");
            connection.Open();

            var command = connection.CreateCommand();
            command.CommandText = @"SELECT Id, UserID, Name, Address, IDCard, Date FROM Registration";

            using var reader = command.ExecuteReader();

            while (reader.Read())
            {
                list.Add(new Registration
                {
                    Id = reader.GetInt32(0),
                    UserID = reader.GetInt32(1),
                    Name = reader["Name"].ToString(),
                    Address = reader["Address"].ToString(),
                    IDCard = reader["IDCard"].ToString(),
                    Date = reader["Date"].ToString()
                });
            }

            return list;
        }
        public static List<FaceRecord> GetFace()
        {
            var list = new List<FaceRecord>();
            using var connection = new SqliteConnection("Data Source=M_ONE_AIO.db");
            connection.Open();

            var command = connection.CreateCommand();
            command.CommandText = @" SELECT c.Id, c.UserID, c.Image_data, c.Date, b.Name, b.Address FROM FaceRecognition c
                                     INNER JOIN Registration b ON b.UserID = c.UserID";

            using var reader = command.ExecuteReader();

            while (reader.Read())
            {
                list.Add(new FaceRecord
                {
                    Id = reader.GetInt32(0),
                    UserID = reader.GetInt32(1),
                    Name = reader.GetString(4),
                    Address = reader.GetString(5),
                    Date = reader.GetString(3),
                    Feature = ByteArrayToFloatArray(reader.GetFieldValue<byte[]>(2))
                });
            }

            return list;
        }
        public static List<PalmRecord> GetPalm()
        {
            var list = new List<PalmRecord>();

            using var connection = new SqliteConnection("Data Source=M_ONE_AIO.db");
            connection.Open();

            using var command = connection.CreateCommand();
            command.CommandText = @" SELECT c.Id, c.UserID, c.Ir_data, c.Rgb_data, c.Date, b.Name, b.Address FROM PalmVein c
                                     INNER JOIN Registration b ON b.UserID = c.UserID";

            using var reader = command.ExecuteReader();

            while (reader.Read())
            {
                var json = new PalmRecord
                {
                    Id = reader.GetInt32(0),
                    UserID = reader.GetInt32(1),
                    Name   = reader.GetString(5),
                    Address = reader.GetString(6),
                    Date = reader.GetString(4),
                    // Convert image to base64 so JSON can send it safely
                    Ir_data = reader.GetFieldValue<byte[]>(2),
                    // Convert float[] properly
                    Rgb_data = reader.GetFieldValue<byte[]>(3)
                };

                list.Add(json);
            }

            return list;
        }
        public static List<FingerPrintRecord> GetFinger()
        {
            var list = new List<FingerPrintRecord>();
            using var connection = new SqliteConnection("Data Source=M_ONE_AIO.db");
            connection.Open();

            var command = connection.CreateCommand();
            command.CommandText = @" SELECT c.Id, c.UserID,  c.ImageTemplate, c.FingerIndex, c.Date, b.Name, b.Address, c.Image FROM FingerPrint c
                                     INNER JOIN Registration b ON b.UserID = c.UserID";

            using var reader = command.ExecuteReader();

            while (reader.Read())
            {
                list.Add(new FingerPrintRecord
                {
                    Id = reader.GetInt32(0),
                    UserID = reader.GetInt32(1),
                    Name = reader.GetString(5),
                    Address = reader.GetString(6),
                    Date = reader.GetString(4),
                    ImageTemplate = reader.GetFieldValue<byte[]>(2),
                    FingerIndex = reader.GetInt32(3),
                    Image = reader.GetFieldValue<byte[]>(7),
                });
            }

            return list;
        }
        public static List<FingerPrint> GetFingerPrintByUserId(int userId)
        {
            var list = new List<FingerPrint>();
            using var connection = new SqliteConnection("Data Source=M_ONE_AIO.db");
            connection.Open();

            var command = connection.CreateCommand();
            command.CommandText = @"SELECT Id, UserID,ImageTemplate,Image,FingerIndex,Date FROM FingerPrint WHERE UserID = @userId";
            command.Parameters.AddWithValue("@userId", userId);

            using var reader = command.ExecuteReader();

            while (reader.Read())
            {
                list.Add(new FingerPrint
                {
                    Id = reader.GetInt32(0),
                    UserID = reader.GetInt32(1),
                    ImageTemplate = reader["ImageTemplate"] as byte[],
                    Image = reader["Image"] as byte[],
                    FingerIndex = reader.GetInt32(4),
                    Date = reader["Date"].ToString()
                });
            }

            return list;
        }

        public static List<PalmVein> GetPalmVeinByUserId(int userId)
        {
            var list = new List<PalmVein>();

            using var connection = new SqliteConnection("Data Source=M_ONE_AIO.db");
            connection.Open();

            var command = connection.CreateCommand();
            command.CommandText = "SELECT * FROM PalmVein WHERE UserID = @userId";
            command.Parameters.AddWithValue("@userId", userId);
            using var reader = command.ExecuteReader();

            while (reader.Read())
            {
                list.Add(new PalmVein
                {
                    Id = reader.GetInt32(0),
                    UserID = reader.GetInt32(1),
                    Image_ir = reader["Image_ir"] as byte[],
                    Image_rgb = reader["Image_rgb"] as byte[],
                    Date = reader["Date"].ToString()
                });
            }

            return list;
        }

        public static List<Registration> GetRegistrationByUserId(int userId)
        {
            var list = new List<Registration>();
            using var connection = new SqliteConnection("Data Source=M_ONE_AIO.db");
            connection.Open();

            var command = connection.CreateCommand();
            command.CommandText = @"SELECT Id, UserID, Name, Address, IDCard, Date
                            FROM Registration
                            WHERE UserID = @userId";

            command.Parameters.AddWithValue("@userId", userId);

            using var reader = command.ExecuteReader();

            while (reader.Read())
            {
                list.Add(new Registration
                {
                    Id = reader.GetInt32(0),
                    UserID = reader.GetInt32(1),
                    Name = reader["Name"].ToString(),
                    Address = reader["Address"].ToString(),
                    IDCard = reader["IDCard"].ToString(),
                    Date = reader["Date"].ToString()
                });
            }

            return list;
        }
        public static List<Signature> GetSignatureByUserId(int userId)
        {
            var list = new List<Signature>();

            using var connection = new SqliteConnection("Data Source=M_ONE_AIO.db");
            connection.Open();

            var command = connection.CreateCommand();
            command.CommandText = "SELECT * FROM Signature WHERE UserID = @userId";
            command.Parameters.AddWithValue("@userId", userId);
            using var reader = command.ExecuteReader();

            while (reader.Read())
            {
                list.Add(new Signature
                {
                    Id = reader.GetInt32(0),
                    UserID = reader.GetInt32(1),
                    Image = reader["Image"] as byte[],
                    Date = reader["Date"].ToString()
                });
            }

            return list;
        }
        public static List<JsonObject> GetBiometricFace(int userId)
        {
            var list = new List<JsonObject>();

            using var connection = new SqliteConnection("Data Source=M_ONE_AIO.db");
            connection.Open();

            using var command = connection.CreateCommand();
            command.CommandText = @" SELECT c.Id, c.UserID, c.Image, c.Image_data, c.Date, b.Name, b.Address FROM FaceRecognition c
                                     INNER JOIN Registration b ON b.UserID = c.UserID WHERE c.UserID = @userId";

            command.Parameters.AddWithValue("@userId", userId);

            using var reader = command.ExecuteReader();

            while (reader.Read())
            {
                var json = new JsonObject
                {
                    ["Id"] = reader.GetInt32(0),
                    ["UserID"] = reader.GetInt32(1),
                    ["Name"] = reader.GetString(5),
                    ["Address"] = reader.GetString(6),
                    ["Date"] = reader.GetString(4),

                    // Convert image to base64 so JSON can send it safely
                    ["Image"] = Convert.ToBase64String(reader.GetFieldValue<byte[]>(2)),

                    // Convert float[] properly
                    ["Image_data"] = new JsonArray(ByteArrayToFloatArray(reader.GetFieldValue<byte[]>(3)).Select(f => JsonValue.Create(f)).ToArray())
                };

                list.Add(json);
            }

            return list;
        }
        public static List<JsonObject> GetBiometricFinger(int userId)
        {
            var list = new List<JsonObject>();

            using var connection = new SqliteConnection("Data Source=M_ONE_AIO.db");
            connection.Open();

            using var command = connection.CreateCommand();
            command.CommandText = @" SELECT c.Id, c.UserID, c.Image, c.FingerIndex, c.Date, b.Name, b.Address FROM FingerPrint c
                                     INNER JOIN Registration b ON b.UserID = c.UserID WHERE c.UserID = @userId";

            command.Parameters.AddWithValue("@userId", userId);

            using var reader = command.ExecuteReader();

            while (reader.Read())
            {
                var json = new JsonObject
                {
                    ["Id"] = reader.GetInt32(reader.GetOrdinal("Id")),
                    ["UserID"] = reader.GetInt32(reader.GetOrdinal("UserID")),
                    ["Name"] = reader.GetString(reader.GetOrdinal("Name")),
                    ["Address"] = reader.GetString(reader.GetOrdinal("Address")),
                    ["Date"] = reader.GetString(reader.GetOrdinal("Date")),
                    ["FingerIndex"] = reader.GetInt32(reader.GetOrdinal("FingerIndex")),
                    ["Image"] = Convert.ToBase64String(reader.GetFieldValue<byte[]>(reader.GetOrdinal("Image")))
                };

                list.Add(json);
            }

            return list;
        }
        public static List<JsonObject> GetBiometricPalm(int userId)
        {
            var list = new List<JsonObject>();

            using var connection = new SqliteConnection("Data Source=M_ONE_AIO.db");
            connection.Open();

            using var command = connection.CreateCommand();
            command.CommandText = @" SELECT c.Id, c.UserID, c.Image_ir, c.Image_rgb, c.Date, b.Name, b.Address FROM PalmVein c
                                     INNER JOIN Registration b ON b.UserID = c.UserID WHERE c.UserID = @userId";

            command.Parameters.AddWithValue("@userId", userId);

            using var reader = command.ExecuteReader();

            while (reader.Read())
            {
                var json = new JsonObject
                {
                    ["Id"] = reader.GetInt32(0),
                    ["UserID"] = reader.GetInt32(1),
                    ["Name"] = reader.GetString(5),
                    ["Address"] = reader.GetString(6),
                    ["Date"] = reader.GetString(4),

                    // Convert image to base64 so JSON can send it safely
                    ["Image_ir"] = Convert.ToBase64String(reader.GetFieldValue<byte[]>(2)),

                    // Convert float[] properly
                    ["Image_rgb"] = Convert.ToBase64String(reader.GetFieldValue<byte[]>(3))
                };

                list.Add(json);
            }

            return list;
        }

        public static List<JsonObject> GetBiometricSign(int userId)
        {
            var list = new List<JsonObject>();

            using var connection = new SqliteConnection("Data Source=M_ONE_AIO.db");
            connection.Open();

            using var command = connection.CreateCommand();
            command.CommandText = @" SELECT c.Id, c.UserID, c.Image, b.Date, b.Name, b.Address FROM Signature c
                                     INNER JOIN Registration b ON b.UserID = c.UserID WHERE c.UserID = @userId";

            command.Parameters.AddWithValue("@userId", userId);

            using var reader = command.ExecuteReader();

            while (reader.Read())
            {
                var json = new JsonObject
                {
                    ["Id"] = reader.GetInt32(0),
                    ["UserID"] = reader.GetInt32(1),
                    ["Name"] = reader.GetString(4),
                    ["Address"] = reader.GetString(5),
                    ["Date"] = reader.GetString(3),
                    ["Image"] = Convert.ToBase64String(reader.GetFieldValue<byte[]>(2)),
                };

                list.Add(json);
            }

            return list;
        }


    }
}
