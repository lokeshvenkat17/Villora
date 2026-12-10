#!/usr/bin/env python3
"""Read-only validation of LGD "Download All Entities of State" SpreadsheetML exports.

Evidence tool for task 1a, NOT the importer. It never writes to a database, never modifies the inputs and
keeps every cell as a string (codes are never converted to numbers). Standard library only.

    python3 docs/operations/ap-geography/tools/validate_lgd_exports.py \
        --raw .local/lgd/2026-12-10T10-01-12Z/raw \
        --summary docs/operations/ap-geography/validation-2026-12-10.json \
        --findings .local/lgd/2026-12-10T10-01-12Z/findings.csv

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

SS = "{urn:schemas-microsoft-com:office:spreadsheet}"
HEADER_ROWS = 5
SAMPLE = 10
ADAPTER_VERSION = "lgd-spreadsheetml-2003/1"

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
}
PREFIX = {"district": "districtofSpecificState", "subdistrict": "subDistrictofSpecificState",
          "village": "villageofSpecificState", "pri": "priLbSpecificState"}
TITLE = {"district": r"^All Districts of Andhra Pradesh\(State Code:28\) State$",
         "subdistrict": r"^All Subdistricts of Andhra Pradesh\(State Code:28\) State$",
         "village": r"^All Villages of Andhra Pradesh\(State code : 28\) State$",
         "pri": r"^PRI Local bodies of Andhra Pradesh\(State Code:28\) State$"}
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
    header = None
    title = None
    footer = []
    data = []
    for n, cells, types in read(path):
        if n == 2:
            title = cells[0]
        elif n == 4:
            header = [c.strip() for c in cells]
        elif n <= HEADER_ROWS:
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


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--raw", required=True)
    ap.add_argument("--summary", required=True)
    ap.add_argument("--findings", required=True)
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
