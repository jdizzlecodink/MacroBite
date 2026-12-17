using MacroBite.Models;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging;

namespace MacroBite.Data
{
    public class RatingRepository
    {
        private bool _hasBeenInitialized = false;
        private readonly ILogger _logger;

        public RatingRepository(ILogger<RatingRepository> logger)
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
            CREATE TABLE IF NOT EXISTS RecipeRating (
                ID INTEGER PRIMARY KEY AUTOINCREMENT,
                RecipeID INTEGER NOT NULL,
                UserID INTEGER NOT NULL,
                UserDisplayName TEXT NOT NULL,
                Stars INTEGER NOT NULL,
                Comment TEXT NOT NULL DEFAULT '',
                CreatedAt TEXT NOT NULL,
                UNIQUE (RecipeID, UserID)
            );";
                await cmd.ExecuteNonQueryAsync();
            }
            catch (Exception e)
            {
                _logger.LogError(e, "Error creating RecipeRating table");
                throw;
            }

            _hasBeenInitialized = true;
        }

        public async Task<List<RecipeRating>> ListByRecipeAsync(int recipeId)
        {
            await Init();
            await using var connection = new SqliteConnection(Constants.DatabasePath);
            await connection.OpenAsync();

            var cmd = connection.CreateCommand();
            cmd.CommandText = @"
                SELECT ID, RecipeID, UserID, UserDisplayName, Stars, Comment, CreatedAt
                FROM RecipeRating
                WHERE RecipeID = @recipeId
                ORDER BY ID DESC";
            cmd.Parameters.AddWithValue("@recipeId", recipeId);

            var ratings = new List<RecipeRating>();
            await using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                ratings.Add(new RecipeRating
                {
                    ID = reader.GetInt32(0),
                    RecipeID = reader.GetInt32(1),
                    UserID = reader.GetInt32(2),
                    UserDisplayName = reader.GetString(3),
                    Stars = reader.GetInt32(4),
                    Comment = reader.GetString(5),
                    CreatedAt = reader.GetString(6)
                });
            }

            return ratings;
        }

        public async Task<RecipeRating?> GetUserRatingAsync(int recipeId, int userId)
        {
            await Init();
            await using var connection = new SqliteConnection(Constants.DatabasePath);
            await connection.OpenAsync();

            var cmd = connection.CreateCommand();
            cmd.CommandText = @"
                SELECT ID, RecipeID, UserID, UserDisplayName, Stars, Comment, CreatedAt
                FROM RecipeRating
                WHERE RecipeID = @recipeId AND UserID = @userId
                LIMIT 1";
            cmd.Parameters.AddWithValue("@recipeId", recipeId);
            cmd.Parameters.AddWithValue("@userId", userId);

            await using var reader = await cmd.ExecuteReaderAsync();
            if (await reader.ReadAsync())
            {
                return new RecipeRating
                {
                    ID = reader.GetInt32(0),
                    RecipeID = reader.GetInt32(1),
                    UserID = reader.GetInt32(2),
                    UserDisplayName = reader.GetString(3),
                    Stars = reader.GetInt32(4),
                    Comment = reader.GetString(5),
                    CreatedAt = reader.GetString(6)
                };
            }

            return null;
        }

        public async Task SaveRatingAsync(RecipeRating rating)
        {
            await Init();
            await using var connection = new SqliteConnection(Constants.DatabasePath);
            await connection.OpenAsync();

            var cmd = connection.CreateCommand();
            cmd.CommandText = @"
                INSERT INTO RecipeRating (RecipeID, UserID, UserDisplayName, Stars, Comment, CreatedAt)
                VALUES (@recipeId, @userId, @userName, @stars, @comment, @created)
                ON CONFLICT(RecipeID, UserID) DO UPDATE SET
                    UserDisplayName = excluded.UserDisplayName,
                    Stars = excluded.Stars,
                    Comment = excluded.Comment,
                    CreatedAt = excluded.CreatedAt;";
            cmd.Parameters.AddWithValue("@recipeId", rating.RecipeID);
            cmd.Parameters.AddWithValue("@userId", rating.UserID);
            cmd.Parameters.AddWithValue("@userName", rating.UserDisplayName);
            cmd.Parameters.AddWithValue("@stars", Math.Clamp(rating.Stars, 1, 5));
            cmd.Parameters.AddWithValue("@comment", rating.Comment ?? string.Empty);
            cmd.Parameters.AddWithValue("@created", DateTime.UtcNow.ToString("yyyy-MM-dd"));

            await cmd.ExecuteNonQueryAsync();
        }

        public async Task<Dictionary<int, (double Average, int Count)>> GetAllSummariesAsync()
        {
            await Init();
            await using var connection = new SqliteConnection(Constants.DatabasePath);
            await connection.OpenAsync();

            var cmd = connection.CreateCommand();
            cmd.CommandText = "SELECT RecipeID, AVG(CAST(Stars AS REAL)), COUNT(*) FROM RecipeRating GROUP BY RecipeID";

            var map = new Dictionary<int, (double Average, int Count)>();
            await using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                map[reader.GetInt32(0)] = (reader.GetDouble(1), reader.GetInt32(2));
            }

            return map;
        }

        public async Task DeleteByRecipeAsync(int recipeId)
        {
            await Init();
            await using var connection = new SqliteConnection(Constants.DatabasePath);
            await connection.OpenAsync();

            var cmd = connection.CreateCommand();
            cmd.CommandText = "DELETE FROM RecipeRating WHERE RecipeID = @recipeId";
            cmd.Parameters.AddWithValue("@recipeId", recipeId);
            await cmd.ExecuteNonQueryAsync();
        }

        public async Task DropTableAsync()
        {
            await using var connection = new SqliteConnection(Constants.DatabasePath);
            await connection.OpenAsync();

            var cmd = connection.CreateCommand();
            cmd.CommandText = "DROP TABLE IF EXISTS RecipeRating;";
            await cmd.ExecuteNonQueryAsync();
            _hasBeenInitialized = false;
        }
    }
}
