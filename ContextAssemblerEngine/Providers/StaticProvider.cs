namespace ContextAssemblerEngine.Providers;

/// <summary>
/// A simple provider for experiments. Replace this with memory, retrieval,
/// tool, or Ollama-backed providers later.
/// </summary>
public sealed class StaticProvider : IContextProvider
{
    private readonly string _content;
    private readonly ContextPriority _priority;
    private readonly ContextCategory _category;
    private readonly double _relevance;

    public StaticProvider(
        string name,
        string content,
        ContextPriority priority,
        ContextCategory category = ContextCategory.Other,
        double relevance = 0)
    {
        Name = name;
        _content = content;
        _priority = priority;
        _category = category;
        _relevance = relevance;
    }

    public string Name { get; }

    public Task<IEnumerable<ContextChunk>> FetchContextAsync(
        string query,
        CancellationToken cancellationToken = default)
    {
        var chunk = new ContextChunk(
            Source: Name,
            Content: _content,
            Priority: _priority,
            Category: _category,
            Relevance: _relevance,
            Timestamp: DateTimeOffset.UtcNow);

        return Task.FromResult<IEnumerable<ContextChunk>>(new[] { chunk });
    }
}
