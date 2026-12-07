// Sostituti minimi di Microsoft.Data.SqlClient per compilare senza accesso a NuGet (-p:UseStubs=true).
// Mai in produzione: il workflow di pubblicazione compila con il pacchetto vero.
using System.Data;
using System.Data.Common;
using System.Diagnostics.CodeAnalysis;

namespace Microsoft.Data.SqlClient;

public sealed class SqlConnection(string? connectionString) : DbConnection
{
    [AllowNull] public override string ConnectionString { get; set; } = connectionString ?? "";
    public override string Database => "";
    public override string DataSource => "";
    public override string ServerVersion => "";
    public override ConnectionState State => ConnectionState.Closed;
    public override void ChangeDatabase(string databaseName) => throw new NotSupportedException();
    public override void Close() { }
    public override void Open() => throw new NotSupportedException("Stub SqlClient: nessun database");
    protected override DbTransaction BeginDbTransaction(IsolationLevel isolationLevel) => new SqlTransaction(this);
    protected override DbCommand CreateDbCommand() => new SqlCommand { Connection = this };
    public new SqlCommand CreateCommand() => new() { Connection = this };
}

public sealed class SqlTransaction(SqlConnection cn) : DbTransaction
{
    public override IsolationLevel IsolationLevel => IsolationLevel.ReadCommitted;
    protected override DbConnection DbConnection => cn;
    public override void Commit() { }
    public override void Rollback() { }
}

public sealed class SqlCommand : DbCommand
{
    [AllowNull] public override string CommandText { get; set; } = "";
    public override int CommandTimeout { get; set; }
    public override CommandType CommandType { get; set; }
    public override bool DesignTimeVisible { get; set; }
    public override UpdateRowSource UpdatedRowSource { get; set; }
    protected override DbConnection? DbConnection { get; set; }
    protected override DbParameterCollection DbParameterCollection => Parameters;
    protected override DbTransaction? DbTransaction { get; set; }
    public new SqlParameterCollection Parameters { get; } = new();
    public override void Cancel() { }
    public override int ExecuteNonQuery() => throw new NotSupportedException();
    public override object? ExecuteScalar() => throw new NotSupportedException();
    public override void Prepare() { }
    protected override DbParameter CreateDbParameter() => throw new NotSupportedException();
    protected override DbDataReader ExecuteDbDataReader(CommandBehavior behavior) => throw new NotSupportedException();
}

public sealed class SqlParameterCollection : DbParameterCollection
{
    readonly List<object> _l = new();
    public object AddWithValue(string name, object value) { _l.Add(value); return value; }
    public override int Count => _l.Count;
    public override object SyncRoot => _l;
    public override int Add(object value) { _l.Add(value); return _l.Count - 1; }
    public override void AddRange(Array values) { foreach (var v in values) _l.Add(v); }
    public override void Clear() => _l.Clear();
    public override bool Contains(object value) => _l.Contains(value);
    public override bool Contains(string value) => false;
    public override void CopyTo(Array array, int index) { }
    public override System.Collections.IEnumerator GetEnumerator() => _l.GetEnumerator();
    public override int IndexOf(object value) => _l.IndexOf(value);
    public override int IndexOf(string parameterName) => -1;
    public override void Insert(int index, object value) => _l.Insert(index, value);
    public override void Remove(object value) => _l.Remove(value);
    public override void RemoveAt(int index) => _l.RemoveAt(index);
    public override void RemoveAt(string parameterName) { }
    protected override DbParameter GetParameter(int index) => throw new NotSupportedException();
    protected override DbParameter GetParameter(string parameterName) => throw new NotSupportedException();
    protected override void SetParameter(int index, DbParameter value) { }
    protected override void SetParameter(string parameterName, DbParameter value) { }
}

public sealed class SqlException : DbException { }
