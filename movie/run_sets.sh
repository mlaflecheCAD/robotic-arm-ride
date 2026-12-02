#!/bin/bash
# run_sets.sh "set:first:last" ...   (first/last optional) -> runs isaac_movie2.py per set, logs to movie/sets.log
L=/home/shadeform/robotic_arm_ride/movie/sets.log; : > $L
for a in "$@"; do
  IFS=: read s f l <<< "$a"
  SCRIPT=isaac_movie2.py /home/shadeform/robotic_arm_ride/movie/run_movie.sh camsets/$s.json $f $l
  grep -E "\[movie\] DONE|Traceback|Error:" /home/shadeform/robotic_arm_ride/movie/render.log | tail -2 >> $L
done
echo ALLDONE >> $L
