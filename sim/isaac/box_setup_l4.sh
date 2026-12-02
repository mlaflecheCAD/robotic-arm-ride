#!/bin/bash
# One-time L4 box setup (run detached with systemd-run). Log: ~/rcsim/setup.log. Reports driver, disk, RAM, pulls Isaac Sim 5.1.
{
date -u; nvidia-smi --query-gpu=name,driver_version,memory.total --format=csv,noheader; free -g | head -2; df -h / | tail -1
docker --version; docker info 2>/dev/null | grep -i -E "runtime|nvidia" | head -5
time docker pull nvcr.io/nvidia/isaac-sim:5.1.0
echo "PULL EXIT $?"; df -h / | tail -1; date -u
} > /home/ubuntu/rcsim/setup.log 2>&1
