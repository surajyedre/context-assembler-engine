namespace ContextAssemblerEngine;

public enum ContextPriority
{
    Critical = 1, // System rules and the current user query. Never silently dropped.
    High = 2,     // Immediate tool output or current session data.
    Medium = 3,   // Retrieved RAG documents.
    Low = 4       // Older conversation history.
}

public enum ContextCategory
{
    UserQuery,
    System,
    Memory,
    Retrieval,
    Tools,
    History,
    Other
}

public record ContextChunk(
    string Source,
    string Content,
    ContextPriority Priority,
    int TokenCount = 0,
    ContextCategory Category = ContextCategory.Other,
    double Relevance = 0,
    DateTimeOffset? Timestamp = null);

public interface IContextProvider
{
    string Name { get; }
    Task<IEnumerable<ContextChunk>> FetchContextAsync(string query, CancellationToken cancellationToken = default);
}