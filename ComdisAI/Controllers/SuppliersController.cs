using System.Globalization;
using ComdisAI.Authorization;
using ComdisAI.Data;
using ComdisAI.Models;
using ComdisAI.Repositories;
using ComdisAI.ViewModels.Suppliers;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace ComdisAI.Controllers;

public class SuppliersController(IUnitOfWork unitOfWork, AppDbContext dbContext) : Controller
{
    [RequireAction(AuthorizationActionCodes.ViewSupplier)]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var suppliers = (await unitOfWork.Repository<Supplier>().GetAllAsync(cancellationToken))
            .OrderBy(supplier => supplier.Name)
            .ToList();
        var banks = await unitOfWork.Repository<Bank>().GetAllAsync(cancellationToken);
        var actorIds = suppliers
            .SelectMany(supplier => new[] { supplier.CreatedBy, supplier.UpdatedBy })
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

        return View(new SuppliersIndexViewModel
        {
            Suppliers = suppliers,
            UserNames = users.ToDictionary(
                user => user.Id.ToString(CultureInfo.InvariantCulture),
                user => $"{user.Name} {user.Surname}".Trim()),
            BankNames = banks.ToDictionary(bank => bank.Id, bank => bank.Name)
        });
    }

    [RequireAction(AuthorizationActionCodes.CreateSupplier)]
    public async Task<IActionResult> Create(CancellationToken cancellationToken)
    {
        await PopulateBanksAsync(null, cancellationToken);
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequireAction(AuthorizationActionCodes.CreateSupplier)]
    public async Task<IActionResult> Create(
        [Bind("Name,Address,RFC,BankId,BankAccount")] Supplier supplier,
        CancellationToken cancellationToken)
    {
        await ValidateBankAsync(supplier.BankId, cancellationToken);
        if (!ModelState.IsValid)
        {
            await PopulateBanksAsync(supplier.BankId, cancellationToken);
            return View(supplier);
        }

        await unitOfWork.Repository<Supplier>().AddAsync(supplier, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return RedirectToAction(nameof(Index));
    }

    [RequireAction(AuthorizationActionCodes.EditSupplier)]
    public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken)
    {
        var supplier = await unitOfWork.Repository<Supplier>().GetByIdAsync(id, cancellationToken);
        if (supplier is null)
            return NotFound();
        await PopulateBanksAsync(supplier.BankId, cancellationToken);
        return View(supplier);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequireAction(AuthorizationActionCodes.EditSupplier)]
    public async Task<IActionResult> Edit(
        int id,
        [Bind("Name,Address,RFC,BankId,BankAccount")] Supplier input,
        CancellationToken cancellationToken)
    {
        await ValidateBankAsync(input.BankId, cancellationToken);
        if (!ModelState.IsValid)
        {
            input.Id = id;
            await PopulateBanksAsync(input.BankId, cancellationToken);
            return View(input);
        }

        var supplier = await unitOfWork.Repository<Supplier>().GetByIdAsync(id, cancellationToken);
        if (supplier is null)
            return NotFound();

        supplier.Name = input.Name;
        supplier.Address = input.Address;
        supplier.RFC = input.RFC;
        supplier.BankId = input.BankId;
        supplier.BankAccount = input.BankAccount;
        unitOfWork.Repository<Supplier>().Update(supplier);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequireAction(AuthorizationActionCodes.DeleteSupplier)]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var supplier = await unitOfWork.Repository<Supplier>().GetByIdAsync(id, cancellationToken);
        if (supplier is null)
            return NotFound();

        supplier.IsDeleted = true;
        unitOfWork.Repository<Supplier>().Update(supplier);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return RedirectToAction(nameof(Index));
    }

    private async Task PopulateBanksAsync(int? selectedId, CancellationToken cancellationToken)
    {
        var banks = await unitOfWork.Repository<Bank>().GetAllAsync(cancellationToken);
        ViewData["Banks"] = new SelectList(banks.OrderBy(bank => bank.Name), "Id", "Name", selectedId);
    }

    private async Task ValidateBankAsync(int bankId, CancellationToken cancellationToken)
    {
        if (bankId <= 0)
            return;
        var bank = await unitOfWork.Repository<Bank>().GetByIdAsync(bankId, cancellationToken);
        if (bank is null)
            ModelState.AddModelError(nameof(Supplier.BankId), "Select a valid bank.");
    }
}
