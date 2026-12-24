namespace ContextAssemblerEngine.Budgeting;

public sealed record CategoryBudget(
    ContextCategory Category,
    int Weight,
    int DemandTokens,
    int AllocatedTokens);

public sealed record ContextBudgetTrace(
    int ContextWindowTokens,
    int ReservedResponseTokens,
    int AvailableContextTokens,
    int MandatoryTokens,
    int OptionalTokens,
    IReadOnlyList<CategoryBudget> CategoryBudgets);

/// <summary>
/// Splits optional context between categories based on both configured
/// weights and actual demand. Empty categories give their unused budget
/// back to categories that still have content.
/// </summary>
public sealed class DynamicBudgetCalculator
{
    public ContextBudgetTrace Calculate(
        ContextBudgetPolicy policy,
        IReadOnlyList<ContextChunk> chunks)
    {
        var mandatoryChunks = chunks
            .Where(chunk => chunk.Priority == ContextPriority.Critical)
            .ToList();

        int mandatoryTokens = mandatoryChunks.Sum(chunk =>
            chunk.TokenCount > 0 ? chunk.TokenCount : 0);

        if (mandatoryTokens > policy.AvailableContextTokens)
        {
            throw new InvalidOperationException(
                $"Mandatory context requires {mandatoryTokens} tokens, but only " +
                $"{policy.AvailableContextTokens} prompt tokens are available.");
        }

        int optionalBudget = policy.AvailableContextTokens - mandatoryTokens;

        var optionalChunks = chunks
            .Where(chunk => chunk.Priority != ContextPriority.Critical)
            .ToList();

        var demands = optionalChunks
            .GroupBy(chunk => chunk.Category)
            .ToDictionary(
                group => group.Key,
                group => group.Sum(chunk => chunk.TokenCount));

        var activeCategories = policy.Weights
            .Where(item => (demands.GetValueOrDefault(item.Key) > 0) && item.Value > 0)
            .OrderByDescending(item => item.Value)
            .ThenBy(item => item.Key)
            .ToList();

        var allocations = new Dictionary<ContextCategory, int>();
        int remainingBudget = optionalBudget;
        int remainingWeight = activeCategories.Sum(item => item.Value);

        foreach (var category in activeCategories)
        {
            int demand = demands.GetValueOrDefault(category.Key);

            int share = remainingWeight == 0
                ? 0
                : (int)Math.Ceiling(
                    remainingBudget * (double)category.Value / remainingWeight);

            int allocation = Math.Min(demand, share);
            allocations[category.Key] = allocation;
            remainingBudget -= allocation;
            remainingWeight -= category.Value;
        }

        // If any weighted category ran out of demand, redistribute the remainder
        // to the highest-weighted category that still has content.
        if (remainingBudget > 0)
        {
            var recipientList = activeCategories
                .Where(item => allocations[item.Key] < demands.GetValueOrDefault(item.Key))
                .OrderByDescending(item => item.Value)
                .Take(1)
                .ToList();

            if (recipientList.Count > 0)
            {
                var recipient = recipientList[0];
                int extra = Math.Min(
                    remainingBudget,
                    demands[recipient.Key] - allocations[recipient.Key]);
                allocations[recipient.Key] += extra;
            }
        }

        var categoryBudgets = policy.Weights
            .Select(item => new CategoryBudget(
                item.Key,
                item.Value,
                demands.GetValueOrDefault(item.Key),
                allocations.GetValueOrDefault(item.Key)))
            .OrderByDescending(item => item.Weight)
            .ToList();

        return new ContextBudgetTrace(
            policy.ContextWindowTokens,
            policy.ReservedResponseTokens,
            policy.AvailableContextTokens,
            mandatoryTokens,
            optionalBudget,
            categoryBudgets);
    }
}
