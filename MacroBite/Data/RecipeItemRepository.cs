using MacroBite.Models;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging;

namespace MacroBite.Data
{
    /// <summary>
    /// Repository class for managing recipe items (ingredients and cooking steps) in the database.
    /// </summary>
    public class RecipeItemRepository
    {
        private bool _hasBeenInitialized = false;
        private readonly ILogger _logger;

        public RecipeItemRepository(ILogger<RecipeItemRepository> logger)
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
            CREATE TABLE IF NOT EXISTS RecipeItem (
                ID INTEGER PRIMARY KEY AUTOINCREMENT,
                Title TEXT NOT NULL,
                IsCompleted INTEGER NOT NULL,
                IsStep INTEGER NOT NULL DEFAULT 0,
                RecipeID INTEGER NOT NULL
            );";
                await createTableCmd.ExecuteNonQueryAsync();
            }
            catch (Exception e)
            {
                _logger.LogError(e, "Error creating RecipeItem table");
                throw;
            }

            _hasBeenInitialized = true;
        }

        public async Task<List<RecipeItem>> ListAsync()
        {
            await Init();
            await using var connection = new SqliteConnection(Constants.DatabasePath);
            await connection.OpenAsync();

            var selectCmd = connection.CreateCommand();
            selectCmd.CommandText = "SELECT ID, Title, IsCompleted, IsStep, RecipeID FROM RecipeItem";
            var items = new List<RecipeItem>();

            await using var reader = await selectCmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                items.Add(new RecipeItem
                {
                    ID = reader.GetInt32(0),
                    Title = reader.GetString(1),
                    IsCompleted = reader.GetBoolean(2),
                    IsStep = reader.GetBoolean(3),
                    RecipeID = reader.GetInt32(4)
                });
            }

            return items;
        }

        public async Task<List<RecipeItem>> ListAsync(int recipeId)
        {
            await Init();
            await using var connection = new SqliteConnection(Constants.DatabasePath);
            await connection.OpenAsync();

            var selectCmd = connection.CreateCommand();
            selectCmd.CommandText = "SELECT ID, Title, IsCompleted, IsStep, RecipeID FROM RecipeItem WHERE RecipeID = @recipeId";
            selectCmd.Parameters.AddWithValue("@recipeId", recipeId);
            var items = new List<RecipeItem>();

            await using var reader = await selectCmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                items.Add(new RecipeItem
                {
                    ID = reader.GetInt32(0),
                    Title = reader.GetString(1),
                    IsCompleted = reader.GetBoolean(2),
                    IsStep = reader.GetBoolean(3),
                    RecipeID = reader.GetInt32(4)
                });
            }

            return items;
        }

        public async Task<RecipeItem?> GetAsync(int id)
        {
            await Init();
            await using var connection = new SqliteConnection(Constants.DatabasePath);
            await connection.OpenAsync();

            var selectCmd = connection.CreateCommand();
            selectCmd.CommandText = "SELECT ID, Title, IsCompleted, IsStep, RecipeID FROM RecipeItem WHERE ID = @id";
            selectCmd.Parameters.AddWithValue("@id", id);

            await using var reader = await selectCmd.ExecuteReaderAsync();
            if (await reader.ReadAsync())
            {
                return new RecipeItem
                {
                    ID = reader.GetInt32(0),
                    Title = reader.GetString(1),
                    IsCompleted = reader.GetBoolean(2),
                    IsStep = reader.GetBoolean(3),
                    RecipeID = reader.GetInt32(4)
                };
            }

            return null;
        }

        public async Task<int> SaveItemAsync(RecipeItem item)
        {
            await Init();
            await using var connection = new SqliteConnection(Constants.DatabasePath);
            await connection.OpenAsync();

            var command = connection.CreateCommand();
            if (item.ID != 0)
            {
                command.CommandText = "UPDATE RecipeItem SET Title = @title, IsCompleted = @isCompleted, IsStep = @isStep, RecipeID = @recipeId WHERE ID = @id";
                command.Parameters.AddWithValue("@id", item.ID);
            }
            else
            {
                command.CommandText = "INSERT INTO RecipeItem (Title, IsCompleted, IsStep, RecipeID) VALUES (@title, @isCompleted, @isStep, @recipeId)";
            }

            command.Parameters.AddWithValue("@title", item.Title);
            command.Parameters.AddWithValue("@isCompleted", item.IsCompleted ? 1 : 0);
            command.Parameters.AddWithValue("@isStep", item.IsStep ? 1 : 0);
            command.Parameters.AddWithValue("@recipeId", item.RecipeID);

            var result = await command.ExecuteNonQueryAsync();

            if (item.ID == 0)
            {
                var idCmd = connection.CreateCommand();
                idCmd.CommandText = "SELECT last_insert_rowid()";
                item.ID = Convert.ToInt32(await idCmd.ExecuteScalarAsync());
            }

            return result;
        }

        public async Task<int> DeleteItemAsync(RecipeItem item)
        {
            await Init();
            await using var connection = new SqliteConnection(Constants.DatabasePath);
            await connection.OpenAsync();

            var command = connection.CreateCommand();
            command.CommandText = "DELETE FROM RecipeItem WHERE ID = @id";
            command.Parameters.AddWithValue("@id", item.ID);

            return await command.ExecuteNonQueryAsync();
        }

        public async Task DropTableAsync()
        {
            await using var connection = new SqliteConnection(Constants.DatabasePath);
            await connection.OpenAsync();

            var command = connection.CreateCommand();
            command.CommandText = "DROP TABLE IF EXISTS RecipeItem;";
            await command.ExecuteNonQueryAsync();
            _hasBeenInitialized = false;
        }
    }
}
