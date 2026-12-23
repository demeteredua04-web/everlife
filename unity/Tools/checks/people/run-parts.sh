#!/usr/bin/env bash
# Shape, regions, fingers, clothes: runs the original and the C# version and compares them. Output folder: $LOCALAPPDATA/Temp/ev/people
set -e; here="$(cd "$(dirname "$0")" && pwd)"; U="$(cd "$here/../../.." && pwd)"; T="$LOCALAPPDATA/Temp/ev/people"; mkdir -p "$T"; cd "$U"; E=Assets/Everlife
trap '[ "$1" = keep ] || rm -f "$T/parts.bin"' EXIT # about 75 MB, deleted afterwards unless "keep"
[ -f "$T/parts.bin" ] && [ "$1" = keep ] || (cd .. && node unity/Tools/checks/people/parts.mjs "$T/parts.bin")
Tools/build.sh "$T/parts.exe" $E/Core/{Js,Json,Types,Db}.cs $E/Geometry $E/People/{Contracts,Looks,Shape,Regions,Fingers,Clothes,Sewing,Sewing.Sew,Sewing.Skirt}.cs Tools/checks/people/{Diff,Parts}.cs
"$T/parts.exe" $E/Resources/everlife-data.json ../src/assets/people/people.bin "$T/parts.bin"
