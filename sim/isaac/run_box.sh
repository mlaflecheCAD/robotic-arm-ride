#!/bin/bash
# Runs ON the Brev box from ~/rcsim (copied with scp). Launch detached so ssh does not hang:
#   ssh <inst> 'sudo systemd-run --unit=rcsim-<mode> --no-block /home/ubuntu/rcsim/run_box.sh <mode> [args]'
# mode: physics | stills | frames. Log: ~/rcsim/<mode>.log, last lines "... COMPLETE|FAILED" then "EXIT <code>".
# Isaac Sim 5.x containers run as uid 1234; PYTHONUNBUFFERED so prints survive Kit's hard exit.
set -u
MODE=$1; shift
IMG=${IMG:-nvcr.io/nvidia/isaac-sim:5.1.0}
W=/home/ubuntu/rcsim; C=/home/ubuntu/docker/isaac-sim
mkdir -p $C/cache/main $C/cache/computecache $C/logs $C/config $C/data $C/pkg "$W/out"
chown -R 1234:1234 $C "$W"
S="ride_isaac.py"
{
date -u; nvidia-smi --query-gpu=name,driver_version,memory.total --format=csv,noheader
docker run --rm --gpus all --network=host -u 1234:1234 -e ACCEPT_EULA=Y -e PRIVACY_CONSENT=Y -e PYTHONUNBUFFERED=1 \
  -v $C/cache/main:/isaac-sim/.cache:rw -v $C/cache/computecache:/isaac-sim/.nv/ComputeCache:rw \
  -v $C/logs:/isaac-sim/.nvidia-omniverse/logs:rw -v $C/config:/isaac-sim/.nvidia-omniverse/config:rw \
  -v $C/data:/isaac-sim/.local/share/ov/data:rw -v $C/pkg:/isaac-sim/.local/share/ov/pkg:rw \
  -v "$W":/work:rw --entrypoint bash "$IMG" -c "/isaac-sim/python.sh -u /work/$S --headless $*"
echo "EXIT $?"; date -u
} > "$W/$MODE.log" 2>&1
chown -R ubuntu:ubuntu "$W"
