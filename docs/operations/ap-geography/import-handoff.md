# Task 1a handoff: normalized seed and promotion design

Status: design only, no importer exists yet. Read the [observed sources and acquisition steps](source-register.md), [sample report based on actual preflight](sample-import-report.json) and [parent import contract](../../../.kiro/specs/andhra-geography-village-governance/geography-import.md). The owner approved the full reliable AP **reference** locally, not more than 1–3 activated villages, public registration or a migration. Data presence enables nothing. Operations on eligible members, independent event review and separate publication remain future work in the existing twelve modules.

## Seed package, not an EF seed migration

Immutable input files live in `.local/lgd/<retrieval-UTC>/raw/`. For each byte-identical original, record role(s), publisher, resource ID, URL or reproducible report filters, scope, release/source date and date meaning, actual retrieval instant, format, byte size, SHA-256, licensing evidence, permitted uses and required attribution. A separate conversion manifest identifies the source hash, sheet/JSON pointer, code columns, null markers, encoding, locale evidence, parser/profile version and output digest. A digest detects changes, not mistakes by a publisher. Never change the original to make validation pass.

Proposed canonical UTF-8 CSV files below use **typed codes**, not synthetic rows. Read codes as strings; sort deterministically by typed key, never deduplicate by label. Every fact carries `source_resource_id`, `source_revision`, `source_locator`, `observed_at_utc`; add source-effective dates only when known. At promotion record the actual `imported_at_utc` independently. Store provenance once by reference if many rows share it.

| Normalized seed | Key and essential fields | Future PostgreSQL mapping under `geo` |
|---|---|---|
| `states.csv` | `state_lgd_code, official_name_en, source_status` | `states` with immutable internal ID and unique LGD code |
| `districts.csv` | `district_lgd_code, state_lgd_code, official_name_en, source_status` | `districts` + versioned parent FK to state |
| `subdistricts.csv` | `subdistrict_lgd_code, district_lgd_code, official_name_en, source_status` | `subdistricts` + district FK; UI uses Mandal for AP |
| `revenue_villages.csv` | `village_lgd_code, subdistrict_lgd_code, official_name_en, source_status, settlement_class_if_evidenced` | `revenue_villages` + historical parent versions; do not silently drop urbanised identities |
| `gram_panchayats.csv` | `local_body_lgd_code, state_lgd_code, official_body_type, official_name_en, source_status` | `gram_panchayats` (typed government ID); retain any relevant parent-body codes as separately evidenced edges |
| `village_gp_coverage.csv` | `village_lgd_code, local_body_lgd_code, coverage_extent, effective_from, effective_to, source_edge_id_if_available` | `village_gp_mappings` with two FKs and versioned edges. No single GP column on village. Unknown dates are null, not import time. |
| `place_names.csv` | `entity_type, lgd_code, name, source_language, name_kind, source_locator` | Sourced official names separate from alternate/editorial names; locale `te` only when evidenced. Preserve raw spelling; normalized search string separate. |
| `changes.csv` | `entity_type, source_transaction, operation, old_code, new_code, government_order, order_date, effective_date` | `entity_versions` and explicit predecessor/successor links if supported by source. Separate observed/recorded date from legal effect. |

Missing English, unknown status, or missing mandatory semantics is a review issue, not a license to supply a value. Preserve unknown vs officially inactive vs absent-from-extract. An explicit urban/other body relationship does not become an invalid GP row: classify separately with evidence. If several edges are supplied for partial coverage, preserve them and reconcile their extent rather than forcing a single GP. Never interpret a missing mapping as confirmed no coverage.

## Proposed operator commands (future task 1b; not runnable now)

```text
villora-geo validate --manifest <manifest.json> --scope AP --offline --report <report.json>
villora-geo diff --candidate <fingerprint> --base <current-revision> --report <diff.json>
villora-geo promote --candidate <fingerprint> --expect-base <current-revision> --approval <review-id>
villora-geo rollback --target <prior-revision> --expect-head <published-revision> --approval <review-id>
```

