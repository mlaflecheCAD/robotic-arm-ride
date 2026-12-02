#!/bin/bash
# Swap Ubuntu's compute-only 595-server driver for the full 580-server-open driver (GL/Vulkan libs that Isaac Sim's RTX renderer needs).
{
date -u
export DEBIAN_FRONTEND=noninteractive
apt-get remove -y --purge nvidia-fabricmanager-595 libnvidia-nscq-595 || true
apt-get install -y nvidia-driver-580-server-open linux-modules-nvidia-580-server-open-gcp libvulkan1
echo "APT EXIT $?"
dpkg -l | grep -E "nvidia-(driver|utils|kernel)|libnvidia-gl|linux-modules-nvidia" | awk '{print $2, $3}'
date -u
} > /home/ubuntu/rcsim/driver.log 2>&1
