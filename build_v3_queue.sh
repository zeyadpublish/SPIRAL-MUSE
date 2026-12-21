#!/bin/bash
cd ~/workspace/projects/spiral-horror-coop
while pgrep -x Unity >/dev/null; do sleep 10; done
sleep 5
rm -rf Builds/Windows
DISPLAY=:99 ~/workspace/custom-connectors/custom.unity-mcp/bin/run-unity-editor.sh ~/workspace/tools/unity/editors/6000.7.1f1/Editor/Unity -projectPath ~/workspace/projects/spiral-horror-coop -batchmode -burst-disable-compilation -executeMethod Spiral.Editor.WindowsBuild.Build -logFile ~/workspace/projects/spiral-horror-coop/winbuild_v3.log
echo "queue build exit:$?" >> ~/workspace/projects/spiral-horror-coop/winbuild_v3.out
