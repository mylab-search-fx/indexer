using LinqToDB;
using LinqToDB.Mapping;

namespace MyLab.Search.Indexer.Infrastructure.Database.SourceRepository;

static class CustomMappingSchema
{
    public static readonly MappingSchema Schema = new MappingSchema()
        .SetValueToSqlConverter(typeof(DateTime), (sb, type, value) =>
        {
            var dt = (DateTime)value;

            var format = type.Type.Precision == 6 || type.Type.DataType == DataType.DateTime2
                ? "'{0:yyyy-MM-dd HH:mm:ss.ffffff}'"
                : "'{0:yyyy-MM-dd HH:mm:ss.fff}'";

            sb.AppendFormat(System.Globalization.CultureInfo.InvariantCulture, format, dt);
        });
}