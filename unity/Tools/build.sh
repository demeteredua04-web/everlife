#!/bin/bash
# Compiles engine-free C# without Unity, to catch mistakes early.
# Usage: Tools/build.sh <output .exe or .dll> <files or folders...>   (language level is the one Unity uses)
set -e; out="$1"; shift; csc="/c/Program Files (x86)/Microsoft Visual Studio/2022/BuildTools/MSBuild/Current/Bin/Roslyn/csc.exe"
kind=exe; [[ "$out" == *.dll ]] && kind=library; mkdir -p "$(dirname "$out")"; list="$out.$$.rsp"; trap 'rm -f "$list"' EXIT
# one helper call for all files: starting one per file is slow when several builds run at once
for a in "$@"; do if [ -d "$a" ]; then find "$a" -name '*.cs' -not -path '*/Unity/*'; else echo "$a"; fi; done | cygpath -w -f - | sed 's/.*/"&"/' > "$list"
MSYS2_ARG_CONV_EXCL='*' "$csc" -nologo -langversion:9 -optimize+ -debug:portable -warn:4 -nowarn:1591,0649,0169 -target:$kind "-out:$(cygpath -w "$out")" -r:System.Core.dll "@$(cygpath -w "$list")"
