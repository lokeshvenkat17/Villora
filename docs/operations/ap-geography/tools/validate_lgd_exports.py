#!/usr/bin/env python3
"""Read-only validation of LGD Andhra Pradesh exports: the four "Download All Entities of State" SpreadsheetML
reports, the "All States of India" OOXML register and the "Gram Panchayat Mapping to village" report.

Evidence tool for task 1a, NOT the importer. It never writes to a database, never modifies the inputs and
keeps every cell as a string (codes are never converted to numbers). Standard library only.

    python3 docs/operations/ap-geography/tools/validate_lgd_exports.py \
        --raw .local/lgd/2026-12-10T10-01-12Z/raw \
        --state .local/lgd/2026-12-10T17-02-07Z/raw/All_Stateof_India_2026-12-10_22-32-07.xlsx \
        --mapping ".local/lgd/2026-12-10T17-04-11Z/raw/villageGramPanchayatMapping2026:12:10:22:34:11:558.xls" \
        --summary docs/operations/ap-geography/validation-2026-12-10-six-exports.json \
        --findings .local/lgd/findings-2026-12-10-six-exports.csv

--state and --mapping are optional; without them the tool validates only the four state-bundle exports.

The summary holds aggregate counts and a bounded sample of official codes. Row-level findings go to the
findings CSV, which must stay in the ignored staging directory.
"""
import argparse
import collections
import csv
import glob
import hashlib
import json
import os
import re
import sys
import unicodedata
import xml.etree.ElementTree as ET
import zipfile

SS = "{urn:schemas-microsoft-com:office:spreadsheet}"
HEADER_ROWS = 5
SAMPLE = 10
ADAPTER_VERSION = "lgd-spreadsheetml-2003+ooxml/2"

# Exact header text observed in the 2026-12-10 exports (row 4 + row 5 qualifier). A different layout fails.
EXPECTED = {
    "district": ["S. No.", "District Code", "District Version", "District Name", "District Name",
                 "Census 2001 Code", "Census 2011 Code"],
    "subdistrict": ["S.No.", "District code", "District Name", "Subdistrict Code", "Subdistrict Version",
                    "Subdistrict Name", "Subdistrict Name", "Census 2001 Code", "Census 2011 Code"],
    "village": ["S.No.", "District Code", "District Name", "Sub-District Code", "Sub-District Name",
                "Village Code", "Village Version", "Village Name", "Village Name", "Village Status",
                "Census 2001 Code", "Census 2011 Code", "Remark"],
    "pri": ["S.No.", "Localbody Type Code", "Localbody Type Name", "Localbody Code", "Localbody Version",
            "Localbody Name", "Localbody Name", "Parent Localbody Code"],
    "mapping": ["S.No.", "District Code", "District Name", "District Census 2011 Code", "District Census 2001 Code",
                "Subdistrict Code", "Subdistrict Name", "Subdistrict Census 2011 Code", "Subdistrict Census 2001 Code",
                "Village Code", "Village Name", "Village Census 2011 Code", "Village Census 2001 Code",
                "Local Body Code", "Local Body Name"],
    "state": ["S.No.", "State Code", "State Version", "State Name (In English)", "State Name (In Local)",
              "Census 2001 Code", "Census 2011 Code", "State or UT"],
}
# (title row, header row, last header/qualifier row) for SpreadsheetML reports.
LAYOUT = {"district": (2, 4, 5), "subdistrict": (2, 4, 5), "village": (2, 4, 5), "pri": (2, 4, 5),
          "mapping": (3, 5, 6)}
PREFIX = {"district": "districtofSpecificState", "subdistrict": "subDistrictofSpecificState",
          "village": "villageofSpecificState", "pri": "priLbSpecificState"}
TITLE = {"district": r"^All Districts of Andhra Pradesh\(State Code:28\) State$",
         "subdistrict": r"^All Subdistricts of Andhra Pradesh\(State Code:28\) State$",
         "village": r"^All Villages of Andhra Pradesh\(State code : 28\) State$",
         "pri": r"^PRI Local bodies of Andhra Pradesh\(State Code:28\) State$",
         "mapping": r"^Village To Gram Panchayat Mapping Of Andhra Pradesh\(State Code : 28\) State$"}
CODE = re.compile(r"^[1-9][0-9]*$")


