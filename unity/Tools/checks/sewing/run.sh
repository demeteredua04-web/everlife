#!/bin/bash
# Compares the sewn clothes, trims, headwear, vestments, fabrics and embroidery with the original. Usage (Git Bash): Tools/checks/sewing/run.sh [full]
# ONLY="0 3" checks just those test people, ONLY=" " none; NOPAINT=1 leaves out the pictures (they need Microsoft Edge). Needs about 550 MB in %LOCALAPPDATA%/Temp/ev/sewing, or in the folder named by EVTMP (such as /d/everlife-temp/sewing); the data is removed at the end.
here="$(cd "$(dirname "$0")" && pwd)"; unity="$(cd "$here/../../.." && pwd)"; game="$unity/.."; tmp="${EVTMP:-$LOCALAPPDATA/Temp/ev/sewing}"; data="$tmp/data"; P="$unity/Assets/Everlife"
# the acting people (Actor.cs) need the whole simulation, the clothes do not
people=(); for f in "$P"/People/*.cs; do [ "$(basename "$f")" = Actor.cs ] || people+=("$f"); done
"$unity/Tools/build.sh" "$tmp/check.exe" "$here/Check.cs" "$P/Core/Js.cs" "$P/Core/Json.cs" "$P/Core/Types.cs" "$P/Core/Db.cs" "$P/Core/World" "$P/Geometry" "${people[@]}" || exit 1
rec() { (cd "$game" && node "$here/$1.mjs" "$(cygpath -m "$data")" $2 2>&1 | grep -v 'WebSocket server error'); }; chk() { "$tmp/check.exe" "$(cygpath -w "$P/Resources/everlife-data.json")" "$(cygpath -w "$game/src/assets/people/people.bin")" "$(cygpath -w "$data")" $1 $2 || bad=1; }
bad=0; rec record cut; chk cut $1; for i in ${ONLY:-$(seq 0 $(($(rec record list) - 1)))}; do rec record $i; chk person $1; done; [ -n "$NOPAINT" ] || { rec paint; chk paint $1; }
[ -n "$KEEP" ] || rm -rf "$data"; [ $bad = 0 ] && echo "all equal" || echo "DIFFERENCES FOUND"; exit $bad
