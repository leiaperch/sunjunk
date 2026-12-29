# Assemble un champion, mesure ses appuis et rend les images demandées. sh lancer.sh <nom> <Nom> <vitesse> <repos> <course> <coup> <plans...>
BL="/c/Program Files/Blender Foundation/Blender 5.1/blender.exe"; S="$TMPOUT/$1"; n=$1; mkdir -p $S; rm -f $S/*.png
"$BL" -b -t 2 --factory-startup --python assembler.py -- $n > $S.log 2>&1; grep -E "SANS|CLIP|DEMO|Error|line " $S.log | sed "s/^/$n: /"
"$BL" -b -t 2 --factory-startup $n/$n.blend --python pieds.py -- $2 $3 $4 $5 $6 2>&1 | grep -E "PIEDS|Error|line " | sed "s/^/$n: /"
shift 6; [ -z "$1" ] || "$BL" -b -t 3 --factory-startup $n/$n.blend --python scene.py -- $S 400 400 8 "$@" 2>&1 | grep -E "Error|line "
a=""; i=0; for f in $S/*.png; do a="$a -i $f"; i=$((i+1)); done; ffmpeg -v error -y $a -filter_complex "concat=n=$i:v=1,crop=300:360:50:20,tile=6x2" -frames:v 1 -q:v 3 $S.jpg
