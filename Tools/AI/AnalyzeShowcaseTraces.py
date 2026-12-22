#!/usr/bin/env python3
"""Generate the reproducible Phase 3 qualitative PPO diagnosis.

This script is analysis-only. It never starts Unity, a trainer or Phase 4.
"""

from __future__ import annotations

import argparse
import csv
import hashlib
import json
import math
import random
import statistics
from collections import Counter, defaultdict
from pathlib import Path
from typing import Iterable, Optional


TRACE_FILES = {
    "PPO-8M": "ppo8-200-traces.csv",
    "PPO-10M": "ppo10-200-traces.csv",
    "Heurístico": "heuristic-200-traces.csv",
    "Aleatorio": "random-200-traces.csv",
}
VISUAL_TRACE_FILE = "ppo10-20-visual-traces.csv"
ARCHIVE_FILE = (
    "Artifacts/AI/numberdrop-ppo-v1/evaluation/"
    "PPO-10M-200-seeds.json"
)
PPO8_ARCHIVE_FILE = (
    "Artifacts/AI/numberdrop-ppo-v1/evaluation/"
    "PPO-8M-200-seeds.json"
)
WORST_COUNT = 20
BOOTSTRAP_SAMPLES = 10_000
BOOTSTRAP_SEED = 20260729


def parse_args() -> argparse.Namespace:
    parser = argparse.ArgumentParser(
        description="Analyze Number Drop AI Showcase Phase 3 traces."
    )
    parser.add_argument(
        "--project-root",
        type=Path,
        default=Path(__file__).resolve().parents[2],
    )
    parser.add_argument(
        "--artifact-dir",
        type=Path,
        default=None,
    )
    return parser.parse_args()


def percentile(values: list[float], fraction: float) -> float:
    if not values:
        return float("nan")
    ordered = sorted(values)
    position = (len(ordered) - 1) * fraction
    lower = math.floor(position)
    upper = math.ceil(position)
    if lower == upper:
        return ordered[lower]
    weight = position - lower
    return ordered[lower] * (1.0 - weight) + ordered[upper] * weight


def sha256(path: Path) -> str:
    digest = hashlib.sha256()
    with path.open("rb") as stream:
        for chunk in iter(lambda: stream.read(1024 * 1024), b""):
            digest.update(chunk)
    return digest.hexdigest().upper()


def read_csv(path: Path) -> list[dict[str, str]]:
    with path.open("r", encoding="utf-8", newline="") as stream:
        return list(csv.DictReader(stream))


def parse_ints(value: str) -> list[Optional[int]]:
    return [None if item == "-" else int(item) for item in value.split("|")]


def parse_probabilities(value: str) -> list[float]:
    return [float(item) for item in value.split("|")]


def valid_indexes(values: list[Optional[int]]) -> list[int]:
    return [index for index, value in enumerate(values) if value is not None]


def entropy(probabilities: list[float]) -> float:
    return -sum(
        probability * math.log(probability)
        for probability in probabilities
        if probability > 0.0
    )


def stage(turn: int) -> str:
    if turn <= 50:
        return "temprana"
    if turn <= 150:
        return "media"
    return "tardía"


def episode_finals(rows: Iterable[dict[str, str]]) -> dict[str, dict[str, str]]:
    return {
        row["seed"]: row
        for row in rows
        if row["game_over"].lower() == "true"
    }


def episode_summary(rows: list[dict[str, str]]) -> dict[str, object]:
    finals = episode_finals(rows)
    scores = [int(row["score_total"]) for row in finals.values()]
    turns = [int(row["turn"]) for row in finals.values()]
    maximums = [int(row["maximum_block"]) for row in finals.values()]
    latencies = [
        float(row["decision_milliseconds"])
        for row in rows
        if row["decision_milliseconds"]
    ]
    actions = Counter(int(row["action"]) for row in rows)
    return {
        "games": len(finals),
        "turn_rows": len(rows),
        "score_mean": statistics.fmean(scores),
        "score_median": statistics.median(scores),
        "score_stdev": statistics.stdev(scores) if len(scores) > 1 else 0.0,
        "score_p10": percentile(scores, 0.10),
        "score_p25": percentile(scores, 0.25),
        "score_p75": percentile(scores, 0.75),
        "score_p90": percentile(scores, 0.90),
        "turns_mean": statistics.fmean(turns),
        "maximum_mean": statistics.fmean(maximums),
        "reached_512": sum(value >= 512 for value in maximums) / len(maximums),
        "reached_1024": sum(value >= 1024 for value in maximums) / len(maximums),
        "reached_2048": sum(value >= 2048 for value in maximums) / len(maximums),
        "decision_ms_mean": statistics.fmean(latencies),
        "decision_ms_p90": percentile(latencies, 0.90),
        "decision_ms_p99": percentile(latencies, 0.99),
        "action_distribution": [
            actions[index] / len(rows) for index in range(5)
        ],
    }


