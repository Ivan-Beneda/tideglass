"""Rebuild two static, OFL-licensed font instances from locally supplied WOFF2 subsets.

Run with Python, fonttools 4.69.1 and brotli. Arguments are local paths.
The game only needs the checked-in TTFs and their license notices.
"""
import argparse
from io import BytesIO
import json
from pathlib import Path
from fontTools.merge import Merger
from fontTools.ttLib import TTFont
from fontTools.varLib.instancer import instantiateVariableFont

SLOVAK = "ÁÄČĎÉÍĽĹŇÓÔŔŠŤÚÝŽáäčďéíľĺňóôŕšťúýž"
FACES = (
    ("fraunces", "5.3.2", 635, "GardenDisplay"),
    ("figtree", "5.3.1", 610, "GardenText"),
)


def make_font(source, family, weight, new_name):
    parts = []
    for group in ("latin", "latin-ext"):
        face = TTFont(source / "files" / f"{family}-{group}-wght-normal.woff2",
                      recalcTimestamp=False)
        static = instantiateVariableFont(face, {"wght": weight}, optimize=False)
        static.flavor = None
        static.recalcTimestamp = False
        for tag in ("STAT", "DSIG"):
            if tag in static:
                del static[tag]
        output = BytesIO()
        static.save(output)
        output.seek(0)
        parts.append(output)

    combined = Merger().merge(parts)
    combined.recalcTimestamp = False
    combined["head"].modified = combined["head"].created
    names = {1: new_name, 2: "Regular", 3: new_name + "-Tideglass-1.0", 4: new_name,
             6: new_name + "-Regular", 16: new_name, 17: "Regular"}
    combined["name"].names = [n for n in combined["name"].names if n.nameID not in names]
    for key, value in names.items():
        combined["name"].setName(value, key, 3, 1, 0x409)
    blob = BytesIO()
    combined.save(blob)
    check(TTFont(BytesIO(blob.getvalue())), new_name)
    return blob.getvalue()


def check(face, new_name):
    assert face["name"].getBestFamilyName() == new_name and "fvar" not in face
    missing = set(map(ord, "0123456789ABCDEF ×·…–“”’!" + SLOVAK)) - face.getBestCmap().keys()
    assert not missing, missing


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("fontsource", type=Path, help="Local @fontsource-variable directory")
    parser.add_argument("destination", type=Path, help="An unused directory")
    args = parser.parse_args()
    args.destination.mkdir(parents=True, exist_ok=False)
    for family, version, weight, name in FACES:
        source = args.fontsource / family
        assert json.loads((source / "package.json").read_text("utf-8"))["version"] == version
        license_data = (source / "LICENSE").read_bytes()
        assert b"SIL Open Font License" in license_data
        binary = make_font(source, family, weight, name)
        for extension, data in ((".ttf", binary), (".txt", license_data)):
            dest = args.destination / (name + extension)
            with dest.open("xb") as file:
                file.write(data)
            assert dest.read_bytes() == data
            if extension == ".ttf":
                check(TTFont(dest), name)
            print(dest.name, len(data))


if __name__ == "__main__":
    main()
