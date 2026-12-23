#!/bin/bash
[ -n "$EVERLIFE_HAS_TURN" ] || exec "$(dirname "$0")/turn.sh" bash "$0" "$@" # one Unity at a time
# The finished game:  Tools/make-game.sh <project folder> <Win64|Android> <target folder>     LEAVE="…" leaves folders out (see assemble.mjs); ALL=-all makes the version for everybody: older PCs and all looks (much slower to make)
P="$1"; T="$2"; O="$3"; here="$(cd "$(dirname "$0")/.." && pwd)"; mkdir -p "$O"; [ "$T" = Android ] && LEAVE="$LEAVE Resources/Photo Resources/Nature" # phones never show the realistic look
node "$here/Tools/assemble.mjs" "$(cygpath -m "$P")" $LEAVE || exit 1
U="/c/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Unity.exe"; W="$(cygpath -w "$P")"; s=$(date +%s); MSYS2_ARG_CONV_EXCL='*' "$U" -batchmode -projectPath "$W" -buildTarget "$T" -logFile "$W\\build.txt" -executeMethod Everlife.EditorTools.Build.Run -to "$(cygpath -w "$O")" $ALL; c=$?
echo "unity exit $c after $(( $(date +%s) - s )) s"; grep -E "error CS|[Ss]hader error|BUILD |Error building|BuildFailed|Exception:" "$P/build.txt" | sort | uniq -c | sort -rn | cut -c1-300 | head -20; exit $c
