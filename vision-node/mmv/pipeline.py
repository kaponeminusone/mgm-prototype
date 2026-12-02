"""Modelos de visión: pose (+ manos opcional), distancia y zonas."""
import math
import time
from pathlib import Path

import mediapipe as mp
import numpy as np
from mediapipe.tasks import python as mpt
from mediapipe.tasks.python import vision

from .filters import OneEuro

# Zonas (m) con histéresis: entrada al límite, salida al límite +/- HYST
ZONES = [("near", 0.9), ("mid", 1.55), ("pose", 2.4), ("far", 99.0)]
HYST = 0.12
SHOULDER_M = 0.40  # ancho de hombros promedio (biacromial aprox.)


class ZoneTracker:
    def __init__(self):
        self.zone = "none"

    def update(self, dist):
        if dist is None:
            self.zone = "none"
            return self.zone
        order = [z for z, _ in ZONES]
        limits = dict(ZONES)
        if self.zone not in limits:
            self.zone = next(z for z, lim in ZONES if dist < lim)
            return self.zone
        i = order.index(self.zone)
        lower = ZONES[i - 1][1] if i > 0 else 0.0
        upper = limits[self.zone]
        if dist > upper + HYST or dist < lower - HYST:
            self.zone = next(z for z, lim in ZONES if dist < lim)
        return self.zone


class Pipeline:
    def __init__(self, models: Path, pose_model: str = "lite", hfov_deg: float = 43.0):
        VM = vision.RunningMode.VIDEO
        self.pose = vision.PoseLandmarker.create_from_options(vision.PoseLandmarkerOptions(
            base_options=mpt.BaseOptions(model_asset_path=str(models / f"pose_landmarker_{pose_model}.task")),
            running_mode=VM, num_poses=1, min_pose_detection_confidence=0.5,
            min_pose_presence_confidence=0.5, min_tracking_confidence=0.5))
        self.hands = vision.HandLandmarker.create_from_options(vision.HandLandmarkerOptions(
            base_options=mpt.BaseOptions(model_asset_path=str(models / "hand_landmarker.task")),
            running_mode=VM, num_hands=2))
        self.hfov = math.radians(hfov_deg)
        self.filter = OneEuro(min_cutoff=1.5, beta=0.3)
        self.zones = ZoneTracker()
        self.dist_f = None
        self.ts = 0
        self.last_presence = False

    def process(self, rgb: np.ndarray, want_hands: bool) -> dict:
        h, w = rgb.shape[:2]
        self.ts += 33
        img = mp.Image(image_format=mp.ImageFormat.SRGB, data=np.ascontiguousarray(rgb))
        t0 = time.perf_counter()
        res = self.pose.detect_for_video(img, self.ts)
        out = {"t": "vis", "w": w, "h": h, "presence": False, "zone": "none", "dist_m": -1.0,
               "pose": [], "hands": [], "handedness": [], "ev": []}
        if res.pose_landmarks:
            lm = res.pose_landmarks[0]
            arr = np.array([[p.x, p.y, p.z, p.visibility] for p in lm], dtype=np.float32)
            arr[:, :3] = self.filter(arr[:, :3], time.perf_counter())
            out["presence"] = True
            out["pose"] = [round(float(v), 4) for v in arr.flatten()]
            # distancia por ancho de hombros (11, 12)
            f_px = (w / 2) / math.tan(self.hfov / 2)
            sw = math.hypot((arr[11, 0] - arr[12, 0]) * w, (arr[11, 1] - arr[12, 1]) * h)
            if sw > 4:
                d = SHOULDER_M * f_px / sw
                self.dist_f = d if self.dist_f is None else 0.8 * self.dist_f + 0.2 * d
                out["dist_m"] = round(self.dist_f, 2)
        else:
            self.filter.reset()
            self.dist_f = None
        prev_zone = self.zones.zone
        out["zone"] = self.zones.update(self.dist_f if out["presence"] else None)
        if out["presence"] != self.last_presence:
            out["ev"].append("presence.enter" if out["presence"] else "presence.exit")
            self.last_presence = out["presence"]
        if out["zone"] != prev_zone:
            out["ev"].append(f"zone.{out['zone']}")
        if want_hands and out["presence"]:
            hr = self.hands.detect_for_video(img, self.ts)
            for hand, cat in zip(hr.hand_landmarks, hr.handedness):
                out["hands"].extend(round(float(v), 4) for p in hand for v in (p.x, p.y, p.z))
                out["handedness"].append(cat[0].category_name)
        out["pm"] = round((time.perf_counter() - t0) * 1000, 1)
        return out