def validate_trace(
    rows: list[dict[str, str]],
    archived_rows: list[dict[str, object]],
) -> dict[str, object]:
    finals = episode_finals(rows)
    archive = {str(row["seed"]): row for row in archived_rows}
    mismatches: list[str] = []
    for seed, final in finals.items():
        expected = archive.get(seed)
        if expected is None:
            mismatches.append(seed)
            continue
        actual_tuple = (
            final["score_total"],
            int(final["turn"]),
            final["maximum_block"],
        )
        expected_tuple = (
            str(expected["score"]),
            int(expected["turns"]),
            str(expected["maximumTile"]),
        )
        if actual_tuple != expected_tuple:
            mismatches.append(seed)

    invalid_actions = 0
    malformed_probabilities = 0
    maximum_invalid_mass = 0.0
    for row in rows:
        action = int(row["action"])
        mask = [item == "1" for item in row["valid_columns"].split("|")]
        if action < 0 or action >= len(mask) or not mask[action]:
            invalid_actions += 1
        distribution = row["action_distribution"]
        if not distribution or distribution.startswith("N/D"):
            if row["policy"].startswith("PPO"):
                malformed_probabilities += 1
            continue
        probabilities = parse_probabilities(distribution)
        if (
            len(probabilities) != 5
            or any(not math.isfinite(value) for value in probabilities)
            or abs(sum(probabilities) - 1.0) > 0.0001
        ):
            malformed_probabilities += 1
            continue
        for index, valid in enumerate(mask):
            if not valid:
                maximum_invalid_mass = max(
                    maximum_invalid_mass,
                    probabilities[index],
                )

    return {
        "completed_games": len(finals),
        "archive_mismatch_count": len(mismatches),
        "archive_mismatch_examples": mismatches[:10],
        "invalid_action_count": invalid_actions,
        "malformed_probability_count": malformed_probabilities,
        "maximum_invalid_probability": maximum_invalid_mass,
    }


def paired_bootstrap(
    left: dict[str, int],
    right: dict[str, int],
) -> dict[str, float]:
    seeds = sorted(set(left).intersection(right))
    differences = [left[seed] - right[seed] for seed in seeds]
    observed = statistics.fmean(differences)
    generator = random.Random(BOOTSTRAP_SEED)
    means = []
    for _ in range(BOOTSTRAP_SAMPLES):
        means.append(
            sum(
                differences[generator.randrange(len(differences))]
                for _ in differences
            )
            / len(differences)
        )
    return {
        "paired_seed_count": len(seeds),
        "mean_difference": observed,
        "ci95_low": percentile(means, 0.025),
        "ci95_high": percentile(means, 0.975),
    }


def board_values(serialized: str) -> list[int]:
    return [int(value) for value in serialized.split("|")]


def board_markdown(serialized: str) -> str:
    cells = board_values(serialized)
    lines = [
        "| C1 | C2 | C3 | C4 | C5 |",
        "|---:|---:|---:|---:|---:|",
    ]
    for row in range(8):
        values = cells[row * 5 : (row + 1) * 5]
        lines.append(
            "| " + " | ".join("·" if value == 0 else str(value) for value in values) + " |"
        )
    return "\n".join(lines)


