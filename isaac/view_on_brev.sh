#!/bin/bash
# Start the Isaac Sim livestream on the Brev box (WebRTC, ports 49100/tcp + 47998/udp on the host network).
IMG=${IMG:-nvcr.io/nvidia/isaac-sim:5.1.0}
cd "$(dirname "$0")"
C=~/docker/isaac-sim
mkdir -p $C/cache/main $C/cache/computecache $C/logs $C/config $C/data $C/pkg
sudo chown -R 1234:1234 $C "$PWD"
docker rm -f robotic_arm_ride-view >/dev/null 2>&1
docker run -d --name robotic_arm_ride-view --gpus all --network=host -u 1234:1234 -e ACCEPT_EULA=Y -e PRIVACY_CONSENT=Y -e PUBLIC_EP=${PUBLIC_EP:-127.0.0.1} \
  -v $C/cache/main:/isaac-sim/.cache:rw -v $C/cache/computecache:/isaac-sim/.nv/ComputeCache:rw \
  -v $C/logs:/isaac-sim/.nvidia-omniverse/logs:rw -v $C/config:/isaac-sim/.nvidia-omniverse/config:rw \
  -v $C/data:/isaac-sim/.local/share/ov/data:rw -v $C/pkg:/isaac-sim/.local/share/ov/pkg:rw \
  -v "$PWD":/robotic_arm_ride:rw --entrypoint bash "$IMG" -c "./python.sh /robotic_arm_ride/isaac_view.py"
echo "started container robotic_arm_ride-view; logs: docker logs -f robotic_arm_ride-view"
