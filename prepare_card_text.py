#!/usr/bin/env python3
"""Build the ignored runtime card-text resource from pinned Hearthstone data."""

from __future__ import annotations

import argparse
import hashlib
import json
import re
import sys
import tempfile
import xml.etree.ElementTree as ET
from collections import defaultdict
from pathlib import Path
from urllib.error import URLError


NORMALIZE = re.compile(r"(?<!\\)&")
FORMATTERS = (
    "strip-x",
    "newline-space",
    "collapse-ws",
    "strip-b",
    "dollar-hash",
    "newline-escape",
    "underscore-nbsp",
)
TEXT_TAGS = {"185": "CARDNAME", "184": "CARDTEXT", "325": "TARGETING_ARROW_TEXT"}
FIELD_IDS = {value: key for key, value in TEXT_TAGS.items()}

SOURCES = (
    ("XML255", "CardDefs-255130.xml",
     "https://api.hearthstonejson.com/v1/255130/CardDefs.xml",
     "316c2db4746d702c19478a5759db0703521f79cc2fc4ab716c1eb9bac0a4923d", ""),
    ("NXML255", "CardDefs-255130.xml",
     "https://api.hearthstonejson.com/v1/255130/CardDefs.xml",
     "316c2db4746d702c19478a5759db0703521f79cc2fc4ab716c1eb9bac0a4923d",
     "Apply client_text: remove unescaped ampersands and unescape \\&."),
    ("JSON255", "enUS.cards.json",
     "https://api.hearthstonejson.com/v1/255130/enUS/cards.json",
     "06e61ce4afd2bce9c2ff53de8c2c1cc0080df27aa4743c8eee3d63894d10dc04", ""),
    ("NJSON255", "enUS.cards.json",
     "https://api.hearthstonejson.com/v1/255130/enUS/cards.json",
     "06e61ce4afd2bce9c2ff53de8c2c1cc0080df27aa4743c8eee3d63894d10dc04",
     "Apply client_text: remove unescaped ampersands and unescape \\&."),
    ("XML251", "CardDefs-251952.xml",
     "https://api.hearthstonejson.com/v1/251952/CardDefs.xml",
     "91255b96731ba1dcc1b26343237dd6e6722d0417f7bd93118caac03ee86e2435", ""),
)


def sha256_file(path: Path) -> str:
    digest = hashlib.sha256()
    with path.open("rb") as stream:
        for chunk in iter(lambda: stream.read(1024 * 1024), b""):
            digest.update(chunk)
    return digest.hexdigest()


def client_text(value: str) -> str:
    return NORMALIZE.sub("", value).replace(r"\&", "&")


def format_text(value: str, formatter: str) -> str:
    if formatter == "strip-x":
        return value.replace("[x]", "")
    if formatter == "newline-space":
        return value.replace("\r\n", "\n").replace("\r", "\n").replace("\n", " ")
    if formatter == "collapse-ws":
        return re.sub(r"\s+", " ", value).strip()
    if formatter == "strip-b":
        return value.replace("<b>", "").replace("</b>", "")
    if formatter == "dollar-hash":
        return value.replace("$", "#")
    if formatter == "newline-escape":
        return value.replace("\r\n", "\n").replace("\r", "\n").replace("\n", r"\n")
    if formatter == "underscore-nbsp":
        return value.replace("_", "\u00a0")
    raise ValueError(f"unsupported card-text formatter: {formatter}")


def resolve_variant(variant: str, base_values: dict[tuple[str, str, str], str],
                    card_id: str, field: str) -> str | None:
    parts = variant.split("+")
    base_variant, formatters = parts[0], parts[1:]
    value = base_values.get((card_id, field, base_variant))
    if value is None:
        return None
    if len(set(formatters)) != len(formatters):
        raise ValueError(f"duplicate formatting step in card text variant {variant}")
    for formatter in formatters:
        value = format_text(value, formatter)
    return value


def add_value(rows: dict[tuple[str, str, str], list[str]],
              card_id: str | None, field: str, variant: str, value: str,
              requested: set[tuple[str, str]]) -> None:
    if not card_id or (card_id, field) not in requested:
        return
    variants = rows[(card_id, field, variant)]
    if value not in variants:
        variants.append(value)


