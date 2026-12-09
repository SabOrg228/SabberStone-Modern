#!/usr/bin/env python3
"""Fetch pinned Hearthstone data and generate local build and test resources.

Hearthstone data is extracted from the game client by HearthSim; card data is
Copyright © Blizzard Entertainment. All Rights Reserved. SabberStone retains its
upstream author credits.
"""

from __future__ import annotations

import argparse
import base64
import hashlib
import json
import os
import shutil
import subprocess
import sys
import tempfile
import xml.etree.ElementTree as ET
from pathlib import Path
from urllib.error import URLError
from urllib.request import Request, urlopen


ROOT = Path(__file__).resolve().parent
DATA_DIR = ROOT / ".hearthstone-data"
USER_AGENT = "SabberStone-setup/1.0"

PINNED_FILES = {
    "CardDefs.xml": (
        "https://raw.githubusercontent.com/HearthSim/hsdata/77c6445438a4d05131cfd50964cecfc851adc418/CardDefs.xml",
        "a9460e3f45fe17f2c72b25f9d3c561ee02d5c95b5baf54a8e64585563ce4609f",
    ),
    "CardDefs-255130.xml": (
        "https://api.hearthstonejson.com/v1/255130/CardDefs.xml",
        "316c2db4746d702c19478a5759db0703521f79cc2fc4ab716c1eb9bac0a4923d",
    ),
    "CardDefs-251952.xml": (
        "https://api.hearthstonejson.com/v1/251952/CardDefs.xml",
        "91255b96731ba1dcc1b26343237dd6e6722d0417f7bd93118caac03ee86e2435",
    ),
    "PlayErrors.xml": (
        "https://raw.githubusercontent.com/HearthSim/hsdata/77c6445438a4d05131cfd50964cecfc851adc418/PlayErrors.xml",
        "c1ed81007e15c138c2d991f48c9ebf6534307360f28ff335f2de27aae7271d9d",
    ),
    "enUS.cards.json": (
        "https://api.hearthstonejson.com/v1/255130/enUS/cards.json",
        "06e61ce4afd2bce9c2ff53de8c2c1cc0080df27aa4743c8eee3d63894d10dc04",
    ),
}
EXPECTED_MINIONS = 11846
EXPECTED_ASSEMBLE_TEMPLATES = 299


def sha256_file(path: Path) -> str:
    digest = hashlib.sha256()
    with path.open("rb") as stream:
        for chunk in iter(lambda: stream.read(1024 * 1024), b""):
            digest.update(chunk)
    return digest.hexdigest()


def install_verified(name: str, expected_hash: str, source: Path | None = None, url: str | None = None) -> Path:
    """Copy/download to a temporary file, verify it, then replace the local copy."""
    if source is None and url is None:
        raise ValueError("a source file or URL is required")

    DATA_DIR.mkdir(exist_ok=True)
    if source is not None and sha256_file(source) != expected_hash:
        raise ValueError(f"SHA-256 mismatch for {source}: expected {expected_hash}")

    destination = DATA_DIR / name
    if destination.exists() and sha256_file(destination) == expected_hash:
        print(f"Verified existing {destination.relative_to(ROOT)}")
        return destination

    fd, temporary_name = tempfile.mkstemp(prefix=f".{name}.", suffix=".tmp", dir=DATA_DIR)
    temporary = Path(temporary_name)
    try:
        with os.fdopen(fd, "wb") as output:
            if source is not None:
                with source.open("rb") as input_file:
                    shutil.copyfileobj(input_file, output, length=1024 * 1024)
            else:
                request = Request(url, headers={"User-Agent": USER_AGENT})
                with urlopen(request, timeout=60) as response:
                    shutil.copyfileobj(response, output, length=1024 * 1024)
            output.flush()
            os.fsync(output.fileno())
        actual_hash = sha256_file(temporary)
        if actual_hash != expected_hash:
            raise ValueError(f"SHA-256 mismatch for {name}: expected {expected_hash}, got {actual_hash}")
        os.replace(temporary, destination)
        print(f"Installed {destination.relative_to(ROOT)} ({actual_hash})")
        return destination
    finally:
        temporary.unlink(missing_ok=True)


def make_race_fixture(snapshot_path: Path) -> Path:
    if sha256_file(snapshot_path) != PINNED_FILES["enUS.cards.json"][1]:
        raise ValueError(f"snapshot SHA-256 mismatch: {snapshot_path}")
    cards = json.loads(snapshot_path.read_text(encoding="utf-8-sig"))
    if not isinstance(cards, list):
        raise ValueError("the pinned cards snapshot must contain a JSON array")

    minions: dict[str, list[str]] = {}
    for card in cards:
        if not isinstance(card, dict) or card.get("type") != "MINION":
            continue
        card_id = card.get("id")
        races = card.get("races") or ([card["race"]] if card.get("race") else [])
        if not isinstance(card_id, str) or not isinstance(races, list) or not all(isinstance(race, str) for race in races):
            raise ValueError("a MINION row has an invalid id or races field")
        if card_id in minions:
            raise ValueError(f"duplicate MINION id in snapshot: {card_id}")
        minions[card_id] = races

    if len(minions) != EXPECTED_MINIONS:
        raise ValueError(f"expected {EXPECTED_MINIONS} MINION rows, found {len(minions)}")

    destination = DATA_DIR / "minion-races-255130.json"
    payload = json.dumps(minions, ensure_ascii=False, indent=2) + "\n"
    write_generated_text(destination, payload)
    print(f"Generated {destination.relative_to(ROOT)} ({len(minions)} MINION records)")
    return destination


