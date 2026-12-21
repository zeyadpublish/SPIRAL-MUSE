#!/bin/bash
TRACKER=~/workspace/projects/spiral-horror-coop/PROGRESS_TRACKER.md
for i in $(seq 1 72); do
  echo "$(date -u +%FT%TZ) poll $i"
  grep -E "Ch1 Act|Chapter 1" "$TRACKER" | tail -5
  if grep -qE "^- \[x\] Ch1 Act1" "$TRACKER"; then echo CH1_COMPLETE; exit 0; fi
  sleep 600
done
echo CH1_TIMEOUT; exit 2
