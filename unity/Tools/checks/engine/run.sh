#!/bin/bash
# Compares the C# simulation with the original engine, everything in one go. Run from anywhere (Git Bash).
#   Tools/checks/engine/run.sh              record with the original, compile, compare
#   Tools/checks/engine/run.sh --again      compare only, with the recordings already there (after a C# fix)
#   Tools/checks/engine/run.sh --more 100   also 100 invented stories (default 24)
#   Tools/checks/engine/run.sh --cover      also shows how much of the original's rules was played (slower)
#   CORE=<folder> …/run.sh                  test another copy of Assets/Everlife/Core
#   TEMP_DIR=<folder> …/run.sh              keep the recordings somewhere else than $LOCALAPPDATA/Temp/ev/engine
# Exit code 0 = the same everywhere.
here="$(cd "$(dirname "$0")" && pwd)"; unity="$(cd "$here/../../.." && pwd)"; src="$(cd "$unity/.." && pwd)"; core="${CORE:-$unity/Assets/Everlife/Core}"; ev="${TEMP_DIR:-${LOCALAPPDATA:?}/Temp/ev/engine}"; w="$(cygpath -m "$ev")"; data="$(cygpath -m "$unity")/Assets/Everlife/Resources/everlife-data.json"; tool="$(cygpath -m "$here")"; exe="$ev/check$$.exe"; P=12; fail=0; again=""; more=24; cover=""
while [ $# -gt 0 ]; do case "$1" in --again) again=1;; --more) more="$2"; shift;; --cover) cover="--cover";; *) echo "unknown: $1"; exit 2;; esac; shift; done; log="$ev/log$$"; mkdir -p "$log"; trap 'rm -rf "${log:?}"; rm -f "${exe:?}" "${exe%.exe}.pdb"' EXIT
rec() { (cd "$src" && node "$@" 2>&1 | grep -v 'WebSocket server error'; exit "${PIPESTATUS[0]}"); }
"$unity/Tools/build.sh" "$exe" "$core"/{Js,Json,Types,Db,Save}.cs "$core/World" "$core/Sim" "$here" || exit 2
if [ -z "$again" ]; then
  echo "Recording with the original…"; rm -rf "${ev:?}/run" "${ev:?}/saves" "${ev:?}/static"; rec "$tool/static.mjs" "$w/static" > "$log/static" & s=("$!"); rec "$tool/saves.mjs" make "$w/saves" > "$log/saves" & s+=("$!")
  for ((i = 0; i < P; i++)); do rec "$tool/record.mjs" "$w/run" --part "$i/$P" --more "$more" $cover > "$log/run$i" & s+=("$!"); done
  for p in "${s[@]}"; do wait "$p" || fail=1; done; if [ $fail = 1 ]; then cat "$log"/*; echo "Recording failed."; exit 2; fi
fi
"$exe" "$data" static "$w/static" || fail=1
"$exe" "$data" saves "$w/saves" || fail=1
rec "$tool/saves.mjs" verify "$w/saves" || fail=1
echo "== stories played by both engines"; names=($(cd "$ev/run" && ls -S *.json.gz | grep -v trace | sed 's/\.json\.gz$//')); s=()
for ((i = 0; i < P; i++)); do l=""; for ((k = i; k < ${#names[@]}; k += P)); do l="$l,${names[k]}"; done; "$exe" "$data" run "$w/run" "${l:1}" > "$log/cmp$i" & s+=("$!"); done; for p in "${s[@]}"; do wait "$p" || fail=1; done
cat "$log"/cmp* | grep -v '^@\|stories,' ; echo "${#names[@]} stories, $(cat "$log"/cmp* | grep -c '^@') different"
# closer look: every single step before a difference
bad=$(cat "$log"/cmp* | sed -n 's/^@ //p' | head -12); if [ -n "$bad" ]; then a=(); l=""; while read -r n at; do a+=(--trace "$n:$((at > 150 ? at - 150 : 0)):$((at + 2))"); l="$l,$n.trace"; done <<< "$bad"; echo "== the same stories, looking at every step before the difference"; rm -f "${ev:?}"/run/*.trace.json.gz; rec "$tool/record.mjs" "$w/run" "${a[@]}" > "$log/trace"; "$exe" "$data" run "$w/run" "${l:1}" | grep -v '^@'; fi
[ -n "$cover" ] && { echo "== how much of the original's rules the stories played"; node "$tool/cover.mjs" "$w/run"; }
[ $fail = 0 ] && echo "ALL THE SAME" || echo "THERE ARE DIFFERENCES"; exit $fail
