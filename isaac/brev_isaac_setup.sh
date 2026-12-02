#!/bin/bash
# Brev boot script: pre-pull the Isaac Sim container so it's ready for the smoke test.
set -x
docker pull nvcr.io/nvidia/isaac-sim:4.5.0 > /tmp/isaac_pull.log 2>&1 && touch /tmp/isaac_pulled