def read(path):
    """Yield (row_number, cells, types). Honors ss:Index and ss:MergeAcross; text is returned unmodified."""
    n = 0
    for _, el in ET.iterparse(path, events=("end",)):
        if el.tag != SS + "Row":
            continue
        n += 1
        cells, types = [], []
        for c in el.findall(SS + "Cell"):
            idx = c.get(SS + "Index")
            if idx is not None:
                while len(cells) < int(idx) - 1:
                    cells.append("")
                    types.append(None)
            d = c.find(SS + "Data")
            cells.append("" if d is None else "".join(d.itertext()))
            types.append(None if d is None else d.get(SS + "Type"))
            for _ in range(int(c.get(SS + "MergeAcross") or 0)):
                cells.append("")
                types.append(None)
        yield n, cells, types
        el.clear()


def script(text):
    """Classify a label by the scripts its letters use. Evidence of glyphs, not of an official language tag."""
    if not text.strip():
        return "empty"
    kinds = set()
    for ch in text:
        if not ch.isalpha():
            continue
        if "\u0C00" <= ch <= "\u0C7F":
            kinds.add("telugu")
        elif ch.isascii():
            kinds.add("latin")
        else:
            kinds.add("other:" + unicodedata.name(ch, "?").split()[0].lower())
    if not kinds:
        return "no-letters"
    return "+".join(sorted(kinds))


def norm(text):
    return re.sub(r"\s+", " ", unicodedata.normalize("NFC", text)).strip().casefold()


class Findings:
    def __init__(self):
        self.rows = []
        self.counts = collections.Counter()
        self.samples = collections.defaultdict(list)

    def add(self, role, row, field, code, detail=""):
        self.rows.append((role, row, field, code, detail))
        self.counts[(role, code)] += 1
        if len(self.samples[(role, code)]) < SAMPLE:
            self.samples[(role, code)].append({"row": row, "field": field, "detail": detail})


def load(role, path, findings):
    title_row, header_row, last_header = LAYOUT[role]
    header = None
    title = None
    footer = []
    data = []
    for n, cells, types in read(path):
        if n == title_row:
            title = cells[0]
        elif n == header_row:
            header = [c.strip() for c in cells]
        elif n <= last_header:
            continue
        elif not any(c.strip() for c in cells):
            continue
        elif len([c for c in cells if c.strip()]) == 1 and not CODE.match(cells[0].split(".")[0] or "x"):
            footer.append(cells[0])
        else:
            data.append((n, cells, types))
    if not re.match(TITLE[role], title or ""):
        raise SystemExit(f"{role}: unexpected report title {title!r}")
    if header[: len(EXPECTED[role])] != EXPECTED[role]:
        raise SystemExit(f"{role}: unexpected header {header!r}")
    width = len(EXPECTED[role])
    for n, cells, _ in data:
        if len(cells) > width and any(c.strip() for c in cells[width:]):
            findings.add(role, n, "row", "extra_columns")
    return title, header, footer, [(n, (cells + [""] * width)[:width]) for n, cells, _ in data]


OOXML = "{http://schemas.openxmlformats.org/spreadsheetml/2006/main}"
INTEGRAL = re.compile(r"^([0-9]+)\.0$")


