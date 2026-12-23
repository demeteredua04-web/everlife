#!/bin/bash
[ -n "$EVERLIFE_HAS_TURN" ] || exec "$(dirname "$0")/turn.sh" bash "$0" "$@" # one Unity at a time
# Test pictures from the real Unity:  Tools/snap.sh <project folder> <picture folder> "name,house,hour,view[,turn];…"   (see Editor/Snap.cs)   LEAVE="Game/Ui" leaves folders out; LOOK=Valodi takes them in the realistic look
P="$1"; O="$2"; J="$3"; here="$(cd "$(dirname "$0")/.." && pwd)"; mkdir -p "$O"; node "$here/Tools/assemble.mjs" "$(cygpath -m "$P")" $LEAVE || exit 1
U="/c/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Unity.exe"; W="$(cygpath -w "$P")"; s=$(date +%s); MSYS2_ARG_CONV_EXCL='*' "$U" -batchmode -projectPath "$W" -logFile "$W\\log.txt" -executeMethod Everlife.EditorTools.Snap.Run -look "${LOOK:-PC}" -snap "$(cygpath -w "$O");$J"; c=$?
echo "unity exit $c after $(( $(date +%s) - s )) s"; grep -E "error CS|[Ss]hader error|SNAP|Exception|Hiányzó" "$P/log.txt" | sort | uniq -c | sort -rn | cut -c1-300 | head -40
