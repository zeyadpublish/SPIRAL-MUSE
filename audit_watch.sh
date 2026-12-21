#!/bin/bash
cd ~/workspace/projects/spiral-horror-coop
while [ $(ps aux | grep -c "[E]ditor/Unity -project") -gt 0 ]; do sleep 5; done
DISPLAY=:99 ~/workspace/custom-connectors/custom.unity-mcp/bin/run-unity-editor.sh ~/workspace/tools/unity/editors/6000.7.1f1/Editor/Unity -projectPath ~/workspace/projects/spiral-horror-coop -batchmode -executeMethod Spiral.Editor.PlaytimeAuditor.AuditBuildScenesMenu -logFile /tmp/audit_v3.log &
APID=$!
for i in $(seq 1 60); do grep -q "Zero-Primitive" /tmp/audit_v3.log 2>/dev/null && break; sleep 10; done
sleep 3; kill $APID 2>/dev/null
echo AUDIT_DONE
