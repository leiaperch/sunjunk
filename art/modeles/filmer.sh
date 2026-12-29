# Filme la démo d'un champion, vue proche au-dessus et vue du jeu dessous. TMPOUT=<dossier> sh filmer.sh <nom> <début> <fin>
# Basse priorité, deux fils ; les images déjà rendues avec le .blend actuel sont gardées.
BL="/c/Program Files/Blender Foundation/Blender 5.1/blender.exe"; n=$1; a=$2; z=$3; S="$TMPOUT/film-$n"; export FILS=2
mkdir -p "$S"; [ "$n/$n.blend" -nt "$S/debut" ] && rm -f "$S"/*.png; touch "$S/debut"
[ -f "$S/action-$(printf %04d $z).png" ] || nice -n 19 "$BL" -b -t 2 --factory-startup $n/$n.blend --python scene.py -- "$S" 720 720 16 action:$a-$z > "$S.log" 2>&1
[ -f "$S/jeu-$(printf %04d $z).png" ] || nice -n 19 "$BL" -b -t 2 --factory-startup $n/$n.blend --python scene.py -- "$S" 720 360 16 jeu:$a-$z >> "$S.log" 2>&1
grep -E "Error|line " "$S.log" | grep -v "Info"
ffmpeg -v error -y -framerate 30 -start_number $a -i "$S/action-%04d.png" -framerate 30 -start_number $a -i "$S/jeu-%04d.png" -filter_complex "[0][1]vstack,format=yuv420p" -c:v libx264 -crf 18 "$S/une.mp4" &&
ffmpeg -v error -y -stream_loop 1 -i "$S/une.mp4" -c copy -movflags +faststart $n/$n-mouvement.mp4 && ffprobe -v error -show_entries stream=nb_frames,duration -of csv=p=0 $n/$n-mouvement.mp4 | sed "s/^/$n: /"
