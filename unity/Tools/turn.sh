#!/bin/bash
# One heavy program (Unity) at a time on this computer:  Tools/turn.sh <command and its arguments>
# Waits until nobody else has the turn, runs the command, passes the turn on. A turn left behind by a stopped program is taken over. Calls inside a turn run at once.
L="${EVERLIFE_TURN:-${TMPDIR:-/tmp}/everlife-turn}"; [ -n "$EVERLIFE_HAS_TURN" ] && exec "$@"
s=$(date +%s); while ! mkdir "$L" 2>/dev/null; do p=$(cat "$L/pid" 2>/dev/null); if [ -n "$p" ] && ! kill -0 "$p" 2>/dev/null; then rm -f "$L/pid" "$L/what"; rmdir "$L" 2>/dev/null; continue; fi; [ $(( $(date +%s) - s )) -gt 1500 ] && { echo "turn: waited 25 minutes for: $(cat "$L/what" 2>/dev/null)"; exit 75; }; sleep 2; done
echo $$ > "$L/pid"; echo "$*" | cut -c1-200 > "$L/what"; trap 'rm -f "$L/pid" "$L/what"; rmdir "$L" 2>/dev/null' EXIT; trap 'exit 130' INT TERM
w=$(( $(date +%s) - s )); [ $w -gt 3 ] && echo "turn: waited $w s"; EVERLIFE_HAS_TURN=1 "$@"
