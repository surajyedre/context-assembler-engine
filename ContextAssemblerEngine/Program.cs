using ContextAssemblerEngine;

//Simple approximation (replace with Microsoft.ML.Tokenizers in production)
int EstimateTokens(string text) => (int)Math.Ceiling(text.Length / 4.0);

//Example Providers
var providers = new IContextProvider[]
{
    new StaticProvider("System","You are a helpful .NET assistant.", ContextPriority.Critical),
    new StaticProvider("Documents","RAG Chunk 1: Use IAsyncEnumerable for streaming", ContextPriority.Medium),
    new StaticProvider("History","User: Hi\nAssistant: Hello!", ContextPriority.Low),
};

var assembler = new ContextAssembler(providers, EstimateTokens);
string finalPrompt = await assembler.AssembleAsync("How do I stream in C#?", maxTokenBudget: 500);

Console.WriteLine(finalPrompt);

//Helper provider for testing
public class StaticProvider(string name, string content, ContextPriority priority) : IContextProvider
{
    public string Name=> name;
    public Task<IEnumerable<ContextChunk>> FetchContextAsync(string userQuery, CancellationToken cancellationToken = default) =>
        Task.FromResult<IEnumerable<ContextChunk>>([new ContextChunk(Name, content, priority)]);
}