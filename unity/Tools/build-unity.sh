#!/bin/bash
# Compiles the Unity layer against the stand-in in Tools/unity-stubs (typing check only; Unity itself is the real test).
# Usage: Tools/build-unity.sh <output .dll> [more files]
set -e; out="$1"; shift; csc="/c/Program Files (x86)/Microsoft Visual Studio/2022/BuildTools/MSBuild/Current/Bin/Roslyn/csc.exe"
mkdir -p "$(dirname "$out")"; list="$out.$$.rsp"; trap 'rm -f "$list"' EXIT
{ find Assets/Everlife Tools/unity-stubs -name '*.cs' -not -path '*/Editor/*'; for f in "$@"; do echo "$f"; done; } | cygpath -w -f - | sed 's/.*/"&"/' > "$list"
MSYS2_ARG_CONV_EXCL='*' "$csc" -nologo -langversion:9 -warn:4 -nowarn:1591,0649,0169 -target:library "-out:$(cygpath -w "$out")" -r:System.Core.dll "@$(cygpath -w "$list")"