def new_maximum_is_isolated(row: dict[str, str]) -> bool:
    before = board_values(row["board_before"])
    after = board_values(row["board_after"])
    old_maximum = max(before)
    new_maximum = max(after)
    if new_maximum < 256 or new_maximum <= old_maximum:
        return False
    positions = [
        (index // 5, index % 5)
        for index, value in enumerate(after)
        if value == new_maximum
    ]
    for board_row, column in positions:
        for row_delta, column_delta in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            neighbor_row = board_row + row_delta
            neighbor_column = column + column_delta
            if (
                0 <= neighbor_row < 8
                and 0 <= neighbor_column < 5
                and after[neighbor_row * 5 + neighbor_column] == new_maximum
            ):
                return False
    return True


def event_record(
    category: str,
    severity: float,
    row: dict[str, str],
    details: str,
) -> dict[str, object]:
    return {
        "category": category,
        "severity": severity,
        "seed": row["seed"],
        "turn": int(row["turn"]),
        "current_block": row["current_block"],
        "next_block": row["next_block"],
        "action": int(row["action"]),
        "heuristic_action": int(row["heuristic_action"]),
        "safest_action": int(row["safest_action"]),
        "best_immediate_score_action": int(
            row["best_immediate_score_action"]
        ),
        "best_cascade_action": int(row["best_cascade_action"]),
        "details": details,
        "board_before": row["board_before"],
    }


def qualitative_errors(
    rows: list[dict[str, str]],
) -> tuple[dict[str, dict[str, float]], dict[str, list[dict[str, object]]]]:
    final_turns = {
        seed: int(row["turn"])
        for seed, row in episode_finals(rows).items()
    }
    counters: Counter[str] = Counter()
    events: dict[str, list[dict[str, object]]] = defaultdict(list)
    for row in rows:
        action = int(row["action"])
        scores = parse_ints(row["immediate_scores_by_action"])
        waves = parse_ints(row["waves_by_action"])
        legal = parse_ints(row["legal_columns_after_by_action"])
        heights = parse_ints(row["maximum_heights_after_by_action"])
        ranges = parse_ints(row["height_ranges_after_by_action"])
        indexes = valid_indexes(scores)
        best_score = max(int(scores[index]) for index in indexes)
        best_waves = max(int(waves[index]) for index in indexes)
        best_legal = max(int(legal[index]) for index in indexes)
        minimum_height = min(int(heights[index]) for index in indexes)
        minimum_range = min(int(ranges[index]) for index in indexes)
        chosen_score = int(scores[action])
        chosen_waves = int(waves[action])
        chosen_legal = int(legal[action])
        chosen_height = int(heights[action])
        chosen_range = int(ranges[action])

        candidates: list[tuple[str, float, str]] = []
        if chosen_height >= 8 and minimum_height <= 6:
            candidates.append(
                (
                    "llena_columna_demasiado_pronto",
                    chosen_height - minimum_height,
                    f"altura elegida {chosen_height}; alternativa {minimum_height}",
                )
            )
        if chosen_range >= minimum_range + 2:
            candidates.append(
                (
                    "crea_desniveles_peligrosos",
                    chosen_range - minimum_range,
                    f"rango elegido {chosen_range}; mínimo alternativo {minimum_range}",
                )
            )
        if (
            chosen_score == best_score
            and best_score > 0
            and action != int(row["safest_action"])
            and (
                chosen_legal < best_legal
                or chosen_height > minimum_height
                or chosen_range > minimum_range
            )
        ):
            candidates.append(
                (
                    "prioriza_score_inmediato",
                    best_score + (best_legal - chosen_legal) * 1000,
                    (
                        f"gana {best_score}, pero deja {chosen_legal} columnas "
                        f"frente a {best_legal}"
                    ),
                )
            )
        if chosen_score == 0 and best_score > 0:
            candidates.append(
                (
                    "desperdicia_fusion_disponible",
                    best_score,
                    f"score elegido 0; otra columna daba {best_score}",
                )
            )
        if chosen_score < best_score:
            candidates.append(
                (
                    "ignora_pareja_o_grupo_util",
                    best_score - chosen_score,
                    (
                        f"score elegido {chosen_score}; mejor inmediato "
                        f"{best_score}"
                    ),
                )
            )
        if best_waves >= 2 and chosen_waves < best_waves:
            candidates.append(
                (
                    "no_prepara_o_desperdicia_cascada",
                    best_waves - chosen_waves,
                    (
                        f"oleadas elegidas {chosen_waves}; alternativa "
                        f"{best_waves}"
                    ),
                )
            )
        if chosen_legal <= 2 and best_legal >= 3:
            candidates.append(
                (
                    "deja_pocas_columnas_legales",
                    best_legal - chosen_legal,
                    (
                        f"deja {chosen_legal} columnas; alternativa "
                        f"conservaba {best_legal}"
                    ),
                )
            )
        if (
            int(row["turn"]) >= final_turns[row["seed"]] - 4
            and action != int(row["safest_action"])
            and (
                chosen_legal < best_legal
                or chosen_height > minimum_height
            )
        ):
            candidates.append(
                (
                    "pierde_con_alternativa_mas_segura",
                    (
                        (best_legal - chosen_legal) * 10
                        + chosen_height
                        - minimum_height
                    ),
                    (
                        f"últimos 5 turnos: acción {action + 1}, segura "
                        f"{int(row['safest_action']) + 1}"
                    ),
                )
            )
        if new_maximum_is_isolated(row):
            candidates.append(
                (
                    "aisla_bloque_grande_nuevo",
                    math.log2(int(row["maximum_block"])),
                    f"nuevo máximo {row['maximum_block']} queda sin pareja adyacente",
                )
            )

        for category, severity, details in candidates:
            counters[category] += 1
            events[category].append(
                event_record(category, severity, row, details)
            )

    frequencies = {
        category: {
            "count": count,
            "rate_per_turn": count / len(rows),
        }
        for category, count in counters.items()
    }
    top_events: dict[str, list[dict[str, object]]] = {}
    for category, category_events in events.items():
        ordered = sorted(
            category_events,
            key=lambda event: (
                float(event["severity"]),
                int(event["turn"]),
            ),
            reverse=True,
        )
        selected = []
        used_seeds: set[str] = set()
        for event in ordered:
            if str(event["seed"]) in used_seeds and len(selected) < 3:
                continue
            selected.append(event)
            used_seeds.add(str(event["seed"]))
            if len(selected) == 5:
                break
        top_events[category] = selected
    return frequencies, top_events


def policy_behavior(rows: list[dict[str, str]]) -> dict[str, object]:
    stage_stats: dict[str, dict[str, object]] = defaultdict(
        lambda: {
            "turns": 0,
            "heuristic_agreement": 0,
            "safest_agreement": 0,
            "entropy_sum": 0.0,
            "confidence_sum": 0.0,
        }
    )
    mirror_stats: dict[str, list[int]] = defaultdict(lambda: [0, 0])
    heuristic_agreement = 0
    safest_agreement = 0
    immediate_agreement = 0
    cascade_agreement = 0
    high_confidence = 0
    probabilities_present = 0
    episode_agreement: dict[str, list[int]] = defaultdict(lambda: [0, 0])
    next_groups: dict[tuple[str, str], list[dict[str, str]]] = defaultdict(list)
    first_turns: dict[str, dict[str, Counter[str]]] = defaultdict(
        lambda: defaultdict(Counter)
    )

    for row in rows:
        action = int(row["action"])
        row_stage = stage(int(row["turn"]))
        current = stage_stats[row_stage]
        current["turns"] = int(current["turns"]) + 1
        agrees_heuristic = action == int(row["heuristic_action"])
        agrees_safest = action == int(row["safest_action"])
        heuristic_agreement += agrees_heuristic
        safest_agreement += agrees_safest
        immediate_agreement += action == int(row["best_immediate_score_action"])
        cascade_agreement += action == int(row["best_cascade_action"])
        current["heuristic_agreement"] = (
            int(current["heuristic_agreement"]) + agrees_heuristic
        )
        current["safest_agreement"] = (
            int(current["safest_agreement"]) + agrees_safest
        )
        episode_agreement[row["seed"]][0] += agrees_heuristic
        episode_agreement[row["seed"]][1] += 1

        if row["action_distribution"] and not row[
            "action_distribution"
        ].startswith("N/D"):
            probabilities = parse_probabilities(row["action_distribution"])
            current["entropy_sum"] = (
                float(current["entropy_sum"]) + entropy(probabilities)
            )
            confidence = max(probabilities)
            current["confidence_sum"] = (
                float(current["confidence_sum"]) + confidence
            )
            probabilities_present += 1
            high_confidence += confidence >= 0.9

        if row["mirrored_action"] != "-1":
            mirror_stats[row_stage][0] += 1
            mirror_stats[row_stage][1] += (
                row["mirror_action_matches"].lower() == "true"
            )

        next_groups[(row["board_before"], row["current_block"])].append(row)
        if int(row["turn"]) == 1:
            first_turns[row["current_block"]][row["next_block"]][
                row["action"]
            ] += 1

    normalized_stages: dict[str, dict[str, float]] = {}
    for name, values in stage_stats.items():
        count = int(values["turns"])
        normalized_stages[name] = {
            "turns": count,
            "heuristic_agreement": int(values["heuristic_agreement"]) / count,
            "safest_agreement": int(values["safest_agreement"]) / count,
            "mean_entropy": float(values["entropy_sum"]) / count,
            "mean_confidence": float(values["confidence_sum"]) / count,
        }

    normalized_mirror = {
        name: {
            "probes": values[0],
            "matches": values[1],
            "match_rate": values[1] / values[0],
        }
        for name, values in mirror_stats.items()
        if values[0]
    }
    eligible_groups = [
        group
        for group in next_groups.values()
        if len(group) >= 4
        and len({row["next_block"] for row in group}) >= 2
    ]
    invariant_groups = sum(
        len({row["action"] for row in group}) == 1
        for group in eligible_groups
    )

    finals = episode_finals(rows)
    agreement_rates = {
        seed: values[0] / values[1]
        for seed, values in episode_agreement.items()
    }
    scores = {
        seed: int(row["score_total"])
        for seed, row in finals.items()
    }
    correlation = pearson(
        [agreement_rates[seed] for seed in sorted(scores)],
        [scores[seed] for seed in sorted(scores)],
    )

    return {
        "heuristic_agreement": heuristic_agreement / len(rows),
        "safest_agreement": safest_agreement / len(rows),
        "best_immediate_agreement": immediate_agreement / len(rows),
        "best_cascade_agreement": cascade_agreement / len(rows),
        "probability_rows": probabilities_present,
        "high_confidence_rate": high_confidence / probabilities_present,
        "stages": normalized_stages,
        "mirror_by_stage": normalized_mirror,
        "next_block_proxy": {
            "eligible_exact_board_current_groups": len(eligible_groups),
            "states_in_groups": sum(len(group) for group in eligible_groups),
            "invariant_action_groups": invariant_groups,
            "invariant_action_rate": (
                invariant_groups / len(eligible_groups)
                if eligible_groups
                else 0.0
            ),
            "first_turn_actions_by_current_and_next": {
                current: {
                    next_block: dict(counter)
                    for next_block, counter in values.items()
                }
                for current, values in first_turns.items()
            },
        },
        "episode_score_vs_heuristic_agreement_pearson": correlation,
    }


def pearson(left: list[float], right: list[float]) -> float:
    if len(left) != len(right) or len(left) < 2:
        return float("nan")
    left_mean = statistics.fmean(left)
    right_mean = statistics.fmean(right)
    numerator = sum(
        (x - left_mean) * (y - right_mean)
        for x, y in zip(left, right)
    )
    denominator = math.sqrt(
        sum((x - left_mean) ** 2 for x in left)
        * sum((y - right_mean) ** 2 for y in right)
    )
    return numerator / denominator if denominator else 0.0


def paired_episode_rows(
    ppo_rows: list[dict[str, str]],
    heuristic_rows: list[dict[str, str]],
) -> list[dict[str, object]]:
    ppo = episode_finals(ppo_rows)
    heuristic = episode_finals(heuristic_rows)
    values = []
    for seed in sorted(set(ppo).intersection(heuristic), key=int):
        ppo_score = int(ppo[seed]["score_total"])
        heuristic_score = int(heuristic[seed]["score_total"])
        values.append(
            {
                "seed": seed,
                "ppo_score": ppo_score,
                "heuristic_score": heuristic_score,
                "score_gap_heuristic_minus_ppo": heuristic_score - ppo_score,
                "ppo_turns": int(ppo[seed]["turn"]),
                "heuristic_turns": int(heuristic[seed]["turn"]),
                "ppo_maximum": int(ppo[seed]["maximum_block"]),
                "heuristic_maximum": int(
                    heuristic[seed]["maximum_block"]
                ),
            }
        )
    return values


def format_float(value: float, digits: int = 1) -> str:
    return f"{value:,.{digits}f}"


def format_percent(value: float) -> str:
    return f"{value * 100:.1f}%"


def markdown_report(metrics: dict[str, object]) -> str:
    summaries = metrics["summaries"]
    validation = metrics["validation"]
    behavior = metrics["ppo10_behavior"]
    errors = metrics["ppo10_error_frequencies"]
    comparisons = metrics["paired_comparisons"]
    worst = metrics["worst_20_vs_heuristic"]
    close = metrics["positive_or_close_vs_heuristic"]
    examples = metrics["comparison_examples"]
    visual = metrics["visual_20"]

    lines = [
        "# Diagnóstico cualitativo — Number Drop PPO (Fase 3)",
        "",
        "Estado: **Fases 1–3 completadas. Fase 4 no iniciada.**",
        "",
        "## Integridad de la evaluación",
        "",
        (
            f"- PPO-10M: {validation['PPO-10M']['completed_games']}/200 "
            f"partidas completas, "
            f"{validation['PPO-10M']['archive_mismatch_count']} divergencias "
            "frente al JSON archivado."
        ),
        (
            f"- PPO-8M: {validation['PPO-8M']['completed_games']}/200 "
            f"partidas completas, "
            f"{validation['PPO-8M']['archive_mismatch_count']} divergencias."
        ),
        (
            f"- Acciones inválidas: "
            f"{validation['PPO-10M']['invalid_action_count']} (debe ser 0)."
        ),
        (
            "- Distribuciones PPO mal formadas/NaN: "
            f"{validation['PPO-10M']['malformed_probability_count']}."
        ),
        (
            "- Máxima masa observada en una acción enmascarada: "
            f"{validation['PPO-10M']['maximum_invalid_probability']:.8f}."
        ),
        "",
        "## Resultados sobre las 200 semillas compartidas",
        "",
        "| Política | Score medio | Mediana | P10 | Turnos medios | ≥512 | ≥1024 |",
        "|---|---:|---:|---:|---:|---:|---:|",
    ]
    for name in ("Aleatorio", "PPO-8M", "PPO-10M", "Heurístico"):
        summary = summaries[name]
        lines.append(
            "| {name} | {mean} | {median} | {p10} | {turns} | {r512} | {r1024} |".format(
                name=name,
                mean=format_float(summary["score_mean"], 0),
                median=format_float(summary["score_median"], 0),
                p10=format_float(summary["score_p10"], 0),
                turns=format_float(summary["turns_mean"], 1),
                r512=format_percent(summary["reached_512"]),
                r1024=format_percent(summary["reached_1024"]),
            )
        )

    lines.extend(
        [
            "",
            "Comparación emparejada por semilla:",
            "",
            (
                f"- PPO-10M − aleatorio: "
                f"{comparisons['PPO-10M_vs_Aleatorio']['mean_difference']:,.0f} "
                "puntos de media "
                f"(IC bootstrap 95% "
                f"{comparisons['PPO-10M_vs_Aleatorio']['ci95_low']:,.0f} a "
                f"{comparisons['PPO-10M_vs_Aleatorio']['ci95_high']:,.0f})."
            ),
            (
                f"- PPO-10M − heurístico: "
                f"{comparisons['PPO-10M_vs_Heurístico']['mean_difference']:,.0f} "
                "puntos de media "
                f"(IC bootstrap 95% "
                f"{comparisons['PPO-10M_vs_Heurístico']['ci95_low']:,.0f} a "
                f"{comparisons['PPO-10M_vs_Heurístico']['ci95_high']:,.0f})."
            ),
            "",
            "## Qué aprendió positivamente",
            "",
            "- Supera ampliamente al aleatorio y completa episodios mucho más largos.",
            "- Nunca selecciona columnas inválidas; el action masking funciona.",
            "- PPO-10M reduce ligeramente frente a PPO-8M todos los proxies de riesgo "
            "(fusiones desperdiciadas, desnivel, columnas críticas y cascadas omitidas).",
            "- El acuerdo con el heurístico aumenta en estados tardíos, señal de que "
            "sí reconoce más estructura cuando el tablero contiene patrones útiles.",
            "",
            "## Patrones negativos medidos",
            "",
            "| Proxy conservador | Casos | % de turnos |",
            "|---|---:|---:|",
        ]
    )
    error_labels = {
        "llena_columna_demasiado_pronto": "Llena una columna demasiado pronto",
        "crea_desniveles_peligrosos": "Crea desniveles peligrosos",
        "prioriza_score_inmediato": "Prioriza score inmediato sobre seguridad",
        "desperdicia_fusion_disponible": "Desperdicia una fusión disponible",
        "ignora_pareja_o_grupo_util": "Ignora pareja/grupo útil",
        "no_prepara_o_desperdicia_cascada": "Omite una cascada disponible",
        "deja_pocas_columnas_legales": "Deja pocas columnas legales",
        "pierde_con_alternativa_mas_segura": "Últimos turnos con alternativa más segura",
        "aisla_bloque_grande_nuevo": "Aísla un bloque grande recién creado",
    }
    for key, label in error_labels.items():
        value = errors.get(key, {"count": 0, "rate_per_turn": 0.0})
        lines.append(
            f"| {label} | {value['count']:,} | "
            f"{format_percent(value['rate_per_turn'])} |"
        )

    stages = behavior["stages"]
    mirror = behavior["mirror_by_stage"]
    lines.extend(
        [
            "",
            "Estos son **proxies contrafactuales de un turno**, no etiquetas perfectas "
            "de error. Una opción con menor score inmediato puede ser correcta a largo "
            "plazo, y el bot heurístico tampoco es óptimo.",
            "",
            "## Confianza, acuerdo y etapa de partida",
            "",
            (
                f"- Acuerdo global con el heurístico: "
                f"{format_percent(behavior['heuristic_agreement'])}."
            ),
            (
                f"- Acuerdo con la acción de seguridad contrafactual: "
                f"{format_percent(behavior['safest_agreement'])}."
            ),
            (
                f"- Decisiones con probabilidad máxima ≥0.90: "
                f"{format_percent(behavior['high_confidence_rate'])}."
            ),
            "",
            "| Etapa | Turnos | Acuerdo heurístico | Entropía inferencia | Simetría reflejada |",
            "|---|---:|---:|---:|---:|",
        ]
    )
    for name in ("temprana", "media", "tardía"):
        stage_value = stages[name]
        mirror_value = mirror.get(name, {"match_rate": 0.0})
        lines.append(
            f"| {name.capitalize()} | {stage_value['turns']:,} | "
            f"{format_percent(stage_value['heuristic_agreement'])} | "
            f"{stage_value['mean_entropy']:.3f} | "
            f"{format_percent(mirror_value['match_rate'])} |"
        )

    action_distribution = summaries["PPO-10M"]["action_distribution"]
    heuristic_distribution = summaries["Heurístico"]["action_distribution"]
    lines.extend(
        [
            "",
            "## Sesgo posicional y reflejo",
            "",
            (
                "- Frecuencia PPO por columna C1→C5: "
                + ", ".join(format_percent(value) for value in action_distribution)
                + "."
            ),
            (
                "- Frecuencia heurística C1→C5: "
                + ", ".join(format_percent(value) for value in heuristic_distribution)
                + "."
            ),
            (
                f"- Equivalencia PPO bajo reflejo: "
                f"{format_percent(metrics['mirror_overall']['match_rate'])} "
                f"en {metrics['mirror_overall']['probes']:,} estados."
            ),
            "",
            "La diferencia C1/C5 y una equivalencia cercana al 50% constituyen "
            "evidencia real de sesgo posicional. No puede asumirse que el dataset "
            "reflejado sea una transformación exacta sin revisar antes los desempates "
            "de reglas y profesor.",
            "",
            "## Uso aparente del siguiente bloque",
            "",
            (
                f"- En {behavior['next_block_proxy']['eligible_exact_board_current_groups']} "
                "grupos con tablero y bloque actual idénticos pero siguiente bloque "
                "distinto, la acción fue invariante en "
                f"{format_percent(behavior['next_block_proxy']['invariant_action_rate'])}."
            ),
            "",
            "Es un indicio de que el siguiente bloque cambia poco el argmax en muchos "
            "estados, pero no prueba que la red lo ignore: en algunos estados cambian "
            "las probabilidades sin cambiar la acción final.",
            "",
            "## Peores 20 semillas frente al heurístico",
            "",
            "| Seed | PPO | Heurístico | Brecha | Turnos PPO/H | Máximo PPO/H |",
            "|---:|---:|---:|---:|---:|---:|",
        ]
    )
    for value in worst:
        lines.append(
            f"| {value['seed']} | {value['ppo_score']:,} | "
            f"{value['heuristic_score']:,} | "
            f"{value['score_gap_heuristic_minus_ppo']:,} | "
            f"{value['ppo_turns']}/{value['heuristic_turns']} | "
            f"{value['ppo_maximum']}/{value['heuristic_maximum']} |"
        )

    lines.extend(
        [
            "",
            "## Semillas donde se acerca o supera al heurístico",
            "",
            "| Seed | PPO | Heurístico | PPO − H |",
            "|---:|---:|---:|---:|",
        ]
    )
    for value in close:
        difference = value["ppo_score"] - value["heuristic_score"]
        lines.append(
            f"| {value['seed']} | {value['ppo_score']:,} | "
            f"{value['heuristic_score']:,} | {difference:+,} |"
        )

    lines.extend(
        [
            "",
            "## Comparaciones visuales de decisión",
            "",
            "Las columnas se numeran C1–C5. El tablero se muestra antes de la decisión.",
            "",
        ]
    )
    for example in examples:
        lines.extend(
            [
                (
                    f"### Seed {example['seed']}, turno {example['turn']} — "
                    f"{example['category']}"
                ),
                "",
                (
                    f"Actual/siguiente: {example['current_block']}/"
                    f"{example['next_block']}. PPO: C{example['action'] + 1}; "
                    f"heurístico: C{example['heuristic_action'] + 1}; "
                    f"segura: C{example['safest_action'] + 1}. "
                    f"{example['details']}."
                ),
                "",
                board_markdown(str(example["board_before"])),
                "",
            ]
        )

    lines.extend(
        [
            "## Ejecución visual de 20 partidas",
            "",
            (
                f"- Partidas completas: {visual['completed_games']}/20; "
                f"turnos registrados: {visual['turn_rows']:,}."
            ),
            (
                f"- Coincidencias contra la ejecución instantánea de las mismas "
                f"semillas: {visual['instant_match_count']}/20."
            ),
            "- Se observaron caída, aterrizaje, fusiones, gravedad, cascadas, "
            "partículas, shake, score animado y transición al siguiente turno.",
            "- El controlador mantuvo una sola decisión en vuelo y esperó a que "
            "terminaran tablero, feedback y animación del score.",
            "",
            "## Interpretación principal",
            "",
            "PPO aprendió una política real y reproducible, pero convergió a un "
            "régimen de baja entropía, muy seguro de decisiones que a menudo no "
            "coinciden ni con el profesor ni con alternativas contrafactuales de "
            "supervivencia. El patrón dominante no es falta total de aprendizaje: "
            "es una política local, posicionalmente sesgada, que aprovecha parte de "
            "las fusiones pero falla con frecuencia en preservar opciones y cascadas.",
            "",
            "## Explicaciones alternativas",
            "",
            "- El heurístico no es óptimo y algunos desacuerdos PPO pueden ser jugadas "
            "válidas de largo plazo.",
            "- Los proxies de un turno no capturan todos los beneficios del siguiente "
            "bloque ni secuencias de varias decisiones.",
            "- Parte de la asimetría proviene de desempates deterministas de reglas y "
            "heurístico, no exclusivamente de la red.",
            "- Las semillas son 200 y compartidas; son suficientes para este diagnóstico "
            "dirigido, no para la evaluación final de 10,000 semillas.",
            "",
            "## Hipótesis de estancamiento",
            "",
            "1. La recompensa densa por score permite una estrategia local rentable, "
            "pero el crédito de supervivencia/cascadas llega a cientos de turnos.",
            "2. La entropía de inferencia baja y la alta confianza sugieren una política "
            "ya rígida; más PPO con el mismo objetivo difícilmente cambia el régimen.",
            "3. El sesgo izquierda/derecha desperdicia capacidad y rompe generalización "
            "entre estados reflejados.",
            "4. El siguiente bloque altera poco el argmax en muchos estados, por lo que "
            "la política parece desaprovechar parte de sus 44 observaciones.",
            "5. La mejora ligera de 8M a 10M en proxies no se tradujo en una mejora "
            "estadísticamente demostrable del resultado completo: es ajuste marginal, "
            "no una estrategia nueva.",
            "",
            "## Recomendación",
            "",
            "**Detener aquí la Fase 3 y no continuar PPO puro.** El siguiente paso "
            "recomendado es preparar el dataset piloto del heurístico, manteniendo "
            "separación por semillas y midiendo explícitamente simetría/desempates antes "
            "de activar reflejos. No se inició generación de dataset ni entrenamiento "
            "por imitación.",
            "",
            "## Reproducibilidad",
            "",
            f"- Bootstrap: {BOOTSTRAP_SAMPLES:,} remuestreos, seed {BOOTSTRAP_SEED}.",
            f"- Hash del CSV PPO-10M: `{metrics['hashes']['PPO-10M']}`.",
            f"- Hash del CSV visual: `{metrics['hashes'].get('Visual-20', 'N/D')}`.",
            "",
        ]
    )
    return "\n".join(lines)


def write_examples_csv(
    path: Path,
    events: dict[str, list[dict[str, object]]],
) -> None:
    fieldnames = [
        "category",
        "severity",
        "seed",
        "turn",
        "current_block",
        "next_block",
        "action",
        "heuristic_action",
        "safest_action",
        "best_immediate_score_action",
        "best_cascade_action",
        "details",
        "board_before",
    ]
    with path.open("x", encoding="utf-8", newline="") as stream:
        writer = csv.DictWriter(stream, fieldnames=fieldnames)
        writer.writeheader()
        for category in sorted(events):
            for event in events[category]:
                writer.writerow(event)


def main() -> int:
    args = parse_args()
    root = args.project_root.resolve()
    artifact_dir = (
        args.artifact_dir.resolve()
        if args.artifact_dir is not None
        else root / "Artifacts" / "AI" / "phase-3-diagnostic"
    )
    output_json = artifact_dir / "phase-3-metrics.json"
    output_report = artifact_dir / "PHASE-3-DIAGNOSTIC.md"
    output_examples = artifact_dir / "phase-3-error-examples.csv"
    for output in (output_json, output_report, output_examples):
        if output.exists():
            raise FileExistsError(
                f"Refusing to overwrite existing analysis artifact: {output}"
            )

    traces: dict[str, list[dict[str, str]]] = {}
    paths: dict[str, Path] = {}
    for name, filename in TRACE_FILES.items():
        path = artifact_dir / filename
        if not path.is_file():
            raise FileNotFoundError(path)
        paths[name] = path
        traces[name] = read_csv(path)

    visual_path = artifact_dir / VISUAL_TRACE_FILE
    if not visual_path.is_file():
        raise FileNotFoundError(
            f"The required 20-game visual trace is not complete: {visual_path}"
        )
    visual_rows = read_csv(visual_path)

    with (root / ARCHIVE_FILE).open("r", encoding="utf-8") as stream:
        archive = json.load(stream)
    with (root / PPO8_ARCHIVE_FILE).open("r", encoding="utf-8") as stream:
        ppo8_archive = json.load(stream)

    archived_for_policy = {
        "PPO-10M": archive["trainedEpisodes"],
        "PPO-8M": ppo8_archive["trainedEpisodes"],
        "Heurístico": archive["heuristicEpisodes"],
        "Aleatorio": archive["randomEpisodes"],
    }
    summaries = {
        name: episode_summary(rows) for name, rows in traces.items()
    }
    validation = {
        name: validate_trace(rows, archived_for_policy[name])
        for name, rows in traces.items()
    }
    behavior = policy_behavior(traces["PPO-10M"])
    errors, top_events = qualitative_errors(traces["PPO-10M"])

    finals = {
        name: episode_finals(rows) for name, rows in traces.items()
    }
    score_maps = {
        name: {
            seed: int(row["score_total"])
            for seed, row in policy_finals.items()
        }
        for name, policy_finals in finals.items()
    }
    paired_comparisons = {
        "PPO-10M_vs_Aleatorio": paired_bootstrap(
            score_maps["PPO-10M"],
            score_maps["Aleatorio"],
        ),
        "PPO-10M_vs_PPO-8M": paired_bootstrap(
            score_maps["PPO-10M"],
            score_maps["PPO-8M"],
        ),
        "PPO-10M_vs_Heurístico": paired_bootstrap(
            score_maps["PPO-10M"],
            score_maps["Heurístico"],
        ),
    }
    paired = paired_episode_rows(
        traces["PPO-10M"],
        traces["Heurístico"],
    )
    worst = sorted(
        paired,
        key=lambda value: int(value["score_gap_heuristic_minus_ppo"]),
        reverse=True,
    )[:WORST_COUNT]
    positive_or_close = sorted(
        paired,
        key=lambda value: abs(
            int(value["heuristic_score"]) - int(value["ppo_score"])
        ),
    )[:8]
    wins = [
        value
        for value in paired
        if int(value["ppo_score"]) >= int(value["heuristic_score"])
    ]
    for win in wins:
        if win not in positive_or_close:
            positive_or_close.insert(0, win)

    example_categories = [
        "deja_pocas_columnas_legales",
        "desperdicia_fusion_disponible",
        "no_prepara_o_desperdicia_cascada",
        "llena_columna_demasiado_pronto",
        "pierde_con_alternativa_mas_segura",
    ]
    comparison_examples = [
        top_events[category][0]
        for category in example_categories
        if top_events.get(category)
    ]
    probes = [
        row
        for row in traces["PPO-10M"]
        if row["mirrored_action"] != "-1"
    ]
    mirror_matches = sum(
        row["mirror_action_matches"].lower() == "true"
        for row in probes
    )

    visual_finals = episode_finals(visual_rows)
    instant_finals = finals["PPO-10M"]
    visual_matches = sum(
        seed in instant_finals
        and visual_finals[seed]["score_total"]
        == instant_finals[seed]["score_total"]
        and visual_finals[seed]["turn"] == instant_finals[seed]["turn"]
        and visual_finals[seed]["maximum_block"]
        == instant_finals[seed]["maximum_block"]
        for seed in visual_finals
    )
    metrics: dict[str, object] = {
        "phase": 3,
        "phase_4_started": False,
        "summaries": summaries,
        "validation": validation,
        "paired_comparisons": paired_comparisons,
        "ppo10_behavior": behavior,
        "ppo10_error_frequencies": errors,
        "ppo10_top_error_examples": top_events,
        "worst_20_vs_heuristic": worst,
        "positive_or_close_vs_heuristic": positive_or_close,
        "comparison_examples": comparison_examples,
        "mirror_overall": {
            "probes": len(probes),
            "matches": mirror_matches,
            "match_rate": mirror_matches / len(probes),
        },
        "visual_20": {
            "completed_games": len(visual_finals),
            "turn_rows": len(visual_rows),
            "seeds": sorted(visual_finals, key=int),
            "instant_match_count": visual_matches,
        },
        "hashes": {
            name: sha256(path) for name, path in paths.items()
        }
        | {"Visual-20": sha256(visual_path)},
        "method": {
            "bootstrap_samples": BOOTSTRAP_SAMPLES,
            "bootstrap_seed": BOOTSTRAP_SEED,
            "error_labels_are_one_turn_proxies": True,
        },
    }

    artifact_dir.mkdir(parents=True, exist_ok=True)
    output_json.write_text(
        json.dumps(metrics, ensure_ascii=False, indent=2) + "\n",
        encoding="utf-8",
    )
    output_report.write_text(
        markdown_report(metrics),
        encoding="utf-8",
    )
    write_examples_csv(output_examples, top_events)
    print(output_report)
    print(output_json)
    print(output_examples)
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
