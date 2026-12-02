#!/bin/bash
# ON the Brev box: render the sunset movie of the SimReady run. W=/home/ubuntu/sunset mounted at /work.
#   sudo systemd-run --unit=sunset-render --no-block /home/ubuntu/sunset/run_render.sh [first last]
set -u
IMG=nvcr.io/nvidia/isaac-sim:5.1.0; W=/home/ubuntu/sunset; C=/home/ubuntu/docker/isaac-sim
mkdir -p $W/frames $C/cache/main $C/cache/computecache $C/logs $C/config $C/data $C/pkg; chown -R 1234:1234 $C "$W"   # create first: docker would make them root-owned and Isaac then cannot write its texture cache (segfault)
{
date -u
docker run --rm --gpus all --network=host -u 1234:1234 -e ACCEPT_EULA=Y -e PRIVACY_CONSENT=Y -e PYTHONUNBUFFERED=1 \
  -v $C/cache/main:/isaac-sim/.cache:rw -v $C/cache/computecache:/isaac-sim/.nv/ComputeCache:rw \
  -v $C/logs:/isaac-sim/.nvidia-omniverse/logs:rw -v $C/config:/isaac-sim/.nvidia-omniverse/config:rw \
  -v $C/data:/isaac-sim/.local/share/ov/data:rw -v $C/pkg:/isaac-sim/.local/share/ov/pkg:rw \
  -v "$W":/work:rw --entrypoint bash "$IMG" -c "/isaac-sim/python.sh -u /work/render_sunset.py camsets/sunset.json $*"
echo "EXIT $?"; date -u
} > "$W/render.log" 2>&1
chown -R ubuntu:ubuntu "$W"
