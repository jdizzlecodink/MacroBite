using MacroBite.Models;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging;

namespace MacroBite.Data
{
    public class DailyLogRepository
    {
        private bool _hasBeenInitialized = false;
        private readonly ILogger _logger;

        public DailyLogRepository(ILogger<DailyLogRepository> logger)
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
            CREATE TABLE IF NOT EXISTS DailyLog (
                ID INTEGER PRIMARY KEY AUTOINCREMENT,
                UserID INTEGER NOT NULL DEFAULT 0,
                DateKey TEXT NOT NULL,
                RecipeID INTEGER NOT NULL,
                RecipeName TEXT NOT NULL,
                Calories INTEGER NOT NULL,
                Protein INTEGER NOT NULL,
                Carbs INTEGER NOT NULL,
                Fat INTEGER NOT NULL,
                LoggedTime TEXT NOT NULL
            );";
                await cmd.ExecuteNonQueryAsync();
            }
            catch (Exception e)
            {
                _logger.LogError(e, "Error creating DailyLog table");
                throw;
            }

            _hasBeenInitialized = true;
        }

        public async Task<List<DailyLogEntry>> ListByDateAsync(int userId, string dateKey)
        {
            await Init();
            await using var connection = new SqliteConnection(Constants.DatabasePath);
            await connection.OpenAsync();

            var cmd = connection.CreateCommand();
            cmd.CommandText = @"
                SELECT ID, UserID, DateKey, RecipeID, RecipeName, Calories, Protein, Carbs, Fat, LoggedTime
                FROM DailyLog
                WHERE UserID = @userId AND DateKey = @dateKey
                ORDER BY ID DESC";
            cmd.Parameters.AddWithValue("@userId", userId);
            cmd.Parameters.AddWithValue("@dateKey", dateKey);

            var entries = new List<DailyLogEntry>();
            await using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                entries.Add(new DailyLogEntry
                {
                    ID = reader.GetInt32(0),
                    UserID = reader.GetInt32(1),
                    DateKey = reader.GetString(2),
                    RecipeID = reader.GetInt32(3),
                    RecipeName = reader.GetString(4),
                    Calories = reader.GetInt32(5),
                    Protein = reader.GetInt32(6),
                    Carbs = reader.GetInt32(7),
                    Fat = reader.GetInt32(8),
                    LoggedTime = reader.GetString(9)
                });
            }

            return entries;
        }

        public async Task<int> AddAsync(DailyLogEntry entry)
        {
            await Init();
            await using var connection = new SqliteConnection(Constants.DatabasePath);
            await connection.OpenAsync();

            var cmd = connection.CreateCommand();
            cmd.CommandText = @"
                INSERT INTO DailyLog (UserID, DateKey, RecipeID, RecipeName, Calories, Protein, Carbs, Fat, LoggedTime)
                VALUES (@userId, @dateKey, @recipeId, @recipeName, @calories, @protein, @carbs, @fat, @loggedTime);";
            cmd.Parameters.AddWithValue("@userId", entry.UserID);
            cmd.Parameters.AddWithValue("@dateKey", entry.DateKey);
            cmd.Parameters.AddWithValue("@recipeId", entry.RecipeID);
            cmd.Parameters.AddWithValue("@recipeName", entry.RecipeName);
            cmd.Parameters.AddWithValue("@calories", entry.Calories);
            cmd.Parameters.AddWithValue("@protein", entry.Protein);
            cmd.Parameters.AddWithValue("@carbs", entry.Carbs);
            cmd.Parameters.AddWithValue("@fat", entry.Fat);
            cmd.Parameters.AddWithValue("@loggedTime", entry.LoggedTime);

            var result = await cmd.ExecuteNonQueryAsync();

            var idCmd = connection.CreateCommand();
            idCmd.CommandText = "SELECT last_insert_rowid()";
            entry.ID = Convert.ToInt32(await idCmd.ExecuteScalarAsync());

            return result;
        }

        public async Task<int> DeleteAsync(int id)
        {
            await Init();
            await using var connection = new SqliteConnection(Constants.DatabasePath);
            await connection.OpenAsync();

            var cmd = connection.CreateCommand();
            cmd.CommandText = "DELETE FROM DailyLog WHERE ID = @id";
            cmd.Parameters.AddWithValue("@id", id);

            return await cmd.ExecuteNonQueryAsync();
        }

        public async Task ClearDateAsync(int userId, string dateKey)
        {
            await Init();
            await using var connection = new SqliteConnection(Constants.DatabasePath);
            await connection.OpenAsync();

            var cmd = connection.CreateCommand();
            cmd.CommandText = "DELETE FROM DailyLog WHERE UserID = @userId AND DateKey = @dateKey";
            cmd.Parameters.AddWithValue("@userId", userId);
            cmd.Parameters.AddWithValue("@dateKey", dateKey);

            await cmd.ExecuteNonQueryAsync();
        }

        public async Task DeleteByUserAsync(int userId)
        {
            await Init();
            await using var connection = new SqliteConnection(Constants.DatabasePath);
            await connection.OpenAsync();

            var cmd = connection.CreateCommand();
            cmd.CommandText = "DELETE FROM DailyLog WHERE UserID = @userId";
            cmd.Parameters.AddWithValue("@userId", userId);
            await cmd.ExecuteNonQueryAsync();
        }

        public async Task DropTableAsync()
        {
            await using var connection = new SqliteConnection(Constants.DatabasePath);
            await connection.OpenAsync();

            var cmd = connection.CreateCommand();
            cmd.CommandText = "DROP TABLE IF EXISTS DailyLog;";
            await cmd.ExecuteNonQueryAsync();
            _hasBeenInitialized = false;
        }
    }
}
