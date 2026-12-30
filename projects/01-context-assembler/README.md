# Context Assembler Engine

A .NET 8 playground for learning how AI prompts are assembled under a token budget.

## Start here

Run the console application:

```powershell
dotnet run --project .\ContextAssemblerEngine\ContextAssemblerEngine.csproj
```

The first implemented concept is dynamic token budgeting.

## Folder map

- `Assembly/` - assembles providers, chunks, and budget decisions into a prompt.
- `Budgeting/` - owns budget policies and demand-aware category allocation.
- `Providers/` - supplies context. `StaticProvider` is a learning provider.
- `Models.cs` - shared priorities, categories, chunks, and provider interface.

## Recommended source-reading order

Read and understand the files in this order:

1. [Models.cs](ContextAssemblerEngine/Models.cs) - shared context types.
2. [Providers/StaticProvider.cs](ContextAssemblerEngine/Providers/StaticProvider.cs) -
   the simplest source of context chunks.
3. [Budgeting/ContextBudgetPolicy.cs](ContextAssemblerEngine/Budgeting/ContextBudgetPolicy.cs) -
   model context limits and category weights.
4. [Budgeting/DynamicBudgetCalculator.cs](ContextAssemblerEngine/Budgeting/DynamicBudgetCalculator.cs) -
   mandatory-context validation and optional-category allocation.
5. [Assembly/ContextAssembler.cs](ContextAssemblerEngine/Assembly/ContextAssembler.cs) -
   provider orchestration, chunk selection, and prompt formatting.
6. [Program.cs](ContextAssemblerEngine/Program.cs) - runnable experiments and budget output.

Each file begins with comments describing its role and the file that should be
read before it. Inline comments explain the important budgeting steps.

## Dynamic budgeting concepts

1. `ContextWindowTokens` is the model's total context limit.
2. `ReservedResponseTokens` is removed before prompt assembly.
3. Critical chunks and the user query are mandatory.
4. Optional chunks are allocated according to category weight and actual demand.
5. Empty categories release unused tokens to categories that still have content.
6. Critical context that cannot fit throws an explicit overflow error.

In `Program.cs`, experiments are marked with comments. Try changing the
context window, response reservation, provider priorities, relevance scores,
and category weights.

## Planned stages

- Priority-based context injection
- Memory
- Retrieval
- Tool allocation
- Overflow prevention
- Ollama integration

## Documentation

- [FAQ: basic, intermediate, and advanced concepts](docs/FAQ.md)
