#!/usr/bin/env python3
"""Batch-generate mono 22 kHz Vorbis .ogg clips for base word cards using edge-tts + ffmpeg."""

from __future__ import annotations

import argparse
import asyncio
import csv
import re
import shutil
import subprocess
import sys
import tempfile
from pathlib import Path

REQUIRED_COLUMNS = ("id", "word", "category", "star_level", "tts_text")
VALID_CATEGORIES = {"Familia", "Objetos", "Animales", "Comida", "Acciones", "Emociones"}
VALID_STARS = {"1", "2", "3"}
ID_PATTERN = re.compile(r"^[a-z0-9_]+$")

DEFAULT_VOICE = "es-MX-DaliaNeural"
DEFAULT_RATE = "-10%"


def load_and_validate_cards(csv_path: Path) -> list[dict[str, str]]:
    if not csv_path.is_file():
        raise FileNotFoundError(f"CSV file not found: {csv_path}")

    with csv_path.open("r", encoding="utf-8-sig", newline="") as f:
        reader = csv.DictReader(f)
        if reader.fieldnames is None or any(col not in reader.fieldnames for col in REQUIRED_COLUMNS):
            raise ValueError(f"CSV must contain columns: {', '.join(REQUIRED_COLUMNS)}")

        cards: list[dict[str, str]] = []
        seen_ids: set[str] = set()

        for row_num, row in enumerate(reader, start=2):
            cleaned = {col: (row.get(col) or "").strip() for col in REQUIRED_COLUMNS}
            missing = [col for col, val in cleaned.items() if not val]
            if missing:
                raise ValueError(f"Row {row_num}: empty field(s): {', '.join(missing)}")

            card_id = cleaned["id"]
            if not ID_PATTERN.match(card_id):
                raise ValueError(f"Row {row_num}: invalid id '{card_id}' (use [a-z0-9_]+)")
            if card_id in seen_ids:
                raise ValueError(f"Row {row_num}: duplicate id '{card_id}'")
            if cleaned["category"] not in VALID_CATEGORIES:
                raise ValueError(f"Row {row_num}: invalid category '{cleaned['category']}'")
            if cleaned["star_level"] not in VALID_STARS:
                raise ValueError(f"Row {row_num}: invalid star_level '{cleaned['star_level']}'")

            seen_ids.add(card_id)
            cards.append(cleaned)

    return cards


async def generate_clips(
    cards: list[dict[str, str]],
    out_dir: Path,
    voice: str,
    rate: str,
    overwrite: bool,
) -> tuple[int, int]:
    try:
        import edge_tts
    except ImportError as exc:
        raise RuntimeError("Missing dependency 'edge-tts'. Install with: pip install edge-tts") from exc

    ffmpeg_bin = shutil.which("ffmpeg")
    if ffmpeg_bin is None:
        raise RuntimeError("Missing 'ffmpeg' in PATH. Install ffmpeg before generating .ogg clips.")

    out_dir.mkdir(parents=True, exist_ok=True)
    generated = 0
    skipped = 0

    with tempfile.TemporaryDirectory() as tmp_dir:
        tmp_path = Path(tmp_dir)
        for card in cards:
            ogg_path = out_dir / f"{card['id']}.ogg"
            if ogg_path.exists() and not overwrite:
                skipped += 1
                continue

            mp3_path = tmp_path / f"{card['id']}.mp3"
            communicate = edge_tts.Communicate(text=card["tts_text"], voice=voice, rate=rate)
            await communicate.save(str(mp3_path))

            subprocess.run(
                [
                    ffmpeg_bin,
                    "-y",
                    "-loglevel",
                    "error",
                    "-i",
                    str(mp3_path),
                    "-ac",
                    "1",
                    "-ar",
                    "22050",
                    "-c:a",
                    "libvorbis",
                    "-q:a",
                    "3",
                    str(ogg_path),
                ],
                check=True,
            )
            generated += 1
            print(f"[ok] {ogg_path.name} <- {card['tts_text']}")

    return generated, skipped


def parse_args() -> argparse.Namespace:
    parser = argparse.ArgumentParser(description="Generate Vorbis .ogg card voices from CSV using edge-tts.")
    parser.add_argument("--csv", type=Path, default=Path("Tools/cards_base.csv"))
    parser.add_argument("--out", type=Path, default=Path("Assets/_Project/Art/Audio/Cards"))
    parser.add_argument("--voice", default=DEFAULT_VOICE)
    parser.add_argument("--rate", default=DEFAULT_RATE)
    parser.add_argument("--overwrite", action="store_true", help="Overwrite existing .ogg files.")
    parser.add_argument("--dry-run", action="store_true", help="Validate CSV and report counts without synthesizing.")
    return parser.parse_args()


def main() -> int:
    args = parse_args()
    cards = load_and_validate_cards(args.csv)

    if args.dry_run:
        existing = sum(1 for c in cards if (args.out / f"{c['id']}.ogg").exists())
        pending = len(cards) if args.overwrite else len(cards) - existing
        print(f"Dry run OK: total={len(cards)}, existing={existing}, would_generate={pending}, out={args.out}")
        return 0

    generated, skipped = asyncio.run(generate_clips(cards, args.out, args.voice, args.rate, args.overwrite))
    print(f"Done: generated={generated}, skipped={skipped}, total={len(cards)}")
    return 0


if __name__ == "__main__":
    try:
        sys.exit(main())
    except Exception as err:
        print(f"Error: {err}", file=sys.stderr)
        sys.exit(1)
