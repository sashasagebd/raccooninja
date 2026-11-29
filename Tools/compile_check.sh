#!/usr/bin/env bash
# Offline C# compile check of Assets/_Project/Scripts with Unity's bundled Roslyn (no Unity needed).
# Prints errors only; "OK" if there are none. Usage: Tools/compile_check.sh   (from anywhere)
# Excludes PixelArtImportSettings.cs (needs the Aseprite package, whose missing-namespace error would hide all others)
# and filters the two expected follow-on errors about it in GreyboxSetup.cs.
# Tools/compile_refs.txt (machine-specific, gitignored) is one line of -r:<dll> references to Unity's assemblies.
set -e
cd "$(dirname "$0")/.."
UNITY=/home/sasha/Unity/Hub/Editor/6000.6.10f1/Editor/Data
CSC=$UNITY/DotNetSdk/sdk/8.0.318/Roslyn/bincore/csc.dll
TILEMAP=$(find Library/Bee -name Unity.2D.Tilemap.Editor.dll 2>/dev/null | head -1)
OUT=$(mktemp -d)
errors=$(dotnet "$CSC" -nologo -noconfig -target:library -define:UNITY_EDITOR -out:"$OUT/check.dll" \
  -nowarn:CS0414,CS0649,CS0169,CS0067 @Tools/compile_refs.txt ${TILEMAP:+-r:$TILEMAP} \
  $(find Assets/_Project/Scripts -name "*.cs" ! -name PixelArtImportSettings.cs) 2>&1 \
  | grep "error" | grep -v PixelArtImportSettings || true)
rm -rf "$OUT"
if [ -z "$errors" ]; then echo OK; else echo "$errors"; exit 1; fi
