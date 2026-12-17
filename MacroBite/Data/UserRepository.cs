using MacroBite.Models;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging;

namespace MacroBite.Data
{
    public class UserRepository
    {
        private bool _hasBeenInitialized = false;
        private readonly ILogger _logger;

        public UserRepository(ILogger<UserRepository> logger)
        {
            _logger = logger;
        }

        private async Task Init()
        {
            if (_hasBeenInitialized)
                return;

            await using var connection = new SqliteConnection(Constants.DatabasePath);
            await connection.OpenAsync();

            try
            {
                var cmd = connection.CreateCommand();
                cmd.CommandText = @"
            CREATE TABLE IF NOT EXISTS UserAccount (
                ID INTEGER PRIMARY KEY AUTOINCREMENT,
                Username TEXT NOT NULL UNIQUE,
                Email TEXT NOT NULL UNIQUE,
                PasswordHash TEXT NOT NULL,
                PasswordSalt TEXT NOT NULL,
                Role INTEGER NOT NULL DEFAULT 0,
                DisplayName TEXT NOT NULL,
                Bio TEXT NOT NULL DEFAULT '',
                ProfileImagePath TEXT NOT NULL DEFAULT '',
                FitnessGoal TEXT NOT NULL DEFAULT 'Build Muscle',
                DietaryPreference TEXT NOT NULL DEFAULT 'High Protein',
                TargetCalories INTEGER NOT NULL DEFAULT 2000,
                TargetProtein INTEGER NOT NULL DEFAULT 150,
                TargetCarbs INTEGER NOT NULL DEFAULT 200,
                TargetFat INTEGER NOT NULL DEFAULT 65,
                CreatedAt TEXT NOT NULL
            );";
                await cmd.ExecuteNonQueryAsync();
            }
            catch (Exception e)
            {
                _logger.LogError(e, "Error creating UserAccount table");
                throw;
            }

            _hasBeenInitialized = true;
        }

        private static UserAccount ReadUser(SqliteDataReader reader) => new()
        {
            ID = reader.GetInt32(0),
            Username = reader.GetString(1),
            Email = reader.GetString(2),
            PasswordHash = reader.GetString(3),
            PasswordSalt = reader.GetString(4),
            Role = (UserRole)reader.GetInt32(5),
            DisplayName = reader.GetString(6),
            Bio = reader.GetString(7),
            ProfileImagePath = reader.GetString(8),
            FitnessGoal = reader.GetString(9),
            DietaryPreference = reader.GetString(10),
            TargetCalories = reader.GetInt32(11),
            TargetProtein = reader.GetInt32(12),
            TargetCarbs = reader.GetInt32(13),
            TargetFat = reader.GetInt32(14),
            CreatedAt = reader.GetString(15)
        };

        public async Task<List<UserAccount>> ListAsync()
        {
            await Init();
            await using var connection = new SqliteConnection(Constants.DatabasePath);
            await connection.OpenAsync();

            var cmd = connection.CreateCommand();
            cmd.CommandText = @"
                SELECT ID, Username, Email, PasswordHash, PasswordSalt, Role, DisplayName, Bio,
                       ProfileImagePath, FitnessGoal, DietaryPreference, TargetCalories, TargetProtein,
                       TargetCarbs, TargetFat, CreatedAt
                FROM UserAccount
                ORDER BY Role DESC, DisplayName ASC";

            var users = new List<UserAccount>();
            await using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                users.Add(ReadUser(reader));
            }

            return users;
        }

        public async Task<UserAccount?> GetByIdAsync(int id)
        {
            await Init();
            await using var connection = new SqliteConnection(Constants.DatabasePath);
            await connection.OpenAsync();

            var cmd = connection.CreateCommand();
            cmd.CommandText = @"
                SELECT ID, Username, Email, PasswordHash, PasswordSalt, Role, DisplayName, Bio,
                       ProfileImagePath, FitnessGoal, DietaryPreference, TargetCalories, TargetProtein,
                       TargetCarbs, TargetFat, CreatedAt
                FROM UserAccount WHERE ID = @id";
            cmd.Parameters.AddWithValue("@id", id);

            await using var reader = await cmd.ExecuteReaderAsync();
            return await reader.ReadAsync() ? ReadUser(reader) : null;
        }

