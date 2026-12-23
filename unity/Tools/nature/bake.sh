#!/bin/bash
# Paints the plant pictures, the ground and the mountains of the realistic look (see Bake.cs):  Tools/nature/bake.sh <target folder or -> [leaves|bark|turf|noise|hills|name of a sprite …]     "-" = into the project
here="$(cd "$(dirname "$0")/../.." && pwd)"; to="$1"; shift; [ "$to" = "-" ] && to="$here/Assets/Everlife/Resources/Nature"; x="$LOCALAPPDATA/Temp/ev/nature/bake.exe"; mkdir -p "$to"; cd "$here" && Tools/build.sh "$x" Tools/nature Assets/Everlife/Nature Assets/Everlife/Geometry Assets/Everlife/Core && "$x" "$(cygpath -w "$to")" "$@"