1. **Validate without database mutation.** Compare content hashes to the manifest. Reject unidentified releases, incompatible vintages, lossy numeric coercion and missing/ambiguous headers. Bind AP by verified state code. Require closure of state→district→mandal→village; cross-check redundant ancestor fields. Within each typed code, count exact duplicate rows, reject conflicting records. Check mapping endpoints/types, duplicate edges, overlapping contradictory intervals, invalidated records and names without language evidence. Produce per-role read/excluded/retained/duplicate/rejected counts and row locators. Distinguish orphaned required FKs (block whole batch) from an absent optional mapping (report gap). Unknown metrics remain null. Compare totals only to reports of matching scope and vintage.
2. **Review candidate.** Fingerprint ordered raw/derived hashes, scope, adapter and policy versions. Detect rename, move, changed GP coverage, invalidation, split/merger, anomalous shrinkage and possible code reuse. Same input + same base → same diff; no blind overwrites. Reconcile totals including unknowns. Document official explanations and reviewer approval. Estimate staging/index/history high-water disk and enforce free cap before promotion. Review rights separately for internal use, transformations, UI display and raw redistribution.
3. **Future promotion.** Single transaction and per-scope lock, check expected head and approved fingerprint. Upsert identity only by type+code, append revisions/edges with provenance. Changed code requires official lineage and review; do not re-key historical village IDs or transfer memberships/grants. Omission alone never deletes. Record outcome plus audit and return prior recorded result on replay. Staging failure leaves live head unchanged. Keep activation in Administration, outside import credentials.
4. **Rollback.** With approved backup and rehearsed recovery, publish an audited rollback revision pointing to the last reviewed geographic view. Keep intervening revisions and identities referenced by newer community data. Reassess affected selections separately; never enable a village or reset membership. Do not restore an old DB over newer community writes.

## Next gate

A human should deliver the state-specific original exports, release/vintage evidence and reuse review described in the register. Run row-level validation once originals are available and obtain sign-off on the manifest. Then propose a local dry-run importer with synthetic negative tests for missing parent, ambiguous duplicate, changed code, unmapped village, stale base, interrupted import and replay. Persistence and the first EF migration require separate explicit approval. No local or hosted schema needs to change to finish evidence review.

## Evidence update, 10 December 2026

The six actual LGD exports (see source register, Acquisitions 2 and 3) refine the seed design above. The table above is unchanged; apply these notes when building task 1b.

- **Sources per seed file:**
  - `states.csv`: All States of India register (`.xlsx`; numeric code cells read as integer strings).
  - `districts`, `subdistricts`, `revenue_villages`, `gram_panchayats`: the four SpreadsheetML state-bundle reports.
  - `village_gp_coverage.csv`: the Village To Gram Panchayat Mapping report.
- **The `.xls` exports are SpreadsheetML XML**, and the state register is OOXML. Read them with a streaming XML parser and never through a spreadsheet application that may coerce codes. The read-only validator is the reference adapter: [`tools/validate_lgd_exports.py`](tools/validate_lgd_exports.py), adapter v2.
- **Coverage edges:** 20,175 distinct pairs, and up to 8 GPs for one village. `coverage_extent`, `effective_from` and `effective_to` are **not supplied**. Store them as null or unknown, never default them to "whole" or the import date.
- **688 villages have no GP row.** Store them with no coverage edge and a reportable "no LGD mapping" state. Do not create a placeholder GP.
- **Local names:** the mapping and state register supply none usable for AP. The village export's `In Local` column is mostly empty. Import local names into `place_names` with `source_language = unknown` and a detected-script attribute; `te` requires review.
- **Type every key:** 297 Mandal Panchayat codes equal subdistrict codes. Keep Zilla Parishad and Mandal Panchayat rows in their own typed tables or as typed local-body rows with the PRI parent edge, separate from district and subdistrict.
- **Vintage:** record three generation times (bundle, register, mapping) and an unknown publisher revision. A dry run should flag any later re-download whose cross-file joins stop matching.
