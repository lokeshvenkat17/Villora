# Proposed: Andhra Pradesh geography and village-governance import

Status: proposed for review. This is a contract for evaluating official Local Government Directory (LGD) extracts, not approval to acquire, import, publish or activate them. No dataset was downloaded for this proposal.

## Evidence and release gates

The [LGD portal](https://lgdirectory.gov.in/) and the [Ministry of Panchayati Raj’s LGD overview](https://panchayat.gov.in/lgd/) distinguish land regions from local governments. A village is a geographic identity; a gram panchayat is a governing body. Neither its name nor its code can stand in for the village. A mandal is a subdistrict in the AP presentation; a development block or an intermediate panchayat must not be substituted for it.

The observed [data.gov.in catalog response](https://www.data.gov.in/catalog/local-government-directory-lgd) contained only the site shell. It did not verify any resource file, schema, format, resource ID, release/effective date, update frequency, Telugu coverage or dataset-specific license. The two explanatory pages do not establish those facts either. The six inputs below are **logical requirements**, not verified filenames, live endpoints or a claim about the most recent release.

Before accepting a file, a reviewer must bind it to an identifiable official resource and dated/versioned release, verify its scope and column semantics, and record applicable terms covering acquisition, adaptation, storage and intended display/redistribution. Public access is not permission. Do not assume a particular open-data license, invent a release date, or substitute retrieval time for a publisher date. Unresolved rights or unidentified releases block use; seek clarification or retain the approved manual process. Show the required attribution wherever records are displayed or exported, including publisher, resource title/link, stated release/version, license/link and an indication of AP filtering, normalization and any editorial additions. Do not imply government endorsement.

## Six official input contracts

Accept only reviewed official CSV or JSON representations. A combined official resource may satisfy several roles via documented projections; each projection retains its physical source and checksum. Field descriptions below convey meaning, not literal provider headers.

| Logical input | Required identity and relationships | Acceptance check |
|---|---|---|
| 1. States/UTs | Official state/UT code and name | Bind the AP scope to a reviewer-confirmed state identity; never select by substring. |
| 2. Districts | District code, name and state code | Resolve each retained district to the AP state. |
| 3. Subdistricts | Subdistrict code, name and district code | Resolve through an AP district; retain the official unit type independently of its UI label. |
| 4. Villages | Village code, official name and subdistrict code | Resolve to an AP subdistrict; retain source lifecycle status where supplied. A village name is not unique. |
| 5. Local governments | Local-body code, name, official body type/tier and state scope; official parent-body reference where applicable | Identify gram panchayats by a documented type, not a name suffix. Retain needed governance context, not a second land hierarchy. |
| 6. Village-to-local-body coverage | Typed village and body codes; coverage kind, extent, status and effective interval where supplied | Resolve both endpoints within scope. Preserve distinct and partial coverage rows. No same-name join, assumed one-to-one mapping or inferred panchayat for an unmapped village. |

## Format adapter and provenance

Select an explicitly versioned mapping profile per resource/release. Record encoding, delimiter, quoting, header aliases or JSON envelope/field paths, null markers, code/status dictionaries, date semantics and locale tags. Parse quoted CSV fields (including embedded newlines) and JSON records into the same typed intermediate rows. Reject unknown required layouts, duplicate/ambiguous fields, lossy numeric code conversions, invalid encoding, malformed records and unsupported types. Preserve codes as opaque strings, including significant leading zeros; never generate missing LGD codes. Use bounded file, record and field sizes; treat text as data, never executable formulas, markup or URLs to follow.

Keep a source locator (CSV logical record number or JSON pointer), unmodified source spellings, language indication, manifest/resource identity and digest for each accepted fact, including parent and coverage edges. Keep search normalization separate from display and identity. An official Telugu name requires source language evidence. If missing, fall back visibly to the available official name; a human-reviewed Telugu alias is a separate editorial fact with reviewer, basis and review date, never a replacement official name. Unknown is distinct from empty, translated or transliterated. Do not infer language from a column called “local” alone. Reimport must not overwrite editorial aliases.

## Sample manifest: fields, not fabricated release values

One immutable manifest describes one candidate batch. Repeat the resource fields for each input binding. Record missing optional metadata explicitly as unknown, with a reason; a missing gate cannot be waived by leaving a field blank.

| Field | Definition |
|---|---|
| `manifestVersion`, `scope`, `purpose` | Contract version, verified AP state selector, and approved use (manual seed or proposed reference evaluation). |
| `baseRevision`, `adapterVersion`, `policyVersion` | Published revision compared against, exact parser/mapping rules and validation/filter policy. |
| `role`, `publisher`, `title`, `resourceId`, `landingUrl`, `fileUrl` | Logical role and evidence identifying the official resource and specific artifact. For a manual official export record its reproducible report selection/filters instead of inventing a stable file URL. Never record credentials or signed query strings. |
| `release`, `sourceDate`, `dateMeaning`, `retrievedAtUtc` | Publisher version or dated snapshot, date if stated and whether publication, update or effective date; separately, actual acquisition instant. Document cross-resource vintage compatibility. |
| `format`, `profile`, `sha256`, `byteCount` | Actual CSV/JSON encoding/layout profile, digest of the exact input bytes and size before transformation. |
| `coverage`, `snapshotKind`, `counts` | Geographic and lifecycle filters, full snapshot versus documented delta, and source/staged/in-scope/excluded/rejected counts per role, reconciled before approval. Unknown completeness never implies deletion. |
| `licenseEvidence`, `attribution`, `review` | Terms title/version, evidence URL and review date, approved uses and required credit text; reviewer, decision, reason and time. |

## Scope and activation

[Preview decisions D1 and D9](../../../docs/phase-0/decisions-required.md) remain binding: manually seed 1–3 curated villages and their evidenced hierarchy. The proposed broader AP reference subset requires separate approval and a ₹0 storage/processing check. Do not stage a national database. Use official AP-filtered extracts where possible; if broader extracts are approved for filtering, exclude proven out-of-scope records before persistence. An unresolved parent is not proof that a row is outside AP.

Reference presence, source active status, preview activation and authorization are four independent facts. Imports never enable a village, grant roles, create memberships or establish residence. Maintain an explicit manually approved activation list keyed by stable internal village ID; expose only activated villages for community selection. Review an affected active village separately before a geographic change takes effect. Stop on quota pressure rather than expanding scope or incurring cost.

## Staging, row failures and promotion

1. Register the manifest, verify hashes, terms, scope and compatible vintages, then open an isolated staging run. Do not write live geography while parsing. Pin a fingerprint over ordered role-to-source digests, release bindings, scope, adapter and policy versions; associate each comparison with its base revision.
2. Stage typed identities, then parents and coverage. Validate the complete candidate graph, including uniqueness within type, referential closure, hierarchy consistency, valid intervals and conflicting edges. For a documented delta, validate against its exact declared base plus the staged changes. Never interpret a delta as a full snapshot.
3. Classify every record: retained, proven outside scope, exact repeat, or rejected. Coalesce exact repeats only with traceable counts/locators. Missing optional Telugu or officially unspecified coverage is a reported gap, not a fabricated value. Any malformed, conflicting, ambiguous-scope or unresolved required row fails the **whole batch**; do not publish the good rows or silently skip a broken edge. Report role, locator, stable reason code and counts, not raw row payloads. Correct the source/binding and submit a new candidate; keep failure and retry history.
4. Produce a dry-run diff: counts and affected identities for adds, renames, parent moves, coverage changes, status changes, absences and suspected splits/mergers. Flag changes touching active villages or historical references. Unexpected shrinkage, changed schema, incompatible dates, code reuse and conflicting mappings block promotion pending documented resolution. Missing rows alone never mean retirement. A correction with different bytes but the same release label is a new reviewed revision, not a retry.
5. A scoped operator with strong recent authentication approves the exact candidate digest, base, diff and reason. Serialize promotion per scope, recheck the current base and activation impact, then atomically publish the new revision and audit entry or neither. A stale base requires a new diff and approval. A retry of an already applied operation returns its recorded result without reapplying it (including after rollback); retries after interruption cannot duplicate identities, edges or revisions. An unchanged reimport produces a no-change report. Record actor, scope, target, reason, time and correlation ID for approval, rejection, promotion and rollback.

## Immutable references, change control and rollback

Assign immutable internal identities to land units and separately to governments. Bind each to a typed LGD identifier with source and revision history; names, display language and current parents are not keys. Existing content, relationships, assignments and activation records retain their original internal village IDs. A rename or documented move appends a version. Retirement ends availability for new use, not historical resolution. For a split, merger, replacement or suspected code reassignment, require official change evidence and human review; record typed predecessor/successor links with effective dates if known. Never automatically move posts, privileges, followers or activation to a successor. Keep old revisions and historical mappings addressable; preserve publisher effective dates separately from Villora publication time.

Before promotion identify the last approved revision and rehearse recovery within quota. For rollback, review differences and references created since promotion, verify the current head, then atomically restore the prior approved geography view via a new audited rollback revision. Do not erase the failed release, reuse identifiers or restore the entire application database over newer community writes. Newly referenced identities remain resolvable historically even if absent from the restored selectable view. Reconcile affected activation decisions explicitly; if consistent selection cannot be guaranteed, suspend the affected selection pending review. Rollback does not reactivate a village or reverse later access decisions.

## Acceptance tests for a future implementation

Use synthetic fixtures explicitly marked non-official; none of these tests requires a live LGD endpoint.

| Scenario | Required result |
|---|---|
| Shell-only catalog, missing reuse terms, unverifiable vintage or changed checksum | Block before promotion; no inferred license, date or freshness claim. |
| Equivalent CSV and JSON, quoted delimiters, Unicode names and significant leading zeros | Same typed graph and diff, distinct byte provenance, unchanged source names and codes. Unknown layout fails closed. |
| Same name in two districts; village and local body share a label; partial or multiple coverage | Distinct typed identities, correct parents and only evidenced governance links. |
| Non-AP rows, ambiguous parent, broader AP reference set | Exclude only proven non-AP rows; unresolved parent fails batch. No new activation, role or selectable village; a fourth preview activation is refused. |
| Missing Telugu, reviewed alias, then official Telugu added | Honest fallback first; editorial and official labels remain separately attributable after reimport. |
| Exact duplicate, conflicting duplicate, broken mapping or malformed final row | Exact repeat counted once; any invalid required row leaves the published revision untouched and yields a locatable error. |
| Retry after partial staging, lost promotion response, concurrent promotion or stale approval | No partial visibility or duplicate publication; stale comparisons require fresh review. |
| Rename, omission, documented transfer, split/merger, same-label corrected release | Reviewable per-identity diff; omission never deletes; old references survive and privileges do not transfer. |
| Roll back after new content and replay the old import request | Prior view restored, new content and historical references intact, no silent reactivation or republication; audit reconstructs both decisions. |
