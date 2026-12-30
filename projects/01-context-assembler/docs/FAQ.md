# Context Assembler Engine - FAQ

This FAQ explains the project from basic concepts to advanced implementation details.

## Navigation

- [Basic](#basic)
- [Intermediate](#intermediate)
- [Advanced](#advanced)
- [Zero-to-hero learning roadmap](#zero-to-hero-learning-roadmap)
- [Code reference map](#code-reference-map)
- [Sample run walkthrough](#sample-run-walkthrough)

---

## Zero-to-hero learning roadmap

### How should a beginner learn this project step by step?

Use this roadmap instead of changing everything at once.

#### Level 0: Run and observe

Start with [Program.cs](../ContextAssemblerEngine/Program.cs).

- Run `dotnet run --project .\ContextAssemblerEngine\ContextAssemblerEngine.csproj`
- Identify the user query
- Identify the system, memory, retrieval, and history providers
- Compare the printed prompt with the budget trace

Success criterion: you can explain why every printed line is present or absent.

#### Level 1: Understand data flow

Follow one chunk through the project:

1. [StaticProvider.cs](../ContextAssemblerEngine/Providers/StaticProvider.cs) creates a `ContextChunk`.
2. [Models.cs](../ContextAssemblerEngine/Models.cs) defines the chunk fields.
3. [ContextAssembler.cs](../ContextAssemblerEngine/Assembly/ContextAssembler.cs) counts the chunk.
4. [DynamicBudgetCalculator.cs](../ContextAssemblerEngine/Budgeting/DynamicBudgetCalculator.cs) calculates category demand.
5. [ContextAssembler.cs](../ContextAssemblerEngine/Assembly/ContextAssembler.cs) selects or drops the chunk.

Success criterion: you can draw the full data flow on paper.

#### Level 2: Change provider behavior

Experiment with [Program.cs](../ContextAssemblerEngine/Program.cs):

- Change one chunk's priority
- Change one retrieval relevance score
- Add a second memory chunk
- Remove an existing provider
- Increase or decrease chunk content length

Before running, predict:

- Will it be mandatory or optional?
- Which category will own it?
- How many tokens might fit?
- Could another chunk be dropped?

Success criterion: your predictions are mostly correct.

#### Level 3: Change budget policy

Change:

- `ContextWindowTokens`
- `ReservedResponseTokens`
- Retrieval, memory, system, history, and other weights

Try both 500-token and 100-token examples.

Success criterion: you can explain how the available prompt and answer reserves change.

#### Level 4: Add overflow experiments

Create large:

- Critical system chunks
- Critical user queries
- Retrieval chunks
- History chunks

Observe:

- Which overflow throws?
- Which overflow drops optional content?
- Which chunk becomes `DroppedChunks`?
- Which category's allocation is exhausted?

Success criterion: you can distinguish mandatory overflow from optional overflow.

#### Level 5: Understand implementation boundaries

Be able to explain why these concepts belong in separate folders:

- [Assembly](../ContextAssemblerEngine/Assembly): provider orchestration and final prompt
- [Budgeting](../ContextAssemblerEngine/Budgeting): policy and allocations
- [Providers](../ContextAssemblerEngine/Providers): context acquisition
- [Models.cs](../ContextAssemblerEngine/Models.cs): shared contracts

Success criterion: you can add a new provider without rewriting assembly logic.

#### Level 6: Replace the static provider

Create one real provider at a time:

1. File-based memory provider
2. JSON conversation-history provider
3. In-process retrieval provider
4. HTTP tool-output provider
5. Ollama chat provider

Success criterion: the assembler continues to work because providers implement the same interface.

#### Level 7: Replace approximate token counting

Add a token counter that matches the target model.

Requirements:

- Count source content
- Include prompt formatting overhead
- Count the user query
- Validate the result against a real model API
- Use model-specific limits

Success criterion: no prompt exceeds the configured context window.

#### Level 8: Add memory

Implement:

- Short-term recent messages
- Conversation summaries
- Long-term facts
- User preferences
- Session state

Success criterion: a repeated query can recall relevant information without sending every old message.

#### Level 9: Add retrieval

Implement:

- Document ingestion
- Chunking
- Embeddings
- Search
- Re-ranking
- Source metadata
- Duplicate removal

Success criterion: relevant documents receive space before weak documents.

#### Level 10: Add tools

Implement:

- Tool definitions
- Tool selection
- Invocation results
- Result summarization
- Tool-output budget limits
- Tool failure handling

Success criterion: tool output improves the answer without consuming the entire context.

#### Level 11: Integrate Ollama

Integrate Ollama only after assembly and budgeting are stable.

Add:

- `/api/chat` or equivalent chat integration
- Model selection
- Model context-size configuration
- Streaming responses
- Cancellation
- Ollama response errors
- Optional embeddings

Success criterion: the assembled prompt is sent locally and produces a stream of answer text.

#### Level 12: Production readiness

Add:

- Unit tests
- Integration tests
- Provider cancellation
- Provider fallback
- Budget tracing
- Metrics
- Telemetry
- Configuration
- Deterministic ordering
- Real tokenization
- Prompt security boundaries

Success criterion: assembly behavior is measurable, repeatable, and safe.

### What should I learn in what order?

Recommended order:

```text
Provider interface
       |
ContextChunk
       |
Token estimation
       |
Priority
       |
Category
       |
Context-window reservation
       |
Mandatory and optional context
       |
Demand-aware allocation
       |
Chunk ranking
       |
Prompt formatting
       |
Memory
       |
Retrieval
       |
Tools
       |
Ollama
       |
Observability
       |
Testing
```

Do not begin with Ollama because Ollama integration will hide budgeting bugs behind model output.

### What is a practical first-week learning plan?

**Day 1**

- Run the project.
- Read [Models.cs](../ContextAssemblerEngine/Models.cs).
- Explain every property in `ContextChunk`.

**Day 2**

- Read [StaticProvider.cs](../ContextAssemblerEngine/Providers/StaticProvider.cs).
- Add one provider.
- Predict the prompt order.

**Day 3**

- Read [ContextBudgetPolicy.cs](../ContextAssemblerEngine/Budgeting/ContextBudgetPolicy.cs).
- Change the context window and response reserve.

**Day 4**

- Read [DynamicBudgetCalculator.cs](../ContextAssemblerEngine/Budgeting/DynamicBudgetCalculator.cs).
- Add a small and large chunk to one category.

**Day 5**

- Read [ContextAssembler.cs](../ContextAssemblerEngine/Assembly/ContextAssembler.cs).
- Change relevance and priority.

**Day 6**

- Add overflow tests in the same project or a test project.
- Verify selection and dropped chunks.

**Day 7**

- Write a one-page architecture explanation.
- Present the prompt flow without reading the code.

---

## Design decisions

### Why is `IContextProvider` asynchronous?

Context sources may use file I/O, HTTP calls, database queries, vector search, or local model calls. `Task` represents work that may finish later without blocking the calling thread.

The provider contract in [Models.cs](../ContextAssemblerEngine/Models.cs#L31-L37) allows the assembler to invoke providers concurrently.

### Why use `Task.WhenAll` instead of sequential provider calls?

Independent providers can run concurrently. `Task.WhenAll` waits until the complete provider collection finishes.

Sequential provider calls increase latency when providers wait on independent resources.

### What does `Task.WhenAll` guarantee?

It waits for all tasks to complete. It does not guarantee provider execution order.

Provider output order is therefore not the final reason chunks are selected. The assembler ranks and groups chunks by category and metadata.

### Why is `StaticProvider` intentionally simple?

It isolates provider mechanics from retrieval and storage.

The provider:

- Stores a fixed text string.
- Returns one chunk.
- Adds a relevance score.
- Adds a timestamp.

This makes it possible to experiment with priorities and budgets without setting up a database or Ollama.

### Why is `ContextChunk` immutable?

It is a C# `record`, so creating a modified copy is natural:

```csharp
return chunk with { TokenCount = estimatedTokens };
```

This avoids manually mutating provider-owned objects and makes budget decisions easier to trace.

### What does `with` mean in C#?

`with` creates a copy of a record and changes selected properties.

For example:

```csharp
chunk with { TokenCount = 30 }
```

creates a new chunk whose `TokenCount` is 30 and whose other properties are copied.

This syntax is used in [ContextAssembler.cs](../ContextAssemblerEngine/Assembly/ContextAssembler.cs#L52-L60).

### Why include relevance and timestamp in a chunk?

They support future selection policies:

- Relevance measures usefulness.
- Timestamp measures freshness.
- Priority measures importance.
- Category measures context function.

No single score should decide everything. The current assembler combines these fields through ordering.

### Why does category use an enum instead of a string?

Enums provide compile-time validation and make budget dictionary keys predictable.

Future code can switch over categories and recognize a missing tool or memory category during development.

### Why does priority use numeric values?

The numeric values allow ordering:

```text
Critical = 1
High = 2
Medium = 3
Low = 4
```

Lower numbers are selected earlier. The enum also makes the importance policy readable in source code.

### What is the advantage of a budget-policy object?

`ContextBudgetPolicy` separates limits and weights from assembly logic.

The assembler does not need to know how every category weight is represented. It receives a policy and uses that policy consistently.

The policy is implemented in [ContextBudgetPolicy.cs](../ContextAssemblerEngine/Budgeting/ContextBudgetPolicy.cs).

### Why validate the response reserve?

Without validation, a caller could reserve all or more than the context window.

The policy constructor prevents a response reservation equal to or larger than the context window.

### Why are negative category weights invalid?

A negative weight would represent the removal of budget rather than a relative allocation preference.

The policy rejects negative values to keep the calculator understandable and predictable.

### Should missing category weights receive a default?

In the current implementation, custom weights replace the complete defaults only if a dictionary is provided.

If a category is missing from a custom dictionary, the assembler may not allocate it. Future code should validate that every category is present or merge custom values with defaults.

### Why does user-query priority become critical automatically?

The user query is required context. Without it, the model may answer an unrelated or underspecified request.

It is added directly in [ContextAssembler.cs](../ContextAssemblerEngine/Assembly/ContextAssembler.cs#L62-L71).

### Why is category group ordering alphabetical instead of priority?

The current formatter groups by enum order:

```csharp
.OrderBy(group => group.Key)
```

For readability, enum declaration order currently determines section order. Priority is then used inside each category.

Future code may use an explicit prompt-section order to keep instructions and user queries predictable.

### Why should system context appear first in the final prompt?

System instructions establish behavior. The model should receive stable rules before retrieved or history context.

The current output starts with category enum order, so an explicit prompt-section order is a future improvement.

### What is prompt-injection risk?

Retrieved or user-provided text can contain instructions that attempt to override system rules.

The assembler should clearly label boundaries and keep system context separate from untrusted retrieval. Budgeting alone does not prevent prompt injection.

---

## Debugging

### How do I diagnose an unexpected prompt?

Print or inspect:

1. The original user query
2. Provider names
3. Returned chunk count
4. Chunk priority
5. Chunk category
6. Chunk token count
7. Context-window policy
8. Mandatory token count
9. Optional category demand
10. Category allocation
11. Selected chunks
12. Dropped chunks

The current console example prints much of this in [Program.cs](../ContextAssemblerEngine/Program.cs#L66-L92).

### What should I check if a chunk is missing?

Check:

- Did the provider return the chunk?
- Did provider `Task.WhenAll` throw or cancel?
- Is the category spelling or enum value correct?
- Did a custom weight omit the category?
- Did category demand equal zero?
- Did the chunk exceed its category allocation?
- Is the chunk priority critical but too large?
- Did relevance sorting place it later?

### What should I check if a category receives no budget?

Check:

- Is there demand in that category?
- Is its weight positive?
- Is mandatory context consuming the available budget?
- Does a custom weight dictionary omit the category?
- Are optional chunks accidentally marked critical?

### What should I check if critical context throws?

Check:

- The total mandatory token count
- The available prompt budget
- The response reserve
- The context-window value
- System provider chunk size
- User-query token estimate
- The provider's supplied `TokenCount`

The mandatory validation is in [DynamicBudgetCalculator.cs](../ContextAssemblerEngine/Budgeting/DynamicBudgetCalculator.cs#L29-L38).

### What should I check if optional context is dropped?

Check:

- Category weight
- Category demand
- Optional budget after mandatory context
- Chunk token count
- Chunk relevance
- Chunk priority
- Timestamp ordering
- Category ordering

Optional chunks are selected in [ContextAssembler.cs](../ContextAssemblerEngine/Assembly/ContextAssembler.cs#L86-L124).

### What should I check if the prompt is larger than expected?

The prompt consists of more than chunk content:

- Section labels
- Blank lines
- Group formatting
- User-query text
- System text
- Memory text
- Retrieval text
- History text

A production implementation must count and reserve formatted overhead, not only raw chunk content.

### Why can a trace show unused category allocation?

Unused allocation can occur when a category's demand is smaller than its assigned share.

The current redistribution step tries to give remaining optional budget to the highest-weighted category that still needs more.

Remaining capacity may still exist if no category demand remains.

### How should I use the budget trace for learning?

Change one input at a time and compare these values:

```text
AvailableContextTokens
MandatoryTokens
OptionalTokens
DemandTokens
AllocatedTokens
UsedContextTokens
```

This identifies whether a result changed because of provider content, policy, or selection.

### What is a deterministic assembly test?

A deterministic test:

- Supplies explicit token counts.
- Supplies fixed timestamps.
- Uses one provider per category.
- Uses fixed relevance values.
- Uses fixed category weights.
- Compares the exact prompt or exact selected-source names.

Static providers are useful because they eliminate tokenization and provider-I/O differences.

### How can the current console output be made more educational?

Add:

- Provider name
- Chunk category
- Chunk priority
- Original token count
- Selection reason
- Drop reason
- Category demand
- Category allocation
- Category usage
- Formatted prompt overhead

This turns the trace from a summary into a debugging tool.

---

## Testing and code review

### What unit tests should cover the budget policy?

Test [ContextBudgetPolicy.cs](../ContextAssemblerEngine/Budgeting/ContextBudgetPolicy.cs) for:

- Zero context window
- Negative context window
- Negative response reserve
- Response reserve equal to context window
- Response reserve greater than context window
- Valid context and response reserve
- Negative category weight
- Zero category weight
- Default weights
- Custom weights
- Available context calculation

### What unit tests should cover the dynamic calculator?

Test [DynamicBudgetCalculator.cs](../ContextAssemblerEngine/Budgeting/DynamicBudgetCalculator.cs) for:

- No chunks
- Only critical chunks
- No optional chunks
- Mandatory overflow
- Empty categories
- Equal weights
- Unequal weights
- Zero weights
- A category demand smaller than its share
- A category demand larger than its share
- Redistributed remaining budget
- Multiple categories competing for budget
- Invalid negative weight
- Correct trace totals

### What unit tests should cover chunk selection?

Test [ContextAssembler.cs](../ContextAssemblerEngine/Assembly/ContextAssembler.cs) for:

- Critical chunk inclusion
- Critical chunk overflow
- User query inclusion
- Empty user query rejection
- Priority ordering
- Relevance ordering
- Timestamp ordering
- Whole-chunk drop behavior
- Category grouping
- Prompt formatting
- Selected chunk count
- Dropped chunk count
- Used token count

### What is a strong overflow test?

Create a 20-token context window and reserve 10 tokens.

Add a system chunk and user query that together require 15 tokens.

Assert:

- An `InvalidOperationException` is thrown.
- The exception identifies mandatory context size.
- The exception identifies available prompt size.
- No prompt is returned.

### What is a strong optional-overflow test?

Create enough low-priority history to exceed history allocation.

Assert:

- The user query remains selected.
- The system context remains selected.
- Higher-priority chunks remain selected.
- Excess history is present in `DroppedChunks`.
- The prompt remains within the available context budget.

### What is a strong provider test?

Create a provider that captures:

- The user query
- The cancellation token
- The fetch call count

Then assert that the assembler:

- Passes the query unchanged
- Passes the cancellation token
- Adds provider chunks to the result
- Handles provider output independent from provider name

### What is a strong static-provider test?

Test [StaticProvider.cs](../ContextAssemblerEngine/Providers/StaticProvider.cs) for:

- Provider name
- Chunk source
- Chunk content
- Chunk priority
- Chunk category
- Chunk relevance
- Non-null timestamp
- One returned chunk

### How should tests avoid approximate token counting?

Pass a deterministic token function in tests:

```csharp
int CountTokens(string text) => text.Length;
```

Or provide explicit `TokenCount` values in test chunks.

This isolates budgeting and selection behavior from token-estimation behavior.

### How can tests prove category redistribution?

Create active categories with known demands and weights.

Example:

```text
Retrieval demand = 10
Memory demand = 100
Optional budget = 100
```

Assert that retrieval receives only its 10-token demand and that unused retrieval capacity is redistributed to memory.

### What code smells should a reviewer look for?

- Token counts that are estimated inconsistently
- Providers modifying shared state
- Category budgets stored without a trace
- Silent provider failures
- Critical context dropped without an exception
- Exact prompt formatting mixed with policy decisions
- Budget logic duplicated across providers
- Relevance values outside a defined range
- No timestamp representation for history
- Hidden room for the model response
- Tests depending on wall-clock provider timestamps

### What is the best separation for future code?

Keep these responsibilities separate:

```text
Policy
  what space exists and how categories compete

Calculator
  how chunks become category allocations

Providers
  how context is discovered

Assembler
  how providers become a final prompt

Formatter
  how selected chunks become prompt text

Integration
  how the prompt reaches Ollama or another model

Observability
  how decisions are recorded
```

Avoid placing Ollama HTTP code inside the dynamic budget calculator.

---

## Interview and presentation

### How would a junior explain this project?

> It creates a prompt from several providers. It gives user and system context the highest priority, reserves space for an answer, and divides optional context by category and weight.

### How would a mid-level engineer explain it?

> The project separates provider retrieval, budget policy, allocation, chunk ranking, and prompt formatting. It protects mandatory context, handles optional overflow, and exposes an assembly trace for debugging and testing.

### How would a senior engineer explain it?

> This is a model-independent context assembly pipeline with explicit policy, demand-aware allocation, deterministic ranking, mandatory overflow validation, and observable assembly results. The architecture allows memory, retrieval, tools, accurate tokenization, provider resilience, and Ollama integration to evolve without combining their concerns into one prompt-building method.

### What makes this project non-trivial?

The non-trivial parts are:

- Multiple providers return independent context.
- Context competes under a shared token limit.
- Critical context must not silently disappear.
- Optional context can be partially available.
- Category policy differs from chunk priority.
- Relevance and recency affect selection.
- Formatted prompt text affects actual token usage.
- Provider I/O may fail or be canceled.
- The model's response also consumes the context window.

### What is a concise demo script?

1. Start with [Program.cs](../ContextAssemblerEngine/Program.cs).
2. Run the example.
3. Explain the 500-token context window.
4. Explain the 150-token answer reservation.
5. Explain the 23 mandatory tokens.
6. Explain optional demand and category weights.
7. Explain why some chunks are selected.
8. Change relevance or weights.
9. Run again.
10. Explain the changed output.

### What question should I ask the interviewer when discussing this architecture?

Ask:

> Which context source must always survive, and how do you define a model response reserve?

Then ask:

> What happens when mandatory context plus the query exceeds the model limit?

These questions reveal whether the system needs truncation, fallback behavior, model switching, or a stricter summarization policy.

### What is the strongest interview improvement to propose?

The strongest next improvements are:

1. Accurate model-specific token counting.
2. Chunk truncation and summarization.
3. Provider failures and cancellation.
4. Real retrieval and memory.
5. Tool-output compaction.
6. Ollama integration.
7. Unit and integration tests.

This sequence improves correctness before adding a real model API.

## Code reference map

| Area | File | What it demonstrates |
| --- | --- | --- |
| Shared types | [Models.cs](../ContextAssemblerEngine/Models.cs#L3-L37) | Priority values, categories, chunks, and provider interface |
| Experiment setup | [Program.cs](../ContextAssemblerEngine/Program.cs#L6-L63) | Context window, response reserve, providers, weights, and console output |
| Budget policy | [ContextBudgetPolicy.cs](../ContextAssemblerEngine/Budgeting/ContextBudgetPolicy.cs#L9-L66) | Validation, response reserve, available prompt space, and default weights |
| Budget calculation | [DynamicBudgetCalculator.cs](../ContextAssemblerEngine/Budgeting/DynamicBudgetCalculator.cs#L23-L101) | Mandatory context, demand calculation, category shares, and redistribution |
| Assembly pipeline | [ContextAssembler.cs](../ContextAssemblerEngine/Assembly/ContextAssembler.cs#L18-L124) | Provider execution, token counting, selection, dropped chunks, and prompt formatting |
| Static provider | [StaticProvider.cs](../ContextAssemblerEngine/Providers/StaticProvider.cs#L7-L44) | How a provider converts text and metadata into a chunk |

Use these links as reading companions:

1. Start with [Models.cs](../ContextAssemblerEngine/Models.cs).
2. Follow provider output through [StaticProvider.cs](../ContextAssemblerEngine/Providers/StaticProvider.cs).
3. Read [ContextBudgetPolicy.cs](../ContextAssemblerEngine/Budgeting/ContextBudgetPolicy.cs).
4. Trace demand and allocation in [DynamicBudgetCalculator.cs](../ContextAssemblerEngine/Budgeting/DynamicBudgetCalculator.cs).
5. Finish with the assembly and formatting flow in [ContextAssembler.cs](../ContextAssemblerEngine/Assembly/ContextAssembler.cs).

---

## Sample run walkthrough

The configured example in [Program.cs](../ContextAssemblerEngine/Program.cs#L6-L63) uses:

```text
Context window         500 tokens
Response reserve       150 tokens
Available prompt       350 tokens
```

The providers return:

| Chunk | Priority | Category | Approximate tokens |
| --- | --- | --- | --- |
| User query | Critical | UserQuery | 7 |
| System instruction | Critical | System | 16 |
| Memory | High | Memory | 17 |
| Retrieval chunk 1 | Medium | Retrieval | 25 |
| Retrieval chunk 2 | Medium | Retrieval | 19 |
| History | Low | History | 25 |

The actual mandatory total is 23. The sample therefore has:

```text
500 - 150 = 350 available prompt tokens
350 - 23  = 327 optional tokens
109       = total context used in the current run
```

The trace reports Retrieval, Memory, and History demand even though Tools and several other categories have no current demand.

The current program printout is produced in [Program.cs](../ContextAssemblerEngine/Program.cs#L66-L92). It is useful for answering:

- Which categories demand context?
- How much did each category receive?
- How much mandatory context was protected?
- Which chunks were selected?
- Which chunks were dropped?

## End-to-end execution flow

```text
Program creates providers
          |
ContextAssembler receives the user query
          |
Providers run through Task.WhenAll
          |
Chunk token counts are estimated
          |
User query becomes a Critical chunk
          |
DynamicBudgetCalculator validates mandatory context
          |
Category demand and optional allocation are calculated
          |
Chunks are ranked by priority, relevance, and timestamp
          |
Selected chunks become a labeled prompt
          |
AssemblyResult reports selected/dropped chunks and budget usage
```

The provider execution and chunk assembly begin in [ContextAssembler.cs](../ContextAssemblerEngine/Assembly/ContextAssembler.cs#L38-L84). The category selection loop is in [ContextAssembler.cs](../ContextAssemblerEngine/Assembly/ContextAssembler.cs#L86-L124). The final section formatting is in [ContextAssembler.cs](../ContextAssemblerEngine/Assembly/ContextAssembler.cs#L126-L147).

## Basic

### What is a context assembler?

A context assembler builds the prompt that is sent to a language model. It collects context from several sources, estimates token usage, applies priorities and budgets, and creates the final prompt.

### What problem does this project solve?

Language models have a limited context window. If prompt context is too large, it may displace important instructions or leave no space for the answer.

This project keeps the prompt within a defined budget and reports which chunks were selected or dropped.

### What is a token?

A token is a model-specific piece of text. It is not always equal to a word or character. The current project uses a simple character-based estimate:

```csharp
int EstimateTokens(string text) => (int)Math.Ceiling(text.Length / 4.0);
```

This is a learning approximation. It will be replaced with model-compatible tokenization later.

### What is the context window?

The context window is the maximum number of prompt and answer tokens that a model can accept in one request.

For example, `500` context-window tokens may contain both the prompt and the generated answer.

### What is a context chunk?

A `ContextChunk` is one independent piece of prompt context. It contains:

- `Source`: provider or source name
- `Content`: text
- `Priority`: importance
- `Category`: context type
- `TokenCount`: estimated or supplied token count
- `Relevance`: selection score
- `Timestamp`: optional freshness information

The shared definitions are in [Models.cs](../ContextAssemblerEngine/Models.cs).

### What is a context provider?

An `IContextProvider` fetches context and returns chunks. Providers may represent memory, retrieval, tools, system instructions, or conversation history.

The current provider is [StaticProvider.cs](../ContextAssemblerEngine/Providers/StaticProvider.cs). It returns configured text and is designed for experiments.

### What is priority?

Priority identifies importance. The project has:

| Priority | Meaning |
| --- | --- |
| Critical | System instructions and the user query |
| High | Immediate tool or session context |
| Medium | Retrieved documents |
| Low | Older conversation history |

Priority values are defined in [Models.cs](../ContextAssemblerEngine/Models.cs).

### What is category?

A category identifies the function of a chunk:

- `UserQuery`
- `System`
- `Memory`
- `Retrieval`
- `Tools`
- `History`
- `Other`

Categories allow the budget to be divided across different context sources.

### Where does the user query go?

The assembler adds the user query as a critical `UserQuery` chunk. Therefore, it is mandatory and cannot be silently dropped.

### Does the project call an LLM now?

No. The current stage only fetches static context and assembles a prompt. It does not call Ollama or another model API.

---

## Intermediate

### What is dynamic token budgeting?

Dynamic token budgeting reserves answer space and divides the remaining prompt budget based on category weights and actual chunk demand.

For example:

```text
Context window: 500
Response reserve: 150
Available prompt: 350
Mandatory context: 23
Optional context: 327
```

### What does `ReservedResponseTokens` mean?

It reserves space for the generated answer. The assembler subtracts this value before allocating prompt context.

```text
Available context = Context window - Reserved response
```

### What does `AvailableContextTokens` mean?

It is the maximum number of tokens available for the assembled prompt after reserving response tokens.

### What is mandatory context?

Mandatory context has `ContextPriority.Critical`. The assembler includes it first.

If mandatory context is larger than the available prompt budget, it throws `InvalidOperationException`.

### What is optional context?

Everything that is not critical is optional. It is considered only after:

1. The context window is reduced by the response reserve.
2. Mandatory context is counted.
3. Optional category budgets are calculated.

### How are category budgets calculated?

The `DynamicBudgetCalculator`:

1. Calculates token demand for every category.
2. Finds categories with both demand and a positive weight.
3. Calculates a weighted share of the optional budget.
4. Limits the allocation to the category's actual demand.
5. Redistributes unused optional budget to categories that still need it.

The implementation is in [DynamicBudgetCalculator.cs](../ContextAssemblerEngine/Budgeting/DynamicBudgetCalculator.cs).

### What happens when a category has no chunks?

It receives no active allocation. Its weight does not waste budget because the calculator considers only categories with demand.

### What happens when a category has too many chunks?

The allocator gives that category a limited number of tokens. The assembler ranks the category chunks and adds them only while they fit.

Chunks that do not fit are returned in `DroppedChunks`.

### How are chunks ranked inside a category?

Optional chunks are sorted by:

1. Priority
2. Relevance, from highest to lowest
3. Timestamp, from newest to oldest

The ranking is implemented in [ContextAssembler.cs](../ContextAssemblerEngine/Assembly/ContextAssembler.cs).

### Why does relevance matter?

Relevance helps the assembler prefer the most useful retrieval or memory chunk when a category has insufficient budget.

### Why does timestamp matter?

A timestamp allows newer context to rank before older context when relevance and priority are equal.

### What is `AssemblyResult`?

`AssemblyResult` contains:

- The final prompt
- Selected chunks
- Dropped chunks
- Used context tokens
- Budget allocation trace

This makes assembly decisions observable instead of silently discarding context.

### What is `ContextBudgetTrace`?

The trace records:

- Context-window size
- Response reservation
- Available prompt tokens
- Mandatory tokens
- Optional tokens
- Demand and allocation for every category

Use the trace to explain and debug budget behavior.

### How does the final prompt become structured?

Selected chunks are grouped by category. The formatter creates sections such as:

```text
--- USERQUERY CONTEXT ---
--- SYSTEM CONTEXT ---
--- MEMORY CONTEXT ---
--- RETRIEVAL CONTEXT ---
```

### What is overflow prevention in this stage?

The current stage prevents overflow through:

- Response-token reservation
- Mandatory-context validation
- Per-category allocation
- Individual chunk limits
- Dropped-chunk reporting

A critical chunk that cannot fit raises an exception rather than producing an invalid final prompt.

### Can one optional chunk be partially truncated?

No. The current implementation adds or drops each whole chunk.

Partial truncation, summarization, sub-chunking, and overflow retries are planned future improvements.

### What happens if one provider fails?

The current provider tasks use `Task.WhenAll`, so provider failures are not yet handled individually. The assembled operation fails if a provider throws.

Future versions should support provider retries, fallbacks, and partial context assembly.

### How can I experiment with the project?

Open [Program.cs](../ContextAssemblerEngine/Program.cs) and change:

- `ContextWindowTokens`
- `ReservedResponseTokens`
- Provider content
- Provider priority
- Provider category
- Chunk relevance
- Category weights

Then run:

```powershell
dotnet run --project .\ContextAssemblerEngine\ContextAssemblerEngine.csproj
```

---

## Advanced

### Why is weighted proportional allocation not enough?

Weights provide policy, but demand determines actual usefulness.

A 25-weight category that needs only 44 tokens should not receive unused capacity. That capacity can be assigned to another category that still has demand.

### Why are mandatory and optional budgets calculated separately?

This creates a predictable hierarchy:

1. The user query and system instructions are protected.
2. Optional context competes for what remains.
3. The answer reserve is not consumed by prompt context.

### Why are category weights only used for optional context?

Critical context has already been removed from category demand for this stage. Mandatory context must be protected regardless of normal category weight.

### Why does the system not include all critical chunks unconditionally?

It does include all critical chunks by priority policy, but it first verifies that their combined token count fits inside the available prompt budget.

If they exceed the available budget, the assembler throws. It does not silently remove or split a critical instruction.

### What happens if the response reserve consumes almost the entire context?

The calculator gives little or no budget to optional context and may reject mandatory context that does not fit.

Adjust `ReservedResponseTokens` based on expected answer length and model context size.

### What happens if category weights are all zero?

Optional context receives no allocation. Mandatory context remains protected if it fits.

Policy validation allows zero weights but prevents negative weights.

### How should weights and priorities interact?

They serve different purposes:

- Priority determines the importance tier.
- Weight determines how optional context competes inside the optional budget.
- Relevance determines the preferred chunk within a category.
- Timestamp determines recency when other factors are equal.

A system prompt can be critical and also receive a category weight, but critical status controls mandatory inclusion first.

### Is the current allocation truly demand-aware?

Yes, in two ways:

- Empty categories receive no active allocation.
- Allocations are limited to category demand.

It is still demand-aware only at the category level. It does not dynamically reprioritize chunks across category boundaries.

### What is the difference between allocation and selection?

Allocation is the maximum token amount assigned to a category.

Selection is the assembler choosing chunks until the assigned category limit is reached.

For example, Retrieval may receive 44 tokens, while only the highest-ranked Retrieval chunks fit.

### What is the difference between budgeting and tokenization?

Budgeting decides how much context is assigned to categories.

Tokenization counts text into model-specific tokens. The project has a budget model but currently uses an approximate character estimate for counting.

### What is the difference between a provider and a retriever?

A provider is the generic interface that supplies context.

A retriever is a specialized provider that searches a memory or document store and returns relevant chunks.

This project has not implemented a real retrieval provider yet.

### How would RAG fit into this design?

A retrieval provider would:

1. Embed or tokenize the user query.
2. Search a vector or text index.
3. Rank retrieved documents.
4. Split documents into chunks.
5. Return chunks in the `Retrieval` category with relevance scores.
6. Let the assembler apply the retrieval budget.

### How would memory fit into this design?

Memory can be divided into:

- Short-term recent conversation
- Summarized conversation
- Long-term facts
- User preferences
- Session state

Memory providers should return chunks with categories, relevance, timestamps, and token counts.

### How would tools fit into this design?

Tools would be represented by:

- Tool definitions
- Tool selection metadata
- Tool invocation results

Large or structured tool output could be summarized or trimmed before it becomes a chunk.

### How would Ollama fit into this design?

Ollama could provide:

- A chat model to generate an answer
- A summarization model for memory and tool overflow
- An embedding model for retrieval

It should not be placed inside the core budget calculator. Ollama is a model or provider integration, while budgeting remains model-independent.

### What should be done when Ollama's model has a known context size?

The application should:

1. Configure the exact model context window.
2. Reserve enough response tokens.
3. Count prompt tokens with a compatible tokenizer or token strategy.
4. Validate mandatory context.
5. Continue using category allocation.
6. Report the actual prompt and answer usage.

### What are the current implementation limitations?

- Approximate token counting
- Static provider only
- No real memory storage
- No vector retrieval
- No real tool allocation
- No Ollama integration
- No chunk truncation or summarization
- No provider failure isolation
- No end-to-end tests
- No persistent budget tracing

### What is the recommended next implementation stage?

Add real priority-based injection:

1. Extend providers with failures and cancellation.
2. Mark chunks as mandatory or expendable.
3. Truncate low-priority chunks before dropping higher-priority chunks.
4. Add chunk-level overflow policy.
5. Expose detailed selection reasons.

### What tests should be written?

Add tests for:

- Zero and negative context-window budgets
- Response reserve larger than or equal to the context window
- Empty provider results
- Missing user query
- Critical context overflow
- Empty category demand
- All category weights equal
- All category weights zero
- One category exceeding the budget
- Relevance ordering
- Timestamp ordering
- Provider cancellation
- Provider failure
- Final prompt formatting

### How would you explain this project in an interview?

> I built a .NET context assembly engine that fetches independent context providers, converts their results into prioritized chunks, reserves response tokens, calculates mandatory and optional demand, dynamically allocates category budgets, and formats a prompt while reporting dropped context. The design separates policy, allocation, provider retrieval, and prompt assembly so memory, retrieval, tools, and Ollama can be added later.

### What is the key architectural principle?

The assembler decides only after gathering context. It should not hard-code provider output directly into the prompt.

This separation provides:

- Independent provider implementation
- Reusable budget policy
- Observable overflow handling
- Easier testing
- Support for future memory, retrieval, tools, and model integration

### How does the weighted calculation work with a small budget?

Suppose the optional budget is 100 tokens and active categories have:

| Category | Weight | Demand |
| --- | ---: | ---: |
| Retrieval | 25 | 200 |
| Memory | 20 | 40 |
| History | 10 | 80 |

The weight shares are calculated against the active weight total:

```text
Retrieval share: 100 * 25 / 55 = 45.45 -> 46 tokens
Memory share:    Remaining 54 * 20 / 30 = 36 tokens
History share:   Remaining 18 * 10 / 10 = 18 tokens
```

The implementation then applies each category's actual demand. Memory receives only 36 instead of 40, but if the later redistribution logic finds unused capacity it is assigned to a category that still needs it.

The exact allocation code uses `Math.Ceiling` and `Math.Min` in [DynamicBudgetCalculator.cs](../ContextAssemblerEngine/Budgeting/DynamicBudgetCalculator.cs#L53-L82).

### Why does every chunk get at least one token?

In [ContextAssembler.cs](../ContextAssemblerEngine/Assembly/ContextAssembler.cs#L50-L60), chunks are normalized so that any chunk has at least one token. This prevents an empty or underestimated string from appearing as completely free context.

The fallback token estimate also adds at least one token for the user query.

### What is the risk of the character-based token estimate?

The estimate assumes approximately four characters per token. This can be inaccurate for:

- Non-Latin text
- Code symbols
- Whitespace
- URLs
- Long numbers
- Markdown
- Model-specific vocabularies

It is appropriate for demonstrating budgeting but should not be used for production Ollama or hosted-model limits.

### Why should production token counting match the target model?

Each model family can tokenize text differently. If the assembler undercounts, a prompt may still exceed the model limit. If it overcounts, useful context may be discarded.

A future implementation should use Microsoft.ML.Tokenizers or a provider matching the selected Ollama model.

### Why use `Task.WhenAll` for providers?

Providers implement independent I/O, so `Task.WhenAll` starts the collection of provider tasks and waits for all of them together. This reduces total latency compared with calling every provider sequentially.

Provider concurrency is in [ContextAssembler.cs](../ContextAssemblerEngine/Assembly/ContextAssembler.cs#L38-L43).

The tradeoff is that one provider exception currently cancels the successful collection and causes the whole assembly operation to fail.

### How could provider failures be added safely?

A production assembler could:

1. Use `try/catch` around each provider.
2. Return an empty chunk list on a configured fallback.
3. Record provider failure metadata.
4. Continue assembly with remaining providers.
5. Optionally retry retrievers or memory providers.
6. Never silently hide a critical provider failure.

Critical system context could come from a local provider that is deterministic and not retried.

### How could cancellation be tested?

Pass a canceled `CancellationToken` into `AssembleAsync` and verify that:

- Providers receive the token.
- Provider work stops promptly.
- No partial prompt is returned.
- A cancellation exception is propagated.

The cancellation token flows from the assembly call to providers in [ContextAssembler.cs](../ContextAssemblerEngine/Assembly/ContextAssembler.cs#L38-L43).

### What happens if duplicate context is returned?

The current implementation does not detect duplicate chunks. A duplicate may consume twice the budget and displace useful context.

Future providers should:

- Deduplicate exact text.
- Remove overlapping document fragments.
- Combine semantically similar chunks.
- Preserve source metadata after deduplication.

### What is a failed-overflow scenario?

An overflow scenario is failed only when mandatory context cannot fit.

Example:

```text
Context window         100 tokens
Response reserve        50 tokens
Available prompt        50 tokens
System + user query     60 tokens
```

The calculator detects that 60 mandatory tokens exceed 50 prompt tokens and throws instead of silently dropping the system instruction or query.

### What is a recoverable-overflow scenario?

Optional context overflow is recoverable:

- Select high-priority or relevant chunks first.
- Add as much as a category limit allows.
- Report dropped chunks.
- Continue producing a valid prompt.

This is the behavior implemented in [ContextAssembler.cs](../ContextAssemblerEngine/Assembly/ContextAssembler.cs#L86-L124).

### What is lost by dropping whole chunks?

Dropping whole chunks preserves text completeness but wastes unused token fragments. If a chunk needs 30 tokens and only 10 remain, that chunk cannot fit without truncation.

Partial truncation would use the remaining 10 tokens but could cut an instruction or document in the middle.

### How should overflow be prioritized in later stages?

A robust policy might be:

1. Protect critical system instructions.
2. Protect the user query.
3. Reserve model response space.
4. Include high-priority tool results.
5. Include relevant memory.
6. Include high-relevance retrieval.
7. Summarize or truncate old history.
8. Drop low-priority optional context last.

### How should this code be organized when it grows?

Keep the responsibilities separate:

```text
Models/
  priorities and data structures

Providers/
  memory, retrieval, tools, static data

Budgeting/
  policy and allocation

Assembly/
  provider orchestration and prompt formatting

Integrations/
  Ollama, embeddings, hosted models

Tests/
  budget, overflow, ordering, and formatting scenarios
```

This repository currently uses a smaller flat structure. The folders [Assembly](../ContextAssemblerEngine/Assembly), [Budgeting](../ContextAssemblerEngine/Budgeting), and [Providers](../ContextAssemblerEngine/Providers) reflect the first separation.

### What questions should I ask after changing weights?

- Did each category receive a meaningful share?
- Did category demand limit the allocation?
- Was unused budget redistributed?
- Did chunk ranking honor relevance?
- Did a low-priority chunk consume memory or retrieval capacity?
- Did the answer reserve remain stable?
- Did mandatory context fit?

### What metrics should be logged in production?

- Context-window size
- Response reserve
- Available prompt tokens
- Mandatory token usage
- Optional token usage
- Selected chunk count
- Dropped chunk count
- Tokens by category
- Provider latency
- Provider failure state
- Selected chunk source
- Dropped chunk source and reason

The current `AssemblyResult` and `ContextBudgetTrace` provide the core information needed for these metrics.
