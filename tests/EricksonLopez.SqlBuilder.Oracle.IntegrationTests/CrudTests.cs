// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AwesomeAssertions;
using EricksonLopez.SqlBuilder;
using EricksonLopez.SqlBuilder.Dapper;
using EricksonLopez.SqlBuilder.Testing.Domain;
using Xunit;

namespace EricksonLopez.SqlBuilder.Oracle.IntegrationTests;

[Collection("OracleCollection")]
[Trait("Category", "Integration")]
public class CrudTests
{
    private readonly OracleFixture _fixture;

    public CrudTests(OracleFixture fixture)
    {
        _fixture = fixture;
        EricksonLopez.SqlBuilder.Dapper.DapperExtensions.RegisterCompiler<global::Oracle.ManagedDataAccess.Client.OracleConnection>(() => new OracleCompiler());
        global::Dapper.DefaultTypeMap.MatchNamesWithUnderscores = true;
    }

    [Fact]
    public async Task InsertAndSelect_ValidUser_RoundTripsSuccessfully()
    {
        // Arrange
        using var connection = _fixture.CreateConnection();
        var uniqueName = $"John Doe {Guid.NewGuid():N}";
        var insertQuery = Sql.Insert<OracleCrudUser>(new OracleCrudUser
        {
            Name = uniqueName,
            Age = 30,
            IsActive = true
        });

        // Act - Insert
        var insertedRows = await connection.ExecuteAsync(insertQuery);
        insertedRows.Should().Be(1);

        // Act - Select
        var selectQuery = Sql.From<OracleCrudUser>()
            .Select("*")
            .Where(u => u.Name == uniqueName);

        var user = (await connection.QueryAsync<OracleCrudUser>(selectQuery)).SingleOrDefault();

        // Assert
        user.Should().NotBeNull();
        user!.Id.Should().BeGreaterThan(0);
        user.Name.Should().Be(uniqueName);
        user.Age.Should().Be(30);
        user.IsActive.Should().BeTrue();
    }

    [Fact]
    public async Task Update_ExistingUser_PersistsChanges()
    {
        // Arrange
        using var connection = _fixture.CreateConnection();
        var uniqueName = $"Update Me {Guid.NewGuid():N}";
        var insertQuery = Sql.Insert<OracleCrudUser>(new OracleCrudUser { Name = uniqueName, Age = 20, IsActive = true });

        await connection.ExecuteAsync(insertQuery);
        var insertedId = (await connection.QueryAsync<OracleCrudUser>(
            Sql.From<OracleCrudUser>().Select("*").Where(u => u.Name == uniqueName))).Single().Id;

        // Act - Update
        var updateQuery = Sql.Update<OracleCrudUser>()
            .Set(u => u.Name, "Updated Name")
            .Set(u => u.Age, 25)
            .Where(u => u.Id == insertedId);

        var rowsAffected = await connection.ExecuteAsync(updateQuery);

        rowsAffected.Should().Be(1);

        // Assert - Verify Update
        var selectQuery = Sql.From<OracleCrudUser>().Select("*").Where(u => u.Id == insertedId);
        var user = (await connection.QueryAsync<OracleCrudUser>(selectQuery)).Single();

        user.Name.Should().Be("Updated Name");
        user.Age.Should().Be(25);
    }

    [Fact]
    public async Task Delete_ExistingUser_RemovesRow()
    {
        // Arrange
        using var connection = _fixture.CreateConnection();
        var uniqueName = $"Delete Me {Guid.NewGuid():N}";
        var insertQuery = Sql.Insert<OracleCrudUser>(new OracleCrudUser { Name = uniqueName, Age = 99, IsActive = false });

        await connection.ExecuteAsync(insertQuery);
        var insertedId = (await connection.QueryAsync<OracleCrudUser>(
            Sql.From<OracleCrudUser>().Select("*").Where(u => u.Name == uniqueName))).Single().Id;

        // Act - Delete
        var deleteQuery = Sql.Delete<OracleCrudUser>()
            .Where(u => u.Id == insertedId);

        var rowsAffected = await connection.ExecuteAsync(deleteQuery);

        rowsAffected.Should().Be(1);

        // Assert - Verify Delete
        var selectQuery = Sql.From<OracleCrudUser>().Select("*").Where(u => u.Id == insertedId);
        var user = (await connection.QueryAsync<OracleCrudUser>(selectQuery)).SingleOrDefault();

        user.Should().BeNull();
    }

