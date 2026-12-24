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
