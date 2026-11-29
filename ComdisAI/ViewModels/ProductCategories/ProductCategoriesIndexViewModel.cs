using ComdisAI.Models;

namespace ComdisAI.ViewModels.ProductCategories;

public sealed class ProductCategoriesIndexViewModel
{
    public IReadOnlyList<ProductCategory> Categories { get; set; } = [];
    public IReadOnlyDictionary<string, string> UserNames { get; set; } = new Dictionary<string, string>();
}
