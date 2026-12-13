---
name: time-slate-builder
description: Generates targeted, time-windowed betting slates (favourites, roughies, and multi combinations) after a specified time cutoff (e.g., "it's 3:30pm so find bets from 3:45pm onwards") with custom mix of Sports (NBA, NFL, AFL) and Australian Racing.
---

# Time-Slate Builder

The **time-slate-builder** skill creates targeted, expected-value-driven betting slates filtered to upcoming events starting after a specific time cutoff. It balances high-probability anchors ("Favourites"), value overlays ("Roughies"), and correlated/cross-sport combinations ("Short-Odds" and "Long-Odds" Multis) across Sports and Racing.

---

## When to Use This Skill

Activate this skill whenever the user asks for:
- Slates filtered to a specific time cutoff, e.g.:
  - *"It's 3:30pm so find bets from 3:45pm onwards"*
  - *"Find bets starting after 7:00 PM tonight"*
  - *"What's coming up this afternoon after 2pm?"*
- Specific mixes of bet types by odds bucket:
  - *"Give me 10 roughies, 10 favourites, and 6 multis — 3 short odds, 3 long odds"*
  - *"Give me 5 bankers and 2 long-shot multis for tonight"*
- Combined sports and racing slates, or specific sport filters:
  - *"Combine NBA and racing multis for this afternoon"*
  - *"Only give me racing roughies after 4pm"*
  - *"Give me NFL and NBA favourites starting after 10am"*

---

## Architecture & Workflow

The skill relies on the BetMate prediction engine, which evaluates all events on the target date using sport-specific ML models (`RacingPredictor`, `NBAPredictor`, `NFLPredictor`, `AFLPredictor`) and cross-market edge calculations.

```
User Prompt (e.g. "It's 3:30pm, give me bets after 3:45pm: 10 favs, 10 roughies, 6 multis")
   │
   ▼
1. Parameter Extraction (Cutoff: 15:45, Favs: 10, Roughies: 10, Short Multis: 3, Long Multis: 3)
   │
   ▼
2. CLI Invocation (`generate_slate.py` via Python venv)
   │
   ▼
3. Filtering & EV Ranking (Time cutoff, Odds ranges, Positive EV Edge)
   │
   ▼
4. Output Markdown Report (Classified tables with odds, probabilities, edges, and leg breakdown)
```

---

## Execution Instructions

When triggered, run the runner script located in `~/.gemini/skills/time-slate-builder/scripts/generate_slate.py` using the prediction-engine's virtual environment:

### Step 1: Parse the Prompt Parameters

Extract the following parameters from the user's prompt:
- **`--after`**: Time cutoff in `HH:MM` or `h:mma/pm` (e.g., `15:45`, `3:45pm`, `19:00`). If user says *"It's 3:30pm"*, check if they specified an offset like *"from 3:45pm onwards"*; use `15:45`.
- **`--date`**: Target date (`YYYY-MM-DD`). Defaults to current Melbourne date if not specified.
- **`--favourites`**: Number of favourite/anchor selections requested (default: `10`).
- **`--roughies`**: Number of value roughie selections requested (default: `10`).
- **`--short-multis`**: Number of short-odds multis requested (default: `3`).
- **`--long-multis`**: Number of long-odds multis requested (default: `3`).
- **`--sport`**: Sport filter:
  - `combined` (default, mixes Racing + NBA + NFL + AFL)
  - `racing` (pure horse racing)
  - `sports` (pure ball sports: NBA, NFL, AFL)
  - `nba`, `nfl`, or `afl` (single sport)

### Step 2: Execute the Script

Run the following command via `run_command`:

```bash
services/prediction-engine/venv/bin/python ~/.gemini/skills/time-slate-builder/scripts/generate_slate.py \
  --after "<CUTOFF_TIME>" \
  --favourites <FAVOURITES_COUNT> \
  --roughies <ROUGHIES_COUNT> \
  --short-multis <SHORT_MULTIS_COUNT> \
  --long-multis <LONG_MULTIS_COUNT> \
  --sport "<SPORT_FILTER>" \
  --format markdown
```

*Example for user prompt:*
```bash
services/prediction-engine/venv/bin/python ~/.gemini/skills/time-slate-builder/scripts/generate_slate.py \
  --after "15:45" \
  --favourites 10 \
  --roughies 10 \
  --short-multis 3 \
  --long-multis 3 \
  --sport combined \
  --format markdown
```

### Step 3: Present the Results

Format the response clearly with:
1. **Header Overview**: Target date, cutoff time, total candidates scanned, and eligible pool size.
2. **Favourites Table**:
   - Time (Melbourne AEST/AEDT)
   - Sport (`NBA`, `NFL`, `RACING`)
   - Event / Race
   - Market & Selection
   - Available Odds, Model Win Probability, Calculated Edge (`+X.X%`)
3. **Roughies Table**:
   - Highlights the value overlay: Model Probability vs. Market Implied Probability.
4. **Short-Odds Multis**:
   - 2-3 legs combining high-probability sports anchors and racing bankers.
   - Combined odds (~$2.20 to $6.00), true compounded win probability, and cumulative edge.
5. **Long-Odds Multis**:
   - 3-4 legs combining value selections and high-EV overlays.
   - Combined odds (~$10.00 to $50.00+), compound probability, and cumulative edge.
6. **Execution Advice**:
   - Bankroll allocation recommendation (e.g., Kelly sizing or fixed unit sizing per category).

---

## Categorization Standards

| Category | Odds Range | Selection Criteria | Typical Role |
| :--- | :--- | :--- | :--- |
| **Favourites** | $1.15 – $2.65 | Top model win probability (P > 38%) + Positive Edge (> +1.0%) | Anchor singles, Multi foundational legs |
| **Roughies** | $3.20 – $35.00 | High expected value overlay (Edge > +2.0%, Model P > Market P) | Standalone value singles, High-leverage multis |
| **Short Multis** | $2.20 – $7.00 | 2-3 cross-sport favourites (e.g., NBA Spread + Metro Thoroughbred Win) | Consistent bankroll compounding |
| **Long Multis** | $8.50 – $60.00+ | 3-4 roughie/anchor combinations with uncorrelated legs | High-upside asymmetric return |

---

## Anti-Patterns to Avoid

- **Do NOT guess odds or inject synthetic fallbacks**: If no events meet the criteria after the cutoff time, report the empty state explicitly rather than inventing fictional candidates.
- **Do NOT combine correlated legs from the same game or race**: Multis must use independent events across different races or matches.
- **Do NOT ignore the time cutoff**: All selections must have a scheduled start time strictly at or after the requested time.
