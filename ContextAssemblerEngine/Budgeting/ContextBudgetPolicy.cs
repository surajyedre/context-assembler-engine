namespace ContextAssemblerEngine.Budgeting;

public sealed record ContextCategoryWeight(ContextCategory Category, int Weight);

/// <summary>
/// Defines how a model's context window is divided, while preserving
/// reserved space for the model to generate an answer.
/// </summary>
public sealed class ContextBudgetPolicy
{
    public ContextBudgetPolicy(
        int contextWindowTokens,
        int reservedResponseTokens,
        IReadOnlyDictionary<ContextCategory, int>? weights = null)
    {
        if (contextWindowTokens <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(contextWindowTokens));
        }

        if (reservedResponseTokens < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(reservedResponseTokens));
        }

        if (reservedResponseTokens >= contextWindowTokens)
        {
            throw new ArgumentOutOfRangeException(
                nameof(reservedResponseTokens),
                "The response reservation must leave room for prompt context.");
        }

        ContextWindowTokens = contextWindowTokens;
        ReservedResponseTokens = reservedResponseTokens;
        AvailableContextTokens = contextWindowTokens - reservedResponseTokens;
        Weights = weights ?? DefaultWeights;

        if (Weights.Any(item => item.Value < 0))
        {
            throw new ArgumentException("Budget weights cannot be negative.");
        }
    }

    public int ContextWindowTokens { get; }
    public int ReservedResponseTokens { get; }
    public int AvailableContextTokens { get; }
    public IReadOnlyDictionary<ContextCategory, int> Weights { get; }

    public static IReadOnlyDictionary<ContextCategory, int> DefaultWeights { get; } =
        new Dictionary<ContextCategory, int>
        {
            [ContextCategory.UserQuery] = 10,
            [ContextCategory.System] = 20,
            [ContextCategory.Memory] = 20,
            [ContextCategory.Retrieval] = 25,
            [ContextCategory.Tools] = 15,
            [ContextCategory.History] = 10,
            [ContextCategory.Other] = 5
        };
}
