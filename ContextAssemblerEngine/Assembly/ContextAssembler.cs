using System.Text;
using ContextAssemblerEngine.Budgeting;

namespace ContextAssemblerEngine.Assembly;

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
        if (string.IsNullOrWhiteSpace(userQuery))
        {
            throw new ArgumentException("A user query is required.", nameof(userQuery));
        }

        var providerTasks = _providers.Select(provider =>
            provider.FetchContextAsync(userQuery, cancellationToken));
        var providerResults = await Task.WhenAll(providerTasks);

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

        int queryTokens = Math.Max(1, _tokenCounter(userQuery));
        chunks.Add(new ContextChunk(
            "User",
            userQuery,
            ContextPriority.Critical,
            queryTokens,
            ContextCategory.UserQuery,
            Relevance: 1));

        var budget = _budgetCalculator.Calculate(policy, chunks);

        var selectedChunks = new List<ContextChunk>();
        var droppedChunks = new List<ContextChunk>();
        int usedTokens = 0;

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
            int categoryBudget = optionalCategoryBudgets.GetValueOrDefault(category);
            int categoryUsed = 0;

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

        return new AssemblyResult(
            prompt,
            selectedChunks,
            droppedChunks,
            usedTokens,
            budget);
    }

    private static string FormatPrompt(IReadOnlyList<ContextChunk> chunks)
    {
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