def xml_string(tag: ET.Element) -> str | None:
    if tag.get("value") is not None:
        return None
    value_type = tag.get("type")
    if value_type == "String":
        return tag.text or ""
    if value_type == "LocString":
        localized = tag.find("enUS")
        return "" if localized is None else "".join(localized.itertext())
    return None


def read_xml(path: Path, variant: str, requested: set[tuple[str, str]],
             rows: dict[tuple[str, str, str], list[str]]) -> None:
    requested_ids = {card_id for card_id, _ in requested}
    for _, entity in ET.iterparse(path, events=("end",)):
        if entity.tag == "Entity":
            card_id = entity.get("CardID")
            if card_id in requested_ids:
                for tag in entity.findall("Tag"):
                    field = TEXT_TAGS.get(tag.get("enumID", ""))
                    if field is None or (card_id, field) not in requested:
                        continue
                    value = xml_string(tag)
                    if value is not None:
                        add_value(rows, card_id, field, variant, value, requested)
                        if variant == "XML255":
                            add_value(rows, card_id, field, "NXML255", client_text(value), requested)
            entity.clear()


def read_json(path: Path, variant: str, requested: set[tuple[str, str]],
              rows: dict[tuple[str, str, str], list[str]]) -> None:
    requested_ids = {card_id for card_id, _ in requested}
    cards = json.loads(path.read_text(encoding="utf-8-sig"))
    if not isinstance(cards, list):
        raise ValueError(f"{path} must contain a JSON array")
    json_fields = {"name": "CARDNAME", "text": "CARDTEXT", "targetingArrowText": "TARGETING_ARROW_TEXT"}
    for card in cards:
        if not isinstance(card, dict):
            continue
        card_id = card.get("id")
        if card_id not in requested_ids:
            continue
        for source_field, field in json_fields.items():
            if (card_id, field) not in requested or source_field not in card:
                continue
            value = card[source_field]
            if not isinstance(value, str):
                raise ValueError(f"{path}: {card_id}.{source_field} is not text")
            add_value(rows, card_id, field, variant, value, requested)
            if variant == "JSON255":
                add_value(rows, card_id, field, "NJSON255", client_text(value), requested)


def read_source_rows(data_dir: Path, requested: set[tuple[str, str]]) -> dict[tuple[str, str, str], list[str]]:
    rows: dict[tuple[str, str, str], list[str]] = defaultdict(list)
    source_files = {variant: data_dir / filename for variant, filename, *_ in SOURCES}
    # Each input is hashed once even when it yields a raw and normalized variant.
    checked: set[Path] = set()
    for variant, filename, _, expected_hash, _ in SOURCES:
        path = source_files[variant]
        if path not in checked:
            if not path.is_file():
                raise FileNotFoundError(f"required pinned source is missing: {path}")
            actual_hash = sha256_file(path)
            if actual_hash != expected_hash:
                raise ValueError(f"SHA-256 mismatch for {path.name}: expected {expected_hash}, got {actual_hash}")
            checked.add(path)

    read_xml(source_files["XML255"], "XML255", requested, rows)
    read_json(source_files["JSON255"], "JSON255", requested, rows)
    read_xml(source_files["XML251"], "XML251", requested, rows)
    return rows


GET_CALL = re.compile(
    r'CardTextCatalog\s*\.\s*Get\s*\(\s*"([A-Za-z0-9_]+)"\s*,\s*'
    r'"(CARDNAME|CARDTEXT|TARGETING_ARROW_TEXT)"\s*,\s*"([A-Za-z0-9_:#-]+(?:\+[A-Za-z0-9_-]+)*)"\s*\)'
)


def find_references(source_root: Path) -> set[tuple[str, str, str]]:
    references: set[tuple[str, str, str]] = set()
    for path in sorted(source_root.rglob("*.cs")):
        source = path.read_text(encoding="utf-8-sig")
        # Calls use simple string constants. Strip comments before matching so examples in prose do not count.
        source = re.sub(r"/\*.*?\*/", "", source, flags=re.DOTALL)
        source = re.sub(r"(?m)//[^\r\n]*", "", source)
        references.update((card_id, field, variant) for card_id, field, variant in GET_CALL.findall(source))
    if not references:
        raise ValueError(f"no CardTextCatalog.Get references found under {source_root}")
    return references


