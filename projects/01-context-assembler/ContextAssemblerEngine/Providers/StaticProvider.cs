namespace ContextAssemblerEngine.Providers;

// READ THIS FILE AFTER Models.cs.
// StaticProvider is the simplest provider: it creates a fixed chunk every time.
// It is useful for learning, then replace it with memory, retrieval, tool,
// or Ollama-backed providers that implement the same IContextProvider contract.
//
// Real-world equivalent: a provider could return "Order 42 is shipped" instead
// of this fixed string. The assembler does not care how the text was obtained.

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
            // Store the provider configuration once; FetchContextAsync creates chunks
            // that can be inspected and selected by the assembler.
            //
            // Real-world example:
            // Name="OrderStatus", content="Order 42 is shipped",
            // priority=High, category=Tools, relevance=0.99.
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
        // Ignore the query in this learning provider. Real providers would use
        // query text for retrieval, memory lookup, or tool selection.
        //
        // Real-world query example:
        // "What is the status of order 42?"
        // A real retrieval provider would embed or search this query, while a
        // real tool provider might call an order-status API using order 42.
        var chunk = new ContextChunk(
            Source: Name,
            Content: _content,
            Priority: _priority,
            Category: _category,
            Relevance: _relevance,
            // A timestamp helps ranking distinguish newer and older context.
            Timestamp: DateTimeOffset.UtcNow);

        // Return the chunk in an IEnumerable because providers may return several.
        //
        // Real retrieval providers may return five related articles. The assembler
        // receives all of them and later decides how many fit under the budget.
        return Task.FromResult<IEnumerable<ContextChunk>>(new[] { chunk });
    }
}
