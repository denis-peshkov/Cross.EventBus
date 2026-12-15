#!/usr/bin/env bash
# Inject Cross.EventBus* sibling dependency corridors into config.nuspec (CI pack only).
# Usage: inject-sibling-nuspec-deps.sh '<corridor>'
# Example: inject-sibling-nuspec-deps.sh '[0.0.0,1.0.0)'
set -euo pipefail

CORRIDOR="${1:?corridor required, e.g. [0.0.0,1.0.0)}"
ROOT="$(cd "$(dirname "$0")/../../.." && pwd)"
cd "$ROOT"

python3 - "$CORRIDOR" <<'PY'
import sys
import xml.etree.ElementTree as ET
from pathlib import Path

corridor = sys.argv[1]
# nuget nuspec default namespace
NS = "http://schemas.microsoft.com/packaging/2013/05/nuspec.xsd"
ET.register_namespace("", NS)

# package folder → sibling package ids to require
SIBLINGS = {
    "Cross.EventBus": ["Cross.EventBus.Contract"],
    "Cross.EventBus.Providers.RabbitMQ": ["Cross.EventBus.Contract", "Cross.EventBus"],
    "Cross.EventBus.Providers.AzureServiceBus": ["Cross.EventBus.Contract", "Cross.EventBus"],
    "Cross.EventBus.IntegrationEventLog": ["Cross.EventBus.Contract", "Cross.EventBus"],
}

TFMS = ["net7.0", "net8.0", "net9.0", "net10.0", "net11.0"]


def q(tag: str) -> str:
    return f"{{{NS}}}{tag}"


def ensure_groups(deps_el: ET.Element) -> list[ET.Element]:
    groups = list(deps_el.findall(q("group")))
    if groups:
        return groups
    for tfm in TFMS:
        g = ET.SubElement(deps_el, q("group"))
        g.set("targetFramework", tfm)
        groups.append(g)
    return groups


def upsert_dep(group: ET.Element, package_id: str, version: str) -> None:
    for dep in group.findall(q("dependency")):
        if dep.get("id") == package_id:
            dep.set("version", version)
            return
    dep = ET.SubElement(group, q("dependency"))
    dep.set("id", package_id)
    dep.set("version", version)


for folder, ids in SIBLINGS.items():
    nuspec = Path(folder) / "config.nuspec"
    if not nuspec.is_file():
        raise SystemExit(f"missing {nuspec}")
    tree = ET.parse(nuspec)
    root = tree.getroot()
    metadata = root.find(q("metadata"))
    if metadata is None:
        raise SystemExit(f"no metadata in {nuspec}")
    deps = metadata.find(q("dependencies"))
    if deps is None:
        deps = ET.SubElement(metadata, q("dependencies"))
    for group in ensure_groups(deps):
        for package_id in ids:
            upsert_dep(group, package_id, corridor)
    tree.write(nuspec, encoding="utf-8", xml_declaration=True)
    print(f"updated {nuspec} siblings={ids} version={corridor}")
PY