def variants_for(rows: dict[tuple[str, str, str], list[str]]) -> dict[tuple[str, str, str], str]:
    values: dict[tuple[str, str, str], str] = {}
    for (card_id, field, source_variant), candidates in rows.items():
        if len(candidates) == 1:
            values[(card_id, field, source_variant)] = candidates[0]
        else:
            for index, value in enumerate(candidates, 1):
                values[(card_id, field, f"{source_variant}:{index}")] = value
    return values


def xml_escape(value: str) -> str:
    for char in value:
        code = ord(char)
        if not (code in (9, 10, 13) or 0x20 <= code <= 0xD7FF or 0xE000 <= code <= 0xFFFD or 0x10000 <= code <= 0x10FFFF):
            raise ValueError(f"card text contains a character XML 1.0 cannot represent: U+{code:04X}")
    return (value.replace("&", "&amp;").replace("<", "&lt;")
            .replace(">", "&gt;").replace("\r", "&#xD;"))


def attr_escape(value: str) -> str:
    return xml_escape(value).replace('"', "&quot;").replace("'", "&apos;")


def generate(data_dir: Path, source_root: Path, output: Path) -> int:
    references = find_references(source_root)
    requested = {(card_id, field) for card_id, field, _ in references}
    source_rows = read_source_rows(data_dir, requested)
    base_values = variants_for(source_rows)
    all_values = {
        key: value
        for key in references
        if (value := resolve_variant(key[2], base_values, key[0], key[1])) is not None
    }

    missing = sorted(key for key in references if key not in all_values)
    if missing:
        lines = [f"{card_id}/{field}/{variant}" for card_id, field, variant in missing[:20]]
        suffix = "" if len(missing) <= 20 else f" and {len(missing) - 20} more"
        raise ValueError("pinned sources do not contain referenced card text: " + ", ".join(lines) + suffix)

    output.parent.mkdir(parents=True, exist_ok=True)
    lines = [
        '<?xml version="1.0" encoding="utf-8"?>',
        '<!-- Hearthstone game data © Blizzard Entertainment. All rights reserved. -->',
        '<CardTexts schemaVersion="1">',
    ]
    for variant, _, url, digest, transformation in SOURCES:
        attrs = f'variant="{attr_escape(variant)}" url="{attr_escape(url)}" sha256="{digest}"'
        if transformation:
            attrs += f' transformation="{attr_escape(transformation)}"'
        lines.append(f"  <Source {attrs} />")
    for card_id, field, variant in sorted(references):
        value = all_values[(card_id, field, variant)]
        base_variant, *formatters = variant.split("+")
        extra_attrs = f' baseVariant="{base_variant}"'
        if formatters:
            extra_attrs += f' transformations="{'+'.join(formatters)}"'
        lines.append(
            f'  <Entry id="{card_id}" field="{field}" variant="{variant}"{extra_attrs}>{xml_escape(value)}</Entry>'
        )
    lines.append("</CardTexts>")
    payload = ("\n".join(lines) + "\n").encode("utf-8")

    output.parent.mkdir(parents=True, exist_ok=True)
    with tempfile.NamedTemporaryFile("wb", dir=output.parent, prefix=f".{output.name}.", suffix=".tmp", delete=False) as temporary:
        temporary.write(payload)
        temporary_path = Path(temporary.name)
    try:
        temporary_path.replace(output)
    finally:
        temporary_path.unlink(missing_ok=True)

    print(f"Generated {output} ({len(references)} keyed entries, {len(payload)} bytes)")
    return len(references)


def parse_args() -> argparse.Namespace:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--data-dir", type=Path, default=Path(".hearthstone-data"))
    parser.add_argument("--source-root", type=Path, default=Path("SabberStoneCore/src"))
    parser.add_argument("--output", type=Path, default=Path(".hearthstone-data/CardText.xml"))
    return parser.parse_args()


def main() -> int:
    args = parse_args()
    try:
        generate(args.data_dir.resolve(), args.source_root.resolve(), args.output.resolve())
    except (OSError, ET.ParseError, URLError, ValueError) as error:
        print(f"card text preparation failed: {error}", file=sys.stderr)
        return 1
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
