using MacroBite.Models;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging;

namespace MacroBite.Data
{
    public class RecipeRepository
    {
        private bool _hasBeenInitialized = false;
        private readonly ILogger _logger;
        private readonly RecipeItemRepository _recipeItemRepository;
        private readonly TagRepository _tagRepository;
        private readonly CategoryRepository _categoryRepository;
        private readonly RatingRepository _ratingRepository;

        public RecipeRepository(
            RecipeItemRepository recipeItemRepository,
            TagRepository tagRepository,
            CategoryRepository categoryRepository,
            RatingRepository ratingRepository,
            ILogger<RecipeRepository> logger)
        {
            _recipeItemRepository = recipeItemRepository;
            _tagRepository = tagRepository;
            _categoryRepository = categoryRepository;
            _ratingRepository = ratingRepository;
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
            CREATE TABLE IF NOT EXISTS Recipe (
                ID INTEGER PRIMARY KEY AUTOINCREMENT,
                OwnerUserID INTEGER NOT NULL DEFAULT 0,
                Name TEXT NOT NULL,
                Description TEXT NOT NULL,
                Icon TEXT NOT NULL,
                ImagePath TEXT NOT NULL DEFAULT '',
                Author TEXT NOT NULL DEFAULT 'MacroBite Kitchen',
                PrepTimeMinutes INTEGER NOT NULL DEFAULT 10,
                CookTimeMinutes INTEGER NOT NULL DEFAULT 15,
                Servings INTEGER NOT NULL DEFAULT 2,
                Calories INTEGER NOT NULL DEFAULT 0,
                Protein INTEGER NOT NULL DEFAULT 0,
                Carbs INTEGER NOT NULL DEFAULT 0,
                Fat INTEGER NOT NULL DEFAULT 0,
                CategoryID INTEGER NOT NULL
            );";
                await createTableCmd.ExecuteNonQueryAsync();

                var createFavCmd = connection.CreateCommand();
                createFavCmd.CommandText = @"
            CREATE TABLE IF NOT EXISTS UserFavorite (
                UserID INTEGER NOT NULL,
                RecipeID INTEGER NOT NULL,
                PRIMARY KEY (UserID, RecipeID)
            );";
                await createFavCmd.ExecuteNonQueryAsync();
            }
            catch (Exception e)
            {
                _logger.LogError(e, "Error creating Recipe/UserFavorite tables");
                throw;
            }

            _hasBeenInitialized = true;
        }

        private static Recipe ReadRecipe(SqliteDataReader reader) => new()
        {
            ID = reader.GetInt32(0),
            OwnerUserID = reader.GetInt32(1),
            Name = reader.GetString(2),
            Description = reader.GetString(3),
            Icon = reader.GetString(4),
            ImagePath = reader.GetString(5),
            Author = reader.GetString(6),
            PrepTimeMinutes = reader.GetInt32(7),
            CookTimeMinutes = reader.GetInt32(8),
            Servings = reader.GetInt32(9),
            Calories = reader.GetInt32(10),
            Protein = reader.GetInt32(11),
            Carbs = reader.GetInt32(12),
            Fat = reader.GetInt32(13),
            CategoryID = reader.GetInt32(14)
        };

        private async Task HydrateRecipesAsync(List<Recipe> recipes, int currentUserId)
        {
            if (recipes.Count == 0)
                return;

            var categories = (await _categoryRepository.ListAsync()).ToDictionary(c => c.ID);
            var ratingSummaries = await _ratingRepository.GetAllSummariesAsync();
            var (userFavorites, likeCounts) = await GetFavoriteMetadataAsync(currentUserId);

            foreach (var recipe in recipes)
            {
                if (categories.TryGetValue(recipe.CategoryID, out var category))
                    recipe.Category = category;

                if (ratingSummaries.TryGetValue(recipe.ID, out var ratingSummary))
                {
                    recipe.AverageRating = ratingSummary.Average;
                    recipe.RatingCount = ratingSummary.Count;
                }

                recipe.IsFavorite = userFavorites.Contains(recipe.ID);
                recipe.LikeCount = likeCounts.TryGetValue(recipe.ID, out var likes) ? likes : 0;
                recipe.Tags = await _tagRepository.ListAsync(recipe.ID);
                recipe.Items = await _recipeItemRepository.ListAsync(recipe.ID);
            }
        }

