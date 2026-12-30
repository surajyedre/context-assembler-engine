# AI Engineering Project Roadmap

This roadmap preserves the eight-project learning sequence shown in the
reference screenshot. All implementation targets are .NET projects.

## Project 1: Context Assembler Engine

**Goal**

Build a model-independent context assembly engine with dynamic token
budgeting, priority-based context injection, memory/retrieval/tool allocation,
and overflow prevention.

**Learning outcomes**

- Understand model context windows and response reservations.
- Compare priority and category as separate context concepts.
- Allocate optional context by demand and category weight.
- Protect mandatory system and user context.
- Select, drop, and explain context chunks.
- Combine multiple providers through a common contract.

**Implementation**

- .NET 8/9 console application.
- `IContextProvider` implementations.
- `ContextChunk`, priority, and category models.
- Dynamic budget policy and calculator.
- Deterministic chunk ranking.
- Prompt formatting and budget trace.
- Model-compatible token counter.
- Ollama completion adapter.
- Provider failure isolation and cancellation.
- Basic tests for budgets, overflow, providers, and formatting.

**Remaining learning work**

- Replace character approximation with model-compatible token counting.
- Isolate provider failures and report provider outcomes.
- Add cancellation and timeout handling.
- Add one file-backed memory/history provider.
- Add one simple retrieval provider.
- Integrate Ollama and optionally Microsoft Semantic Kernel.
- Add configuration and dependency injection.
- Add test coverage and local Ollama setup documentation.

**Reusable foundation**

The shared core should expose:

- `ContextChunk`
- `IContextProvider`
- `ContextAssembler`
- `ContextBudgetPolicy`
- `DynamicBudgetCalculator`
- `ContextBudgetTrace`
- `AssemblyResult`
- `ITokenCounter`
- Model adapter interfaces

## Project 2: Hybrid Reranking Retrieval Stack

**Goal**

Build retrieval that combines sparse and dense search with reranking.

**Learning outcomes**

- Understand lexical and semantic retrieval.
- Implement BM25 or another sparse ranking method.
- Generate and store embeddings.
- Combine sparse/dense result lists.
- Apply metadata filtering.
- Use a cross-encoder or equivalent reranker.
- Measure retrieval quality and latency.

**Implementation**

- .NET library and runnable console/demo application.
- BM25 sparse retrieval.
- Dense vector retrieval using a local or hosted embedding provider.
- Cross-encoder/reranking adapter.
- Metadata filters.
- Source/document/chunk provenance.
- Retrieval evaluation harness.

**Project 1 reuse**

- `IContextProvider`
- `ContextChunk`
- `ContextAssembler`
- Token counter
- Budget trace
- Ollama/model adapters

## Project 3: GraphRAG Knowledge Pipeline

**Goal**

Build a knowledge pipeline that extracts entities and relationships and
supports graph traversal and community summaries.

**Learning outcomes**

- Convert unstructured text into graph entities and relationships.
- Store typed nodes and edges.
- Perform multi-hop graph traversal.
- Build community summaries.
- Convert graph results into context chunks.
- Understand graph retrieval trade-offs.

**Implementation**

- .NET graph ingestion pipeline.
- Entity and relationship extraction.
- Graph storage adapter.
- Traversal and ranking.
- Community summary generation.
- Graph-backed `IContextProvider`.

**Project 1 reuse**

- Shared context/chunk models.
- Budgeting and prompt assembly.
- Model completion adapters.
- Provider failure and cancellation patterns.

## Project 4: Self-Correcting Agentic RAG

**Goal**

Build retrieval that can rewrite queries, retrieve in steps, verify citations,
and abstain when confidence is insufficient.

**Learning outcomes**

- Implement query rewriting.
- Perform multi-step retrieval.
- Ground answers with citations.
- Detect insufficient evidence.
- Detect hallucination patterns.
- Apply confidence thresholds.
- Implement retry/correction loops safely.

**Implementation**

- .NET agent orchestration.
- Query rewrite provider.
- Multi-step retrieval provider.
- Citation grounding.
- Evidence sufficiency evaluation.
- Abstention policy.
- Iteration limits and cancellation.

**Project 1 reuse**

- Context providers.
- Budgeting and prompt assembly.
- Model adapters.
- Provider diagnostics and traces.

## Project 5: Durable Agent State Machine

**Goal**

Build resumable agents that survive process or system failures.

**Learning outcomes**

- Model agent state explicitly.
- Add checkpoints.
- Resume from durable state.
- Implement retry and exponential backoff.
- Add human-in-the-loop gates.
- Persist long-running workflows.
- Recover safely after crashes.

**Implementation**

- .NET durable workflow/state-machine library.
- Checkpoint and resume state.
- Retry and backoff policies.
- Human approval gates.
- Failure and timeout handling.
- Durable storage adapter.
- Workflow status/diagnostics.

**Project 1 reuse**

- Shared model/context interfaces.
- Provider failure semantics.
- Cancellation and timeout patterns.
- Model adapters.

## Project 6: Raw MCP Tool Server

**Goal**

Build a raw Model Context Protocol tool server using JSON-RPC and strict
Pydantic-style validation concepts translated to .NET.

**Learning outcomes**

- Understand JSON-RPC request/response flow.
- Define strict tool schemas.
- Apply permission scoping.
- Isolate/sandbox tool execution.
- Avoid depending on a host SDK for protocol understanding.

**Implementation**

- .NET MCP server.
- JSON-RPC transport.
- Strict request/result schemas.
- Tool registration.
- Permission scopes.
- Safe tool execution.
- Structured errors.

**Project 1 reuse**

- Tool result conversion to `ContextChunk`.
- Provider/tool failure reporting.
- Cancellation and timeout handling.

## Project 7: Three-Tier Memory System

**Goal**

Build working memory, episodic memory, and semantic memory with importance
scoring, TTL eviction, and persistent recall.

**Learning outcomes**

- Separate session, episodic, and semantic memory.
- Compress working context.
- Score memory importance.
- Expire memories using TTL.
- Recall memory across sessions.
- Prevent duplicate or sensitive memory.

**Implementation**

- .NET memory library.
- Working-memory provider.
- Episodic-memory store.
- Semantic-memory retrieval.
- Importance scoring.
- TTL eviction.
- Cross-session persistence.
- Authorization and redaction.

**Project 1 reuse**

- `IContextProvider`
- `ContextChunk`
- Memory category and metadata.
- Context budgeting.
- Model adapters.

## Project 8: Typed Multi-Agent Swarm

**Goal**

Build a typed multi-agent system with researcher, coder, reviewer, shared
state, consensus, conflict resolution, and supervisor orchestration.

**Learning outcomes**

- Model typed agent roles.
- Pass typed state between agents.
- Coordinate research, coding, and review.
- Resolve conflicting conclusions.
- Apply consensus or supervisor policies.
- Prevent fragile/shared mutable state.
- Observe agent execution.

**Implementation**

- .NET typed agent orchestration.
- Researcher/coder/reviewer roles.
- Typed shared state.
- Consensus/conflict resolution.
- Supervisor orchestration.
- Human approval where appropriate.
- Agent execution traces.

**Project 1 reuse**

- Shared context assembly.
- Memory/retrieval/tool providers.
- Model adapters.
- Failure, cancellation, and trace patterns.

## Portfolio guidance

1. Finish Project 1 before beginning Project 2.
2. Reuse stable interfaces instead of copying code.
3. Add tests and README instructions for every completed project.
4. Keep project-specific code under `projects/`.
5. Keep reusable code under `src/`.
6. Keep later projects independent enough to run and demonstrate.
7. Keep every implementation in .NET.
