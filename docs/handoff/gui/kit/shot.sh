#!/bin/bash
# usage: shot.sh OUT.png [client args...]   e.g. shot.sh /tmp/a.png --start gentry --demo --advance 12 --tab firm
export PATH=$HOME/.dotnet:$PATH DOTNET_ROOT=$HOME/.dotnet
out="$1"; shift
G=$HOME/godot/Godot_v4.8-stable_mono_linux_x86_64/Godot_v4.8-stable_mono_linux.x86_64
cd /home/user/ir-guild/client
timeout 240 xvfb-run -a -s "-screen 0 1920x1080x24" "$G" --audio-driver Dummy --resolution 1920x1080 --path . -- "$@" --screenshot "$out" 2>&1 | grep -iE "error|exception" | grep -v "^\s*at " | head -5
ls -la "$out" 2>/dev/null || echo "NO SHOT"
