using ContextAssemblerEngine;
using ContextAssemblerEngine.Assembly;
using ContextAssemblerEngine.Budgeting;
using ContextAssemblerEngine.Providers;

// EXPERIMENT 1: Change this to simulate a larger or smaller model context window.
const int ContextWindowTokens = 500;

// EXPERIMENT 2: Change this to reserve more room for the model's answer.
const int ReservedResponseTokens = 150;

// Simple approximation. Replace this method with Microsoft.ML.Tokenizers later.
int EstimateTokens(string text) => (int)Math.Ceiling(text.Length / 4.0);

var providers = new IContextProvider[]
{
    new StaticProvider(
        "System",
        "You are a helpful .NET assistant. Prefer concise, correct examples.",
        ContextPriority.Critical,
        ContextCategory.System),

    // EXPERIMENT 3: Add or remove memory chunks.
    new StaticProvider(
        "Memory",
        "The learner is new to context assembly and wants simple C# examples.",
        ContextPriority.High,
        ContextCategory.Memory,
        relevance: 0.95),

    // EXPERIMENT 4: Change Relevance to see retrieved chunks win before others.
    new StaticProvider(
        "Retrieval",
        "IAsyncEnumerable<T> streams values asynchronously and avoids loading all results into memory.",
        ContextPriority.Medium,
        ContextCategory.Retrieval,
        relevance: 0.98),
    new StaticProvider(
        "Retrieval",
        "An async iterator is declared with async and yields values using yield return.",
        ContextPriority.Medium,
        ContextCategory.Retrieval,
        relevance: 0.72),

    // EXPERIMENT 5: Simulate recent and old conversation history.
    new StaticProvider(
        "History",
        "User: How can I understand context assembly?\nAssistant: Start with priority, budgets, and providers.",
        ContextPriority.Low,
        ContextCategory.History,
        relevance: 0.30),
};

var assembler = new ContextAssembler(providers, EstimateTokens);

// EXPERIMENT 6: Change these weights to make one context category receive more
// or less of the dynamic optional budget.
var customWeights = new Dictionary<ContextCategory, int>
{
    [ContextCategory.UserQuery] = 10,
    [ContextCategory.System] = 20,
    [ContextCategory.Memory] = 20,
    [ContextCategory.Retrieval] = 25,
    [ContextCategory.Tools] = 15,
    [ContextCategory.History] = 10,
    [ContextCategory.Other] = 5
};

var policy = new ContextBudgetPolicy(
    ContextWindowTokens,
    ReservedResponseTokens,
    customWeights);

const string UserQuery = "How do I stream in C#?";
var result = await assembler.AssembleAsync(UserQuery, policy);

Console.WriteLine("=== FINAL PROMPT ===");
Console.WriteLine(result.Prompt);
Console.WriteLine();
Console.WriteLine("=== DYNAMIC BUDGET TRACE ===");
Console.WriteLine($"Context window: {result.Budget.ContextWindowTokens}");
Console.WriteLine($"Reserved for answer: {result.Budget.ReservedResponseTokens}");
Console.WriteLine($"Available prompt budget: {result.Budget.AvailableContextTokens}");
Console.WriteLine($"Mandatory tokens: {result.Budget.MandatoryTokens}");
Console.WriteLine($"Optional tokens: {result.Budget.OptionalTokens}");
Console.WriteLine($"Used context: {result.UsedContextTokens}");

foreach (var category in result.Budget.CategoryBudgets
             .OrderByDescending(item => item.Weight))
{
    Console.WriteLine(
        $"{category.Category,-10} weight={category.Weight,-3} " +
        $"demand={category.DemandTokens,-3} allocated={category.AllocatedTokens}");
}

Console.WriteLine();
Console.WriteLine($"Selected chunks: {result.SelectedChunks.Count}");
Console.WriteLine($"Dropped chunks: {result.DroppedChunks.Count}");