---
name: ghidra
description: Reverse engineer binaries, decompile functions, search cross-references, inspect data structures, and analyze assembly using the Ghidra MCP bridge and Ghidra reverse engineering suite.
---

# Ghidra Reverse Engineering & Binary Analysis Skill

Use this skill when analyzing compiled binaries, executables, libraries, firmware, or decompiling functions using Ghidra and GhidraMCP.

## Capabilities & Architecture
- **GhidraMCP Bridge:** Exposes 200+ Ghidra analysis tools via Model Context Protocol (`bridge-mcp-ghidra`).
- **Core Operations:**
  - Decompiling C/C++ pseudo-code from machine code.
  - Cross-reference analysis (callers, callees, memory references).
  - Symbol and function identification, signature recovery.
  - Struct definition and memory mapping.
  - Binary diffing and BSim integration.

## CLI & Server Usage
- Start MCP bridge: `bridge-mcp-ghidra --transport stdio`
- Headless analysis: `./gradlew buildExtension` or run ghidra headless scripts in `ghidra_scripts/`.
