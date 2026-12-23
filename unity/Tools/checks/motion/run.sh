#!/bin/bash
# Movements against the original. Git Bash, from anywhere: Tools/checks/motion/run.sh [poses] [view] [perf]   (nothing = all; about 15 minutes)
#   CORE=<folder> …   uses another copy of Assets/Everlife/Core        STORIES="babies cooking" …   only these stories of view.mjs
#   BIG=<folder> …    where recordings go for the moment (default: "big" in $LOCALAPPDATA/Temp/ev/motion). Up to 1 GB at a time; each is deleted as soon as it was compared.
here="$(cd "$(dirname "$0")" && pwd)"; root="$(cd "$here/../../.." && pwd)"; src="$root/.."; T="$LOCALAPPDATA/Temp/ev/motion"; B="${BIG:-$T/big}"; L="$T/log"; w() { cygpath -w "$1"; }; A="$root/Assets/Everlife"; C="${CORE:-$A/Core}"; what=" ${*:-poses view perf} "; code=0
data="$(w "$A/Resources/everlife-data.json")"; bin="$(w "$src/src/assets/people/people.bin")"; mkdir -p "$B" "$L"; trap 'rm -rf "$B/data" "$B"/view-*' EXIT
rec() { (cd "$src" && node "$@" 2>&1 | grep -v 'WebSocket\|Multiple inst'; exit "${PIPESTATUS[0]}"); }
"$root/Tools/build.sh" "$T/x.exe" "$C"/{Js,Json,Types,Db,Save}.cs "$C/World" "$C/Sim" "$A/Geometry" "$A/People/Contracts.cs" "$A"/People/Motion*.cs "$A/People/Actor.cs" "$here" || exit 2
if [[ "$what" == *" poses "* || "$what" == *" perf "* ]]; then
  rec "$here/poses.mjs" "$(w "$B/data")" || exit 2
  if [[ "$what" == *" poses "* ]]; then for m in poses runs blanket; do echo "== $m"; "$T/x.exe" $m "$(w "$B/data")" "$data" "$bin" || code=1; done; fi; rm -f "$B"/data/*.bin
  if [[ "$what" == *" perf "* ]]; then echo "== time and memory: skeleton"; "$T/x.exe" perf "$(w "$B/data")" "$data" "$bin" || code=1; fi; rm -rf "$B/data"
fi
story() { local d="$B/view-$1" r=0; rm -rf "$d"; rec "$here/view.mjs" "$(w "$d")" "$1" && "$T/x.exe" view "$(w "$d")" "$data" "$bin" "$(w "$L")" || r=1; rm -rf "$d"; return $r; }
if [[ "$what" == *" view "* ]]; then
  echo "== the crowd, story by story"; rm -f "$L"/*.sum "$L"/*.seen "$L"/view-*; s=(${STORIES:-socials-0 life-csaladi-big socials-1 church-kat church-ort storeys-csaladi-3 cooking birthdays coming-and-going actions-0 actions-1 actions-2 actions-3 babies player-kezdo}); P=4
  for ((i = 0; i < P; i++)); do (r=0; for ((k = i; k < ${#s[@]}; k += P)); do story "${s[k]}" > "$L/view-${s[k]}" 2>&1 || r=1; done; exit $r) & p[i]=$!; done; for q in "${p[@]}"; do wait "$q" || code=1; done; cat "$L"/view-*; echo "== all stories"; "$T/x.exe" total "$(w "$L")" "$data" "$bin" || code=1
fi
if [[ "$what" == *" perf "* ]]; then echo "== time and memory: crowd"; for n in actions-1 socials-1 church-kat; do d="$B/view-perf"; rm -rf "$d"; MAXF=9000 rec "$here/view.mjs" "$(w "$d")" $n && "$T/x.exe" crowdperf "$(w "$d")" "$data" "$bin" || code=1; rm -rf "$d"; done; fi
exit $code
