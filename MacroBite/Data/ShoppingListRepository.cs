using MacroBite.Models;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging;

namespace MacroBite.Data
{
    public class ShoppingListRepository
    {
        private bool _hasBeenInitialized = false;
        private readonly ILogger _logger;

        public ShoppingListRepository(ILogger<ShoppingListRepository> logger)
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
            CREATE TABLE IF NOT EXISTS ShoppingListItem (
                ID INTEGER PRIMARY KEY AUTOINCREMENT,
                UserID INTEGER NOT NULL,
                RecipeID INTEGER NOT NULL DEFAULT 0,
                RecipeName TEXT NOT NULL DEFAULT '',
                Title TEXT NOT NULL,
                IsChecked INTEGER NOT NULL DEFAULT 0
            );";
                await cmd.ExecuteNonQueryAsync();
            }
            catch (Exception e)
            {
                _logger.LogError(e, "Error creating ShoppingListItem table");
                throw;
            }

            _hasBeenInitialized = true;
        }

        public async Task<List<ShoppingListItem>> ListByUserAsync(int userId)
        {
            await Init();
            await using var connection = new SqliteConnection(Constants.DatabasePath);
            await connection.OpenAsync();

            var cmd = connection.CreateCommand();
            cmd.CommandText = @"
                SELECT ID, UserID, RecipeID, RecipeName, Title, IsChecked
                FROM ShoppingListItem
                WHERE UserID = @userId
                ORDER BY IsChecked ASC, ID DESC";
            cmd.Parameters.AddWithValue("@userId", userId);

            var items = new List<ShoppingListItem>();
            await using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                items.Add(new ShoppingListItem
                {
                    ID = reader.GetInt32(0),
                    UserID = reader.GetInt32(1),
                    RecipeID = reader.GetInt32(2),
                    RecipeName = reader.GetString(3),
                    Title = reader.GetString(4),
                    IsChecked = reader.GetBoolean(5)
                });
            }

            return items;
        }

        public async Task<int> AddItemAsync(ShoppingListItem item)
        {
            await Init();
            await using var connection = new SqliteConnection(Constants.DatabasePath);
            await connection.OpenAsync();

            var cmd = connection.CreateCommand();
            cmd.CommandText = @"
                INSERT INTO ShoppingListItem (UserID, RecipeID, RecipeName, Title, IsChecked)
                VALUES (@userId, @recipeId, @recipeName, @title, @isChecked);";
            cmd.Parameters.AddWithValue("@userId", item.UserID);
            cmd.Parameters.AddWithValue("@recipeId", item.RecipeID);
            cmd.Parameters.AddWithValue("@recipeName", item.RecipeName ?? string.Empty);
            cmd.Parameters.AddWithValue("@title", item.Title.Trim());
            cmd.Parameters.AddWithValue("@isChecked", item.IsChecked ? 1 : 0);

            var result = await cmd.ExecuteNonQueryAsync();

            var idCmd = connection.CreateCommand();
            idCmd.CommandText = "SELECT last_insert_rowid()";
            item.ID = Convert.ToInt32(await idCmd.ExecuteScalarAsync());

            return result;
        }

        public async Task<int> AddRecipeIngredientsAsync(int userId, Recipe recipe)
        {
            var ingredients = recipe.Items.Where(i => !i.IsStep && !string.IsNullOrWhiteSpace(i.Title)).ToList();
            if (ingredients.Count == 0)
                return 0;

            await Init();
            await using var connection = new SqliteConnection(Constants.DatabasePath);
            await connection.OpenAsync();

            int added = 0;
            foreach (var ing in ingredients)
            {
                var cmd = connection.CreateCommand();
                cmd.CommandText = @"
                    INSERT INTO ShoppingListItem (UserID, RecipeID, RecipeName, Title, IsChecked)
                    VALUES (@userId, @recipeId, @recipeName, @title, 0);";
                cmd.Parameters.AddWithValue("@userId", userId);
                cmd.Parameters.AddWithValue("@recipeId", recipe.ID);
                cmd.Parameters.AddWithValue("@recipeName", recipe.Name);
                cmd.Parameters.AddWithValue("@title", ing.Title.Trim());
                await cmd.ExecuteNonQueryAsync();
                added++;
            }

            return added;
        }

        public async Task UpdateCheckedAsync(int id, bool isChecked)
        {
            await Init();
            await using var connection = new SqliteConnection(Constants.DatabasePath);
            await connection.OpenAsync();

            var cmd = connection.CreateCommand();
            cmd.CommandText = "UPDATE ShoppingListItem SET IsChecked = @checked WHERE ID = @id";
            cmd.Parameters.AddWithValue("@checked", isChecked ? 1 : 0);
            cmd.Parameters.AddWithValue("@id", id);
            await cmd.ExecuteNonQueryAsync();
        }

        public async Task DeleteAsync(int id)
        {
            await Init();
            await using var connection = new SqliteConnection(Constants.DatabasePath);
            await connection.OpenAsync();

            var cmd = connection.CreateCommand();
            cmd.CommandText = "DELETE FROM ShoppingListItem WHERE ID = @id";
            cmd.Parameters.AddWithValue("@id", id);
            await cmd.ExecuteNonQueryAsync();
        }

        public async Task ClearCheckedAsync(int userId)
        {
            await Init();
            await using var connection = new SqliteConnection(Constants.DatabasePath);
            await connection.OpenAsync();

            var cmd = connection.CreateCommand();
            cmd.CommandText = "DELETE FROM ShoppingListItem WHERE UserID = @userId AND IsChecked = 1";
            cmd.Parameters.AddWithValue("@userId", userId);
            await cmd.ExecuteNonQueryAsync();
        }

        public async Task ClearAllForUserAsync(int userId)
        {
            await Init();
            await using var connection = new SqliteConnection(Constants.DatabasePath);
            await connection.OpenAsync();

            var cmd = connection.CreateCommand();
            cmd.CommandText = "DELETE FROM ShoppingListItem WHERE UserID = @userId";
            cmd.Parameters.AddWithValue("@userId", userId);
            await cmd.ExecuteNonQueryAsync();
        }

        public async Task DropTableAsync()
        {
            await using var connection = new SqliteConnection(Constants.DatabasePath);
            await connection.OpenAsync();

            var cmd = connection.CreateCommand();
            cmd.CommandText = "DROP TABLE IF EXISTS ShoppingListItem;";
            await cmd.ExecuteNonQueryAsync();
            _hasBeenInitialized = false;
        }
    }
}
