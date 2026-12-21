#!/bin/bash
cd ~/workspace/projects/spiral-horror-coop || exit 1
run_until() {
  local m="$1" log="$2" t="$3" marker="$4"
  for a in $(seq 1 80); do
    timeout "$t" env DISPLAY=:99 ~/workspace/custom-connectors/custom.unity-mcp/bin/run-unity-editor.sh \
      ~/workspace/tools/unity/editors/6000.7.1f1/Editor/Unity \
      -projectPath ~/workspace/projects/spiral-horror-coop -batchmode -job-worker-count 2 \
      -executeMethod "$m" -logFile "$log" >/dev/null 2>&1
    if grep -qa "$marker" "$log"; then echo "OK $m"; return 0; fi
    if [ -f "$marker" ]; then echo "OKFILE $m"; return 0; fi
    sleep 15
  done
  echo "FAIL $m"
}
run_until Spiral.Editor.SliceBuilder.BuildAll /tmp/slice_build.log 900 "BUILD ALL DONE"
rm -f Assets_Raw/Core/_previews/opening_result.txt
run_until Spiral.Editor.OpeningRecorder.Start /tmp/slice_opening_rec.log 700 Assets_Raw/Core/_previews/opening_result.txt
cat Assets_Raw/Core/_previews/opening_result.txt 2>/dev/null
ls Assets_Raw/Core/_previews/opening_frames 2>/dev/null | wc -l
rm -f Assets_Raw/Core/_previews/ch1_act1_result.txt
run_until Spiral.Editor.Ch1Act1Recorder.Start /tmp/slice_ch1_rec.log 700 Assets_Raw/Core/_previews/ch1_act1_result.txt
cat Assets_Raw/Core/_previews/ch1_act1_result.txt 2>/dev/null
ls Assets_Raw/Core/_previews/ch1_act1_frames 2>/dev/null | wc -l
echo SLICE_RUN_DONE
