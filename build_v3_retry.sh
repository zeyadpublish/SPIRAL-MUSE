#!/bin/bash
cd ~/workspace/projects/spiral-horror-coop
for a in $(seq 1 60); do
  if pgrep -x Unity >/dev/null; then sleep 15; continue; fi
  rm -rf Builds/Windows
  DISPLAY=:99 ~/workspace/custom-connectors/custom.unity-mcp/bin/run-unity-editor.sh ~/workspace/tools/unity/editors/6000.7.1f1/Editor/Unity -projectPath ~/workspace/projects/spiral-horror-coop -batchmode -burst-disable-compilation -executeMethod Spiral.Editor.WindowsBuild.Build -logFile ~/workspace/projects/spiral-horror-coop/winbuild_v3.log
  if grep -qa "WINDOWS_BUILD result=Succeeded" winbuild_v3.log; then echo BUILD_OK >> winbuild_v3.out; exit 0; fi
  if grep -qa "WINDOWS_BUILD result=Failed" winbuild_v3.log; then echo BUILD_FAILED >> winbuild_v3.out; exit 1; fi
  sleep 10
done
echo BUILD_TIMEOUT >> winbuild_v3.out