def load_state_xlsx(path, findings):
    """Read the single-sheet OOXML state register. Numeric cells arrive as text such as '28.0'.

    Profile rule (documented, not silent): a numeric cell whose text is an integer followed by '.0' is read as
    that integer string. Any other numeric text is a finding. Leading zeros cannot exist in numeric cells, so
    codes that are officially zero-padded (for example some Census codes) are not recoverable from this file.
    """
    z = zipfile.ZipFile(path)
    if z.testzip() is not None:
        raise SystemExit("state: corrupt xlsx")
    wb = ET.fromstring(z.read("xl/workbook.xml"))
    sheets = [s.get("name") for s in wb.iter(OOXML + "sheet")]
    shared = []
    if "xl/sharedStrings.xml" in z.namelist():
        shared = ["".join(si.itertext()) for si in ET.fromstring(z.read("xl/sharedStrings.xml")).findall(OOXML + "si")]
    sheet = ET.fromstring(z.read("xl/worksheets/sheet1.xml"))
    core = z.read("docProps/core.xml").decode("utf-8") if "docProps/core.xml" in z.namelist() else ""
    created = re.search(r"<dcterms:created[^>]*>([^<]+)<", core)
    creator = re.search(r"<dc:creator>([^<]+)<", core)
    grid = []
    for row in sheet.iter(OOXML + "row"):
        n = int(row.get("r"))
        cells = {}
        for c in row.findall(OOXML + "c"):
            col = re.match(r"[A-Z]+", c.get("r")).group(0)
            idx = 0
            for ch in col:
                idx = idx * 26 + ord(ch) - 64
            t = c.get("t")
            v = c.find(OOXML + "v")
            inline = c.find(OOXML + "is")
            if inline is not None:
                text = "".join(inline.itertext())
            elif v is None:
                text = ""
            elif t == "s":
                text = shared[int(v.text)]
            else:
                text = v.text or ""
            if t in (None, "n") and text:
                m = INTEGRAL.match(text)
                if m:
                    text = m.group(1)
                else:
                    findings.add("state", n, f"col{idx}", "non_integral_numeric", text)
            cells[idx] = text
        width = max(cells) if cells else 0
        grid.append((n, [cells.get(i, "") for i in range(1, width + 1)]))
    title = grid[0][1][0] if grid else ""
    header = [c.strip() for c in grid[1][1]] if len(grid) > 1 else []
    if title != "All States Of India":
        raise SystemExit(f"state: unexpected title {title!r}")
    if header[: len(EXPECTED["state"])] != EXPECTED["state"]:
        raise SystemExit(f"state: unexpected header {header!r}")
    width = len(EXPECTED["state"])
    data = [(n, (r + [""] * width)[:width]) for n, r in grid[2:] if any(c.strip() for c in r)]
    meta = {"worksheets": sheets, "createdUtc": created.group(1) if created else None,
            "creatorApplication": creator.group(1) if creator else None}
    return title, header, meta, data


def check_codes(role, rows, col, findings, label):
    seen = {}
    for n, r in rows:
        v = r[col]
        if not v.strip():
            findings.add(role, n, label, "missing_code")
        elif not CODE.match(v):
            findings.add(role, n, label, "non_canonical_code", v)
        elif v in seen:
            findings.add(role, n, label, "duplicate_code", f"{v} first at row {seen[v]}")
        else:
            seen[v] = n
    return seen


def name_profile(rows, en_col, local_col):
    local = collections.Counter(script(r[local_col]) for _, r in rows)
    same = sum(1 for _, r in rows if r[local_col].strip() and norm(r[local_col]) == norm(r[en_col]))
    en_missing = sum(1 for _, r in rows if not r[en_col].strip())
    padded = sum(1 for _, r in rows for c in (en_col, local_col) if r[c] != r[c].strip())
    return {"englishPresent": len(rows) - en_missing, "englishMissing": en_missing,
            "localScript": dict(local), "localIdenticalToEnglish": same,
            "cellsWithLeadingOrTrailingWhitespace": padded}


def census(rows, col):
    c = collections.Counter()
    values = collections.Counter()
    for _, r in rows:
        v = r[col].strip()
        if not v:
            c["empty"] += 1
        elif set(v) == {"0"}:
            c["all_zero_placeholder"] += 1
        else:
            c["value"] += 1
            values[v] += 1
    c["duplicate_nonzero_values"] = sum(1 for k, x in values.items() if x > 1)
    return dict(c)


def file_facts(path):
    with open(path, "rb") as fh:
        raw = fh.read()
    return {"file": os.path.basename(path), "bytes": len(raw), "sha256": hashlib.sha256(raw).hexdigest()}


def validate_state(path, f, summary):
    title, header, meta, rows = load_state_xlsx(path, f)
    codes = check_codes("state", rows, 1, f, "State Code")
    for n, r in rows:
        if not CODE.match(r[2]):
            f.add("state", n, "State Version", "non_canonical_version", r[2])
        if r[7] not in ("S", "U"):
            f.add("state", n, "State or UT", "unexpected_state_or_ut", r[7])
    ap = [r for _, r in rows if r[1] == "28"]
    names_en = collections.Counter(norm(r[3]) for _, r in rows)
    summary["inputs"]["state"] = dict(file_facts(path), **{
        "actualFormat": "Office Open XML workbook (.xlsx), single worksheet",
        "worksheets": meta["worksheets"], "reportTitle": title,
        "generatedBy": meta["creatorApplication"], "workbookCreatedUtc": meta["createdUtc"],
        "dataRows": len(rows),
    })
    return {
        "distinctCodes": len(codes),
        "stateOrUt": dict(collections.Counter(r[7] for _, r in rows)),
        "duplicateEnglishNames": sum(1 for x in names_en.values() if x > 1),
        "names": name_profile(rows, 3, 4),
        "andhraPradesh": None if len(ap) != 1 else {
            "code": ap[0][1], "version": ap[0][2], "nameEnglish": ap[0][3], "nameLocal": ap[0][4],
            "nameLocalScript": script(ap[0][4]), "census2001": ap[0][5], "census2011": ap[0][6], "stateOrUt": ap[0][7],
        },
        "andhraPradeshRows": len(ap),
        "codeMatchesReportTitles": len(ap) == 1,
        "census2011EqualsStateCode": sum(1 for _, r in rows if r[6] == r[1]),
        "zeroPaddingNote": "numeric cells; any official leading zeros in Census codes are not present in this file",
    }


