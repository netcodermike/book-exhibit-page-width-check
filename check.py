"""Verify sample output and malformed inputs with an already built project."""
import json
from pathlib import Path
import subprocess
from tempfile import TemporaryDirectory

ROOT = Path(__file__).resolve().parent
COMMAND = ["dotnet", str(ROOT / "bin/Release/net8.0/App.dll")]


def run(path, expected_code=0):
    result = subprocess.run([*COMMAND, str(path)], cwd=ROOT, text=True, capture_output=True, timeout=20)
    assert result.returncode == expected_code, (result.returncode, result.stdout, result.stderr)
    return json.loads(result.stdout) if expected_code == 0 else result.stderr.strip()


def variant(data, expected_code=0):
    with TemporaryDirectory() as directory:
        path = Path(directory) / "input.json"
        path.write_text(json.dumps(data), encoding="utf-8")
        return run(path, expected_code)


sample = json.loads((ROOT / "sample.json").read_text(encoding="utf-8"))
report = run(ROOT / "sample.json")
assert variant({}, 2), "Expected a clear error for missing input fields"

from math import isclose

assert report["withinLimitCount"] == 2 and report["bookCount"] == 3
atlas, notes, sketchbook = report["books"]
assert isclose(atlas["projectedWidthCm"], 34.64101615137754)
assert isclose(atlas["maximumOpeningDegrees"], 97.18075578145829)
assert atlas["clearanceCm"] < 0 and not atlas["withinLimit"]
assert notes["projectedWidthCm"] == 23 and notes["maximumOpeningDegrees"] == 180
assert notes["clearanceCm"] == 7 and notes["withinLimit"]
assert sketchbook["withinLimit"]
book = sample["books"][0]
def at(angle, available):
    return variant({"displayWidthCm": available, "books": [{**book, "openingDegrees": angle}]})["books"][0]

assert at(0, 30)["projectedWidthCm"] == 0
assert at(180, 40)["clearanceCm"] == 0
assert at(60, 20)["withinLimit"] and at(60, 20)["clearanceCm"] == 0
assert not at(60, 19.9999)["withinLimit"]
assert "angle" in variant({**sample, "books": [{**book, "openingDegrees": 181}]}, 2)
assert "positive widths" in variant({**sample, "books": [{**book, "leftWidthCm": 0}]}, 2)
assert "displayWidthCm" in variant({**sample, "displayWidthCm": 0}, 2)
print("Sample, edge case and invalid input checks passed.")

root = Path(__file__).resolve().parent
with TemporaryDirectory() as directory:
    path = Path(directory) / "case.json"
    data = json.loads((root / "sample.json").read_text(encoding="utf-8"))
    data.update({'books': [{'title': 'X', 'leftWidthCm': 15, 'rightWidthCm': 20, 'openingDegrees': 180}]})
    path.write_text(json.dumps(data), encoding="utf-8")
    args = ['dotnet', 'bin/Release/net8.0/App.dll'] + [str(path)]
    actual = json.loads(subprocess.check_output(args, cwd=root, timeout=30))
    assert actual["minimumDisplayWidthCm"] == 35, actual
    path.write_text("{" + json.dumps(next(iter(data))) + ":-1," + json.dumps(data)[1:], encoding="utf-8")
    duplicate = subprocess.run(args, cwd=root, capture_output=True, timeout=30)
    assert duplicate.returncode == 2 and b"Duplicate field" in duplicate.stderr, duplicate

    data.update({'displayWidthCm': 0})
    path.write_text(json.dumps(data), encoding="utf-8")
    bad = subprocess.run(args, cwd=root, capture_output=True, timeout=30)
    assert bad.returncode == 2 and bad.stderr and not bad.stdout, bad
print("minimumDisplayWidthCm and input validation passed.")
