using ContextAssemblerEngine;
using ContextAssemblerEngine.Assembly;
using ContextAssemblerEngine.Budgeting;
using ContextAssemblerEngine.Providers;

// READ THIS FILE LAST, AFTER the Models, Budgeting, and Assembly files.
// This is the runnable experiment: change values here and observe the resulting
// prompt and budget trace in the console.
//
// Real-world mental model: a 4096-token model with an 800-token answer reserve
// leaves 3296 tokens for prompt context. This learning example uses smaller
// values (500 and 150) so the trace is easier to understand.

// EXPERIMENT 1: Change this to simulate a larger or smaller model context window.
const int ContextWindowTokens = 500;

// EXPERIMENT 2: Change this to reserve more room for the model's answer.
const int ReservedResponseTokens = 150;

// Simple approximation. Replace this method with Microsoft.ML.Tokenizers later.
int EstimateTokens(string text) => (int)Math.Ceiling(text.Length / 4.0);
// This approximation assumes about four characters per token. It is useful for
// learning only. Code, URLs, non-English text, and model vocabularies can make
// real token counts differ significantly.

var providers = new IContextProvider[]
{
    // System context is critical and belongs in the System category.
    // Real-world example: "Never reveal customer card details."
    new StaticProvider(
        "System",
        "You are a helpful .NET assistant. Prefer concise, correct examples.",
        ContextPriority.Critical,
        ContextCategory.System),
    

    // EXPERIMENT 3: Add or remove memory chunks.
    // Real-world memory example: "The customer prefers email communication."
    new StaticProvider(
        "Memory",
        "The learner is new to context assembly and wants simple C# examples.",
        ContextPriority.High,
        ContextCategory.Memory,
        relevance: 0.95),

    // EXPERIMENT 4: Change Relevance to see retrieved chunks win before others.
    // Real-world retrieval example: two refund-policy articles with relevance
    // 0.98 and 0.72. The 0.98 article is considered first.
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
    // Real-world history example: older support messages may be useful but
    // should usually lose to current tools and retrieval.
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
// Real-world policy: retrieval=25 gives help articles substantial room,
// memory=20 preserves preferences, and history=10 keeps old conversation expendable.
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
// The assembler fetches providers, budgets chunks, selects context, and formats
// the final prompt. The returned result also contains selected/dropped traces.
var result = await assembler.AssembleAsync(UserQuery, policy);

// Print the generated prompt first so you can compare it with the budget trace.
Console.WriteLine("=== FINAL PROMPT ===");
Console.WriteLine(result.Prompt);
Console.WriteLine();
Console.WriteLine("=== DYNAMIC BUDGET TRACE ===");
// These values explain how the total context window was divided.
Console.WriteLine($"Context window: {result.Budget.ContextWindowTokens}");
Console.WriteLine($"Reserved for answer: {result.Budget.ReservedResponseTokens}");
Console.WriteLine($"Available prompt budget: {result.Budget.AvailableContextTokens}");
Console.WriteLine($"Mandatory tokens: {result.Budget.MandatoryTokens}");
Console.WriteLine($"Optional tokens: {result.Budget.OptionalTokens}");
Console.WriteLine($"Used context: {result.UsedContextTokens}");

// Every category reports demand and allocation. Demand is what providers supplied;
// allocation is what the policy assigned from the optional budget.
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