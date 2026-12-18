#!/usr/bin/env python3
"""Merge expansion_v2 lead/principal role family updates into job_roles_catalog.json."""
from __future__ import annotations

import copy
import json
import os
from collections import OrderedDict

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.dirname(os.path.dirname(HERE))
CATALOG_PATH = os.path.join(
    REPO, "src/building-blocks/SkillHorizon.Database/Scripts/Seed/job_roles_catalog.json"
)
EXPANSION_PATH = os.path.join(HERE, "expansion_v2/lead_principal_roles.json")

FAMILIES = ("RF-BE", "RF-FE", "RF-GENAI", "RF-SA")


def main() -> None:
    with open(CATALOG_PATH, encoding="utf-8") as handle:
        catalog = json.load(handle, object_pairs_hook=OrderedDict)
    with open(EXPANSION_PATH, encoding="utf-8") as handle:
        expansion = json.load(handle, object_pairs_hook=OrderedDict)

    current = {f["role_family_code"]: f for f in catalog["role_families"]}
    expanded = {f["role_family_code"]: f for f in expansion["role_families"]}
    for code in FAMILIES:
        current[code] = copy.deepcopy(expanded[code])

    catalog["role_families"] = [
        current[f["role_family_code"]] for f in catalog["role_families"]
    ]

    with open(CATALOG_PATH, "w", encoding="utf-8") as handle:
        json.dump(catalog, handle, indent=2, ensure_ascii=False)
        handle.write("\n")

    print("Updated", CATALOG_PATH)


if __name__ == "__main__":
    main()