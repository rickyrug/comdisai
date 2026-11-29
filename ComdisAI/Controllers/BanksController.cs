using System.Globalization;
using ComdisAI.Data;
using ComdisAI.Authorization;
using ComdisAI.Models;
using ComdisAI.Repositories;
using ComdisAI.ViewModels.Banks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace ComdisAI.Controllers;

public class BanksController(IUnitOfWork unitOfWork, AppDbContext dbContext) : Controller
{
    [RequireAction(AuthorizationActionCodes.ViewBank)]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var banks = (await unitOfWork.Repository<Bank>().GetAllAsync(cancellationToken))
            .OrderBy(bank => bank.Name)
            .ToList();
        var actorIds = banks
            .SelectMany(bank => new[] { bank.CreatedBy, bank.UpdatedBy })
            .Select(actor => int.TryParse(actor, NumberStyles.None, CultureInfo.InvariantCulture, out var id)
                ? (int?)id : null)
            .Where(id => id.HasValue)
            .Select(id => id!.Value)
            .Distinct()
            .ToList();
        var users = await dbContext.Users
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(user => actorIds.Contains(user.Id))
            .Select(user => new { user.Id, user.Name, user.Surname })
            .ToListAsync(cancellationToken);

        return View(new BanksIndexViewModel
        {
            Banks = banks,
            UserNames = users.ToDictionary(
                user => user.Id.ToString(CultureInfo.InvariantCulture),
                user => $"{user.Name} {user.Surname}".Trim())
        });
    }

    [RequireAction(AuthorizationActionCodes.CreateBank)]
    public IActionResult Create() => View();

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequireAction(AuthorizationActionCodes.CreateBank)]
    public async Task<IActionResult> Create(
        [Bind("Name")] Bank bank,
        CancellationToken cancellationToken)
    {
        NormalizeAndValidateName(bank);
        if (!ModelState.IsValid)
            return View(bank);

        if (await NameIsReservedAsync(bank.Name, null, cancellationToken))
        {
            ModelState.AddModelError(nameof(Bank.Name), "A bank with this name already exists.");
            return View(bank);
        }

        await unitOfWork.Repository<Bank>().AddAsync(bank, cancellationToken);
        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (IsUniqueConstraintViolation(exception))
        {
            ModelState.AddModelError(nameof(Bank.Name), "A bank with this name already exists.");
            return View(bank);
        }

        return RedirectToAction(nameof(Index));
    }

    [RequireAction(AuthorizationActionCodes.EditBank)]
    public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken)
    {
        var bank = await unitOfWork.Repository<Bank>().GetByIdAsync(id, cancellationToken);
        return bank is null ? NotFound() : View(bank);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequireAction(AuthorizationActionCodes.EditBank)]
    public async Task<IActionResult> Edit(
        int id,
        [Bind("Name")] Bank input,
        CancellationToken cancellationToken)
    {
        NormalizeAndValidateName(input);
        if (!ModelState.IsValid)
        {
            input.Id = id;
            return View(input);
        }

        var bank = await unitOfWork.Repository<Bank>().GetByIdAsync(id, cancellationToken);
        if (bank is null)
            return NotFound();

        if (await NameIsReservedAsync(input.Name, id, cancellationToken))
        {
            input.Id = id;
            ModelState.AddModelError(nameof(Bank.Name), "A bank with this name already exists.");
            return View(input);
        }

        bank.Name = input.Name;
        unitOfWork.Repository<Bank>().Update(bank);
        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (IsUniqueConstraintViolation(exception))
        {
            input.Id = id;
            ModelState.AddModelError(nameof(Bank.Name), "A bank with this name already exists.");
            return View(input);
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequireAction(AuthorizationActionCodes.DeleteBank)]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var bank = await unitOfWork.Repository<Bank>().GetByIdAsync(id, cancellationToken);
        if (bank is null)
            return NotFound();

        bank.IsDeleted = true;
        unitOfWork.Repository<Bank>().Update(bank);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return RedirectToAction(nameof(Index));
    }

    private void NormalizeAndValidateName(Bank bank)
    {
        bank.Name = bank.Name?.Trim() ?? string.Empty;
        ModelState.Remove(nameof(Bank.Name));
        TryValidateModel(bank);
    }

    private Task<bool> NameIsReservedAsync(
        string name,
        int? exceptId,
        CancellationToken cancellationToken) =>
        dbContext.Banks
            .IgnoreQueryFilters()
            .AnyAsync(
                bank => EF.Property<string>(bank, "NormalizedName") == name.Trim().ToUpperInvariant()
                    && (!exceptId.HasValue || bank.Id != exceptId.Value),
                cancellationToken);

    private static bool IsUniqueConstraintViolation(DbUpdateException exception) =>
        exception.InnerException is SqliteException
        {
            SqliteErrorCode: 19,
            SqliteExtendedErrorCode: 2067
        };
}