def write_generated_text(destination: Path, payload: str) -> None:
    fd, temporary_name = tempfile.mkstemp(prefix=f".{destination.stem}.", suffix=".tmp", dir=DATA_DIR)
    temporary = Path(temporary_name)
    try:
        with os.fdopen(fd, "w", encoding="utf-8", newline="\n") as output:
            output.write(payload)
        os.replace(temporary, destination)
    finally:
        temporary.unlink(missing_ok=True)


def make_assemble_templates(card_definitions: Path, snapshot_path: Path) -> Path:
    cards = {
        card["id"]: card
        for card in json.loads(snapshot_path.read_text(encoding="utf-8-sig"))
        if card.get("type") == "MINION"
    }
    # The Assemble marker narrows the source pool, which consists of collectible minions.
    marker_tags = {("CRAFTABLE_OUTPUT_POWER", "1"), ("CARDTYPE", "4"), ("COLLECTIBLE", "1")}
    templates = {}
    for entity in ET.parse(card_definitions).getroot().findall("Entity"):
        tags = {tag.attrib["name"]: tag for tag in entity.findall("Tag")}
        if not marker_tags.issubset((name, tag.get("value")) for name, tag in tags.items()):
            continue

        card_id = entity.attrib["CardID"]
        if card_id in templates:
            raise ValueError(f"duplicate Assemble template: {card_id}")
        card = cards[card_id]
        if any(child.tag not in {"Tag", "ReferencedTag"} for child in entity):
            raise ValueError(f"unsupported metadata in Assemble template {card_id}")
        name = tags["CARDNAME"].findtext("enUS")
        text = tags["CARDTEXT"].findtext("enUS")
        if not name or not text:
            raise ValueError(f"Assemble template {card_id} is missing English card text")
        classes = card.get("classes") or [card["cardClass"]]
        races = card.get("races") or ([card["race"]] if card.get("race") else [])
        templates[card_id] = (
            encode_template_text(card_id),
            entity.attrib["ID"],
            encode_template_text(name),
            encode_template_text(text),
            template_numeric_tags(entity, "Tag"),
            template_numeric_tags(entity, "ReferencedTag"),
            "",
            "",
            ",".join(classes),
            ",".join(races),
        )

    if len(templates) != EXPECTED_ASSEMBLE_TEMPLATES:
        raise ValueError(f"expected {EXPECTED_ASSEMBLE_TEMPLATES} Assemble templates, found {len(templates)}")
    output = DATA_DIR / "AssembleTemplates.tsv"
    payload = "\n".join("\t".join(templates[card_id]) for card_id in sorted(templates))
    write_generated_text(output, payload)
    print(f"Generated {output.relative_to(ROOT)} ({len(templates)} Assemble templates)")
    return output


def encode_template_text(value: str) -> str:
    return base64.b64encode(value.encode("utf-8")).decode("ascii")


def template_numeric_tags(entity: ET.Element, tag_name: str) -> str:
    return ",".join(
        f"{tag.attrib['enumID']}={tag.attrib['value']}"
        for tag in entity.findall(tag_name)
        if "value" in tag.attrib
    )


def parse_args() -> argparse.Namespace:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument(
        "--cards-json",
        type=Path,
        help="use a local copy of the exact pinned enUS.cards.json snapshot instead of downloading it",
    )
    return parser.parse_args()


def main() -> int:
    args = parse_args()
    try:
        for name in ("CardDefs.xml", "CardDefs-255130.xml", "CardDefs-251952.xml", "PlayErrors.xml"):
            default_url, digest = PINNED_FILES[name]
            install_verified(name, digest, url=default_url)

        snapshot_default_url, snapshot_hash = PINNED_FILES["enUS.cards.json"]
        if args.cards_json:
            snapshot = args.cards_json.expanduser().resolve()
            if not snapshot.is_file():
                raise FileNotFoundError(f"cards snapshot not found: {snapshot}")
            installed_snapshot = install_verified("enUS.cards.json", snapshot_hash, source=snapshot)
        else:
            installed_snapshot = install_verified("enUS.cards.json", snapshot_hash, url=snapshot_default_url)
        make_race_fixture(installed_snapshot)
        make_assemble_templates(DATA_DIR / "CardDefs-255130.xml", installed_snapshot)
        card_text_generator = ROOT / "prepare_card_text.py"
        if not card_text_generator.is_file():
            raise FileNotFoundError(f"missing generated-resource helper: {card_text_generator.name}")
        subprocess.run(
            [
                sys.executable,
                str(card_text_generator),
                "--data-dir",
                str(DATA_DIR),
                "--output",
                str(DATA_DIR / "CardText.xml"),
            ],
            cwd=ROOT,
            check=True,
        )
    except (OSError, URLError, ValueError, KeyError, ET.ParseError, subprocess.CalledProcessError) as error:
        print(f"setup failed: {error}", file=sys.stderr)
        if not args.cards_json:
            print("If the snapshot endpoint is unavailable, pass the verified file with --cards-json.", file=sys.stderr)
        return 1
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
