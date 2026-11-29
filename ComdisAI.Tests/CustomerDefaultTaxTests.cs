using ComdisAI.Controllers;
using ComdisAI.Data;
using ComdisAI.Models;
using ComdisAI.Repositories;
using ComdisAI.ViewModels.Customers;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SQLitePCL;
using Xunit;

namespace ComdisAI.Tests;

public sealed class CustomerDefaultTaxTests
{
    [Fact]
    public async Task Customer_persists_optional_default_tax()
    {
        Batteries.Init();
        using var connection = new Microsoft.Data.Sqlite.SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        using var context = new AppDbContext(
            new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connection).Options,
            new HttpContextAccessor());
        await context.Database.EnsureCreatedAsync();

        var tax = new Tax { Name = "VAT", Value = 0.16m };
        context.Taxes.Add(tax);
        await context.SaveChangesAsync();
        context.Customers.AddRange(
            new Customer { Name = "A", Address = "x", RFC = "R1", DefaultTaxId = tax.Id },
            new Customer { Name = "B", Address = "y", RFC = "R2" });
        await context.SaveChangesAsync();

        var customers = await context.Customers.AsNoTracking().OrderBy(c => c.Name).ToListAsync();
        Assert.Equal(tax.Id, customers[0].DefaultTaxId);
        Assert.Null(customers[1].DefaultTaxId);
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

        var creator = new User { Name = "Alex", Surname = "Creator", Email = "customer.creator@example.com", PasswordHash = "hash" };
        var editor = new User { Name = "Sam", Surname = "Editor", Email = "customer.editor@example.com", PasswordHash = "hash", IsDeleted = true };
        var customer = new Customer { Name = "A", Address = "x", RFC = "R1" };
        var otherCustomer = new Customer { Name = "B", Address = "y", RFC = "R2" };
        context.AddRange(creator, editor, customer, otherCustomer);
        await context.SaveChangesAsync();

        var createdAt = new DateTime(2026, 1, 2, 3, 4, 0, DateTimeKind.Utc);
        var updatedAt = new DateTime(2026, 2, 3, 4, 5, 0, DateTimeKind.Utc);
        await context.Customers.Where(candidate => candidate.Id == customer.Id)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(candidate => candidate.CreatedBy, creator.Id.ToString())
                .SetProperty(candidate => candidate.UpdatedBy, editor.Id.ToString())
                .SetProperty(candidate => candidate.CreatedAtUtc, createdAt)
                .SetProperty(candidate => candidate.UpdatedAtUtc, updatedAt));
        await context.Customers.Where(candidate => candidate.Id == otherCustomer.Id)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(candidate => candidate.CreatedBy, "system")
                .SetProperty(candidate => candidate.UpdatedBy, "99999"));

        var result = await new CustomersController(new UnitOfWork(context), context)
            .Index(CancellationToken.None);
        var model = Assert.IsType<CustomersIndexViewModel>(Assert.IsType<ViewResult>(result).Model);
        var actualCustomer = Assert.Single(model.Customers, candidate => candidate.Id == customer.Id);
        var actualOtherCustomer = Assert.Single(model.Customers, candidate => candidate.Id == otherCustomer.Id);

        Assert.Equal("Alex Creator", model.UserNames[actualCustomer.CreatedBy]);
        Assert.Equal("Sam Editor", model.UserNames[actualCustomer.UpdatedBy]);
        Assert.Equal(createdAt, actualCustomer.CreatedAtUtc);
        Assert.Equal(updatedAt, actualCustomer.UpdatedAtUtc);
        Assert.Equal("system", actualOtherCustomer.CreatedBy);
        Assert.Equal("99999", actualOtherCustomer.UpdatedBy);
        Assert.DoesNotContain(actualOtherCustomer.CreatedBy, model.UserNames.Keys);
        Assert.DoesNotContain(actualOtherCustomer.UpdatedBy, model.UserNames.Keys);
    }
}
