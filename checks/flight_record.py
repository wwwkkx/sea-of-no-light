#!/usr/bin/env python3
"""Inspect one film frame, export records, or check the cut against the browser data."""
import argparse
import csv
import json
from pathlib import Path
import sys

ROOT = Path(__file__).resolve().parents[1]
DATA = ROOT / "docs" / "data"
DATASET = json.loads((DATA / "flight.json").read_text(encoding="utf-8"))
PHASES = ("pad", "climb", "orbit", "transfer", "jupiter", "uranus", "bridge", "kerr")


def timecode(frame):
    return f"{frame//1440:02d}:{frame//24%60:02d}:{frame%24:02d}"


def frame_info(frame):
    if not 0 <= frame < DATASET["frames"]:
        raise ValueError("Expected a zero-based film frame from 0 through 8552.")
    shot = next(s[0] for s in reversed(DATASET["shots"]) if s[1] <= frame)
    info = {"frame": frame, "timecode": timecode(frame), "shot": shot, "measurements": []}
    for section in DATASET["sections"]:
        index = frame - section["first"]
        if 0 <= index < len(section["rows"]):
            row = section["rows"][index]
            info.update(segment=section["title"], model=section["note"])
            for field, value in zip([section["clock"]] + section["fields"], row):
                info["measurements"].append({"name": field[0], "unit": field[1], "value": value})
            break
    return info


def export_csv():
    writer = csv.writer(sys.stdout, lineterminator="\n")
    writer.writerow(("phase", "frame", "clock", "one", "two", "three", "four", "five"))
    for section in DATASET["sections"]:
        if section["key"] not in PHASES:
            continue
        for i, row in enumerate(section["rows"], section["first"]):
            writer.writerow([section["key"], i, *row, *([""] * (6-len(row)))])


def validate():
    obj = DATASET
    browser = (DATA / "flight.js").read_text(encoding="utf-8")
    assert obj == json.loads(browser.split("=", 1)[1].strip().rstrip(";"))
    html = (ROOT / "docs" / "index.html").read_text(encoding="utf-8")
    edit_list = html.split('<script id="filmIndex" type="application/json">', 1)[1].split("</script>", 1)[0]
    assert json.loads(edit_list) == {k: v for k, v in obj.items() if k != "sections"}
    assert obj["fps"] == 24 and obj["frames"] == 8553
    assert [len(obj[k]) for k in ("chapters", "shots", "sections", "studies", "moments")] == [13, 51, 16, 23, 29]
    start = 288
    for s in obj["sections"]:
        assert s["first"] == start
        assert all(len(row) == len(s["fields"]) + 1 for row in s["rows"])
        start += len(s["rows"])
    assert start == 7173
    for kind in ("chapters", "shots"):
        times = [s[1] for s in obj[kind]]
        assert times == sorted(set(times)) and times[0] == 0
        for n, (_, first, preview) in enumerate(obj[kind]):
            assert first <= preview < (times[n+1] if n+1 < len(times) else obj["frames"])
            assert (ROOT / "docs" / "stills" / f"{kind[:-1]}-{n:02d}.webp").is_file()
    for index, study in enumerate(obj["studies"]):
        assert 288 <= study["a"] < study["b"] < start
        for side in "ab":
            assert (ROOT / "docs" / "stills" / f"pair-{index:02d}-{side}.webp").is_file()
    assert all(288 <= frame < start for frame, _ in obj["moments"])
    print("Verified 8,553 frames, 6,885 recorded samples, 51 shots and cards, 23 pairs, 29 events.")


def main():
    p = argparse.ArgumentParser(description=__doc__)
    select = p.add_mutually_exclusive_group()
    select.add_argument("--frame", type=int, default=1440, help="zero-based film frame")
    select.add_argument("--csv", action="store_true", help="write rows supported by checks/replay to stdout")
    select.add_argument("--check", action="store_true", help="check coverage, indices and still paths")
    options = p.parse_args()
    if options.csv:
        export_csv()
    elif options.check:
        validate()
    else:
        try:
            print(json.dumps(frame_info(options.frame), indent=2))
        except ValueError as error:
            p.error(str(error))


if __name__ == "__main__":
    main()
