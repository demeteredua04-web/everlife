#!/usr/bin/env bash
# Complete people and held things: original against C#, then clothing, threads, reuse, detail. Takes about 20 minutes.
# "clothes" as first word = only the clothing test: everyone, at three levels of detail (2 minutes, needs no big files).
# Works in 30 parts and deletes each part's numbers (30-170 MB) as soon as they are compared. PARTS="0 5" = only these parts; PEOPLE=folder = another copy of the C# files (to try the check itself).
set -e; here="$(cd "$(dirname "$0")" && pwd)"; U="$(cd "$here/../../.." && pwd)"; T="$LOCALAPPDATA/Temp/ev/people"; mkdir -p "$T"; cd "$U"; E=Assets/Everlife; B="$T/person.bin"; N=30; code=0; trap 'rm -f "$B"' EXIT
Tools/build.sh "$T/person.exe" $E/Core $E/Geometry "${PEOPLE:-$E/People}" Tools/checks/people/{Diff,PersonCheck}.cs
if [ "$1" != clothes ]; then for p in ${PARTS:-$(seq 0 $((N - 1)))}; do
  (cd .. && node unity/Tools/checks/people/person.mjs "$B" $p/$N 2>&1 | grep -v 24678); echo "numbers: $(($(stat -c %s "$B") / 1000000)) MB"
  for how in "" cold; do "$T/person.exe" $E/Resources/everlife-data.json ../src/assets/people/people.bin "$B" $how || code=1; done; rm -f "$B"
done; fi
(cd .. && node unity/Tools/checks/people/person.mjs "$B" cases 2>&1 | grep -v 24678); "$T/person.exe" $E/Resources/everlife-data.json ../src/assets/people/people.bin "$B" clothes || code=1
[ $code = 0 ] && echo "ALL PARTS FINE" || echo "SOMETHING IS WRONG"; exit $code