        private async Task<(HashSet<int> UserFavorites, Dictionary<int, int> LikeCounts)> GetFavoriteMetadataAsync(int currentUserId)
        {
            await Init();
            await using var connection = new SqliteConnection(Constants.DatabasePath);
            await connection.OpenAsync();

            var userFavorites = new HashSet<int>();
            if (currentUserId > 0)
            {
                var userFavCmd = connection.CreateCommand();
                userFavCmd.CommandText = "SELECT RecipeID FROM UserFavorite WHERE UserID = @userId";
                userFavCmd.Parameters.AddWithValue("@userId", currentUserId);
                await using var favReader = await userFavCmd.ExecuteReaderAsync();
                while (await favReader.ReadAsync())
                    userFavorites.Add(favReader.GetInt32(0));
            }

            var likeCounts = new Dictionary<int, int>();
            var countCmd = connection.CreateCommand();
            countCmd.CommandText = "SELECT RecipeID, COUNT(*) FROM UserFavorite GROUP BY RecipeID";
            await using var countReader = await countCmd.ExecuteReaderAsync();
            while (await countReader.ReadAsync())
                likeCounts[countReader.GetInt32(0)] = countReader.GetInt32(1);

            return (userFavorites, likeCounts);
        }

        public async Task<List<Recipe>> ListAsync(int currentUserId = 0)
        {
            await Init();
            await using var connection = new SqliteConnection(Constants.DatabasePath);
            await connection.OpenAsync();

            var selectCmd = connection.CreateCommand();
            selectCmd.CommandText = @"
                SELECT ID, OwnerUserID, Name, Description, Icon, ImagePath, Author, PrepTimeMinutes, CookTimeMinutes,
                       Servings, Calories, Protein, Carbs, Fat, CategoryID
                FROM Recipe
                ORDER BY ID DESC";
            var recipes = new List<Recipe>();

            await using var reader = await selectCmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
                recipes.Add(ReadRecipe(reader));

            await HydrateRecipesAsync(recipes, currentUserId);
            return recipes;
        }

        public async Task<Recipe?> GetAsync(int id, int currentUserId = 0)
        {
            await Init();
            await using var connection = new SqliteConnection(Constants.DatabasePath);
            await connection.OpenAsync();

            var selectCmd = connection.CreateCommand();
            selectCmd.CommandText = @"
                SELECT ID, OwnerUserID, Name, Description, Icon, ImagePath, Author, PrepTimeMinutes, CookTimeMinutes,
                       Servings, Calories, Protein, Carbs, Fat, CategoryID
                FROM Recipe WHERE ID = @id";
            selectCmd.Parameters.AddWithValue("@id", id);

            Recipe? recipe = null;
            await using var reader = await selectCmd.ExecuteReaderAsync();
            if (await reader.ReadAsync())
                recipe = ReadRecipe(reader);

            if (recipe is not null)
                await HydrateRecipesAsync([recipe], currentUserId);

            return recipe;
        }

        public async Task<int> SaveItemAsync(Recipe recipe)
        {
            await Init();
            await using var connection = new SqliteConnection(Constants.DatabasePath);
            await connection.OpenAsync();

            var command = connection.CreateCommand();
            if (recipe.ID != 0)
            {
                command.CommandText = @"
                    UPDATE Recipe
                    SET OwnerUserID = @ownerUserId,
                        Name = @name,
                        Description = @description,
                        Icon = @icon,
                        ImagePath = @imagePath,
                        Author = @author,
                        PrepTimeMinutes = @prepTime,
                        CookTimeMinutes = @cookTime,
                        Servings = @servings,
                        Calories = @calories,
                        Protein = @protein,
                        Carbs = @carbs,
                        Fat = @fat,
                        CategoryID = @categoryId
                    WHERE ID = @id";
                command.Parameters.AddWithValue("@id", recipe.ID);
            }
            else
            {
                command.CommandText = @"
                    INSERT INTO Recipe
                        (OwnerUserID, Name, Description, Icon, ImagePath, Author, PrepTimeMinutes, CookTimeMinutes,
                         Servings, Calories, Protein, Carbs, Fat, CategoryID)
                    VALUES
                        (@ownerUserId, @name, @description, @icon, @imagePath, @author, @prepTime, @cookTime,
                         @servings, @calories, @protein, @carbs, @fat, @categoryId)";
            }

            command.Parameters.AddWithValue("@ownerUserId", recipe.OwnerUserID);
            command.Parameters.AddWithValue("@name", recipe.Name);
            command.Parameters.AddWithValue("@description", recipe.Description);
            command.Parameters.AddWithValue("@icon", recipe.Icon);
            command.Parameters.AddWithValue("@imagePath", recipe.ImagePath ?? string.Empty);
            command.Parameters.AddWithValue("@author", string.IsNullOrWhiteSpace(recipe.Author) ? "MacroBite Kitchen" : recipe.Author);
            command.Parameters.AddWithValue("@prepTime", recipe.PrepTimeMinutes);
            command.Parameters.AddWithValue("@cookTime", recipe.CookTimeMinutes);
            command.Parameters.AddWithValue("@servings", Math.Max(1, recipe.Servings));
            command.Parameters.AddWithValue("@calories", recipe.Calories);
            command.Parameters.AddWithValue("@protein", recipe.Protein);
            command.Parameters.AddWithValue("@carbs", recipe.Carbs);
            command.Parameters.AddWithValue("@fat", recipe.Fat);
            command.Parameters.AddWithValue("@categoryId", recipe.CategoryID);

            var result = await command.ExecuteNonQueryAsync();

            if (recipe.ID == 0)
            {
                var idCmd = connection.CreateCommand();
                idCmd.CommandText = "SELECT last_insert_rowid()";
                recipe.ID = Convert.ToInt32(await idCmd.ExecuteScalarAsync());
            }

            return result;
        }