def validate_mapping(path, f, summary, D, S, V, P, dist, sub, vil, pri_type):
    title, header, footer, rows = load("mapping", path, f)
    vrec = {r[5]: r for _, r in V}
    srec = {r[3]: r for _, r in S}
    pname = {r[3]: r[5] for _, r in P}
    pairs = collections.Counter()
    gps_per_village = collections.defaultdict(set)
    villages_per_gp = collections.defaultdict(set)
    blank_lb_villages = set()
    seen_villages = set()
    outcome = collections.Counter()
    for n, r in rows:
        vc, lb = r[9].strip(), r[13].strip()
        if not vc:
            f.add("mapping", n, "Village Code", "missing_code")
            continue
        if not CODE.match(vc):
            f.add("mapping", n, "Village Code", "non_canonical_code", vc)
            continue
        seen_villages.add(vc)
        v = vrec.get(vc)
        if v is None:
            f.add("mapping", n, "Village Code", "village_not_in_village_export", vc)
        else:
            if r[5] != v[3]:
                f.add("mapping", n, "Subdistrict Code", "ancestor_mismatch", f"mapping {r[5]}, village export {v[3]}")
            if r[1] != v[1]:
                f.add("mapping", n, "District Code", "ancestor_mismatch", f"mapping {r[1]}, village export {v[1]}")
            if norm(r[10]) != norm(v[7]):
                f.add("mapping", n, "Village Name", "name_mismatch", f"{r[10]!r} vs {v[7]!r}")
            if r[11].strip() != v[11].strip():
                f.add("mapping", n, "Village Census 2011 Code", "census_mismatch", f"{r[11]!r} vs {v[11]!r}")
        if r[5] not in srec:
            f.add("mapping", n, "Subdistrict Code", "missing_parent_subdistrict", r[5])
        if r[1] not in dist:
            f.add("mapping", n, "District Code", "missing_parent_district", r[1])
        if not lb:
            if r[14].strip():
                f.add("mapping", n, "Local Body Code", "name_without_code", r[14])
            blank_lb_villages.add(vc)
            outcome["row_without_local_body"] += 1
            continue
        if not CODE.match(lb):
            f.add("mapping", n, "Local Body Code", "non_canonical_code", lb)
            continue
        pairs[(vc, lb)] += 1
        if pairs[(vc, lb)] > 1:
            f.add("mapping", n, "Local Body Code", "duplicate_mapping", f"village {vc} -> {lb}")
            outcome["duplicate_pair_row"] += 1
            continue
        t = pri_type.get(lb)
        if t is None:
            f.add("mapping", n, "Local Body Code", "local_body_not_in_pri_export", lb)
            outcome["local_body_unresolved"] += 1
        elif t != "3":
            f.add("mapping", n, "Local Body Code", "local_body_not_gram_panchayat", f"{lb} is type {t}")
            outcome["local_body_wrong_type"] += 1
        else:
            outcome["gram_panchayat_edge"] += 1
            if norm(r[14]) != norm(pname[lb]):
                f.add("mapping", n, "Local Body Name", "name_mismatch", f"{r[14]!r} vs {pname[lb]!r}")
        gps_per_village[vc].add(lb)
        villages_per_gp[lb].add(vc)

    both = blank_lb_villages & set(gps_per_village)
    for vc in sorted(both):
        f.add("mapping", None, "Local Body Code", "village_has_blank_and_mapped_rows", vc)
    not_in_mapping = sorted(set(vil) - seen_villages)
    for vc in not_in_mapping:
        f.add("mapping", None, "Village Code", "village_absent_from_mapping", vc)
    gp_codes = {c for c, t in pri_type.items() if t == "3"}
    gp_unmapped = sorted(gp_codes - set(villages_per_gp))
    for gc in gp_unmapped:
        f.add("mapping", None, "Local Body Code", "gram_panchayat_without_village", gc)
    # A village whose GPs span more than one Mandal Panchayat parent, or whose subdistrict is not where any
    # of its GPs sit, is reported, not corrected. GP parent is the Mandal Panchayat code.
    gp_parent = {r[3]: r[7] for _, r in P if r[1] == "3"}
    multi_parent = sum(1 for vc, g in gps_per_village.items() if len({gp_parent.get(x) for x in g}) > 1)

    status_of = {r[5]: r[9] for _, r in V}
    mapped = set(gps_per_village)
    unmapped_by_status = collections.Counter(status_of.get(vc, "(not in village export)") for vc in set(vil) - mapped)
    marker = re.compile(r"\((?:ct|og|u|m|rural|r)\s*\)$", re.I)
    unmapped_with_marker = sum(1 for vc in set(vil) - mapped if marker.search(vrec[vc][7].strip()))

    def dist_of(sizes):
        c = collections.Counter(sizes)
        return {str(k): c[k] for k in sorted(c)}

    summary["inputs"]["mapping"] = dict(file_facts(path), **{
        "actualFormat": "XML Spreadsheet 2003 (SpreadsheetML), UTF-8, single worksheet 'Report'",
        "layout": {"titleRow": LAYOUT["mapping"][0], "headerRow": LAYOUT["mapping"][1], "firstDataRow": LAYOUT["mapping"][2] + 1},
        "reportTitle": title, "footerAsDisplayed": footer, "dataRows": len(rows),
    })
    return {
        "rowOutcomes": dict(outcome),
        "distinctVillagesInMapping": len(seen_villages),
        "villagesWithAtLeastOneGp": len(mapped),
        "villagesOnlyWithBlankLocalBody": len(blank_lb_villages - mapped),
        "villagesWithBlankAndMappedRows": len(both),
        "villagesAbsentFromMapping": len(not_in_mapping),
        "villageExportCoverage": {"mapped": len(mapped), "total": len(vil)},
        "unmappedVillagesByStatus": dict(unmapped_by_status),
        "unmappedVillagesWithUrbanStyleNameSuffix": unmapped_with_marker,
        "gpsPerVillage": dist_of(len(g) for g in gps_per_village.values()),
        "villagesPerGp": dist_of(len(v) for v in villages_per_gp.values()),
        "distinctGpsInMapping": len(villages_per_gp),
        "gramPanchayatsInPriExport": len(gp_codes),
        "gramPanchayatsWithoutAnyVillage": len(gp_unmapped),
        "villagesWhoseGpsHaveDifferentMandalPanchayatParents": multi_parent,
        "distinctVillageGpPairs": len(pairs),
    }


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--raw", required=True)
    ap.add_argument("--summary", required=True)
    ap.add_argument("--findings", required=True)
    ap.add_argument("--state", help="All States of India .xlsx (optional)")
    ap.add_argument("--mapping", help="Village To Gram Panchayat Mapping SpreadsheetML (optional)")
    args = ap.parse_args()

    files = {}
    for role, prefix in PREFIX.items():
        match = glob.glob(os.path.join(args.raw, prefix + "*.xls"))
        if len(match) != 1:
            raise SystemExit(f"{role}: expected exactly one {prefix}*.xls, found {len(match)}")
        files[role] = match[0]

    f = Findings()
    loaded = {role: load(role, path, f) for role, path in files.items()}
    D, S, V, P = (loaded[k][3] for k in ("district", "subdistrict", "village", "pri"))

    # Identity checks (codes unique within their own type only).
    dist = check_codes("district", D, 1, f, "District Code")
    sub = check_codes("subdistrict", S, 3, f, "Subdistrict Code")
    vil = check_codes("village", V, 5, f, "Village Code")
    pri = check_codes("pri", P, 3, f, "Localbody Code")
    for role, rows, col in (("district", D, 2), ("subdistrict", S, 4), ("village", V, 6), ("pri", P, 4)):
        for n, r in rows:
            if not CODE.match(r[col]):
                f.add(role, n, "version", "non_canonical_version", r[col])

    dist_name = {r[1]: r[3] for _, r in D}
    sub_rec = {r[3]: r for _, r in S}

    # Subdistrict -> district.
    sub_per_dist = collections.Counter()
    for n, r in S:
        if r[1] not in dist:
            f.add("subdistrict", n, "District code", "missing_parent_district", r[1])
        else:
            sub_per_dist[r[1]] += 1
            if norm(r[2]) != norm(dist_name[r[1]]):
                f.add("subdistrict", n, "District Name", "parent_name_mismatch", f"{r[2]!r} vs {dist_name[r[1]]!r}")

    # Village -> subdistrict -> district (redundant ancestor fields must agree).
    vil_per_sub = collections.Counter()
    status = collections.Counter()
    remarks = collections.Counter()
    names_in_sub = collections.defaultdict(list)
    for n, r in V:
        status[r[9].strip() or "(empty)"] += 1
        if r[12].strip():
            remarks[r[12].strip()] += 1
        if r[0 + 1] not in dist:
            f.add("village", n, "District Code", "missing_parent_district", r[1])
        s = sub_rec.get(r[3])
        if s is None:
            f.add("village", n, "Sub-District Code", "missing_parent_subdistrict", r[3])
            continue
        vil_per_sub[r[3]] += 1
        if s[1] != r[1]:
            f.add("village", n, "District Code", "ancestor_mismatch", f"village says {r[1]}, subdistrict {r[3]} is in {s[1]}")
        if norm(s[5]) != norm(r[4]):
            f.add("village", n, "Sub-District Name", "parent_name_mismatch", f"{r[4]!r} vs {s[5]!r}")
        if r[1] in dist_name and norm(dist_name[r[1]]) != norm(r[2]):
            f.add("village", n, "District Name", "parent_name_mismatch", f"{r[2]!r} vs {dist_name[r[1]]!r}")
        names_in_sub[(r[3], norm(r[7]))].append(r[5])

    dup_name_groups = {k: v for k, v in names_in_sub.items() if len(v) > 1}
    for (sc, _), codes in dup_name_groups.items():
        f.add("village", None, "Village Name", "same_name_same_subdistrict", f"subdistrict {sc}: codes {','.join(codes)}")
    name_any = collections.Counter(norm(r[7]) for _, r in V)

    # PRI hierarchy: parent code must resolve to a PRI body of the expected tier.
    pri_type = {r[3]: r[1] for _, r in P}
    expected_parent = {"3": "2", "2": "1"}
    pri_types = collections.Counter((r[1], r[2]) for _, r in P)
    parent_outcome = collections.Counter()
    children = collections.Counter()
    gp_parent_is_also_subdistrict_code = 0
    for n, r in P:
        t, parent = r[1], r[7].strip()
        if t == "1":
            parent_outcome["zp:" + ("no_parent" if not parent else "has_parent")] += 1
            if parent:
                f.add("pri", n, "Parent Localbody Code", "unexpected_parent_for_top_tier", parent)
            continue
        if not parent:
            parent_outcome[f"type{t}:missing_parent"] += 1
            f.add("pri", n, "Parent Localbody Code", "missing_parent_localbody")
            continue
        if parent not in pri_type:
            parent_outcome[f"type{t}:parent_not_in_export"] += 1
            f.add("pri", n, "Parent Localbody Code", "parent_not_in_export", parent)
        elif pri_type[parent] != expected_parent.get(t):
            parent_outcome[f"type{t}:parent_wrong_tier"] += 1
            f.add("pri", n, "Parent Localbody Code", "parent_wrong_tier", f"{parent} is type {pri_type[parent]}")
        else:
            parent_outcome[f"type{t}:ok"] += 1
            children[parent] += 1
        if t == "3" and parent in sub:
            gp_parent_is_also_subdistrict_code += 1

    zp_without_mp = [c for c, t in pri_type.items() if t == "1" and children[c] == 0]
    mp_without_gp = [c for c, t in pri_type.items() if t == "2" and children[c] == 0]
    gp_names = collections.Counter(norm(r[5]) for _, r in P if r[1] == "3")

    # Cross-type code collisions: legal (codes are unique per type), but a reason to type every key.
    collisions = {
        "district_vs_subdistrict": len(set(dist) & set(sub)),
        "subdistrict_vs_village": len(set(sub) & set(vil)),
        "village_vs_localbody": len(set(vil) & set(pri)),
        "subdistrict_vs_localbody": len(set(sub) & set(pri)),
        "district_vs_localbody": len(set(dist) & set(pri)),
    }

    summary = {
        "reportType": "task-1a-row-validation",
        "adapterVersion": ADAPTER_VERSION,
        "scope": "Andhra Pradesh (LGD state code 28, from report titles)",
        "databaseRowsWritten": 0,
        "inputs": {
            role: {
                "file": os.path.basename(path),
                "bytes": os.path.getsize(path),
                "sha256": hashlib.sha256(open(path, "rb").read()).hexdigest(),
                "actualFormat": "XML Spreadsheet 2003 (SpreadsheetML), UTF-8, single worksheet 'Report'",
                "layout": {"titleRow": LAYOUT[role][0], "headerRow": LAYOUT[role][1], "firstDataRow": LAYOUT[role][2] + 1},
                "reportTitle": loaded[role][0],
                "footerAsDisplayed": loaded[role][2],
                "dataRows": len(loaded[role][3]),
            }
            for role, path in files.items()
        },
        "findingCounts": {f"{role}:{code}": n for (role, code), n in sorted(f.counts.items())},
        "findingSamples": {f"{role}:{code}": s for (role, code), s in sorted(f.samples.items())},
        "district": {
            "distinctCodes": len(dist),
            "withoutSubdistricts": sorted(c for c in dist if sub_per_dist[c] == 0),
            "names": name_profile(D, 3, 4),
            "census2011": census(D, 6),
            "census2001": census(D, 5),
        },
        "subdistrict": {
            "distinctCodes": len(sub),
            "perDistrictMinMax": [min(sub_per_dist.values()), max(sub_per_dist.values())],
            "withoutVillages": sorted(c for c in sub if vil_per_sub[c] == 0),
            "names": name_profile(S, 5, 6),
            "census2011": census(S, 8),
        },
        "village": {
            "distinctCodes": len(vil),
            "status": dict(status),
            "remarks": dict(remarks.most_common(20)),
            "names": name_profile(V, 7, 8),
            "englishNamesRepeatedAnywhereInAp": sum(1 for x in name_any.values() if x > 1),
            "villagesSharingANameWithinTheirSubdistrict": sum(len(v) for v in dup_name_groups.values()),
            "census2011": census(V, 11),
            "census2001": census(V, 10),
        },
        "pri": {
            "distinctCodes": len(pri),
            "byType": {f"{k[0]}:{k[1]}": v for k, v in sorted(pri_types.items())},
            "parentResolution": dict(parent_outcome),
            "zillaParishadsWithoutMandalPanchayat": sorted(zp_without_mp),
            "mandalPanchayatsWithoutGramPanchayat": sorted(mp_without_gp),
            "gpParentCodesThatAlsoExistAsSubdistrictCodes": gp_parent_is_also_subdistrict_code,
            "gpEnglishNamesRepeated": sum(1 for x in gp_names.values() if x > 1),
            "names": name_profile(P, 5, 6),
            "villageCoverageEvidence": "none: this export has no village codes; village-to-GP mapping is a separate LGD export",
        },
        "crossTypeCodeCollisions": collisions,
    }

    if args.state:
        summary["state"] = validate_state(args.state, f, summary)
    if args.mapping:
        summary["mapping"] = validate_mapping(args.mapping, f, summary, D, S, V, P, dist, sub, vil, pri_type)
    # Recompute after the optional roles added their findings.
    summary["findingCounts"] = {f"{role}:{code}": n for (role, code), n in sorted(f.counts.items())}
    summary["findingSamples"] = {f"{role}:{code}": s for (role, code), s in sorted(f.samples.items())}

    with open(args.summary, "w", encoding="utf-8") as out:
        json.dump(summary, out, ensure_ascii=False, indent=2)
        out.write("\n")
    os.makedirs(os.path.dirname(os.path.abspath(args.findings)), exist_ok=True)
    with open(args.findings, "w", encoding="utf-8", newline="") as out:
        w = csv.writer(out)
        w.writerow(["role", "sourceRow", "field", "reasonCode", "detail"])
        w.writerows(f.rows)
    print(json.dumps(summary["findingCounts"], indent=2))
    return 0


if __name__ == "__main__":
    sys.exit(main())
