#!/usr/bin/env bash
# Skin painting, iris and eyelashes: original against C#. "keep" = do not run the original again.
set -e; here="$(cd "$(dirname "$0")" && pwd)"; U="$(cd "$here/../../.." && pwd)"; T="$LOCALAPPDATA/Temp/ev/people"; mkdir -p "$T"; cd "$U"; E=Assets/Everlife
trap '[ "$1" = keep ] || rm -f "$T/paint.bin"' EXIT # about 95 MB, deleted afterwards unless "keep"
[ -f "$T/paint.bin" ] && [ "$1" = keep ] || (cd .. && node unity/Tools/checks/people/paint.mjs "$T/paint.bin")
Tools/build.sh "$T/paint.exe" $E/Core/{Js,Json,Types,Db}.cs $E/Geometry $E/People/{Contracts,Looks,Shape,Regions,Fingers,Clothes,Sewing,Sewing.Sew,Sewing.Skirt,Lashes,Skin,Skin.Canvas}.cs Tools/checks/people/{Diff,Paint}.cs
"$T/paint.exe" $E/Resources/everlife-data.json ../src/assets/people/people.bin "$T/paint.bin" $2
