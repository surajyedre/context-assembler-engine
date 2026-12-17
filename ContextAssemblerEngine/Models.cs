namespace ContextAssemblerEngine;

public enum ContextPriority
{
    Critical = 1,   // system prompts , core rules (never dropped)
    High = 2,        // Current user query, immediate tool outputs
    Medium = 3,     // Retrieved RAG documents
    Low = 4        // older conversation history
}

public record ContextChunk(string Source,
string Content,
ContextPriority Priority,
int TokenCount=0
);

public interface IContextProvider
{
    string Name { get; }
    Task<IEnumerable<ContextChunk>> FetchContextAsync(string query, CancellationToken cancellationToken = default);
}