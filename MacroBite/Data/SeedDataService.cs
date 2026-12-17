using System.Text.Json;
using MacroBite.Models;
using Microsoft.Extensions.Logging;

namespace MacroBite.Data
{
    public class SeedDataService
    {
        private readonly RecipeRepository _recipeRepository;
        private readonly RecipeItemRepository _recipeItemRepository;
        private readonly TagRepository _tagRepository;
        private readonly CategoryRepository _categoryRepository;
        private readonly string _seedDataFilePath = "SeedData.json";
        private readonly ILogger<SeedDataService> _logger;

        public SeedDataService(
            RecipeRepository recipeRepository,
            RecipeItemRepository recipeItemRepository,
            TagRepository tagRepository,
            CategoryRepository categoryRepository,
            ILogger<SeedDataService> logger)
        {
            _recipeRepository = recipeRepository;
            _recipeItemRepository = recipeItemRepository;
            _tagRepository = tagRepository;
            _categoryRepository = categoryRepository;
            _logger = logger;
        }

        public async Task LoadSeedDataAsync()
        {
            await ClearTablesAsync();

            await using Stream templateStream = await FileSystem.OpenAppPackageFileAsync(_seedDataFilePath);

            RecipesJson? payload = null;
            try
            {
                payload = JsonSerializer.Deserialize(templateStream, JsonContext.Default.RecipesJson);
            }
            catch (Exception e)
            {
                _logger.LogError(e, "Error deserializing seed data");
            }

            try
            {
                if (payload is not null)
                {
                    foreach (var recipe in payload.Recipes)
                    {
                        if (recipe is null)
                        {
                            continue;
                        }

                        if (recipe.Category is not null)
                        {
                            var existingCategory = await _categoryRepository.GetByTitleAsync(recipe.Category.Title);
                            if (existingCategory is not null)
                            {
                                recipe.Category = existingCategory;
                                recipe.CategoryID = existingCategory.ID;
                            }
                            else
                            {
                                await _categoryRepository.SaveItemAsync(recipe.Category);
                                recipe.CategoryID = recipe.Category.ID;
                            }
                        }

                        await _recipeRepository.SaveItemAsync(recipe);

                        if (recipe.Items is not null)
                        {
                            foreach (var item in recipe.Items)
                            {
                                item.RecipeID = recipe.ID;
                                await _recipeItemRepository.SaveItemAsync(item);
                            }
                        }

                        if (recipe.Tags is not null)
                        {
                            foreach (var tag in recipe.Tags)
                            {
                                var existingTag = await _tagRepository.GetByTitleAsync(tag.Title);
                                var tagToLink = existingTag ?? tag;
                                await _tagRepository.SaveItemAsync(tagToLink, recipe.ID);
                            }
                        }
                    }
                }
            }
            catch (Exception e)
            {
                _logger.LogError(e, "Error saving seed data");
                throw;
            }
        }

        private async Task ClearTablesAsync()
        {
            try
            {
                await _recipeItemRepository.DropTableAsync();
                await _tagRepository.DropTableAsync();
                await _recipeRepository.DropTableAsync();
                await _categoryRepository.DropTableAsync();
            }
            catch (Exception e)
            {
                _logger.LogError(e, "Error clearing tables");
            }
        }
    }
}
