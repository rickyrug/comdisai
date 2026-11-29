using ComdisAI.Controllers;
using ComdisAI.Data;
using ComdisAI.Models;
using ComdisAI.Repositories;
using ComdisAI.ViewModels.Suppliers;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SQLitePCL;
using Xunit;

namespace ComdisAI.Tests;

public sealed class SupplierTests
{
    [Fact]
    public async Task Supplier_is_soft_deleted_and_filtered()
    {
        Batteries.Init();
        using var connection = new Microsoft.Data.Sqlite.SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        using var context = new AppDbContext(
            new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connection).Options,
            new HttpContextAccessor());
        await context.Database.EnsureCreatedAsync();

        var bank = new Bank { Name = "B1" };
        context.Banks.Add(bank);
        await context.SaveChangesAsync();
        var supplier = new Supplier { Name = "S", Address = "a", RFC = "R", BankId = bank.Id, BankAccount = "123" };
        context.Suppliers.Add(supplier);
        await context.SaveChangesAsync();

        context.Suppliers.Remove(supplier);
        await context.SaveChangesAsync();

        Assert.Empty(await context.Suppliers.ToListAsync());
        var stored = await context.Suppliers.IgnoreQueryFilters().SingleAsync();
        Assert.True(stored.IsDeleted);
        Assert.NotNull(stored.DeletedAtUtc);
    }

    [Fact]
    public async Task Index_resolves_creator_and_editor_and_preserves_other_actors_and_timestamps()
    {
        Batteries.Init();
        using var connection = new Microsoft.Data.Sqlite.SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        using var context = new AppDbContext(
            new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connection).Options,
            new HttpContextAccessor());
        await context.Database.EnsureCreatedAsync();

        var bank = new Bank { Name = "B1" };
        var creator = new User { Name = "Alex", Surname = "Creator", Email = "supplier.creator@example.com", PasswordHash = "hash" };
        var editor = new User { Name = "Sam", Surname = "Editor", Email = "supplier.editor@example.com", PasswordHash = "hash", IsDeleted = true };
        context.AddRange(bank, creator, editor);
        await context.SaveChangesAsync();
        var supplier = new Supplier { Name = "A", Address = "x", RFC = "R1", BankId = bank.Id, BankAccount = "1" };
        var otherSupplier = new Supplier { Name = "B", Address = "y", RFC = "R2", BankId = bank.Id, BankAccount = "2" };
        context.Suppliers.AddRange(supplier, otherSupplier);
        await context.SaveChangesAsync();

        var createdAt = new DateTime(2026, 1, 2, 3, 4, 0, DateTimeKind.Utc);
        var updatedAt = new DateTime(2026, 2, 3, 4, 5, 0, DateTimeKind.Utc);
        await context.Suppliers.Where(candidate => candidate.Id == supplier.Id)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(candidate => candidate.CreatedBy, creator.Id.ToString())
                .SetProperty(candidate => candidate.UpdatedBy, editor.Id.ToString())
                .SetProperty(candidate => candidate.CreatedAtUtc, createdAt)
                .SetProperty(candidate => candidate.UpdatedAtUtc, updatedAt));
        await context.Suppliers.Where(candidate => candidate.Id == otherSupplier.Id)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(candidate => candidate.CreatedBy, "system")
                .SetProperty(candidate => candidate.UpdatedBy, "99999"));

        var result = await new SuppliersController(new UnitOfWork(context), context)
            .Index(CancellationToken.None);
        var model = Assert.IsType<SuppliersIndexViewModel>(Assert.IsType<ViewResult>(result).Model);
        var actualSupplier = Assert.Single(model.Suppliers, candidate => candidate.Id == supplier.Id);
        var actualOtherSupplier = Assert.Single(model.Suppliers, candidate => candidate.Id == otherSupplier.Id);

        Assert.Equal("Alex Creator", model.UserNames[actualSupplier.CreatedBy]);
        Assert.Equal("Sam Editor", model.UserNames[actualSupplier.UpdatedBy]);
        Assert.Equal(createdAt, actualSupplier.CreatedAtUtc);
        Assert.Equal(updatedAt, actualSupplier.UpdatedAtUtc);
        Assert.Equal("system", actualOtherSupplier.CreatedBy);
        Assert.Equal("99999", actualOtherSupplier.UpdatedBy);
        Assert.DoesNotContain(actualOtherSupplier.CreatedBy, model.UserNames.Keys);
        Assert.DoesNotContain(actualOtherSupplier.UpdatedBy, model.UserNames.Keys);
        Assert.Equal("B1", model.BankNames[bank.Id]);
    }
}
