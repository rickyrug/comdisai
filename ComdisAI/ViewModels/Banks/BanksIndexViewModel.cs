using ComdisAI.Models;

namespace ComdisAI.ViewModels.Banks;

public sealed class BanksIndexViewModel
{
    public IReadOnlyList<Bank> Banks { get; set; } = [];
    public IReadOnlyDictionary<string, string> UserNames { get; set; } = new Dictionary<string, string>();
}
