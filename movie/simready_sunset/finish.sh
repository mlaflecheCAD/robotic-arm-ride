#!/bin/bash
# Pull the rendered frames from the Brev box and cut the sunset movie with a lower-third (first 6 s) and a fade.
#   bash finish.sh   -> "6-Axis Robotic Arm Ride - SimReady run at sunset (Isaac Sim).mp4"
set -e
cd "$(dirname "$0")"
mkdir -p frames
rsync -a -e ssh rcsim-l4:sunset/frames/sunset/ frames/
/usr/bin/python3 - <<'EOF'
import os
from PIL import Image, ImageDraw, ImageFont
F = os.environ.get("FONTS_DIR", "fonts") + "/"
fk = ImageFont.truetype(F + "PTCRaleway-Bold.ttf", 28); ft = ImageFont.truetype(F + "PTCRaleway-ExtraBold.ttf", 54); fs = ImageFont.truetype(F + "PTCRaleway-SemiBold.ttf", 28)
k, t, s = "ONSHAPE SIMREADY EXPORT", "6-Axis Robotic Arm Ride", "NVIDIA Isaac Sim 5.1 · GPU PhysX on Brev · full ride program, 240 Hz"
w = int(max(fk.getlength(k), ft.getlength(t), fs.getlength(s))) + 90; h = 178
im = Image.new("RGBA", (1920, 1080), (0, 0, 0, 0)); d = ImageDraw.Draw(im); x0, y0 = 60, 1080 - h - 60
d.rounded_rectangle([x0, y0, x0 + w, y0 + h], 18, fill=(14, 19, 21, 205)); d.rectangle([x0, y0 + 18, x0 + 8, y0 + h - 18], fill=(64, 170, 29, 255))
d.text((x0 + 40, y0 + 20), k, font=fk, fill=(111, 207, 74, 255)); d.text((x0 + 40, y0 + 54), t, font=ft, fill=(255, 255, 255, 255))
d.text((x0 + 40, y0 + 128), s, font=fs, fill=(205, 214, 216, 255)); im.save("lower_third.png")
EOF
N=$(ls frames/main_*.jpg | wc -l | tr -d ' '); D=$(echo "scale=3; $N/30" | bc)
ffmpeg -v error -y -framerate 30 -i frames/main_%05d.jpg -loop 1 -t "$D" -i lower_third.png \
  -filter_complex "[1:v]format=rgba,fade=t=in:st=0.6:d=0.5:alpha=1,fade=t=out:st=6.0:d=0.6:alpha=1[l];[0:v][l]overlay=0:0:shortest=1,fade=t=in:st=0:d=0.6,fade=t=out:st=$(echo "$D-0.8" | bc):d=0.8,format=yuv420p" \
  -c:v libx264 -crf 17 -preset slow -movflags +faststart "6-Axis Robotic Arm Ride - SimReady run at sunset (Isaac Sim).mp4"
echo "frames $N  duration $D s"
