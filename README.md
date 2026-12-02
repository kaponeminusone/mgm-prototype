# Magic Mirror · prototipo

Espejo interactivo con realidad aumentada para el Centro Histórico de Cartagena (trabajo de grado).

| Carpeta | Qué es |
|---|---|
| `kiosk-unity/` | Kiosco en Unity 6.3 LTS (URP). Corre en el portátil del kiosco (Linux) o en Windows para desarrollar. |
| `vision-node/` | Nodo de visión en Python + MediaPipe. Corre en el Pavilion o en cualquier PC de la red. |
| `docs/` | Planes (HTML/PDF) y el [journal](docs/journal/index.html) del avance. |

## Correr en el Pavilion (desarrollo)

```powershell
# 1. Nodo de visión
cd vision-node
uv sync
uv run python -m mmv.server            # --pose full  --hands  --show

# 2. Kiosco (build de Windows), ventana vertical
kiosk-unity\Builds\Win\MagicMirror.exe -screen-fullscreen 0 -screen-width 540 -screen-height 960
#   -mmImage <ruta>   usar una imagen en vez de la webcam
#   -mmNode <ip>      IP fija del nodo (por defecto se descubre solo)
```

Teclas del kiosco: `F1` HUD · `F3` franja de alcance · `P` perfil de pantalla · `K` esqueleto · `H` manos · `M` espejo · `R` rotar cámara · `Esc` salir.

La configuración está en `kiosk.json` (junto al ejecutable, o la de `StreamingAssets`).

## Compilar

```powershell
$u = "C:\Program Files\Unity\Hub\Editor\6000.3.29f1\Editor\Unity.exe"
& $u -batchmode -quit -projectPath kiosk-unity -executeMethod MM.EditorTools.ProjectConfigure.BuildWindows
& $u -batchmode -quit -projectPath kiosk-unity -buildTarget Linux64 -executeMethod MM.EditorTools.ProjectConfigure.BuildLinuxPlayer
```

## Probar el nodo sin Unity

```powershell
cd vision-node
uv run python -m mmv.server
uv run python tools/test_client.py     # en otra terminal
uv run python tools/bench.py           # benchmark de modelos
```