    [Fact]
    public async Task BulkInsert_MultipleUsers_InsertsAllRows()
    {
        // Arrange
        using var connection = _fixture.CreateConnection();
        var name1 = Guid.NewGuid().ToString("N");
        var name2 = Guid.NewGuid().ToString("N");
        var users = new[]
        {
            new OracleCrudUser { Name = name1, Age = 20, IsActive = true },
            new OracleCrudUser { Name = name2, Age = 25, IsActive = false }
        };

        // Act - Bulk Insert
        var bulkInsert = Sql.BulkInsert(users);
        await connection.ExecuteAsync(bulkInsert);

        // Assert
        var names = new List<string> { name1, name2 };
        var selectQuery = Sql.From<OracleCrudUser>().Where(u => names.Contains(u.Name));
        var insertedUsers = (await connection.QueryAsync<OracleCrudUser>(selectQuery)).ToList();

        insertedUsers.Should().HaveCount(2);
        insertedUsers.Should().AllSatisfy(u => u.Id.Should().BeGreaterThan(0));
    }

    [Fact]
    public async Task BulkUpdate_MultipleUsers_UpdatesAllRows()
    {
        // Arrange
        using var connection = _fixture.CreateConnection();
        var name1 = Guid.NewGuid().ToString("N");
        var name2 = Guid.NewGuid().ToString("N");
        var users = new[]
        {
            new OracleCrudUser { Name = name1, Age = 20, IsActive = true },
            new OracleCrudUser { Name = name2, Age = 25, IsActive = true }
        };

        await connection.ExecuteAsync(Sql.BulkInsert(users));
        var names = new List<string> { name1, name2 };
        var insertedUsers = (await connection.QueryAsync<OracleCrudUser>(Sql.From<OracleCrudUser>().Where(u => names.Contains(u.Name)))).ToList();
        var insertedIds = insertedUsers.Select(u => u.Id).ToList();

        // Act - Bulk Update
        var bulkUpdate = Sql.Update<OracleCrudUser>()
            .Set(u => u.IsActive, false)
            .Set(u => u.Age, 99)
            .Where(u => insertedIds.Contains(u.Id));

        var rowsAffected = await connection.ExecuteAsync(bulkUpdate);

        // Assert
        rowsAffected.Should().Be(2);
        var updatedUsers = (await connection.QueryAsync<OracleCrudUser>(Sql.From<OracleCrudUser>().Where(u => insertedIds.Contains(u.Id)))).ToList();

        updatedUsers.Should().HaveCount(2);
        updatedUsers.Should().AllSatisfy(u => u.IsActive.Should().BeFalse());
        updatedUsers.Should().AllSatisfy(u => u.Age.Should().Be(99));
    }

    [Fact]
    public async Task BulkDelete_MultipleUsers_DeletesAllRows()
    {
        // Arrange
        using var connection = _fixture.CreateConnection();
        var name1 = Guid.NewGuid().ToString("N");
        var name2 = Guid.NewGuid().ToString("N");
        var users = new[]
        {
            new OracleCrudUser { Name = name1, Age = 20, IsActive = true },
            new OracleCrudUser { Name = name2, Age = 25, IsActive = true }
        };

        await connection.ExecuteAsync(Sql.BulkInsert(users));
        var names = new List<string> { name1, name2 };
        var insertedUsers = (await connection.QueryAsync<OracleCrudUser>(Sql.From<OracleCrudUser>().Where(u => names.Contains(u.Name)))).ToList();
        var insertedIds = insertedUsers.Select(u => u.Id).ToList();

        // Act - Bulk Delete
        var bulkDelete = Sql.Delete<OracleCrudUser>()
            .Where(u => insertedIds.Contains(u.Id));

        var rowsAffected = await connection.ExecuteAsync(bulkDelete);

        // Assert
        rowsAffected.Should().Be(2);
        var remainingUsers = (await connection.QueryAsync<OracleCrudUser>(Sql.From<OracleCrudUser>().Where(u => insertedIds.Contains(u.Id)))).ToList();

        remainingUsers.Should().BeEmpty();
    }
}





