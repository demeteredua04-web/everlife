#!/bin/bash
# Puts the present C# code into a finished Windows game within seconds, for testing (pictures, shaders and settings stay as they were made).
# Usage: Tools/swap-game.sh <folder of the finished game> [parts, in this order: Core Geometry Building People Nature Game Unity; default: Game Unity]
G="$1"; shift; M="$G/Everlife_Data/Managed"; csc="/c/Program Files (x86)/Microsoft Visual Studio/2022/BuildTools/MSBuild/Current/Bin/Roslyn/csc.exe"; [ $# = 0 ] && set -- Game Unity
for part in "$@"; do mkdir -p "$LOCALAPPDATA/Temp/ev/swap.$$"; out="$LOCALAPPDATA/Temp/ev/swap.$$/Everlife.$part" # the file name is also the name the parts find each other by
{ find "Assets/Everlife/$part" -name '*.cs' | cygpath -w -f - | sed 's/.*/"&"/'; ls "$M"/*.dll | grep -v "Everlife.$part.dll" | cygpath -w -f - | sed 's/.*/-r:"&"/'; } > "$out.rsp"
MSYS2_ARG_CONV_EXCL='*' "$csc" -nologo -noconfig -nostdlib -optimize+ -langversion:9 -nowarn:0618,1591,0649,0169,1701,1702 -target:library "-out:$(cygpath -w "$out.dll")" "@$(cygpath -w "$out.rsp")"; c=$?; [ $c = 0 ] && mv "$out.dll" "$M/Everlife.$part.dll" && echo "swapped $part"; rm -f "$out.rsp" "$out.dll"; rmdir "${out%/*}"; [ $c = 0 ] || exit $c; done
