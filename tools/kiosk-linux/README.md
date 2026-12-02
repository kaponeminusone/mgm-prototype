# Sesión de kiosco en Linux (HP, Debian 13)

Una sesión X11 sin escritorio para el kiosco. GNOME Shell toma los gestos de 3 dedos o más y consume RAM, por eso no se usa. GDM entra solo a esta sesión al encender.

| Archivo | Va en el HP |
|---|---|
| `kiosk-session.sh` | `~/mgm/kiosk-session.sh`: pantalla siempre encendida, rotación, táctil mapeado, sin cursor y kiosco en bucle |
| `kiosk.env` | `~/mgm/kiosk.env`: rotación (`left`/`right`), salida, táctil y argumentos extra |
| `mgm-kiosk.desktop` | `/usr/share/xsessions/`: aparece como "Magic Mirror (kiosco)" en GDM |
| `kiosk-mode.sh` | `/usr/local/bin/kiosk-mode`, con los enlaces `kiosk-on` y `kiosk-off` |

La build va en `~/mgm/kiosk/`. La configuración de cámara y nodo está en `~/mgm/kiosk/kiosk.json`. La webcam del HP llega solo a 640×480.

## Uso (por SSH: `ssh mgm@192.168.40.46`)

```sh
sudo kiosk-on        # arrancar en modo kiosco (reinicia GDM)
sudo kiosk-off       # volver al escritorio GNOME
kiosk-mode status
pkill -x MagicMirror.x86       # reinicia el kiosco (el bucle lo vuelve a abrir)
touch ~/mgm/STOP               # detener el bucle (borrar el archivo para reanudar)
tail -f ~/mgm/logs/player.log  # log del kiosco; con ARGS="-mmStats 10" muestra fps cada 10 s
```

Sin red, entrar a una terminal con `Ctrl+Alt+F3` y ejecutar `sudo kiosk-off`.

## Nodo de visión detrás de NAT

Si el PC del nodo sale a la red por un módem USB o algo similar, las difusiones no llegan al kiosco. En ese caso hay que darle la IP del kiosco al nodo:

```powershell
cd vision-node; uv run python -m mmv.server --kiosk 192.168.40.46
```

El nodo saluda directo al kiosco desde el puerto 47801, y el kiosco responde desde el 47800, así el NAT deja pasar los cuadros.