        public async Task<UserAccount?> GetByUsernameOrEmailAsync(string identifier)
        {
            await Init();
            await using var connection = new SqliteConnection(Constants.DatabasePath);
            await connection.OpenAsync();

            var cmd = connection.CreateCommand();
            cmd.CommandText = @"
                SELECT ID, Username, Email, PasswordHash, PasswordSalt, Role, DisplayName, Bio,
                       ProfileImagePath, FitnessGoal, DietaryPreference, TargetCalories, TargetProtein,
                       TargetCarbs, TargetFat, CreatedAt
                FROM UserAccount
                WHERE LOWER(Username) = LOWER(@id) OR LOWER(Email) = LOWER(@id)
                LIMIT 1";
            cmd.Parameters.AddWithValue("@id", identifier.Trim());

            await using var reader = await cmd.ExecuteReaderAsync();
            return await reader.ReadAsync() ? ReadUser(reader) : null;
        }

        public async Task<int> CountAdminsAsync()
        {
            await Init();
            await using var connection = new SqliteConnection(Constants.DatabasePath);
            await connection.OpenAsync();

            var cmd = connection.CreateCommand();
            cmd.CommandText = "SELECT COUNT(*) FROM UserAccount WHERE Role = 1";
            return Convert.ToInt32(await cmd.ExecuteScalarAsync());
        }

        public async Task<int> SaveAsync(UserAccount user)
        {
            await Init();
            await using var connection = new SqliteConnection(Constants.DatabasePath);
            await connection.OpenAsync();

            var cmd = connection.CreateCommand();
            if (user.ID != 0)
            {
                cmd.CommandText = @"
                    UPDATE UserAccount
                    SET Username = @username,
                        Email = @email,
                        PasswordHash = @hash,
                        PasswordSalt = @salt,
                        Role = @role,
                        DisplayName = @displayName,
                        Bio = @bio,
                        ProfileImagePath = @imagePath,
                        FitnessGoal = @goal,
                        DietaryPreference = @diet,
                        TargetCalories = @cal,
                        TargetProtein = @pro,
                        TargetCarbs = @carbs,
                        TargetFat = @fat
                    WHERE ID = @id";
                cmd.Parameters.AddWithValue("@id", user.ID);
            }
            else
            {
                cmd.CommandText = @"
                    INSERT INTO UserAccount
                        (Username, Email, PasswordHash, PasswordSalt, Role, DisplayName, Bio,
                         ProfileImagePath, FitnessGoal, DietaryPreference, TargetCalories, TargetProtein,
                         TargetCarbs, TargetFat, CreatedAt)
                    VALUES
                        (@username, @email, @hash, @salt, @role, @displayName, @bio,
                         @imagePath, @goal, @diet, @cal, @pro, @carbs, @fat, @createdAt)";
                cmd.Parameters.AddWithValue("@createdAt", user.CreatedAt);
            }

            cmd.Parameters.AddWithValue("@username", user.Username.Trim());
            cmd.Parameters.AddWithValue("@email", user.Email.Trim());
            cmd.Parameters.AddWithValue("@hash", user.PasswordHash);
            cmd.Parameters.AddWithValue("@salt", user.PasswordSalt);
            cmd.Parameters.AddWithValue("@role", (int)user.Role);
            cmd.Parameters.AddWithValue("@displayName", user.DisplayName.Trim());
            cmd.Parameters.AddWithValue("@bio", user.Bio ?? string.Empty);
            cmd.Parameters.AddWithValue("@imagePath", user.ProfileImagePath ?? string.Empty);
            cmd.Parameters.AddWithValue("@goal", user.FitnessGoal ?? "Build Muscle");
            cmd.Parameters.AddWithValue("@diet", user.DietaryPreference ?? "High Protein");
            cmd.Parameters.AddWithValue("@cal", user.TargetCalories);
            cmd.Parameters.AddWithValue("@pro", user.TargetProtein);
            cmd.Parameters.AddWithValue("@carbs", user.TargetCarbs);
            cmd.Parameters.AddWithValue("@fat", user.TargetFat);

            var result = await cmd.ExecuteNonQueryAsync();

            if (user.ID == 0)
            {
                var idCmd = connection.CreateCommand();
                idCmd.CommandText = "SELECT last_insert_rowid()";
                user.ID = Convert.ToInt32(await idCmd.ExecuteScalarAsync());
            }

            return result;
        }

        public async Task<int> DeleteAsync(int userId)
        {
            await Init();
            await using var connection = new SqliteConnection(Constants.DatabasePath);
            await connection.OpenAsync();

            var cmd = connection.CreateCommand();
            cmd.CommandText = "DELETE FROM UserAccount WHERE ID = @id";
            cmd.Parameters.AddWithValue("@id", userId);
            return await cmd.ExecuteNonQueryAsync();
        }
    }
}
