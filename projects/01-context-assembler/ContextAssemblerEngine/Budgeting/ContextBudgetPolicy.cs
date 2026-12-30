namespace ContextAssemblerEngine.Budgeting;

// READ THIS FILE AFTER Models.cs AND BEFORE DynamicBudgetCalculator.cs.
// This file describes policy: how large the model context is, how much room
// the answer needs, and how optional category weights compete.
//
// Real-world example: a model accepts 4096 prompt/answer tokens. If the application
// needs room for an approximately 800-token answer, only 3296 tokens remain for
// the prompt. This file turns that requirement into a reusable policy.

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
        // Model context must be positive. A 0-token context cannot contain a prompt.
        // Real model limits are usually fixed per model and should be configured
        // from model metadata rather than guessed.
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
        // This is the maximum space available for the assembled prompt.
        //
        // Example: 4096 context - 800 reserved answer = 3296 prompt tokens.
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
    // Weights are relative preferences, not guaranteed token counts.
    //
    // Example: a retrieval weight of 25 does not mean "always use 25 tokens".
    // It means retrieval competes more strongly than history with a weight of 10,
    // but the actual allocation is also limited by retrieval demand and available
    // optional budget.
    public IReadOnlyDictionary<ContextCategory, int> Weights { get; }

    // These defaults show the intended role of each category in the sample.
    // Larger values receive a larger share only when that category has demand.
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
