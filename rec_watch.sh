#!/bin/bash
cd ~/workspace/projects/spiral-horror-coop
while [ $(ps aux | grep -c "[E]ditor/Unity -project") -gt 0 ]; do sleep 5; done
rm -f Assets_Raw/Core/_previews/realism2_result.txt
DISPLAY=:99 ~/workspace/custom-connectors/custom.unity-mcp/bin/run-unity-editor.sh ~/workspace/tools/unity/editors/6000.7.1f1/Editor/Unity -projectPath ~/workspace/projects/spiral-horror-coop -batchmode -executeMethod Spiral.Editor.RealismRecorder3.Start -logFile /tmp/realism3_rec8.log
