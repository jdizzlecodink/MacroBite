using System.Text.Json.Serialization;
using MacroBite.Models;

namespace MacroBite.Data
{
    [JsonSerializable(typeof(RecipesJson))]
    [JsonSerializable(typeof(List<Category>))]
    [JsonSerializable(typeof(Category))]
    [JsonSerializable(typeof(List<Tag>))]
    [JsonSerializable(typeof(Tag))]
    [JsonSerializable(typeof(List<RecipeItem>))]
    [JsonSerializable(typeof(RecipeItem))]
    [JsonSerializable(typeof(List<Recipe>))]
    [JsonSerializable(typeof(Recipe))]
    public partial class JsonContext : JsonSerializerContext
    {
    }
}
