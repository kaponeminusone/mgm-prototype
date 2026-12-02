#!/bin/sh
# Cambia la sesión de inicio automático y reinicia GDM.
#   sudo kiosk-mode on    -> arranca en "Magic Mirror (kiosco)"
#   sudo kiosk-mode off   -> arranca en GNOME (escritorio normal)
#   kiosk-mode status
# Instalado como /usr/local/bin/kiosk-mode (con enlaces kiosk-on / kiosk-off).
set -e
USER_NAME=mgm
CONF=/var/lib/AccountsService/users/$USER_NAME

mode="$1"
case "$(basename "$0")" in kiosk-on) mode=on ;; kiosk-off) mode=off ;; esac

case "$mode" in
    on)  session=mgm-kiosk ;;
    off) session=gnome ;;
    status)
        uid=$(id -u "$USER_NAME")
        busctl get-property org.freedesktop.Accounts "/org/freedesktop/Accounts/User$uid" org.freedesktop.Accounts.User XSession
        loginctl list-sessions --no-legend | grep seat0 || true
        exit 0 ;;
    *) echo "uso: kiosk-mode on|off|status"; exit 1 ;;
esac

[ "$(id -u)" = 0 ] || { echo "necesita sudo"; exit 1; }
rm -f /home/$USER_NAME/mgm/STOP
# accounts-daemon guarda la sesión en memoria: hay que pedírselo por D-Bus (editar el archivo no basta)
uid=$(id -u "$USER_NAME")
for m in SetSession SetXSession; do
    busctl call org.freedesktop.Accounts "/org/freedesktop/Accounts/User$uid" org.freedesktop.Accounts.User "$m" s "$session"
done
echo "sesión de inicio: $session · reiniciando GDM…"
systemctl restart gdm3 2>/dev/null || systemctl restart gdm
