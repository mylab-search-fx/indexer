namespace MyLab.Search.Indexer.Application.Config;

public record IndexDbOverrides(
    string? ConnectionString = null,
    string? DbName = null,
    string? User = null,
    string? Password = null
);