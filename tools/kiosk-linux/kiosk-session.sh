#!/bin/sh
# Sesión de kiosco Magic Mirror: X11 sin escritorio (sin GNOME Shell, que roba los gestos de 3+ dedos y consume RAM).
# La lanza GDM al elegir la sesión "Magic Mirror (kiosco)". Ajustes en ~/mgm/kiosk.env.

MGM="$HOME/mgm"
ROTATE=left            # normal | left | right | inverted   (left/right = vertical)
OUTPUT=eDP-1           # salida de video (xrandr)
TOUCH="ILITEK ILITEK-TP"
ARGS=""                # argumentos extra para el kiosco, p. ej. "-mmStats 10"
[ -f "$MGM/kiosk.env" ] && . "$MGM/kiosk.env"

LOG="$MGM/logs"
mkdir -p "$LOG"
exec >>"$LOG/session.log" 2>&1
echo "=== sesión $(date '+%F %T') rotación=$ROTATE salida=$OUTPUT"

# pantalla siempre encendida
xset s off
xset s noblank
xset -dpms

# vertical; el táctil se mapea a la salida para que siga a la rotación
xrandr --output "$OUTPUT" --rotate "$ROTATE" || xrandr --rotate "$ROTATE"
for id in $(xinput list --id-only "$TOUCH" 2>/dev/null) $(xinput list | sed -n "s/.*$TOUCH.*id=\([0-9]*\).*pointer.*/\1/p"); do
    xinput map-to-output "$id" "$OUTPUT" 2>/dev/null
done

# sin cursor (se ve solo al mover un ratón)
unclutter --timeout 1 --jitter 5 &

# sin gestor de ventanas nadie le da el foco del teclado al kiosco: un vigilante se lo da (y tras cada reinicio)
( while [ ! -f "$MGM/STOP" ]; do
    w=$(xdotool search --class MagicMirror 2>/dev/null | tail -1)
    [ -n "$w" ] && [ "$(xdotool getwindowfocus 2>/dev/null)" != "$w" ] && xdotool windowfocus "$w" 2>/dev/null
    sleep 2
  done ) &

# el kiosco en bucle: si se cierra o se cae, vuelve a abrir
while [ ! -f "$MGM/STOP" ]; do
    [ -f "$MGM/kiosk.env" ] && . "$MGM/kiosk.env"   # releer: ARGS cambia sin reiniciar la sesión
    echo "--- kiosco $(date '+%T') $ARGS"
    "$MGM/kiosk/MagicMirror.x86_64" -screen-fullscreen 1 -logFile "$LOG/player.log" $ARGS
    echo "--- salió con $? $(date '+%T')"
    cp -f "$LOG/player.log" "$LOG/player-prev.log" 2>/dev/null
    sleep 2
done
echo "=== STOP encontrado, fin de la sesión"
