using EStudy.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

internal static class SchemaChecks
{
    internal static async Task VerifyAsync(PlatformDbContext db)
    {
        var entities = db
            .Model.GetEntityTypes()
            .ToDictionary(e => $"{e.GetSchema()}.{e.GetTableName()}");
        var columns = await db
            .Database.SqlQueryRaw<string>(
                """
                SELECT CONCAT(SCHEMA_NAME(t.schema_id),'.',t.name,'.',c.name,':',
                    CASE WHEN y.name='timestamp' THEN 'rowversion' ELSE y.name END,
                    CASE WHEN y.name IN ('varchar','nvarchar','binary','varbinary') THEN CONCAT('(',
                        CASE WHEN c.max_length=-1 THEN 'max' ELSE CONVERT(varchar(6),c.max_length/IIF(y.name='nvarchar',2,1)) END,')')
                        WHEN y.name='datetime2' THEN CONCAT('(',c.scale,')')
                        WHEN y.name='decimal' THEN CONCAT('(',c.precision,',',c.scale,')') ELSE '' END,
                    IIF(c.is_nullable=1,'?',''),IIF(c.is_identity=1,'+',''),COALESCE(k.key_ordinal,0)) AS [Value]
                FROM sys.tables t JOIN sys.columns c ON c.object_id=t.object_id
                JOIN sys.types y ON y.user_type_id=c.user_type_id
                LEFT JOIN sys.indexes i ON i.object_id=t.object_id AND i.is_primary_key=1
                LEFT JOIN sys.index_columns k ON k.object_id=t.object_id AND k.index_id=i.index_id AND k.column_id=c.column_id
                """
            )
            .ToHashSetAsync();
        var mapped = new HashSet<string>();
        foreach (var (table, entity) in entities)
        {
            var id = StoreObjectIdentifier.Table(
                entity.GetTableName()!,
                entity.GetSchema()
            );
            var keys = entity.FindPrimaryKey()!.Properties.ToList();
            foreach (var p in entity.GetProperties())
            {
                var type = p.GetColumnType().Replace(" ", "");
                var generated =
                    p.GetValueGenerationStrategy()
                    == SqlServerValueGenerationStrategy.IdentityColumn;
                var key =
                    $"{table}.{p.GetColumnName(id)}:{type}{(p.IsNullable ? "?" : "")}{(generated ? "+" : "")}{keys.IndexOf(p) + 1}";
                if (
                    type == "rowversion"
                    && (
                        !p.IsConcurrencyToken
                        || p.ValueGenerated != ValueGenerated.OnAddOrUpdate
                    )
                )
                    throw new InvalidOperationException(
                        "Invalid row version " + key
                    );
                mapped.Add(key);
            }
        }
        if (entities.Count != 46 || !mapped.SetEquals(columns))
            throw new InvalidOperationException(
                "EF only "
                    + string.Join(", ", mapped.Except(columns))
                    + " SQL only "
                    + string.Join(", ", columns.Except(mapped))
            );
        Console.WriteLine(
            $"PASS {entities.Count} tables, {columns.Count} columns, primary keys, identity and rowversion"
        );
    }
}
