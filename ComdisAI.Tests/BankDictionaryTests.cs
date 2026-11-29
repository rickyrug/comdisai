using ComdisAI.Controllers;
using ComdisAI.Data;
using ComdisAI.Models;
using ComdisAI.Repositories;
using ComdisAI.ViewModels.Banks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SQLitePCL;
using Xunit;

namespace ComdisAI.Tests;

public sealed class BankDictionaryTests
{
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

        var creator = new User { Name = "Alex", Surname = "Creator", Email = "bank.creator@example.com", PasswordHash = "hash" };
        var editor = new User { Name = "Sam", Surname = "Editor", Email = "bank.editor@example.com", PasswordHash = "hash", IsDeleted = true };
        var bank = new Bank { Name = "A Bank" };
        var otherBank = new Bank { Name = "B Bank" };
        context.AddRange(creator, editor, bank, otherBank);
        await context.SaveChangesAsync();

        var createdAt = new DateTime(2026, 1, 2, 3, 4, 0, DateTimeKind.Utc);
        var updatedAt = new DateTime(2026, 2, 3, 4, 5, 0, DateTimeKind.Utc);
        await context.Banks.Where(candidate => candidate.Id == bank.Id)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(candidate => candidate.CreatedBy, creator.Id.ToString())
                .SetProperty(candidate => candidate.UpdatedBy, editor.Id.ToString())
                .SetProperty(candidate => candidate.CreatedAtUtc, createdAt)
                .SetProperty(candidate => candidate.UpdatedAtUtc, updatedAt));
        await context.Banks.Where(candidate => candidate.Id == otherBank.Id)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(candidate => candidate.CreatedBy, "system")
                .SetProperty(candidate => candidate.UpdatedBy, "99999"));

        var result = await new BanksController(new UnitOfWork(context), context)
            .Index(CancellationToken.None);
        var model = Assert.IsType<BanksIndexViewModel>(Assert.IsType<ViewResult>(result).Model);
        var actualBank = Assert.Single(model.Banks, candidate => candidate.Id == bank.Id);
        var actualOtherBank = Assert.Single(model.Banks, candidate => candidate.Id == otherBank.Id);

        Assert.Equal("Alex Creator", model.UserNames[actualBank.CreatedBy]);
        Assert.Equal("Sam Editor", model.UserNames[actualBank.UpdatedBy]);
        Assert.Equal(createdAt, actualBank.CreatedAtUtc);
        Assert.Equal(updatedAt, actualBank.UpdatedAtUtc);
        Assert.Equal("system", actualOtherBank.CreatedBy);
        Assert.Equal("99999", actualOtherBank.UpdatedBy);
        Assert.DoesNotContain(actualOtherBank.CreatedBy, model.UserNames.Keys);
        Assert.DoesNotContain(actualOtherBank.UpdatedBy, model.UserNames.Keys);
    }
}
