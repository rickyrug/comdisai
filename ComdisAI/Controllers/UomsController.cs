using System.Globalization;
using ComdisAI.Data;
using ComdisAI.Authorization;
using ComdisAI.Models;
using ComdisAI.Repositories;
using ComdisAI.ViewModels.Uoms;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace ComdisAI.Controllers;

public class UomsController(IUnitOfWork unitOfWork, AppDbContext dbContext) : Controller
{
    [RequireAction(AuthorizationActionCodes.ViewUom)]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var uoms = (await unitOfWork.Repository<Uom>().GetAllAsync(cancellationToken))
            .OrderBy(uom => uom.Name)
            .ToList();
        var actorIds = uoms
            .SelectMany(uom => new[] { uom.CreatedBy, uom.UpdatedBy })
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

        return View(new UomsIndexViewModel
        {
            Uoms = uoms,
            UserNames = users.ToDictionary(
                user => user.Id.ToString(CultureInfo.InvariantCulture),
                user => $"{user.Name} {user.Surname}".Trim())
        });
    }

    [RequireAction(AuthorizationActionCodes.CreateUom)]
    public IActionResult Create() => View();

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequireAction(AuthorizationActionCodes.CreateUom)]
    public async Task<IActionResult> Create(
        [Bind("Name")] Uom uom,
        CancellationToken cancellationToken)
    {
        NormalizeAndValidateName(uom);
        if (!ModelState.IsValid)
            return View(uom);

        if (await NameIsReservedAsync(uom.Name, null, cancellationToken))
        {
            ModelState.AddModelError(nameof(Uom.Name), "A UOM with this name already exists.");
            return View(uom);
        }

        await unitOfWork.Repository<Uom>().AddAsync(uom, cancellationToken);
        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (IsUniqueConstraintViolation(exception))
        {
            ModelState.AddModelError(nameof(Uom.Name), "A UOM with this name already exists.");
            return View(uom);
        }

        return RedirectToAction(nameof(Index));
    }

    [RequireAction(AuthorizationActionCodes.EditUom)]
    public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken)
    {
        var uom = await unitOfWork.Repository<Uom>().GetByIdAsync(id, cancellationToken);
        return uom is null ? NotFound() : View(uom);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequireAction(AuthorizationActionCodes.EditUom)]
    public async Task<IActionResult> Edit(
        int id,
        [Bind("Name")] Uom input,
        CancellationToken cancellationToken)
    {
        NormalizeAndValidateName(input);
        if (!ModelState.IsValid)
        {
            input.Id = id;
            return View(input);
        }

        var uom = await unitOfWork.Repository<Uom>().GetByIdAsync(id, cancellationToken);
        if (uom is null)
            return NotFound();

        if (await NameIsReservedAsync(input.Name, id, cancellationToken))
        {
            input.Id = id;
            ModelState.AddModelError(nameof(Uom.Name), "A UOM with this name already exists.");
            return View(input);
        }

        uom.Name = input.Name;
        unitOfWork.Repository<Uom>().Update(uom);
        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (IsUniqueConstraintViolation(exception))
        {
            input.Id = id;
            ModelState.AddModelError(nameof(Uom.Name), "A UOM with this name already exists.");
            return View(input);
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequireAction(AuthorizationActionCodes.DeleteUom)]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var uom = await unitOfWork.Repository<Uom>().GetByIdAsync(id, cancellationToken);
        if (uom is null)
            return NotFound();

        uom.IsDeleted = true;
        unitOfWork.Repository<Uom>().Update(uom);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return RedirectToAction(nameof(Index));
    }

    private void NormalizeAndValidateName(Uom uom)
    {
        uom.Name = uom.Name?.Trim() ?? string.Empty;
        ModelState.Remove(nameof(Uom.Name));
        TryValidateModel(uom);
    }

    private Task<bool> NameIsReservedAsync(
        string name,
        int? exceptId,
        CancellationToken cancellationToken) =>
        dbContext.Uoms
            .IgnoreQueryFilters()
            .AnyAsync(
                uom => EF.Property<string>(uom, "NormalizedName") == name.Trim().ToUpperInvariant()
                    && (!exceptId.HasValue || uom.Id != exceptId.Value),
                cancellationToken);

    private static bool IsUniqueConstraintViolation(DbUpdateException exception) =>
        exception.InnerException is SqliteException
        {
            SqliteErrorCode: 19,
            SqliteExtendedErrorCode: 2067
        };
}
