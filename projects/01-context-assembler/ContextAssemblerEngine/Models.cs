namespace ContextAssemblerEngine;

// READ THIS FILE FIRST.
// These types are the shared language used by providers, the budget calculator,
// and the assembler. They define what a piece of context looks like.
//
// Real-world example: imagine a customer-support chatbot. A provider could
// retrieve the current order, another could read the conversation history,
// and another could search the help center. Each result is converted into a
// ContextChunk before the assembler decides what fits in the model request.

// Priority is an importance tier. Critical context is protected; lower priorities
// are candidates for dropping when optional context exceeds its category budget.
//
// Real-world example:
//   - Critical: "Never reveal payment-card details" and "User asks about order 42"
//   - High:     result from the order-status tool
//   - Medium:   retrieved help-center article
//   - Low:      greeting from five messages ago
public enum ContextPriority
{
    Critical = 1, // System rules and the user query. Never silently removed.
    High = 2,     // Immediate tool output or important current-session context.
    Medium = 3,   // Retrieved RAG documents.
    Low = 4       // Older conversation history or less important context.
}

// ContextCategory describes the PURPOSE or ROLE of a chunk. Think of it as
// putting each piece of text into a labeled folder:
//
//   Folder "System"     -> rules for how the assistant must behave
//   Folder "Memory"     -> facts remembered from this or earlier conversations
//   Folder "Retrieval"  -> documents found in a search/RAG database
//   Folder "Tools"      -> fresh results returned by APIs or tool calls
//   Folder "History"    -> older conversation messages
//
// The budget policy can give every folder a different relative weight.
// For example, Retrieval=25 may receive more optional budget than History=10.
// This does not mean "always use exactly 25 tokens"; it means Retrieval competes
// more strongly for the optional budget, subject to actual chunk demand.
//
// ContextCategory is different from ContextPriority:
//
//   Category = WHAT KIND of context is this?
//   Priority = HOW IMPORTANT is this context?
//
// Example:
//   "A refund-policy article"
//   Category = Retrieval
//   Priority = Medium
//
// Example:
//   "Never reveal a customer's card number"
//   Category = System
//   Priority = Critical
//
// Example:
//   "Order 42 was shipped yesterday"
//   Category = Tools
//   Priority = High
//
// A chunk normally has one category. The same chunk cannot be both Retrieval
// and History merely because it contains old conversation. Its provider should
// choose the category that best describes its purpose.
//
// Real-world support-chatbot mapping:
//   UserQuery  = "What is the status of order 42?"  (current question)
//   System     = "Never reveal payment-card details" (assistant behavior/rules)
//   Memory     = "This customer prefers email"       (remembered preference)
//   Retrieval  = refund-policy or shipping article    (searched document)
//   Tools      = order-status API response            (fresh API/tool result)
//   History    = earlier messages in this conversation (older chat)
//   Other      = a context type that does not fit yet
//
// Why category matters:
//   1. It prevents one source, such as old history, from consuming everything.
//   2. It lets the application reserve policy space for retrieval or tools.
//   3. It makes the final prompt easier to read and debug.
//   4. It allows future providers to be added without changing the budget model.
//
// Important: enum order is currently used only when the final prompt groups
// sections. Category is not automatically a priority. Retrieval and Memory
// are not necessarily more important merely because they appear in this enum.
public enum ContextCategory
{
    UserQuery, // The current question that the model must answer.
    System,    // Rules, safety instructions, role, and behavior constraints.
    Memory,    // Stored facts/preferences learned before or during the session.
    Retrieval, // Text found by searching documents, RAG, or a vector database.
    Tools,     // Fresh structured or text results from APIs/tool calls.
    History,   // Earlier conversation messages that are not the current query.
    Other      // Fallback for context that does not have a dedicated category.
}

// A chunk is one independently selectable unit of prompt context.
// TokenCount is filled or normalized by ContextAssembler before budgeting.
//
// Real-world example:
//   Source     = "OrderAPI"
//   Content    = "Order 42 was shipped yesterday."
//   Priority   = High
//   Category   = Tools
//   Relevance  = 0.99
//   Timestamp  = 2026-12-29 10:30 UTC
//
// The assembler does not need to know whether this came from a database,
// vector search, a tool call, or a static learning provider. It sees only
// metadata and text through the common ContextChunk shape.
public record ContextChunk(
    string Source,                         // Provider/source name, used for debugging.
    string Content,                        // Text that may be added to the prompt.
    ContextPriority Priority,              // Importance tier.
    int TokenCount = 0,                    // 0 means "count this before using it".
    ContextCategory Category = ContextCategory.Other,
    double Relevance = 0,                  // Higher values are preferred within a category.
    DateTimeOffset? Timestamp = null);     // Newer chunks can win equal-ranking ties.

// Every context source implements this contract. A provider retrieves context;
// the assembler decides whether to keep, drop, or format that context.
//
// Real-world provider examples:
//   - StaticProvider: fixed text for learning
//   - MemoryProvider: recent conversation or remembered user preferences
//   - RetrievalProvider: vector/database search over help articles
//   - ToolProvider: order, weather, calendar, or account API results
//
// The provider answers "what context is available?" The assembler answers
// "which available context fits the budget and should be sent?"
public interface IContextProvider
{
    string Name { get; }
    Task<IEnumerable<ContextChunk>> FetchContextAsync(string query, CancellationToken cancellationToken = default);
}