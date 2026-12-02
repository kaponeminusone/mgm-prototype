"""Benchmark de modelos MediaPipe en este equipo (sin cámara).

Uso:  uv run python tools/bench.py [ruta_imagen] [--frames 120]

Usa una imagen fija repetida en modo VIDEO (con seguimiento entre cuadros,
como ocurre con video real). Mide milisegundos por cuadro por modelo y en
una combinación típica del espejo (pose + segmentación) a la resolución que
enviaría el kiosco (320x568 vertical).
"""
import argparse
import statistics
import time
from pathlib import Path

import cv2
import mediapipe as mp
from mediapipe.tasks import python as mpt
from mediapipe.tasks.python import vision

ROOT = Path(__file__).resolve().parents[1]
MODELS = ROOT / "models"


def load_frame(path: str | None, w: int, h: int):
    if path:
        img = cv2.imread(path)
        if img is None:
            raise SystemExit(f"No se pudo leer {path}")
    else:
        img = cv2.imread(str(ROOT / "samples" / "person.jpg"))
        if img is None:
            raise SystemExit("Falta samples/person.jpg; pasa una imagen como argumento.")
    # recorte vertical 9:16 centrado y escalado al tamaño que enviaría el kiosco
    ih, iw = img.shape[:2]
    target_ratio = w / h
    if iw / ih > target_ratio:
        nw = int(ih * target_ratio)
        x0 = (iw - nw) // 2
        img = img[:, x0:x0 + nw]
    else:
        nh = int(iw / target_ratio)
        y0 = (ih - nh) // 2
        img = img[y0:y0 + nh]
    img = cv2.resize(img, (w, h), interpolation=cv2.INTER_AREA)
    rgb = cv2.cvtColor(img, cv2.COLOR_BGR2RGB)
    return mp.Image(image_format=mp.ImageFormat.SRGB, data=rgb)


def base(model: str, gpu: bool = False):
    delegate = mpt.BaseOptions.Delegate.GPU if gpu else mpt.BaseOptions.Delegate.CPU
    return mpt.BaseOptions(model_asset_path=str(MODELS / model), delegate=delegate)


def make(name: str):
    VM = vision.RunningMode.VIDEO
    if name == "pose_lite":
        return vision.PoseLandmarker.create_from_options(vision.PoseLandmarkerOptions(
            base_options=base("pose_landmarker_lite.task"), running_mode=VM, num_poses=1))
    if name == "pose_full":
        return vision.PoseLandmarker.create_from_options(vision.PoseLandmarkerOptions(
            base_options=base("pose_landmarker_full.task"), running_mode=VM, num_poses=1))
    if name == "pose_lite_x4":
        return vision.PoseLandmarker.create_from_options(vision.PoseLandmarkerOptions(
            base_options=base("pose_landmarker_lite.task"), running_mode=VM, num_poses=4))
    if name == "hands":
        return vision.HandLandmarker.create_from_options(vision.HandLandmarkerOptions(
            base_options=base("hand_landmarker.task"), running_mode=VM, num_hands=2))
    if name == "face":
        return vision.FaceLandmarker.create_from_options(vision.FaceLandmarkerOptions(
            base_options=base("face_landmarker.task"), running_mode=VM, num_faces=1,
            output_facial_transformation_matrixes=True))
    if name == "selfie_seg":
        return vision.ImageSegmenter.create_from_options(vision.ImageSegmenterOptions(
            base_options=base("selfie_segmenter.tflite"), running_mode=VM,
            output_confidence_masks=True, output_category_mask=False))
    if name == "multiclass_seg":
        return vision.ImageSegmenter.create_from_options(vision.ImageSegmenterOptions(
            base_options=base("selfie_multiclass_256x256.tflite"), running_mode=VM,
            output_confidence_masks=False, output_category_mask=True))
    raise ValueError(name)


def run(task, img, frames: int):
    fn = getattr(task, "detect_for_video", None) or getattr(task, "segment_for_video")
    times = []
    ts = 0
    for i in range(frames + 10):
        t0 = time.perf_counter()
        fn(img, ts)
        dt = (time.perf_counter() - t0) * 1000
        ts += 33
        if i >= 10:  # descartar calentamiento
            times.append(dt)
    times.sort()
    return statistics.mean(times), times[int(len(times) * 0.95) - 1]


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("image", nargs="?")
    ap.add_argument("--frames", type=int, default=120)
    ap.add_argument("--w", type=int, default=320)
    ap.add_argument("--h", type=int, default=568)
    a = ap.parse_args()
    img = load_frame(a.image, a.w, a.h)
    print(f"Imagen {a.w}x{a.h}, {a.frames} cuadros por modelo (CPU)\n")
    print(f"{'modelo':<16}{'media ms':>10}{'p95 ms':>10}{'fps max':>10}")
    results = {}
    for name in ["pose_lite", "pose_full", "pose_lite_x4", "hands", "face", "selfie_seg", "multiclass_seg"]:
        try:
            task = make(name)
        except Exception as e:  # modelo no descargado u opción no soportada
            print(f"{name:<16}  omitido: {e}")
            continue
        mean, p95 = run(task, img, a.frames)
        task.close()
        results[name] = mean
        print(f"{name:<16}{mean:>10.1f}{p95:>10.1f}{1000 / mean:>10.0f}")
    combo = [k for k in ("pose_lite", "selfie_seg") if k in results]
    if len(combo) == 2:
        total = sum(results[k] for k in combo)
        print(f"\nCombinación espejo (pose_lite + selfie_seg, en serie): {total:.1f} ms -> {1000 / total:.0f} fps")


if __name__ == "__main__":
    main()
