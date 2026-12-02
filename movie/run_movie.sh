#!/bin/bash
# Render the movie in the Isaac Sim 5.1 container. Usage: run_movie.sh [first last] [--pt]
IMG=nvcr.io/nvidia/isaac-sim:5.1.0
cd /home/shadeform/robotic_arm_ride
C=/home/shadeform/docker/isaac-sim
mkdir -p $C/cache/main $C/cache/computecache $C/logs $C/config $C/data $C/pkg
chown -R 1234:1234 $C /home/shadeform/robotic_arm_ride
docker run --rm --gpus all --network=host -u 1234:1234 -e ACCEPT_EULA=Y -e PRIVACY_CONSENT=Y -e PYTHONUNBUFFERED=1 \
  -v $C/cache/main:/isaac-sim/.cache:rw -v $C/cache/computecache:/isaac-sim/.nv/ComputeCache:rw \
  -v $C/logs:/isaac-sim/.nvidia-omniverse/logs:rw -v $C/config:/isaac-sim/.nvidia-omniverse/config:rw \
  -v $C/data:/isaac-sim/.local/share/ov/data:rw -v $C/pkg:/isaac-sim/.local/share/ov/pkg:rw \
  -v /home/shadeform/robotic_arm_ride:/robotic_arm_ride:rw --entrypoint bash $IMG -c "./python.sh -u /robotic_arm_ride/movie/${SCRIPT:-isaac_movie.py} $*" > /home/shadeform/robotic_arm_ride/movie/render.log 2>&1
chown -R shadeform:shadeform /home/shadeform/robotic_arm_ride
echo EXIT $? >> /home/shadeform/robotic_arm_ride/movie/render.log
