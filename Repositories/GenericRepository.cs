using System.ComponentModel.DataAnnotations.Schema;
using System.Reflection;
using Dapper;
using Pharma_Track.Data;
using Pharma_Track.Repositories.Interfaces;

namespace Pharma_Track.Repositories;

public abstract class GenericRepository<T> : IGenericRepository<T> where T : class
{
    protected readonly IDbConnectionFactory _db;
    protected readonly string TableName;

    // Derived repositories can change the sort order of GetAllAsync
    protected virtual string DefaultOrder => "Id";

    // Every public property except Id and [NotMapped] ones is a column.
    // (A static field in a generic class exists once per T.)
    private static readonly PropertyInfo[] Columns =
        typeof(T).GetProperties(BindingFlags.Public | BindingFlags.Instance)
                 .Where(p => p.CanRead && p.CanWrite
                             && p.Name != "Id"
                             && p.GetCustomAttribute<NotMappedAttribute>() == null)
                 .ToArray();

    private readonly string _insertSql;
    private readonly string _updateSql;

    protected GenericRepository(IDbConnectionFactory db, string tableName)
    {
        _db = db;
        TableName = tableName;

        var columnList = string.Join(", ", Columns.Select(c => $"[{c.Name}]"));
        var valueList = string.Join(", ", Columns.Select(c => "@" + c.Name));
        var setList = string.Join(", ", Columns.Select(c => $"[{c.Name}] = @{c.Name}"));

        _insertSql = $"INSERT INTO [{TableName}] ({columnList}) VALUES ({valueList}); " +
                     "SELECT CAST(SCOPE_IDENTITY() AS INT);";
        _updateSql = $"UPDATE [{TableName}] SET {setList} WHERE Id = @Id";
    }
        // Visible to the test project only (InternalsVisibleTo), so the generated SQL can be tested without a database
    internal string InsertSql => _insertSql;
    internal string UpdateSql => _updateSql;
    public virtual async Task<IEnumerable<T>> GetAllAsync()
    {
        using var conn = _db.Create();
        return await conn.QueryAsync<T>($"SELECT * FROM [{TableName}] ORDER BY {DefaultOrder}");
    }

    public virtual async Task<T?> GetByIdAsync(int id)
    {
        using var conn = _db.Create();
        return await conn.QuerySingleOrDefaultAsync<T>(
            $"SELECT * FROM [{TableName}] WHERE Id = @id", new { id });
    }

    public virtual async Task<int> AddAsync(T entity)
    {
        using var conn = _db.Create();
        return await conn.ExecuteScalarAsync<int>(_insertSql, entity);
    }

    public virtual async Task<bool> UpdateAsync(T entity)
    {
        using var conn = _db.Create();
        return await conn.ExecuteAsync(_updateSql, entity) > 0;
    }

    public virtual async Task<bool> DeleteAsync(int id)
    {
        using var conn = _db.Create();
        return await conn.ExecuteAsync(
            $"DELETE FROM [{TableName}] WHERE Id = @id", new { id }) > 0;
    }
}