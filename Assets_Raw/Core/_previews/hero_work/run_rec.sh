#!/bin/bash
cd ~/workspace/projects/spiral-horror-coop
pgrep Xvfb >/dev/null || (Xvfb :99 -screen 0 1920x1080x24 > /tmp/xvfb.log 2>&1 &)
for a in $(seq 1 600); do
  n=$(ps aux | grep "Editor/Unity -projectPath" | grep -v grep | wc -l)
  if [ "$n" = 0 ]; then
    echo "$(date +%H:%M:%S) claiming recorder $a"
    timeout 1200 env DISPLAY=:99 ~/workspace/custom-connectors/custom.unity-mcp/bin/run-unity-editor.sh \
      ~/workspace/tools/unity/editors/6000.7.1f1/Editor/Unity -projectPath . -batchmode \
      -job-worker-count 1 -screen-width 960 -screen-height 540 \
      -executeMethod Spiral.Editor.HeroRecorder.Start -logFile /tmp/hero_rec.log
    if grep -qa HERO_REC_DONE /tmp/hero_rec.log; then echo REC_OK; break; fi
    echo retry
  fi
  sleep 3
done
ls Assets_Raw/Core/_previews/hero_frames/ | wc -l
cat Assets_Raw/Core/_previews/hero_result.txt
echo REC_PIPELINE_DONE
