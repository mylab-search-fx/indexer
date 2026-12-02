using LinqToDB.Mapping;

namespace MyLab.Search.Indexer.Infrastructure.Database.IndexVersionControl;

[Table("version")]
public class IndexVersion
{
    [Column("id", IsPrimaryKey = true, IsIdentity = true)]
    public int Id { get; set; }
    [Column("index_name")]
    public required string IndexName { get; set; }
    [Column("val", Length = 32)]
    public required string Value { get; set; }
    [Column("reg_dt")]
    public DateTime Registered { get; set; }
}   