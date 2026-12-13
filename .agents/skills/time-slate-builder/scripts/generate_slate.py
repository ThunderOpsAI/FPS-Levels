#!/usr/bin/env python3
"""
Targeted Time-Windowed Slate Generator for BetMate.
Filters upcoming bets starting after a given time on a given date,
generating tailored counts of favourites, roughies, and multis (short-odds and long-odds),
with full support for mixed Sports (NBA, NFL, AFL) and Racing.
"""
from __future__ import annotations

import argparse
import json
import os
import re
import sys
from datetime import date, datetime, time, timedelta
from typing import Any, Dict, List, Optional, Tuple

# Path resolution to load prediction-engine modules
SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
# Default location of bet-mate repo
REPO_CANDIDATES = [
    os.path.abspath(os.path.join(SCRIPT_DIR, "..", "..", "..", "Documents", "Workspace", "01_Projects", "bet-mate")),
    os.path.abspath(os.path.join(os.getcwd())),
    "/Users/thunderopsai/Documents/Workspace/01_Projects/bet-mate",
]

PREDICTION_ENGINE_DIR = None
for repo in REPO_CANDIDATES:
    engine_path = os.path.join(repo, "services", "prediction-engine")
    if os.path.isdir(engine_path):
        PREDICTION_ENGINE_DIR = engine_path
        break

if not PREDICTION_ENGINE_DIR:
    raise RuntimeError("Could not find services/prediction-engine directory.")

if PREDICTION_ENGINE_DIR not in sys.path:
    sys.path.insert(0, PREDICTION_ENGINE_DIR)

from app.ml.afl import AFLPredictor
from app.ml.nba import NBAPredictor
from app.ml.nfl import NFLPredictor
from app.ml.racing import RacingPredictor
from app.strategy import (
    StrategyService,
    build_multi_candidate,
    effective_odds,
    confidence_bucket,
)
from app.time_utils import (
    MELBOURNE_TZ,
    now_melbourne,
    today_melbourne,
    to_melbourne_datetime,
)


def parse_time_string(raw: str) -> time:
    """Parse time string like '15:45', '3:45pm', '3:30 pm', '03:45' into datetime.time."""
    cleaned = raw.strip().lower()
    is_pm = "pm" in cleaned
    is_am = "am" in cleaned
    cleaned = cleaned.replace("pm", "").replace("am", "").strip()

    if ":" in cleaned:
        parts = cleaned.split(":")
        hour = int(parts[0])
        minute = int(parts[1])
    else:
        hour = int(cleaned)
        minute = 0

    if is_pm and hour < 12:
        hour += 12
    elif is_am and hour == 12:
        hour = 0

    return time(hour=hour, minute=minute)


def extract_candidate_start_time(candidate: Dict[str, Any], default_date: date) -> Optional[datetime]:
    """Parse candidate start time to Melbourne datetime."""
    st = candidate.get("start_time")
    if not st:
        return None
    try:
        dt = to_melbourne_datetime(st)
        return dt
    except Exception:
        return None


