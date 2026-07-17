using System.Data;
using ContactManager.Web.Data;
using ContactManager.Web.Models;
using Dapper;

namespace ContactManager.Web.Repositories;

/// <summary>
/// All SQL lives here (Dapper, no EF). Column names for sorting come from
/// ContactQueryParameters, which whitelists them, so string-building the ORDER BY
/// clause is safe from injection. Every value is still passed as a parameter.
/// </summary>
public class ContactRepository : IContactRepository
{
    private readonly IDbConnectionFactory _connectionFactory;

    public ContactRepository(IDbConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<(IEnumerable<Contact> Items, int TotalCount)> GetPagedAsync(ContactQueryParameters query)
    {
        using var connection = _connectionFactory.CreateConnection();

        var whereClause = string.IsNullOrWhiteSpace(query.Search)
            ? string.Empty
            : "WHERE Name LIKE @Search OR Phone LIKE @Search";

        var parameters = new DynamicParameters();
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            parameters.Add("Search", $"%{query.Search}%");
        }
        parameters.Add("Offset", (query.Page - 1) * query.PageSize);
        parameters.Add("PageSize", query.PageSize);

        var countSql = $"SELECT COUNT(*) FROM Contacts {whereClause};";
        var totalCount = await connection.ExecuteScalarAsync<int>(countSql, parameters);

        var dataSql = $@"
            SELECT Id, Name, DateOfBirth, Married, Phone, Salary
            FROM Contacts
            {whereClause}
            ORDER BY {query.SortColumn} {query.SortDirection}
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;";

        var items = await connection.QueryAsync<Contact>(dataSql, parameters);

        return (items, totalCount);
    }

    public async Task<Contact?> GetByIdAsync(int id)
    {
        using var connection = _connectionFactory.CreateConnection();
        const string sql = "SELECT Id, Name, DateOfBirth, Married, Phone, Salary FROM Contacts WHERE Id = @Id;";
        return await connection.QuerySingleOrDefaultAsync<Contact>(sql, new { Id = id });
    }

    public async Task<int> InsertAsync(Contact contact)
    {
        using var connection = _connectionFactory.CreateConnection();
        const string sql = @"
            INSERT INTO Contacts (Name, DateOfBirth, Married, Phone, Salary)
            OUTPUT INSERTED.Id
            VALUES (@Name, @DateOfBirth, @Married, @Phone, @Salary);";
        return await connection.ExecuteScalarAsync<int>(sql, contact);
    }

    public async Task InsertManyAsync(IEnumerable<Contact> contacts)
    {
        var contactsList = contacts.ToList();
        if (contactsList.Count == 0) return;

        using var connection = _connectionFactory.CreateConnection();
        connection.Open();
        using var transaction = connection.BeginTransaction();

        const string sql = @"
            INSERT INTO Contacts (Name, DateOfBirth, Married, Phone, Salary)
            VALUES (@Name, @DateOfBirth, @Married, @Phone, @Salary);";

        try
        {
            await connection.ExecuteAsync(sql, contactsList, transaction);
            transaction.Commit();
        }
        catch
        {
            transaction.Rollback();
            throw;
        }
    }

    public async Task<bool> UpdateAsync(Contact contact)
    {
        using var connection = _connectionFactory.CreateConnection();
        const string sql = @"
            UPDATE Contacts
            SET Name = @Name, DateOfBirth = @DateOfBirth, Married = @Married, Phone = @Phone, Salary = @Salary
            WHERE Id = @Id;";
        var rowsAffected = await connection.ExecuteAsync(sql, contact);
        return rowsAffected > 0;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        using var connection = _connectionFactory.CreateConnection();
        const string sql = "DELETE FROM Contacts WHERE Id = @Id;";
        var rowsAffected = await connection.ExecuteAsync(sql, new { Id = id });
        return rowsAffected > 0;
    }
}
