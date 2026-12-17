using System.Text;

namespace ContextAssemblerEngine
{
    public class ContextAssembler
    {
        private readonly IEnumerable<IContextProvider> _providers;
        private readonly Func<string, int> _tokenCounter;

        public ContextAssembler(IEnumerable<IContextProvider> providers, Func<string, int> tokenCounter)
        {
            _providers = providers;
            _tokenCounter = tokenCounter;
        }

        public async Task<string> AssembleAsync(string userQuery, int maxTokenBudget, CancellationToken cancellationToken = default)
        {
            // 1. Fetch context chunks from all providers
            var tasks = _providers.Select(provider => provider.FetchContextAsync(userQuery, cancellationToken));
            var results = await Task.WhenAll(tasks);

            // 2. Flatten, score token counts and sort by priority
            var rankedChunks = results
                .SelectMany(chunks => chunks)
                .Select(c => c with { TokenCount = _tokenCounter(c.Content) })
                .OrderBy(c => c.Priority)
                .ToList();

            // 3. Pack into budget
            var selectedChunks = new List<ContextChunk>();
            int usedTokens = 0;

            foreach (var chunk in rankedChunks)
            {
                if (usedTokens + chunk.TokenCount <= maxTokenBudget)
                {
                    selectedChunks.Add(chunk);
                    usedTokens += chunk.TokenCount;
                }
                else if (chunk.Priority == ContextPriority.Critical)
                {
                   throw new InvalidOperationException($"Critical context chunk '{chunk.Source}' exceeds the token budget of {maxTokenBudget} tokens.");
                }
            }

            // 4. Format final prompt
            var builder = new StringBuilder();
            foreach (var group in selectedChunks.GroupBy(c => c.Source))
            {
                builder.AppendLine($"--- {group.Key.ToUpperInvariant()} Priority Context ---");
                foreach (var item in group)
                {
                    builder.AppendLine(item.Content);
                }
                builder.AppendLine();
            }

            return builder.ToString().Trim();
        }
    }
}