        public async Task<bool> ToggleFavoriteAsync(int userId, int recipeId)
        {
            await Init();
            await using var connection = new SqliteConnection(Constants.DatabasePath);
            await connection.OpenAsync();

            var checkCmd = connection.CreateCommand();
            checkCmd.CommandText = "SELECT COUNT(*) FROM UserFavorite WHERE UserID = @u AND RecipeID = @r";
            checkCmd.Parameters.AddWithValue("@u", userId);
            checkCmd.Parameters.AddWithValue("@r", recipeId);
            bool exists = Convert.ToInt32(await checkCmd.ExecuteScalarAsync()) > 0;

            var cmd = connection.CreateCommand();
            if (exists)
            {
                cmd.CommandText = "DELETE FROM UserFavorite WHERE UserID = @u AND RecipeID = @r";
            }
            else
            {
                cmd.CommandText = "INSERT OR IGNORE INTO UserFavorite (UserID, RecipeID) VALUES (@u, @r)";
            }
            cmd.Parameters.AddWithValue("@u", userId);
            cmd.Parameters.AddWithValue("@r", recipeId);
            await cmd.ExecuteNonQueryAsync();

            return !exists;
        }

        public async Task<int> DeleteItemAsync(Recipe recipe)
        {
            await Init();
            await using var connection = new SqliteConnection(Constants.DatabasePath);
            await connection.OpenAsync();

            var deleteItemsCmd = connection.CreateCommand();
            deleteItemsCmd.CommandText = "DELETE FROM RecipeItem WHERE RecipeID = @id";
            deleteItemsCmd.Parameters.AddWithValue("@id", recipe.ID);
            await deleteItemsCmd.ExecuteNonQueryAsync();

            var deleteTagMapCmd = connection.CreateCommand();
            deleteTagMapCmd.CommandText = "DELETE FROM RecipesTags WHERE RecipeID = @id";
            deleteTagMapCmd.Parameters.AddWithValue("@id", recipe.ID);
            await deleteTagMapCmd.ExecuteNonQueryAsync();

            var deleteFavCmd = connection.CreateCommand();
            deleteFavCmd.CommandText = "DELETE FROM UserFavorite WHERE RecipeID = @id";
            deleteFavCmd.Parameters.AddWithValue("@id", recipe.ID);
            await deleteFavCmd.ExecuteNonQueryAsync();

            await _ratingRepository.DeleteByRecipeAsync(recipe.ID);

            var command = connection.CreateCommand();
            command.CommandText = "DELETE FROM Recipe WHERE ID = @id";
            command.Parameters.AddWithValue("@id", recipe.ID);

            return await command.ExecuteNonQueryAsync();
        }

        public async Task DropTableAsync()
        {
            await using var connection = new SqliteConnection(Constants.DatabasePath);
            await connection.OpenAsync();

            var command = connection.CreateCommand();
            command.CommandText = "DROP TABLE IF EXISTS Recipe; DROP TABLE IF EXISTS UserFavorite;";
            await command.ExecuteNonQueryAsync();
            _hasBeenInitialized = false;
        }
    }
}
