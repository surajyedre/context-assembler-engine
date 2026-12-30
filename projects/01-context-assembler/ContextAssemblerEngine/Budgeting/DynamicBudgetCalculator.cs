namespace ContextAssemblerEngine.Budgeting;

// READ THIS FILE AFTER ContextBudgetPolicy.cs.
// This file turns a policy plus context chunks into concrete category allocations.
//
// Real-world example: a support chatbot has 3296 prompt tokens available.
// Mandatory system instructions and the order question use 180 tokens.
// The remaining 3116 tokens are shared among memory, retrieval, tools, and
// history according to category weights and actual chunk demand.

/// <summary>
/// Shows how much text a category asked for and how many prompt tokens the
/// calculator allowed it to use.
/// </summary>
/// <remarks>
/// <para>
/// <paramref name="Weight"/> is the category's importance number from the
/// budget settings. It is only a preference, not a promise to give the category
/// that many tokens. The category must also have optional text to receive an
/// allocation.
/// </para>
/// <para>
/// <paramref name="DemandTokens"/> is the total size of the optional text in
/// this category. Text marked as critical is counted separately as mandatory
/// tokens on <see cref="ContextBudgetTrace"/>.
/// </para>
/// <para>
/// <paramref name="AllocatedTokens"/> is the maximum number of optional prompt
/// tokens the calculator allows this category to use. The assembler can still
/// use fewer tokens because it selects complete chunks in relevance order.
/// </para>
/// </remarks>
/// <param name="Category">The context category represented by this budget.</param>
/// <param name="Weight">The category's importance number from the budget settings.</param>
/// <param name="DemandTokens">The total tokens requested by optional chunks in this category.</param>
/// <param name="AllocatedTokens">The maximum optional prompt tokens allowed for this category.</param>
public sealed record CategoryBudget(
    ContextCategory Category,
    int Weight,
    int DemandTokens,
    int AllocatedTokens);

/// <summary>
/// Captures the inputs and results used to calculate a context budget so
/// callers can explain and inspect allocation decisions.
/// </summary>
/// <remarks>
/// <para>
/// This trace records the budget calculation but does not contain the selected
/// chunks. It is intended for observability, logging, diagnostics, and
/// explaining why a category received a particular allocation.
/// </para>
/// <para>
/// The main token relationships are:
/// <c>AvailableContextTokens = ContextWindowTokens - ReservedResponseTokens</c>
/// and
/// <c>OptionalTokens = AvailableContextTokens - MandatoryTokens</c>.
/// </para>
/// <para>
/// Category allocations are calculated only from optional chunks. Critical
/// chunks are mandatory and are selected before optional category allocation.
/// If mandatory chunks cannot fit, <see cref="DynamicBudgetCalculator.Calculate"/>
/// throws instead of producing a trace with an invalid or silently truncated
/// budget.
/// </para>
/// </remarks>
/// <param name="ContextWindowTokens">The total model context-window size.</param>
/// <param name="ReservedResponseTokens">Tokens reserved for the model's response.</param>
/// <param name="AvailableContextTokens">Tokens available for the prompt after reserving response tokens.</param>
/// <param name="MandatoryTokens">Tokens required by critical chunks.</param>
/// <param name="OptionalTokens">Tokens left for non-critical chunk allocation.</param>
/// <param name="CategoryBudgets">Per-category demand and allocation details.</param>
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
        // Step 1: Critical chunks are mandatory. User/system context normally
        // enters here, so it is counted before optional category allocation.
        var mandatoryChunks = chunks
            .Where(chunk => chunk.Priority == ContextPriority.Critical)
            .ToList();

        int mandatoryTokens = mandatoryChunks.Sum(chunk =>
            chunk.TokenCount > 0 ? chunk.TokenCount : 0);

        // Stop immediately instead of silently dropping critical instructions.
        // Example: if mandatory context needs 180 tokens but only 120 prompt
        // tokens remain, the assembler should reject this request or use a larger
        // context model. Silently removing a safety instruction is unacceptable.
        if (mandatoryTokens > policy.AvailableContextTokens)
        {
            throw new InvalidOperationException(
                $"Mandatory context requires {mandatoryTokens} tokens, but only " +
                $"{policy.AvailableContextTokens} prompt tokens are available.");
        }

        int optionalBudget = policy.AvailableContextTokens - mandatoryTokens;

        // Step 2: Everything not critical competes for the optional budget.
        // Example: order-status tool output, a refund-policy article, and an old
        // support greeting are all optional candidates.
        var optionalChunks = chunks
            .Where(chunk => chunk.Priority != ContextPriority.Critical)
            .ToList();

        var demands = optionalChunks
            .GroupBy(chunk => chunk.Category)
            .ToDictionary(
                group => group.Key,
                group => group.Sum(chunk => chunk.TokenCount));

        // Step 3: Only categories with positive demand and weight participate.
        // Empty categories do not consume or waste budget.
        var activeCategories = policy.Weights
            .Where(item => (demands.GetValueOrDefault(item.Key) > 0) && item.Value > 0)
            .OrderByDescending(item => item.Value)
            .ThenBy(item => item.Key)
            .ToList();

        var allocations = new Dictionary<ContextCategory, int>();
        int remainingBudget = optionalBudget;
        int remainingWeight = activeCategories.Sum(item => item.Value);

        // Step 4: Divide the tokens still available among the active categories.
        //
        // Think of "weight" as importance:
        // A category with weight 25 gets a larger share than one with weight 10.
        // But the category cannot receive more tokens than it actually needs.
        //
        // Example with 100 optional tokens:
        // Retrieval needs 200 tokens and has weight 25.
        // Memory needs 40 tokens and has weight 20.
        // History needs 80 tokens and has weight 10.
        //
        // The proposed share is:
        // remaining tokens x this category's weight / all remaining weights
        //
        // Retrieval is processed first, so it proposes:
        // 100 x 25 / (25 + 20 + 10) = about 46 tokens.
        // The real allocation is the smaller of the proposed share and the demand.
        foreach (var category in activeCategories)
        {
            // Demand is the total optional text available in this category.
            int demand = demands.GetValueOrDefault(category.Key);

            // Give this category a share of the tokens that are still available.
            // Ceiling rounds the proposed share up to a whole token.
            int share = remainingWeight == 0
                ? 0
                : (int)Math.Ceiling(
                    remainingBudget * (double)category.Value / remainingWeight);

            // Never give a category more tokens than it needs. For example,
            // a proposed share of 46 is limited to 40 if the category only
            // needs 40 tokens.
            int allocation = Math.Min(demand, share);
            allocations[category.Key] = allocation;

            // These tokens and this category's weight are now finished, so
            // remove them before calculating the next category's share.
            remainingBudget -= allocation;
            remainingWeight -= category.Value;
        }

        // If any weighted category ran out of demand, redistribute the remainder
        // to the highest-weighted category that still has content.
        // Example: retrieval supplied only 10 tokens but received 30 from a
        // weighted share. The unused 20 tokens can go to memory or history.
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