def generate_time_slate(
    run_date_str: Optional[str] = None,
    after_time_str: Optional[str] = None,
    num_favourites: int = 10,
    num_roughies: int = 10,
    num_short_multis: int = 3,
    num_long_multis: int = 3,
    sport_filter: str = "combined",
    window_hours: int = 36,
) -> Dict[str, Any]:
    """
    Generate customized time-windowed betting slate.
    """
    target_date = date.fromisoformat(run_date_str) if run_date_str else today_melbourne()
    cutoff_time = parse_time_string(after_time_str) if after_time_str else None
    cutoff_dt = datetime.combine(target_date, cutoff_time, tzinfo=MELBOURNE_TZ) if cutoff_time else None
    max_dt = cutoff_dt + timedelta(hours=window_hours) if cutoff_dt else None

    # Initialize prediction engine services
    racing_predictor = RacingPredictor()
    afl_predictor = AFLPredictor()
    nba_predictor = NBAPredictor()
    nfl_predictor = NFLPredictor()

    racing_predictor.load_or_train()
    afl_predictor.load_or_train()
    nba_predictor.load_or_train()
    nfl_predictor.load_or_train()

    service = StrategyService(
        racing_predictor=racing_predictor,
        afl_predictor=afl_predictor,
        nba_predictor=nba_predictor,
        nfl_predictor=nfl_predictor,
    )

    all_candidates = service.collect_candidates_for_date(target_date.isoformat())

    # 1. Filter by sport if requested
    sport_filter = (sport_filter or "combined").lower()
    if sport_filter in ("racing", "horses"):
        filtered_candidates = [c for c in all_candidates if c.get("sport") == "racing"]
    elif sport_filter in ("sports", "ball"):
        filtered_candidates = [c for c in all_candidates if c.get("sport") in ("nba", "nfl", "afl")]
    elif sport_filter in ("nba", "nfl", "afl"):
        filtered_candidates = [c for c in all_candidates if c.get("sport") == sport_filter]
    else:
        # combined / all
        filtered_candidates = all_candidates

    # 2. Filter by time cutoff (Melbourne timezone)
    slate_candidates = []
    for c in filtered_candidates:
        c_dt = extract_candidate_start_time(c, target_date)
        if cutoff_dt is not None:
            if c_dt is not None:
                if c_dt < cutoff_dt:
                    continue
                if max_dt is not None and c_dt > max_dt:
                    continue
            # If start_time is missing, keep only if it matches today's gameday
        slate_candidates.append(c)

    # 3. Categorize Favourites: short odds (1.15 to 2.50), high probability, positive edge
    fav_candidates = []
    seen_fav_events = set()
    for c in slate_candidates:
        odds = effective_odds(c)
        prob = float(c.get("model_probability", 0.0))
        edge = float(c.get("edge", 0.0))
        eid = str(c.get("event_id", ""))

        if odds and 1.15 <= odds <= 2.65 and edge >= 0.01:
            if eid not in seen_fav_events:
                fav_candidates.append(c)
                seen_fav_events.add(eid)

    # Sort favourites by model win probability and edge
    fav_candidates.sort(key=lambda x: (x.get("model_probability", 0.0), x.get("edge", 0.0)), reverse=True)
    selected_favourites = fav_candidates[:num_favourites]

    # 4. Categorize Roughies: higher odds (3.20 to 35.00), strong value overlay (edge >= 0.02)
    roughie_candidates = []
    seen_roughie_events = set()
    for c in slate_candidates:
        odds = effective_odds(c)
        prob = float(c.get("model_probability", 0.0))
        edge = float(c.get("edge", 0.0))
        eid = str(c.get("event_id", ""))

        if odds and 3.20 <= odds <= 35.00 and edge >= 0.02:
            if eid not in seen_roughie_events:
                roughie_candidates.append(c)
                seen_roughie_events.add(eid)

    # Sort roughies by edge and expected value
    roughie_candidates.sort(key=lambda x: (x.get("edge", 0.0), x.get("model_probability", 0.0)), reverse=True)
    selected_roughies = roughie_candidates[:num_roughies]

    # 5. Build Multis
    # Short-odds multis (~$2.20 to $6.50): 2-3 high probability legs combining Sport + Racing
    short_multis = []
    # Mix sport legs and racing legs for maximum independence
    sport_favs = [c for c in fav_candidates if c.get("sport") in ("nba", "nfl", "afl")]
    racing_favs = [c for c in fav_candidates if c.get("sport") == "racing"]

    pool_for_short_multis = list(fav_candidates)
    used_multi_sigs = set()

    # Prioritize cross-sport mixed pairs first
    if sport_favs and racing_favs:
        for s in sport_favs[:5]:
            for r in racing_favs[:5]:
                if len(short_multis) >= num_short_multis:
                    break
                sig = f"{s['event_id']}|{r['event_id']}"
                if sig in used_multi_sigs:
                    continue
                used_multi_sigs.add(sig)
                multi = build_multi_candidate([s, r])
                if multi and 2.0 <= multi.get("derived_odds", 0) <= 7.0 and multi.get("edge", 0) > 0:
                    short_multis.append(multi)

    # Fill remaining short multis from general favourites pool if needed
    if len(short_multis) < num_short_multis and len(pool_for_short_multis) >= 2:
        for i in range(len(pool_for_short_multis)):
            for j in range(i + 1, min(i + 4, len(pool_for_short_multis))):
                if len(short_multis) >= num_short_multis:
                    break
                c1, c2 = pool_for_short_multis[i], pool_for_short_multis[j]
                if c1["event_id"] == c2["event_id"]:
                    continue
                sig = f"{c1['event_id']}|{c2['event_id']}"
                if sig in used_multi_sigs:
                    continue
                used_multi_sigs.add(sig)
                multi = build_multi_candidate([c1, c2])
                if multi and 2.0 <= multi.get("derived_odds", 0) <= 7.5 and multi.get("edge", 0) > 0:
                    short_multis.append(multi)

    # Long-odds multis (~$10.00 to $60.00+): 3 to 4 legs combining value roughies and sport anchors
    long_multis = []
    roughie_pool = list(selected_roughies)
    if not roughie_pool:
        roughie_pool = [c for c in slate_candidates if (effective_odds(c) or 0) >= 2.5][:15]

    long_sig_set = set()
    # Try 3-leg to 4-leg combos
    if len(roughie_pool) >= 3:
        for i in range(len(roughie_pool)):
            for j in range(i + 1, min(i + 5, len(roughie_pool))):
                for k in range(j + 1, min(j + 5, len(roughie_pool))):
                    if len(long_multis) >= num_long_multis:
                        break
                    legs = [roughie_pool[i], roughie_pool[j], roughie_pool[k]]
                    eids = {l["event_id"] for l in legs}
                    if len(eids) < 3:
                        continue
                    sig = "|".join(sorted(eids))
                    if sig in long_sig_set:
                        continue
                    long_sig_set.add(sig)
                    multi = build_multi_candidate(legs)
                    if multi and multi.get("derived_odds", 0) >= 8.5 and multi.get("edge", 0) > 0:
                        long_multis.append(multi)

    return {
        "date": target_date.isoformat(),
        "cutoff_time": cutoff_time.strftime("%H:%M") if cutoff_time else "Any",
        "sport_filter": sport_filter,
        "summary": {
            "total_candidates_scanned": len(all_candidates),
            "candidates_after_cutoff": len(slate_candidates),
            "favourites_count": len(selected_favourites),
            "roughies_count": len(selected_roughies),
            "short_multis_count": len(short_multis),
            "long_multis_count": len(long_multis),
        },
        "favourites": selected_favourites,
        "roughies": selected_roughies,
        "short_multis": short_multis,
        "long_multis": long_multis,
    }


