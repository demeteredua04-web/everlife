#!/bin/bash
# Compiles the game and its Unity layer against the installed Unity in a few seconds, without starting it.
# Usage: Tools/build-real.sh <project folder that Unity has opened once> [folders below Assets/Everlife to leave out]
P="$1"; shift; D="/c/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data"; csc="/c/Program Files (x86)/Microsoft Visual Studio/2022/BuildTools/MSBuild/Current/Bin/Roslyn/csc.exe"; out="$LOCALAPPDATA/Temp/ev/real.$$"; not=(); for x in "$@"; do not+=(-not -path "*/$x/*"); done
{ find Assets/Everlife -name '*.cs' "${not[@]}" | cygpath -w -f - | sed 's/.*/"&"/'; for r in "$D/NetStandard/ref/2.1.0/netstandard.dll" "$D"/Managed/UnityEngine/*.dll "$P"/Library/ScriptAssemblies/Unity.RenderPipelines.*.dll; do case "$r" in *Tests*|*Everlife*) ;; *) echo "$r";; esac; done | cygpath -w -f - | sed 's/.*/-r:"&"/'; } > "$out.rsp"
MSYS2_ARG_CONV_EXCL='*' "$csc" -nologo -noconfig -nostdlib -langversion:9 -define:UNITY_EDITOR -nowarn:1591,0649,0169,1701,1702 -target:library "-out:$(cygpath -w "$out.dll")" "@$(cygpath -w "$out.rsp")"; c=$?; rm -f "$out.rsp" "$out.dll"; exit $c
