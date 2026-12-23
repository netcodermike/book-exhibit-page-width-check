# Book Exhibit Page Width Check

Check how far synthetic book spreads can open under a width bound and report remaining space.

![Excerpt of the sample command output](docs/demo.webp)

## Run

Install the .NET 8 SDK and run these commands from the repository root.

```sh
dotnet build --nologo -c Release
dotnet bin/Release/net8.0/App.dll sample.json
```

## Input and geometry

Supply a positive `displayWidthCm` and a `books` array. Each book has a distinct `title`, two positive page widths in centimeters (`leftWidthCm` and `rightWidthCm`), and an `openingDegrees` value from 0 (closed) to 180 (flat).

The model treats the pages as rigid panels opening symmetrically around the spine. Projected span equals the sum of the page widths multiplied by the sine of half the opening angle. Clearance equals the available width minus that projected span. The report applies the inverse sine to find the largest angle that fits, up to 180 degrees.

The synthetic model ignores binding thickness, page curvature, and support hardware.


## Verify

After building, run `python check.py` with Python 3.11 or newer.
The checks cover the sample, edge cases, and invalid inputs.

## Report field `minimumDisplayWidthCm`

Widest projected book opening at the specified angles, in centimeters. Zero for no books.

Every JSON object must have unique field names, including nested records.