def format_slate_markdown(slate: Dict[str, Any]) -> str:
    """Format slate dictionary into a crisp GitHub Flavored Markdown report."""
    target_date_str = slate["date"]
    try:
        t_date = date.fromisoformat(target_date_str)
    except Exception:
        t_date = today_melbourne()
    cutoff = slate["cutoff_time"]
    filter_label = slate["sport_filter"].upper()

    lines = []
    lines.append(f"## 🎯 Targeted Betting Slate — {target_date_str} (From {cutoff} Onwards)")
    lines.append(f"**Filter Mode:** `{filter_label}` | **Scanned:** {slate['summary']['total_candidates_scanned']} candidates | **Eligible After Cutoff:** {slate['summary']['candidates_after_cutoff']}\n")

    # 1. Favourites
    lines.append(f"### 🟢 Top {len(slate['favourites'])} Favourites (High Probability / Anchor Plays)")
    if slate["favourites"]:
        lines.append("| Time | Sport | Event | Market | Selection | Odds | Prob | Edge | Grade |")
        lines.append("|:---|:---|:---|:---|:---|:---:|:---:|:---:|:---:|")
        for f in slate["favourites"]:
            time_str = _format_time_col(f.get("start_time"), t_date)
            sport = str(f.get("sport", "")).upper()
            event = str(f.get("event_name", ""))
            market = str(f.get("market_type", "")).replace("_", " ").title()
            sel = str(f.get("selection", ""))
            odds = f"${effective_odds(f):.2f}" if effective_odds(f) else "N/A"
            prob = f"{float(f.get('model_probability', 0)) * 100:.1f}%"
            edge = f"+{float(f.get('edge', 0)) * 100:.1f}%"
            conf = str(f.get("confidence", "MED")).upper()
            lines.append(f"| {time_str} | {sport} | {event} | {market} | **{sel}** | {odds} | {prob} | {edge} | `{conf}` |")
    else:
        lines.append("_No qualifying favourites found meeting the edge criteria after the cutoff time._")
    lines.append("")

    # 2. Roughies
    lines.append(f"### ⚡ Top {len(slate['roughies'])} Roughies (High Edge / Value Overlays)")
    if slate["roughies"]:
        lines.append("| Time | Sport | Event | Market | Selection | Odds | Prob | Edge | Value Overlay |")
        lines.append("|:---|:---|:---|:---|:---|:---:|:---:|:---:|:---|")
        for r in slate["roughies"]:
            time_str = _format_time_col(r.get("start_time"), t_date)
            sport = str(r.get("sport", "")).upper()
            event = str(r.get("event_name", ""))
            market = str(r.get("market_type", "")).replace("_", " ").title()
            sel = str(r.get("selection", ""))
            odds_val = effective_odds(r)
            odds = f"${odds_val:.2f}" if odds_val else "N/A"
            prob_val = float(r.get("model_probability", 0))
            prob = f"{prob_val * 100:.1f}%"
            edge_val = float(r.get("edge", 0))
            edge = f"+{edge_val * 100:.1f}%"
            mkt_implied = f"{round(100 / odds_val, 1)}%" if odds_val else "N/A"
            overlay = f"Model {prob} vs Mkt {mkt_implied}"
            lines.append(f"| {time_str} | {sport} | {event} | {market} | **{sel}** | {odds} | {prob} | {edge} | {overlay} |")
    else:
        lines.append("_No qualifying roughies found meeting the edge criteria after the cutoff time._")
    lines.append("")

    # 3. Short-Odds Multis
    lines.append(f"### 🛡️ {len(slate['short_multis'])} Short-Odds Multis (Compounded Anchors ~$2.50–$6.00)")
    if slate["short_multis"]:
        for idx, m in enumerate(slate["short_multis"], start=1):
            odds = m.get("derived_odds", 0.0)
            prob = float(m.get("model_probability", 0.0)) * 100
            edge = float(m.get("edge", 0.0)) * 100
            legs_desc = " + ".join(f"`{leg.get('selection')}` ({leg.get('sport', '').upper()} in {leg.get('event_name')})" for leg in m.get("legs", []))
            lines.append(f"- **Multi #{idx}:** Combined Odds **${odds:.2f}** | True Prob: **{prob:.1f}%** | Edge: **+{edge:.1f}%**")
            lines.append(f"  - Legs: {legs_desc}")
    else:
        lines.append("_Insufficient multi legs available to build short-odds multis after the cutoff time._")
    lines.append("")

    # 4. Long-Odds Multis
    lines.append(f"### 🚀 {len(slate['long_multis'])} Long-Odds Multis (High Leverage ~$10.00–$50.00+)")
    if slate["long_multis"]:
        for idx, m in enumerate(slate["long_multis"], start=1):
            odds = m.get("derived_odds", 0.0)
            prob = float(m.get("model_probability", 0.0)) * 100
            edge = float(m.get("edge", 0.0)) * 100
            legs_desc = " + ".join(f"`{leg.get('selection')}` ({leg.get('sport', '').upper()} in {leg.get('event_name')})" for leg in m.get("legs", []))
            lines.append(f"- **Multi #{idx}:** Combined Odds **${odds:.2f}** | True Prob: **{prob:.2f}%** | Edge: **+{edge:.1f}%**")
            lines.append(f"  - Legs: {legs_desc}")
    else:
        lines.append("_Insufficient multi legs available to build long-odds multis after the cutoff time._")

    return "\n".join(lines)


