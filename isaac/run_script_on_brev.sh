#!/bin/bash
# Run on the Brev box from ~/robotic_arm_ride. Isaac Sim 5.x containers run as uid 1234 (isaac-sim): host dirs are handed to it.
set -e
IMG=${IMG:-nvcr.io/nvidia/isaac-sim:5.1.0}
cd "$(dirname "$0")"
C=~/docker/isaac-sim
mkdir -p $C/cache/main $C/cache/computecache $C/logs $C/config $C/data $C/pkg
sudo chown -R 1234:1234 $C "$PWD"
docker run --rm --gpus all --network=host -u 1234:1234 -e ACCEPT_EULA=Y -e PRIVACY_CONSENT=Y \
  -v $C/cache/main:/isaac-sim/.cache:rw -v $C/cache/computecache:/isaac-sim/.nv/ComputeCache:rw \
  -v $C/logs:/isaac-sim/.nvidia-omniverse/logs:rw -v $C/config:/isaac-sim/.nvidia-omniverse/config:rw \
  -v $C/data:/isaac-sim/.local/share/ov/data:rw -v $C/pkg:/isaac-sim/.local/share/ov/pkg:rw \
  -v "$PWD":/robotic_arm_ride:rw --entrypoint bash "$IMG" -c "./python.sh /robotic_arm_ride/${SCRIPT:-isaac_ride_test.py} $*"
sudo chown -R "$(id -u):$(id -g)" "$PWD"
