# Andhra Pradesh geography source register — task 1a

**Decision: hold import.** Acquisition evidence below is dated 30 November 2026 UTC. Resource-page metadata and policies were checked on resumption, 10 December 2026 UTC. No current, row-level AP LGD release was obtained. These are observations on different dates, not a joined December snapshot. See the [validation report](sample-import-report.json) and [import handoff](import-handoff.md).

## Publisher and coverage

The [Government of India LGD](https://lgdirectory.gov.in/) is the preferred source. The [Ministry of Panchayati Raj overview](https://panchayat.gov.in/lgd/) distinguishes land regions from local governments. The canonical [Download Directory](https://lgdirectory.gov.in/downloadDirectory.do) is an interactive report generator. It is not a stable URL for the resulting file. The Andhra Pradesh selector's value was `28`; corroborate against the state master before binding it to the state LGD code. Exclude Telangana; do not use development blocks, revenue divisions, intermediate panchayats or Census codes as mandals.

The [LGD state-wise count report](https://lgdirectory.gov.in/reportonStatewiseEntityDetails.do) generated **30/11/2026 11:46:04 PM**, zone unspecified, reported the following. These are reference totals for that observation, **not** counts of validated rows, constraints to hardcode, or evidence of a common effective date.

| AP measure | Reported | Meaning for Villora |
|---|---:|---|
| Districts | 28 | Compare to district master of compatible vintage. |
| Subdistricts | 688 | Land hierarchy; 668 development blocks are a different count. |
| Villages | 17,957 | Includes rural and urbanised villages; do not expect this many GP coverage edges. |
| Village panchayats | 13,327 | Independent body count; one GP can cover several villages. |
| District panchayats / intermediate panchayats / urban bodies | 23 / 660 / 124 | Context only; none of these totals supplies the village→GP relationship. |
| Distinct mapped villages / mapping edges / Telugu names / inactive records | Unknown | Cannot be calculated from entity totals. Do not report zero or a coverage percentage. |

## Resource register

**Common acquisition result:** LGD directory form inspected 30 November. It offered `Xls Report` for supported selections and required a human CAPTCHA to generate the output. No master/mapping workbook was downloaded; dates, actual sheets, column types, optional fields and data vintages for these reports are unknown. The four official [OGD catalog](https://www.data.gov.in/catalog/local-government-directory-lgd) CSV URLs below returned HTTP 403 on anonymous GET on 30 November: no source bytes, download date, checksum or verified CSV header. National resources require AP filtering by validated parent codes. No key or account used. Apply the separate terms under **Rights** below.

| Required input | Canonical LGD export selection; official alternative resource and download | Identifiers, relationships and limits |
|---|---|---|
| State and district masters | `All States of India` and `All Districts of a State` (AP). OGD [states](https://www.data.gov.in/resource/local-government-directory-lgd-states) / [CSV](https://www.data.gov.in/files/ogd20/ogdpv2dms/s3fs-public/datafile/lgd_states.csv); [districts](https://www.data.gov.in/resource/local-government-directory-lgd-districts) / [CSV](https://www.data.gov.in/files/ogd20/ogdpv2dms/s3fs-public/datafile/lgd_districts.csv) | State LGD code; each district LGD code resolves to one current state. English/local label fields listed; population and Telugu provenance unverified. |
| Mandal | `All Sub-Districts of a State` (AP). OGD [subdistricts](https://www.data.gov.in/resource/local-government-directory-lgd-sub-districts) / [CSV](https://www.data.gov.in/files/ogd20/ogdpv2dms/s3fs-public/datafile/lgd_subdistricts.csv) | Subdistrict code, district and state. Do not derive administrative units from repeated village names. |
| Revenue village | `All Villages of a State` (AP). OGD [villages](https://www.data.gov.in/resource/local-government-directory-lgd-villages) / [CSV](https://www.data.gov.in/files/ogd20/ogdpv2dms/s3fs-public/datafile/lgd_villages.csv) | Village LGD code → subdistrict → district → state. Census 2011 identifiers are separate. Check territory, status and urbanisation before calling a subset rural. English village-name field absent from metadata list; inspect actual export. |
| Gram Panchayat | `PRI Local Body of a State` (AP). [GP-only status report](https://lgdirectory.gov.in/stateWiseGPtoVillageMappingReportB.do) is a cross-check, not a master. | Require official local-body code, body type/tier, name and state. Keep GP rows identified by official type. No verified term dates, English/Telugu fields or independent OGD file for this role. |
| Village→GP coverage | `Gram Panchayat Mapping to village` in state bundle or `Village To Gram Panchayat Mapping` in single-entity mode. [GP/ULB status](https://lgdirectory.gov.in/stateWiseGPtoVillageMappingReport.do), [unmapped villages](https://lgdirectory.gov.in/stateWiseUnmappedVillagesReport.do), [rural inhabited subset](https://lgdirectory.gov.in/rptRuralInhabitantVillages.do). | Require village and local-body codes, type of coverage and dates **if stated**. Retain explicit partial/urban mappings separately from missing evidence. No observed AP edge rows. Rural inhabited report is not a comprehensive master. |
| Names, invalidations and reorganisation | Directory `Download Only Modifications`; [date-bounded transactions](https://lgdirectory.gov.in/lgdTransaction.do), [recent modifications](https://lgdirectory.gov.in/getLgdRecentModifications.do), [date-wise active entities](https://lgdirectory.gov.in/localbodyhierarchy.do), [invalidated villages](https://lgdirectory.gov.in/rptDistrictWiseInvalidatedVillage.do), [invalidated local bodies](https://lgdirectory.gov.in/localBodyInvalidation.do). | Recent report advertises transaction, state/district, operation, description, order and operation timestamp. A transaction time is not necessarily an order's effective date. No comprehensive AP predecessor/successor history, historical range, or authoritative Telugu aliases verified. No alternate-name master assumed. |

### Published OGD dictionaries (metadata, not validated headers)

Each reports `text/csv`, monthly frequency and resource publication **22 July 2022**. As of the resumed check all four had metadata changes on **10 December 2026 UTC**; the release date, reference-period, language, dataset licence and policy fields were blank. A resource page timestamp or claimed refresh cadence is not a row revision. `last_updated` is a candidate source field, not a batch vintage until its semantics are verified.

| Resource UUID | Fields listed by publisher |
|---|---|
| States `a71e60f0-a21d-43de-a6c5-fa5d21600cdb` | `state_code, state_name_english, state_name_local, state_census2011_code, state_or_ut, last_updated` |
| Districts `37231365-78ba-44d5-ac22-3deec40b9197` | `state_code, state_name_english, state_name_local, state_census2011_code, district_code, district_name_english, district_name_local, district_census2011_code` |
| Subdistricts `6be51a29-876a-403a-a6da-42fde795e751` | Same state/district fields as districts, plus `subdistrict_code, subdistrict_name_english, subdistrict_name_local, subdistrict_census2011_code, last_updated` |
| Villages `c967fe8f-69c4-42df-8afc-8a2c98057437` | `VillageCode, villageNameLocal, VillageCensus2011Code, SubdistrictCode, SubDistrictNameEnglish, SubDistrictNameLocal, SubDistrictCensus2011Code, DistrictCode, DistrictNameEnglish, DistrictNameLocal, DistrictCensus2011Code, StateCode, StateNameEnglish, StateNameLocal, stateCensus2011Code` |

`*_code` in the relevant entity context is the candidate LGD identifier; `*Census2011Code` is a different identifier system; English/local name fields are labels for their named level, not keys. `state_or_ut` distinguishes unit type. Neither local-language labels nor Telugu glyphs alone establish an officially identified Telugu field. These are proposed interpretations; obtain field definitions/version from publisher before binding a parser. The OGD catalog showed a sandbox disclaimer during the first check. Prefer reproducible exports from canonical LGD, not `/demo/`.

## Saved local evidence (downloaded 30 November 2026 UTC; never use as seed)

Paths below are relative to ignored `.local/lgd/`. SHA-256 verifies local evidence integrity, not publisher authenticity or completeness.

| File and official source | Bytes | SHA-256 | What it supports |
|---|---:|---|---|
| `lgd-statewide-entity-counts-30-11-2026_11-46-04_PM.table.html` · [count report](https://lgdirectory.gov.in/reportonStatewiseEntityDetails.do) | 79,449 | `69bc66e934de4d1967fff682029a2d582227fc5cbdb7dcb0e628c2fb7b7d783b` | Extract of the public summary HTML table without surrounding session material, **not** the full response or an original XLS. |
| `ogd/DH_2011_DCHB_Village_Release_2800.xlsx` · [official workbook](https://censusindia.gov.in/nada/index.php/catalog/129/download/168/DH_2011_DCHB_Village_Release_2800.xlsx) | 53,742,618 | `c16d7f2ce4d1bd00d4ef3bc58a4b904b6d42a4cd86f9505b41090b36dcefb046` | Historical 2011 AP villages/hamlets, pre-bifurcation, Census geography/codes. Not the contemporary village or GP master. |
| `ogd/DH_2011_DCHB_Town_Release_2800.xlsx` · [official workbook](https://censusindia.gov.in/nada/index.php/catalog/129/download/169/DH_2011_DCHB_Town_Release_2800.xlsx) | 1,683,230 | `56d59cc4f6313a642a8678a2398a4c8a05c27766c215f24792e9ee856f4f910d` | Historical towns/slums, out of scope for seeding. Both workbooks are attachments to the [2014 Census handbook record](https://censusindia.gov.in/nada/index.php/catalog/129), not 2014 LGD releases. |
| `ogd/17678549325255.pdf` · [official gazette](https://cdn.s3waas.gov.in/s38f7d807e1f53eff5f9efbe5cb81090fb/uploads/2026/01/17678549325255.pdf) | 176,964 | `52dce9bec3a676ef47f4629d57f8353da78cf8d9407d0a7674c82a3bbb306027` | G.O.Ms.No.524 dated 30 Dec 2025, effective 31 Dec 2025; [listing](https://markapuram.ap.gov.in/document/markapuram-district-gazette-order/) dated 10 Jan 2026. Schedule I: 21 mandals in two revenue divisions of Markapuram. Evidence for one reorganisation, not an LGD-coded statewide crosswalk. |

[AP OGD](https://ap.data.gov.in/) showed a maintenance notice during acquisition. [Krishna district](https://krishna.ap.gov.in/new_villages/) supplies a name-based table and [East Godavari district](https://eastgodavari.ap.gov.in/about-district/administrative-setup/villages/) reports district totals. Neither can replace a dated statewide code graph.

## Manual acquisition — remaining operator action

1. Open the [canonical Download Directory](https://lgdirectory.gov.in/downloadDirectory.do). Under **Download Directory (one entity at a time)** select **All States of India**. Under **Download All Entities of State**, select **Andhra Pradesh**. Select the district, subdistrict, village, PRI local body and GP mapping reports identified above (one bundle or separate reports depending on enabled controls). Record actual report labels, state, filters and visible release/as-of metadata. No need to download all-India village data.
2. Choose **Xls Report** where enabled, solve the portal's visual/audio CAPTCHA yourself and click **Generate Report**. Save each returned original under `.local/lgd/<retrieval-UTC>/raw/`. Retain publisher filenames and suffixes; if a bundle, retain both original archive and entry locators. Do not save session pages, cookies, personal data or logins. A 200 HTML form is not a spreadsheet. Record content signature, byte size and `shasum -a 256 <file>` before conversion. If only PDF/HTML is available, record a gap rather than inferring a master.
3. For history choose **Download Only Modifications**, AP, entity type and explicit From/To dates (`dd/mm/yyyy`). Include relevant invalidation/coverage reports and government-order references. Record the tested interval and whether predecessor/successor IDs are actually supplied. Use [state last-update](https://lgdirectory.gov.in/getStatewiseLastupdated.do) as corroboration, not as a substitute for a release binding. If vintage, code semantics or license is ambiguous, request confirmation from the issuing department.
4. Preserve raw bytes read-only; record conversion tool/version and sheet→UTF-8 CSV/JSON field profile plus digest of derived file. Treat spreadsheet cells as data; do not execute macros/formulas or strip leading zeroes. Record rows excluded and why. Stop on ambiguous conversion. Do not upload or commit any source or derivative. Return the manifest, not sensitive URLs, for review.

## Rights and attribution

The LGD [copyright policy](https://lgdirectory.gov.in/copyRightPolicy.do) permits accurate, non-misleading reproduction of site material with prominent source acknowledgement; third-party works require separate authorization. [Terms](https://lgdirectory.gov.in/termsconditions.do) disclaim legal authority and direct users to confirm ambiguous information. Check each export for a specific notice. These statements do not expressly settle all rights for transformed seed distributions. The OGD [GODL–India](https://www.data.gov.in/Godl) grants broad reuse for covered material, with attribution, exclusions and no implied endorsement; [portal terms](https://www.data.gov.in/terms-of-use) also apply. Blank resource-specific licence fields are not positive confirmation of GODL coverage. The Census record identifies a separate rights holder. Do not extend OGD terms to Census, gazettes or district sites; [Krishna](https://krishna.ap.gov.in/website-policies/) and [East Godavari](https://eastgodavari.ap.gov.in/website-policies/) specify permission conditions for reproduction. No redistribution clearance recorded for any file.

Attribution template once cleared: **Source: [publisher], [exact resource/report and link], [publisher revision/as-of date], retrieved [UTC], [applicable licence + link]. Filtered to Andhra Pradesh and normalized by Villora; editorial names labelled separately. No government endorsement.**

## Acquisition 2: manual LGD export, 10 December 2026

Added 10 December 2026. Earlier sections above are unchanged and remain the record of the 30 November attempt.

**What was acquired.** The product owner exported the AP state bundle from the canonical [Download Directory](https://lgdirectory.gov.in/downloadDirectory.do) (**Download All Entities of State → Andhra Pradesh**), completing the CAPTCHA by hand. The exact output-format option chosen was not recorded. Archive `downloadDir2026_12_10_15_31_12_359.zip` (919,816 bytes, SHA-256 `731c1ae6227ab5c1d2cf2762bf0827eea1f0304827c3372a3663d001d60a07e6`, ZIP integrity test passed). Retrieval time **2026-12-10T10:01:12Z**, derived from the archive filename (15:31:12 IST). It is not a server-supplied value. Copies of the four entries are in ignored `.local/lgd/2026-12-10T10-01-12Z/raw/`, byte-identical to the archive entries and read-only. The local manifest is `.local/lgd/2026-12-10T10-01-12Z/manifest.json`.

| Role | Original file name | Bytes | SHA-256 | Data rows |
|---|---|---:|---|---:|
| Districts | `districtofSpecificState2026:12:10:15:31:12:395.xls` | 30,541 | `6577d74e72e6571f320ca4c7789d50eeeb82a9a7c612a620e1ea9cc004fd2f76` | 28 |
| Subdistricts | `subDistrictofSpecificState2026:12:10:15:31:12:481.xls` | 578,673 | `20cc4b0b362fe7d7c68d453a9c55d16776a36489cdb15e1a7dfa029bae02d737` | 688 |
| Villages | `villageofSpecificState2026:12:10:15:31:14:892.xls` | 20,376,178 | `4d17b923cb4cd8f2ad0c375d5d0083315ddd3e52e188d68ac230cb48b695709b` | 17,957 |
| PRI local bodies | `priLbSpecificState2026:12:10:15:31:16:505.xls` | 11,312,326 | `31fa2ac497d46f8f18f1f11048a7d27220d07ceb4ac1d01cf3e843e89f4d3c47` | 14,018 |

**Format (verified).** Despite the `.xls` extension, all four files are **XML Spreadsheet 2003 (SpreadsheetML), UTF-8**, not binary Excel. Each has one worksheet named `Report`. Row 2 is the report title, which names *Andhra Pradesh (State Code:28)*. Rows 4–5 hold headers and an English/Local qualifier, data starts at row 6, and the last row is a footer `Dec 10, 2026, 3:31 PM`, with no time zone. Some code columns are declared numeric in the XML, but their text is plain integers with no decimal or exponent form. Census codes are stored as strings and keep leading zeros. The column headers are listed in the manifest.

**Revision metadata.** There is none in the files. The footer is a report-generation time. The per-row `Version` columns are entity versions, not a dataset release. The publisher revision and effective date are therefore **unknown**.

### Inventory against the six required inputs

| Input | Status |
|---|---|
| State register | **Missing.** Not in the archive. Code `28` appears only in titles. Obtain via **Download Directory (one entity at a time) → All States of India**. |
| Districts | Present. |
| Subdistricts (mandals) | Present. |
| Revenue villages | Present. |
| Gram Panchayat master | Present inside the PRI export (type 3, "Grama Panchayat"). |
| Village → GP mapping | **Missing.** The PRI export has no village codes, so it is **not** coverage evidence. Obtain via **Download All Entities of State → Andhra Pradesh → Gram Panchayat Mapping to village**, or one-entity **Village To Gram Panchayat Mapping** for Andhra Pradesh. |
| Changes, invalidations, history | Not requested. Use **Download Only Modifications** plus the invalidated villages and local bodies reports, as described above. |

### Validation (read-only, database-free)

Tool: [`tools/validate_lgd_exports.py`](tools/validate_lgd_exports.py), adapter `lgd-spreadsheetml-2003/1`, standard library only. It keeps every cell as a string and fails on unexpected titles or headers. Run at 2026-12-10T16:38:06Z. Two runs were byte-identical. Aggregate output: [`validation-2026-12-10.json`](validation-2026-12-10.json). Row-level findings stay in staging. Database rows written: 0.

**Verified facts**
- Codes are unique within each type. No missing, duplicated or non-canonical code was found, and every version value is an integer.
- Every subdistrict's district exists, and every village's subdistrict and district exist. Each village's district matches its subdistrict's district, and the repeated parent names match. No orphan or invalid parent was found.
- Coverage: all 28 districts have subdistricts (11–40 each), and all 688 subdistricts have at least one village. Markapuram has 21 subdistricts, consistent with the gazette Schedule I count of 21 mandals recorded above.
- Village status: 17,878 `Inhabitant`, 77 `Un-Inhabitant`, 2 `Forest`. The `Remark` column is empty throughout. The urban/rural class is not a field. Name suffixes such as `(Ct)`, `(Og)`, `(U)` and `(R)` appear but are not authoritative classifications.
- PRI: 28 Zilla Parishad (type 1), 663 Mandal Panchayat (type 2), 13,327 Grama Panchayat (type 3). Every GP's parent is an MP in the export and every MP's parent is a ZP. ZPs have no parent, and none of the three tiers has an empty parent body.
- Totals match the 30 November count report for districts, subdistricts, villages and village panchayats. They differ for district panchayats (23 then, 28 now) and intermediate panchayats (660 then, 663 now). The two reports may use different scope or vintage, so this is unresolved.

**Validation findings (not errors in the source)**
- **132** groups of **281** villages share an English name within the same subdistrict (118 pairs, 12 triples, one group of 4 and one of 5). They have distinct codes. Names must never be keys.
- 1,656 English village names repeat somewhere in AP, and 1,135 GP names repeat.
- **297 Mandal Panchayat codes equal subdistrict codes but name different places** (e.g. code 5039 is subdistrict *Koduru* and MP *Agali*). Codes are unique only per type, so every key must be typed. Never join a PRI body to a subdistrict by code.
- ZP names differ from district names in 8 cases (e.g. *East Godavari At Rajamundry*, *Spsr Nellore*). A ZP and a district are separate identities; do not link them by name.
- Census 2011 village codes: 17,488 present, 469 `000…` placeholders, and one non-zero value (`595091`) shared by two villages (*Itikalapalle* 595091, *Anantapur Rural* 912404). Census codes are not identity keys. 17,487 villages have a Census 2011 code equal to their LGD code. That is a coincidence of numbering, not equivalence.

**Local-language names (unknowns and limits)**
- Header says only *"In Local"*. No language tag is present. Values in Telugu script are **Telugu-script text, not verified Telugu names**.
- Villages: 17,565 of 17,957 have an empty local name. 363 are in Telugu script, 9 mix Telugu and Latin script (e.g. `నాగవరప్పాడు (U)`), and 20 are Latin text.
- Subdistricts: 578 of 688 are empty, 44 in Telugu script, 66 a Latin copy of the English name.
- Districts: 6 in Telugu script, 22 Latin, often an upper-case copy of the English name.
- PRI bodies: 12,276 in Telugu script, 39 mixed, 1,693 Latin copies, 10 empty.
- Latin "local" values must not be shown as Telugu. A Telugu fallback must be flagged as such, and missing names must not be machine-translated.

**Assumptions** (to confirm with the publisher)
- "Sub-District" in these exports is the AP mandal.
- Type 3 "Grama Panchayat" is the Gram Panchayat role.
- "Parent Localbody Code" denotes the PRI tier hierarchy, not territorial coverage.

### Rights and uncertainties for this acquisition

No file carries a report-specific licence notice. The LGD copyright terms above still apply. They permit accurate reproduction with prominent acknowledgement, but do not expressly cover redistributing a transformed seed. **The raw files and the row-level findings stay out of Git.** The aggregate validation JSON contains counts and a small number of official codes for review only.

Open items:
- Publisher revision and effective date.
- The state register.
- Village → GP coverage.
- Reorganisation history.
- The ZP/MP count differences against the 30 November report.
- Telugu provenance.
- Whether `Un-Inhabitant` and `Forest` villages should be selectable.
