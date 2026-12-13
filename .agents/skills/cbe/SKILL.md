---
name: cbe
description: All-in-1 pipeline: index with context-mode, build code-review-graph, explore codebase architecture, and format findings with ADHD-friendly actionable output in a single run.
argument-hint: "[path] [--full]"
user-invocable: true
---

# CBE: Context + Build + Explore + ADHD Focus (All-in-1 Pipeline)

`cbe` automates the complete 4-stage pipeline in a single execution:
1. **Context-Mode Indexing** (FTS5 token compression)
2. **Knowledge Graph Build** (AST / relationships / test mapping)
3. **Architecture & Flow Exploration** (Communities, execution paths, entrypoints)
4. **ADHD-Friendly Delivery** (Action-first, zero cognitive overload, numbered single steps, visible wins)

## Pipeline Architecture

```mermaid
flowchart LR
    A["Stage 1: Context Index<br/>(FTS5 Token Reduction)"] --> B["Stage 2: Build Graph<br/>(AST / Calls / Deps)"]
    B --> C["Stage 3: Explore Codebase<br/>(Architecture / Flows)"]
    C --> D["Stage 4: ADHD Output<br/>(Next Action First / Numbered)"]
```

---

## Execution Protocol

Run all stages sequentially:

### Stage 1: Context-Mode Indexing
Indexes project files into persistent SQLite FTS5 for token-efficient search without polluting LLM context.
- **MCP Tool:**
  ```javascript
  ctx_index({
    path: targetPath || ".",
    source: `project:${projectName}`,
    maxDepth: 5,
    maxFiles: 300
  })
  ```
- **CLI Fallback:**
  ```bash
  context-mode index . --source "project:$(basename "$PWD")"
  ```

---

### Stage 2: Code Review Graph Build
Parses the Abstract Syntax Tree (AST), calls, imports, and tests into `.code-review-graph/graph.db`.
- **Check Status:** Call `list_graph_stats_tool` or run `code-review-graph stats`.
- **Build / Update:**
  - For full build or `--full`: `build_or_update_graph_tool(full_rebuild=True)` or `code-review-graph build --full`
  - For incremental update: `build_or_update_graph_tool(full_rebuild=False)` or `code-review-graph build`
- Report files parsed, nodes created, and edges linked.

---

### Stage 3: Codebase Exploration
Performs token-efficient structural exploration:
- Call `get_minimal_context_tool(task="overview")` with `detail_level="minimal"`.
- Call `get_architecture_overview_tool()` to map community clusters.
- Call `list_flows_tool()` to identify critical execution paths and primary entrypoints.

---

### Stage 4: ADHD-Optimized Output Formatting (`i-have-adhd`)
Deliver the final response strictly adhering to the `i-have-adhd` executive guidelines:

1. **Lead with the Next Action:**
   - The very first line must be a concrete, immediate action the user can run or check right now. No conversational warmup or passive preamble.
2. **Numbered, Chunked Steps:**
   - Structure multi-step work into crisp, numbered steps (1, 2, 3). Each step is one bounded action. No walls of text.
3. **Restate Active State Across Turns:**
   - Put current file / module focus and status directly on screen so nothing is lost to small working memory.
4. **Suppress Tangents & Unnecessary Theory:**
   - Only surface the critical architecture paths, core modules, and immediate entrypoints. Strip out redundant fluff.
5. **Clear Time / Effort Estimates & Visible Wins:**
   - Mark completed stages clearly (`[DONE]`, `[INDEXED]`, `[GRAPH READY]`). Give realistic, concrete time horizons for next suggested actions.
6. **End with ONE Concrete Next Action:**
   - Finish with a single, unambiguous next step to eliminate decision paralysis.

---

## Token Efficiency Rules
- Use `detail_level="minimal"` across all graph tool calls.
- Target: finish the entire pipeline in ≤5 tool calls with compact token consumption.
