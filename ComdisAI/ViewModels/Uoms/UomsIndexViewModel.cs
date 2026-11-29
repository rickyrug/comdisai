using ComdisAI.Models;

namespace ComdisAI.ViewModels.Uoms;

public sealed class UomsIndexViewModel
{
    public IReadOnlyList<Uom> Uoms { get; set; } = [];
    public IReadOnlyDictionary<string, string> UserNames { get; set; } = new Dictionary<string, string>();
}
