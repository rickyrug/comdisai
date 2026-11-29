using ComdisAI.Models;

namespace ComdisAI.ViewModels.Roles;

public sealed class RolesIndexViewModel
{
    public IReadOnlyList<Role> Roles { get; set; } = [];
    public IReadOnlyDictionary<string, string> UserNames { get; set; } = new Dictionary<string, string>();
}
