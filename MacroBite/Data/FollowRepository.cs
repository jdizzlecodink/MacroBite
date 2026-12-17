using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging;

namespace MacroBite.Data
{
    public class FollowRepository
    {
        private bool _hasBeenInitialized = false;
        private readonly ILogger _logger;

        public FollowRepository(ILogger<FollowRepository> logger)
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
            CREATE TABLE IF NOT EXISTS UserFollow (
                FollowerUserID INTEGER NOT NULL,
                FollowingUserID INTEGER NOT NULL,
                CreatedAt TEXT NOT NULL,
                PRIMARY KEY (FollowerUserID, FollowingUserID)
            );";
                await cmd.ExecuteNonQueryAsync();
            }
            catch (Exception e)
            {
                _logger.LogError(e, "Error creating UserFollow table");
                throw;
            }

            _hasBeenInitialized = true;
        }

        public async Task<bool> IsFollowingAsync(int followerUserId, int followingUserId)
        {
            await Init();
            await using var connection = new SqliteConnection(Constants.DatabasePath);
            await connection.OpenAsync();

            var cmd = connection.CreateCommand();
            cmd.CommandText = "SELECT COUNT(*) FROM UserFollow WHERE FollowerUserID = @f AND FollowingUserID = @t";
            cmd.Parameters.AddWithValue("@f", followerUserId);
            cmd.Parameters.AddWithValue("@t", followingUserId);
            return Convert.ToInt32(await cmd.ExecuteScalarAsync()) > 0;
        }

        public async Task FollowAsync(int followerUserId, int followingUserId)
        {
            if (followerUserId <= 0 || followingUserId <= 0 || followerUserId == followingUserId)
                return;

            await Init();
            await using var connection = new SqliteConnection(Constants.DatabasePath);
            await connection.OpenAsync();

            var cmd = connection.CreateCommand();
            cmd.CommandText = @"
                INSERT OR IGNORE INTO UserFollow (FollowerUserID, FollowingUserID, CreatedAt)
                VALUES (@f, @t, @created)";
            cmd.Parameters.AddWithValue("@f", followerUserId);
            cmd.Parameters.AddWithValue("@t", followingUserId);
            cmd.Parameters.AddWithValue("@created", DateTime.UtcNow.ToString("yyyy-MM-dd"));
            await cmd.ExecuteNonQueryAsync();
        }

        public async Task UnfollowAsync(int followerUserId, int followingUserId)
        {
            await Init();
            await using var connection = new SqliteConnection(Constants.DatabasePath);
            await connection.OpenAsync();

            var cmd = connection.CreateCommand();
            cmd.CommandText = "DELETE FROM UserFollow WHERE FollowerUserID = @f AND FollowingUserID = @t";
            cmd.Parameters.AddWithValue("@f", followerUserId);
            cmd.Parameters.AddWithValue("@t", followingUserId);
            await cmd.ExecuteNonQueryAsync();
        }

        public async Task<HashSet<int>> GetFollowingIdsAsync(int followerUserId)
        {
            await Init();
            await using var connection = new SqliteConnection(Constants.DatabasePath);
            await connection.OpenAsync();

            var cmd = connection.CreateCommand();
            cmd.CommandText = "SELECT FollowingUserID FROM UserFollow WHERE FollowerUserID = @f";
            cmd.Parameters.AddWithValue("@f", followerUserId);

            var ids = new HashSet<int>();
            await using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
                ids.Add(reader.GetInt32(0));

            return ids;
        }

        public async Task<int> GetFollowerCountAsync(int userId)
        {
            await Init();
            await using var connection = new SqliteConnection(Constants.DatabasePath);
            await connection.OpenAsync();

            var cmd = connection.CreateCommand();
            cmd.CommandText = "SELECT COUNT(*) FROM UserFollow WHERE FollowingUserID = @u";
            cmd.Parameters.AddWithValue("@u", userId);
            return Convert.ToInt32(await cmd.ExecuteScalarAsync());
        }

        public async Task<int> GetFollowingCountAsync(int userId)
        {
            await Init();
            await using var connection = new SqliteConnection(Constants.DatabasePath);
            await connection.OpenAsync();

            var cmd = connection.CreateCommand();
            cmd.CommandText = "SELECT COUNT(*) FROM UserFollow WHERE FollowerUserID = @u";
            cmd.Parameters.AddWithValue("@u", userId);
            return Convert.ToInt32(await cmd.ExecuteScalarAsync());
        }

        public async Task<Dictionary<int, int>> GetAllFollowerCountsAsync()
        {
            await Init();
            await using var connection = new SqliteConnection(Constants.DatabasePath);
            await connection.OpenAsync();

            var cmd = connection.CreateCommand();
            cmd.CommandText = "SELECT FollowingUserID, COUNT(*) FROM UserFollow GROUP BY FollowingUserID";
            var map = new Dictionary<int, int>();
            await using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
                map[reader.GetInt32(0)] = reader.GetInt32(1);

            return map;
        }

        public async Task DeleteByUserAsync(int userId)
        {
            await Init();
            await using var connection = new SqliteConnection(Constants.DatabasePath);
            await connection.OpenAsync();

            var cmd = connection.CreateCommand();
            cmd.CommandText = "DELETE FROM UserFollow WHERE FollowerUserID = @u OR FollowingUserID = @u";
            cmd.Parameters.AddWithValue("@u", userId);
            await cmd.ExecuteNonQueryAsync();
        }
    }
}
