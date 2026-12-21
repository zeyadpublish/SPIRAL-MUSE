#!/bin/bash
cd ~/workspace/projects/spiral-horror-coop
pgrep Xvfb >/dev/null || (Xvfb :99 -screen 0 1920x1080x24 > /tmp/xvfb.log 2>&1 &)
sleep 2
run_method() {
  local method="$1" log="$2" marker="$3" quit="$4"
  for a in $(seq 1 600); do
    n=$(ps aux | grep "Editor/Unity -projectPath" | grep -v grep | wc -l)
    if [ "$n" = 0 ]; then
      echo "$(date +%H:%M:%S) claiming $method attempt $a"
      timeout 1200 env DISPLAY=:99 ~/workspace/custom-connectors/custom.unity-mcp/bin/run-unity-editor.sh \
        ~/workspace/tools/unity/editors/6000.7.1f1/Editor/Unity -projectPath . -batchmode $quit \
        -job-worker-count 1 -screen-width 960 -screen-height 540 \
        -executeMethod "$method" -logFile "$log"
      if grep -qa "$marker" "$log"; then echo "OK $method"; return 0; fi
      echo "retry $method"
    fi
    sleep 3
  done
  echo "FAILED $method"; return 1
}
run_method Spiral.Editor.HeroCharSwap.Run /tmp/hero_swap.log HERO_SWAP_DONE -quit || exit 1
grep -aE "HERO|error CS" /tmp/hero_swap.log | head -30
run_method Spiral.Editor.HeroRecorder.Start /tmp/hero_rec.log HERO_REC_DONE "" || true
ls Assets_Raw/Core/_previews/hero_frames/ 2>/dev/null | wc -l
cat Assets_Raw/Core/_previews/hero_result.txt 2>/dev/null
echo HERO_PIPELINE_DONE
