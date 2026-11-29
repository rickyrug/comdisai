using ComdisAI.Models;

namespace ComdisAI.ViewModels.Taxes;

public sealed class TaxesIndexViewModel
{
    public IReadOnlyList<Tax> Taxes { get; set; } = [];
    public IReadOnlyDictionary<string, string> UserNames { get; set; } = new Dictionary<string, string>();
}
