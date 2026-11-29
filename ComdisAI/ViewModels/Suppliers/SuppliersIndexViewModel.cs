using ComdisAI.Models;

namespace ComdisAI.ViewModels.Suppliers;

public sealed class SuppliersIndexViewModel
{
    public IReadOnlyList<Supplier> Suppliers { get; set; } = [];
    public IReadOnlyDictionary<string, string> UserNames { get; set; } = new Dictionary<string, string>();
    public IReadOnlyDictionary<int, string> BankNames { get; set; } = new Dictionary<int, string>();
}
