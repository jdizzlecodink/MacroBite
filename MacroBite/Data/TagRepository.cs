using MacroBite.Models;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging;

namespace MacroBite.Data
{
    /// <summary>
    /// Repository class for managing dietary tags in the database.
    /// </summary>
    public class TagRepository
    {
        private bool _hasBeenInitialized = false;
        private readonly ILogger _logger;

        public TagRepository(ILogger<TagRepository> logger)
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
                var createTableCmd = connection.CreateCommand();
                createTableCmd.CommandText = @"
            CREATE TABLE IF NOT EXISTS Tag (
                ID INTEGER PRIMARY KEY AUTOINCREMENT,
                Title TEXT NOT NULL,
                Color TEXT NOT NULL
            );";
                await createTableCmd.ExecuteNonQueryAsync();

                createTableCmd.CommandText = @"
            CREATE TABLE IF NOT EXISTS RecipesTags (
                RecipeID INTEGER NOT NULL,
                TagID INTEGER NOT NULL,
                PRIMARY KEY(RecipeID, TagID)
            );";
                await createTableCmd.ExecuteNonQueryAsync();
            }
            catch (Exception e)
            {
                _logger.LogError(e, "Error creating Tag/RecipesTags tables");
                throw;
            }

            _hasBeenInitialized = true;
        }

        public async Task<List<Tag>> ListAsync()
        {
            await Init();
            await using var connection = new SqliteConnection(Constants.DatabasePath);
            await connection.OpenAsync();

            var selectCmd = connection.CreateCommand();
            selectCmd.CommandText = "SELECT * FROM Tag";
            var tags = new List<Tag>();

            await using var reader = await selectCmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                tags.Add(new Tag
                {
                    ID = reader.GetInt32(0),
                    Title = reader.GetString(1),
                    Color = reader.GetString(2)
                });
            }

            return tags;
        }

        public async Task<List<Tag>> ListAsync(int recipeID)
        {
            await Init();
            await using var connection = new SqliteConnection(Constants.DatabasePath);
            await connection.OpenAsync();

            var selectCmd = connection.CreateCommand();
            selectCmd.CommandText = @"
                SELECT t.ID, t.Title, t.Color 
                FROM Tag t 
                JOIN RecipesTags rt ON t.ID = rt.TagID 
                WHERE rt.RecipeID = @recipeID";
            selectCmd.Parameters.AddWithValue("@recipeID", recipeID);
            var tags = new List<Tag>();

            await using var reader = await selectCmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                tags.Add(new Tag
                {
                    ID = reader.GetInt32(0),
                    Title = reader.GetString(1),
                    Color = reader.GetString(2)
                });
            }

            return tags;
        }

        public async Task<Tag?> GetAsync(int id)
        {
            await Init();
            await using var connection = new SqliteConnection(Constants.DatabasePath);
            await connection.OpenAsync();

            var selectCmd = connection.CreateCommand();
            selectCmd.CommandText = "SELECT * FROM Tag WHERE ID = @id";
            selectCmd.Parameters.AddWithValue("@id", id);

            await using var reader = await selectCmd.ExecuteReaderAsync();
            if (await reader.ReadAsync())
            {
                return new Tag
                {
                    ID = reader.GetInt32(0),
                    Title = reader.GetString(1),
                    Color = reader.GetString(2)
                };
            }

            return null;
        }

        public async Task<Tag?> GetByTitleAsync(string title)
        {
            await Init();
            await using var connection = new SqliteConnection(Constants.DatabasePath);
            await connection.OpenAsync();

            var selectCmd = connection.CreateCommand();
            selectCmd.CommandText = "SELECT * FROM Tag WHERE LOWER(Title) = LOWER(@title) LIMIT 1";
            selectCmd.Parameters.AddWithValue("@title", title);

            await using var reader = await selectCmd.ExecuteReaderAsync();
            if (await reader.ReadAsync())
            {
                return new Tag
                {
                    ID = reader.GetInt32(0),
                    Title = reader.GetString(1),
                    Color = reader.GetString(2)
                };
            }

            return null;
        }

        public async Task<int> SaveItemAsync(Tag tag)
        {
            await Init();
            await using var connection = new SqliteConnection(Constants.DatabasePath);
            await connection.OpenAsync();

            var command = connection.CreateCommand();
            if (tag.ID != 0)
            {
                command.CommandText = "UPDATE Tag SET Title = @title, Color = @color WHERE ID = @id";
                command.Parameters.AddWithValue("@id", tag.ID);
            }
            else
            {
                command.CommandText = "INSERT INTO Tag (Title, Color) VALUES (@title, @color)";
            }

            command.Parameters.AddWithValue("@title", tag.Title);
            command.Parameters.AddWithValue("@color", tag.Color);

            var result = await command.ExecuteNonQueryAsync();

            if (tag.ID == 0)
            {
                var idCmd = connection.CreateCommand();
                idCmd.CommandText = "SELECT last_insert_rowid()";
                tag.ID = Convert.ToInt32(await idCmd.ExecuteScalarAsync());
            }

            return result;
        }

        public async Task<int> SaveItemAsync(Tag tag, int recipeID)
        {
            await SaveItemAsync(tag);

            await using var connection = new SqliteConnection(Constants.DatabasePath);
            await connection.OpenAsync();

            var command = connection.CreateCommand();
            command.CommandText = "INSERT OR IGNORE INTO RecipesTags (RecipeID, TagID) VALUES (@recipeID, @tagID)";
            command.Parameters.AddWithValue("@recipeID", recipeID);
            command.Parameters.AddWithValue("@tagID", tag.ID);

            return await command.ExecuteNonQueryAsync();
        }

        public async Task<int> DeleteItemAsync(Tag tag, int recipeID)
        {
            await Init();
            await using var connection = new SqliteConnection(Constants.DatabasePath);
            await connection.OpenAsync();

            var deleteMapCmd = connection.CreateCommand();
            deleteMapCmd.CommandText = "DELETE FROM RecipesTags WHERE RecipeID = @recipeID AND TagID = @tagID";
            deleteMapCmd.Parameters.AddWithValue("@recipeID", recipeID);
            deleteMapCmd.Parameters.AddWithValue("@tagID", tag.ID);

            return await deleteMapCmd.ExecuteNonQueryAsync();
        }

        public async Task<int> DeleteItemAsync(Tag tag)
        {
            await Init();
            await using var connection = new SqliteConnection(Constants.DatabasePath);
            await connection.OpenAsync();

            var deleteMapCmd = connection.CreateCommand();
            deleteMapCmd.CommandText = "DELETE FROM RecipesTags WHERE TagID = @id";
            deleteMapCmd.Parameters.AddWithValue("@id", tag.ID);
            await deleteMapCmd.ExecuteNonQueryAsync();

            var command = connection.CreateCommand();
            command.CommandText = "DELETE FROM Tag WHERE ID = @id";
            command.Parameters.AddWithValue("@id", tag.ID);

            return await command.ExecuteNonQueryAsync();
        }

        public async Task DropTableAsync()
        {
            await using var connection = new SqliteConnection(Constants.DatabasePath);
            await connection.OpenAsync();

            var command = connection.CreateCommand();
            command.CommandText = "DROP TABLE IF EXISTS Tag; DROP TABLE IF EXISTS RecipesTags;";
            await command.ExecuteNonQueryAsync();
            _hasBeenInitialized = false;
        }
    }
}