def _format_time_col(raw_time: Any, target_date: Optional[date] = None) -> str:
    if not raw_time:
        return "TBD"
    try:
        dt = to_melbourne_datetime(raw_time)
        if target_date is not None:
            if dt.date() == target_date:
                return dt.strftime("%H:%M")
            elif dt.date() == target_date + timedelta(days=1):
                return dt.strftime("Tom %H:%M")
            else:
                return dt.strftime("%a %H:%M")
        return dt.strftime("%H:%M")
    except Exception:
        return "TBD"


def main():
    parser = argparse.ArgumentParser(description="BetMate Targeted Time-Window Slate Generator")
    parser.add_argument("--date", type=str, default=None, help="Target run date (YYYY-MM-DD), defaults to today")
    parser.add_argument("--after", type=str, default=None, help="Cutoff time (e.g. '15:45' or '3:45pm')")
    parser.add_argument("--window", type=int, default=36, help="Lookahead window in hours from cutoff time (default: 36)")
    parser.add_argument("--favourites", type=int, default=10, help="Number of favourites to select")
    parser.add_argument("--roughies", type=int, default=10, help="Number of roughies to select")
    parser.add_argument("--short-multis", type=int, default=3, help="Number of short-odds multis to generate")
    parser.add_argument("--long-multis", type=int, default=3, help="Number of long-odds multis to generate")
    parser.add_argument("--sport", type=str, default="combined", help="Sport filter: combined, racing, sports, nba, nfl, afl")
    parser.add_argument("--format", type=str, choices=["markdown", "json"], default="markdown", help="Output format")

    args = parser.parse_args()

    slate = generate_time_slate(
        run_date_str=args.date,
        after_time_str=args.after,
        num_favourites=args.favourites,
        num_roughies=args.roughies,
        num_short_multis=args.short_multis,
        num_long_multis=args.long_multis,
        sport_filter=args.sport,
        window_hours=args.window,
    )

    if args.format == "json":
        print(json.dumps(slate, indent=2, default=str))
    else:
        print(format_slate_markdown(slate))


if __name__ == "__main__":
    main()
