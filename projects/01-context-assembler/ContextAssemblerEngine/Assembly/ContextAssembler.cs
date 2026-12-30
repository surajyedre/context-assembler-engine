using System.Text;
using ContextAssemblerEngine.Budgeting;

namespace ContextAssemblerEngine.Assembly;

// READ THIS FILE AFTER the Budgeting folder.
// This is the orchestration layer: fetch providers, count chunks, calculate
// budgets, select chunks, and turn the result into a labeled prompt.
//
// Real-world example: a support request arrives. Memory may return customer
// preferences, Retrieval may find help articles, Tools may return order status,
// and History may return earlier messages. This class coordinates those sources.

public sealed record AssemblyResult(
    string Prompt,
    IReadOnlyList<ContextChunk> SelectedChunks,
    IReadOnlyList<ContextChunk> DroppedChunks,
    int UsedContextTokens,
    ContextBudgetTrace Budget);

public sealed class ContextAssembler
{
    private readonly IEnumerable<IContextProvider> _providers;
    private readonly Func<string, int> _tokenCounter;
    private readonly DynamicBudgetCalculator _budgetCalculator = new();

    public ContextAssembler(
        IEnumerable<IContextProvider> providers,
        Func<string, int> tokenCounter)
    {
        _providers = providers;
        _tokenCounter = tokenCounter;
    }

    public async Task<string> AssembleAsync(
        string userQuery,
        int maxTokenBudget,
        CancellationToken cancellationToken = default)
    {
        // This overload is convenient for beginners. It creates a policy with
        // 100 answer tokens reserved and returns only the prompt string.
        var policy = new ContextBudgetPolicy(
            contextWindowTokens: maxTokenBudget,
            reservedResponseTokens: 100);

        var result = await AssembleAsync(userQuery, policy, cancellationToken);
        return result.Prompt;
    }

    public async Task<AssemblyResult> AssembleAsync(
        string userQuery,
        ContextBudgetPolicy policy,
        CancellationToken cancellationToken = default)
    {
        // A prompt without a user question is not meaningful; fail early.
        // "What is the status of order 42?" must not disappear before the pipeline.
        if (string.IsNullOrWhiteSpace(userQuery))
        {
            throw new ArgumentException("A user query is required.", nameof(userQuery));
        }

        // Step 1: Ask every provider for context. Independent providers run
        // concurrently through Task.WhenAll.
        // Memory, retrieval, and order-status providers can run at the same time.
        var providerTasks = _providers.Select(provider =>
            provider.FetchContextAsync(userQuery, cancellationToken));
        var providerResults = await Task.WhenAll(providerTasks);

        // Step 2: Collect every context piece from all providers into one list.
        // If a provider did not report how many tokens a piece contains,
        // count the text now so the budget calculator can use it.
        var chunks = providerResults
            .SelectMany(result => result)
            .Select(chunk =>
            {
                int tokens = chunk.TokenCount > 0
                    ? chunk.TokenCount
                    : _tokenCounter(chunk.Content);
                return chunk with { TokenCount = Math.Max(1, tokens) };
            })
            .ToList();

        // Step 3: The user's question must always be included in the prompt.
        // Mark it as critical so the budget calculator reserves space for it.
        // This means retrieved articles, memory, or previous messages may be
        // left out, but the user's question will always remain.
        int queryTokens = Math.Max(1, _tokenCounter(userQuery));
        chunks.Add(new ContextChunk(
            "User",
            userQuery,
            ContextPriority.Critical,
            queryTokens,
            ContextCategory.UserQuery,
            Relevance: 1));

        // Step 4: Calculate how many prompt tokens are needed by required context.
        // Then decide how to divide the remaining tokens among the optional
        // categories, such as memory, retrieved articles, tools, and history.
        // The returned budget trace shows how much text each category had and
        // how many tokens it was allowed to use.
        var budget = _budgetCalculator.Calculate(policy, chunks);

        var selectedChunks = new List<ContextChunk>();
        var droppedChunks = new List<ContextChunk>();
        int usedTokens = 0;

        // Step 5: Add the required context to the prompt first.
        // The budget calculation already checked that this context fits.
        // This includes important safety instructions and the user's question;
        // optional context is considered only after these required pieces are added.
        foreach (var chunk in chunks.Where(chunk => chunk.Priority == ContextPriority.Critical))
        {
            selectedChunks.Add(chunk);
            usedTokens += chunk.TokenCount;
        }

        var optionalCategoryBudgets = budget.CategoryBudgets.ToDictionary(
            item => item.Category,
            item => item.AllocatedTokens);

        foreach (var category in policy.Weights
                     .OrderByDescending(item => item.Value)
                     .Select(item => item.Key))
        {
            // Category budget is the maximum token amount assigned to this category.
            // A 700-token Retrieval allocation is a limit, not a promise that every
            // retrieved article will fit.
            int categoryBudget = optionalCategoryBudgets.GetValueOrDefault(category);
            int categoryUsed = 0;

            // Step 6: Within each category, consider the most useful chunks first.
            // Chunks are ordered by priority, relevance, and then timestamp.
            // For example, a refund-policy article with 0.98 relevance is
            // considered before a related article with 0.72 relevance.
            var optionalChunks = chunks
                .Where(chunk =>
                    chunk.Category == category &&
                    chunk.Priority != ContextPriority.Critical)
                .OrderBy(chunk => chunk.Priority)
                .ThenByDescending(chunk => chunk.Relevance)
                .ThenByDescending(chunk => chunk.Timestamp)
                .ToList();

            foreach (var chunk in optionalChunks)
            {
                // Whole chunks are selected or dropped; the current version does
                // not partially truncate a chunk.
                // If 40 category tokens remain and history needs 60, the entire
                // history chunk is dropped rather than cut in the middle.
                if (categoryUsed + chunk.TokenCount <= categoryBudget)
                {
                    selectedChunks.Add(chunk);
                    categoryUsed += chunk.TokenCount;
                    usedTokens += chunk.TokenCount;
                }
                else
                {
                    droppedChunks.Add(chunk);
                }
            }
        }

        var prompt = FormatPrompt(selectedChunks);

        // Step 7: Return prompt plus an observable decision trace.
        // SelectedChunks shows what entered the prompt; DroppedChunks shows what
        // did not; Budget explains category demand and allocation.
        return new AssemblyResult(
            prompt,
            selectedChunks,
            droppedChunks,
            usedTokens,
            budget);
    }

    private static string FormatPrompt(IReadOnlyList<ContextChunk> chunks)
    {
        // Group into labeled sections so system, memory, retrieval, and history
        // remain understandable in the final prompt.
        // Example:
        // --- SYSTEM CONTEXT ---
        // Never reveal card details.
        //
        // --- RETRIEVAL CONTEXT ---
        // Refund policy: customers can request...
        var builder = new StringBuilder();

        foreach (var group in chunks
                     .GroupBy(chunk => chunk.Category)
                     .OrderBy(group => group.Key))
        {
            builder.AppendLine($"--- {group.Key.ToString().ToUpperInvariant()} CONTEXT ---");
            foreach (var chunk in group
                         .OrderBy(chunk => chunk.Priority)
                         .ThenByDescending(chunk => chunk.Relevance))
            {
                builder.AppendLine(chunk.Content);
            }

            builder.AppendLine();
        }

        return builder.ToString().Trim();
    }
}
