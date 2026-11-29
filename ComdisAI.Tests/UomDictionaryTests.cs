using ComdisAI.Controllers;
using ComdisAI.Data;
using ComdisAI.Models;
using ComdisAI.Repositories;
using ComdisAI.ViewModels.Uoms;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SQLitePCL;
using Xunit;

namespace ComdisAI.Tests;

public sealed class UomDictionaryTests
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

        var creator = new User { Name = "Alex", Surname = "Creator", Email = "uom.creator@example.com", PasswordHash = "hash" };
        var editor = new User { Name = "Sam", Surname = "Editor", Email = "uom.editor@example.com", PasswordHash = "hash", IsDeleted = true };
        var uom = new Uom { Name = "Each" };
        var otherUom = new Uom { Name = "Case" };
        context.AddRange(creator, editor, uom, otherUom);
        await context.SaveChangesAsync();

        var createdAt = new DateTime(2026, 1, 2, 3, 4, 0, DateTimeKind.Utc);
        var updatedAt = new DateTime(2026, 2, 3, 4, 5, 0, DateTimeKind.Utc);
        await context.Uoms.Where(candidate => candidate.Id == uom.Id)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(candidate => candidate.CreatedBy, creator.Id.ToString())
                .SetProperty(candidate => candidate.UpdatedBy, editor.Id.ToString())
                .SetProperty(candidate => candidate.CreatedAtUtc, createdAt)
                .SetProperty(candidate => candidate.UpdatedAtUtc, updatedAt));
        await context.Uoms.Where(candidate => candidate.Id == otherUom.Id)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(candidate => candidate.CreatedBy, "system")
                .SetProperty(candidate => candidate.UpdatedBy, "99999"));

        var result = await new UomsController(new UnitOfWork(context), context)
            .Index(CancellationToken.None);
        var model = Assert.IsType<UomsIndexViewModel>(Assert.IsType<ViewResult>(result).Model);
        var actualUom = Assert.Single(model.Uoms, candidate => candidate.Id == uom.Id);
        var actualOtherUom = Assert.Single(model.Uoms, candidate => candidate.Id == otherUom.Id);

        Assert.Equal("Alex Creator", model.UserNames[actualUom.CreatedBy]);
        Assert.Equal("Sam Editor", model.UserNames[actualUom.UpdatedBy]);
        Assert.Equal(createdAt, actualUom.CreatedAtUtc);
        Assert.Equal(updatedAt, actualUom.UpdatedAtUtc);
        Assert.Equal("system", actualOtherUom.CreatedBy);
        Assert.Equal("99999", actualOtherUom.UpdatedBy);
        Assert.DoesNotContain(actualOtherUom.CreatedBy, model.UserNames.Keys);
        Assert.DoesNotContain(actualOtherUom.UpdatedBy, model.UserNames.Keys);
    }
}
