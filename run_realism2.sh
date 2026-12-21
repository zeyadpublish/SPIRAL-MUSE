#!/bin/bash
cd ~/workspace/projects/spiral-horror-coop
DISPLAY=:99 ~/workspace/custom-connectors/custom.unity-mcp/bin/run-unity-editor.sh ~/workspace/tools/unity/editors/6000.7.1f1/Editor/Unity -projectPath ~/workspace/projects/spiral-horror-coop -batchmode -executeMethod Spiral.Editor.RealismFix2Builder.Run -logFile /tmp/realism2_build3.log &
BPID=$!
for i in $(seq 1 60); do grep -q "Build complete" /tmp/realism2_build3.log 2>/dev/null && break; sleep 10; done
sleep 5; kill $BPID 2>/dev/null; sleep 4
rm -f Assets_Raw/Core/_previews/realism2_result.txt
DISPLAY=:99 ~/workspace/custom-connectors/custom.unity-mcp/bin/run-unity-editor.sh ~/workspace/tools/unity/editors/6000.7.1f1/Editor/Unity -projectPath ~/workspace/projects/spiral-horror-coop -batchmode -executeMethod Spiral.Editor.RealismRecorder3.Start -logFile /tmp/realism3_rec3.log &
RPID=$!
for i in $(seq 1 120); do [ -f Assets_Raw/Core/_previews/realism2_result.txt ] && break; sleep 10; done
sleep 3; kill $RPID 2>/dev/null
echo CHAIN_DONE
