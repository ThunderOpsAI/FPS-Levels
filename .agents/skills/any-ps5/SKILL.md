---
name: any-ps5
description: Relink PlayStation 5 executables into native Linux, Windows, or macOS executables against reimplemented system libraries, compile shaders to SPIR-V, and adhere to AnyPS5 strict development conventions.
---

# AnyPS5 Development & Relinking Skill

AnyPS5 relinks PS5 executables into native Linux, Windows, or macOS programs running against open reimplemented system libraries (it is not a hardware emulator).

## Core Rules & Conventions
- **No comments in code**, except `#endif` and namespace ends.
- **Explicit Not Implemented:** An export you cannot implement calls `NotImplemented_nid_no_patch(__func__)`; never return a fake success.
- **General Implementation:** Implement functions for every input. Never special-case a value, ID, or path seen in one title's trace. If general behaviour is unknown, throw and record in `docs/dev/debt/<library>.md`.
- **Submodules for 3rd-party code:** Add to `3rdparty/<name>` with `.gitmodules` entry and build from source with CMake. Never `find_package` or copy source directly.
- **Convention Checking:** Before pushing, run `python3 tools/check_conventions.py --base origin/main`. Before opening PRs, run `python3 tools/pr_overlap.py --branch <branch>`.
- **Relinker-only build:** Builds with `-DANYPS5_RELINKER_ONLY=ON`.
