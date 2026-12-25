import math
import os
import numpy as np

from build_builder import ObjMeshBuilder
from build_textures import create_soldier_textures

def generate_soldier_obj():
    # First generate textures
    create_soldier_textures()

    b = ObjMeshBuilder()

    # UV Mapping Coordinates
    UV_CAMO    = (0.02, 0.52, 0.48, 0.98) # Camo uniform (sleeves, pants)
    UV_VEST    = (0.52, 0.52, 0.98, 0.98) # Tactical vest, plate carrier, molle
    UV_GUN     = (0.02, 0.02, 0.48, 0.48) # M4 rifle steel, barrel, receiver
    UV_GEAR    = (0.52, 0.02, 0.73, 0.48) # Boots, kneepads, holster, gloves, helmet rim
    UV_LENS    = (0.76, 0.06, 0.98, 0.24) # Glowing red circular NVG lenses
    UV_BEACON  = (0.76, 0.26, 0.98, 0.44) # Glowing red shoulder beacons
    UV_RETICLE = (0.82, 0.40, 0.94, 0.49) # EOTech red reticle

    # =========================================================================
    # 1. HEAD, BALACLAVA, PASGT HELMET & DUAL CIRCULAR GLOWING RED LENSES
    # =========================================================================
    # Neck
    b.add_cylinder((0, 1.40, 0.03), (0, 1.52, 0.05), 0.078, 0.082, 14, UV_VEST)

    # Balaclava Head (Oval/Cranium)
    b.add_sphere((0, 1.62, 0.06), (0.108, 0.128, 0.118), 16, 20, UV_VEST)

    # Lower Jaw / Chin contour
    b.add_box((0, 1.54, 0.11), (0.13, 0.09, 0.11), UV_VEST, rot_deg=(12, 0, 0))

    # Tactical Respirator / Filter unit on mouth
    b.add_cylinder((0, 1.53, 0.13), (0, 1.53, 0.19), 0.046, 0.042, 14, UV_GEAR)

    # Ballistic PASGT Helmet Dome (Curved over cranium)
    b.add_sphere((0, 1.65, 0.055), (0.138, 0.118, 0.146), 14, 20, UV_GEAR, hemi_only=True)

    # Helmet Brim & Ear Flares
    b.add_box((0, 1.64, 0.07), (0.28, 0.038, 0.30), UV_GEAR)
    # Ear Cups (Headset under helmet)
    b.add_cylinder((-0.125, 1.62, 0.05), (-0.145, 1.62, 0.05), 0.045, 0.045, 12, UV_GEAR)
    b.add_cylinder((0.125, 1.62, 0.05), (0.145, 1.62, 0.05), 0.045, 0.045, 12, UV_GEAR)
    # Chinstrap under chin
    b.add_cylinder((-0.11, 1.60, 0.05), (0, 1.51, 0.09), 0.010, 0.010, 8, UV_GEAR, capped=False)
    b.add_cylinder((0.11, 1.60, 0.05), (0, 1.51, 0.09), 0.010, 0.010, 8, UV_GEAR, capped=False)

    # DUAL CIRCULAR GLOWING RED NIGHT-VISION LENSES (Image 3 Signature!)
    # Left Lens: Bezel + Red Core
    b.add_cylinder((-0.046, 1.63, 0.155), (-0.046, 1.63, 0.215), 0.036, 0.035, 16, UV_GEAR, capped=False)
    # Glowing Lens Face
    b.add_cylinder((-0.046, 1.63, 0.210), (-0.046, 1.63, 0.216), 0.032, 0.032, 16, UV_LENS, capped=True)

    # Right Lens: Bezel + Red Core
    b.add_cylinder((0.046, 1.63, 0.155), (0.046, 1.63, 0.215), 0.036, 0.035, 16, UV_GEAR, capped=False)
    # Glowing Lens Face
    b.add_cylinder((0.046, 1.63, 0.210), (0.046, 1.63, 0.216), 0.032, 0.032, 16, UV_LENS, capped=True)

    # NVG Bridge and Helmet Mount Shroud
    b.add_box((0, 1.63, 0.18), (0.048, 0.024, 0.05), UV_GEAR)
    b.add_box((0, 1.68, 0.165), (0.052, 0.048, 0.035), UV_GEAR)

    # =========================================================================
    # 2. TORSO, PLATE CARRIER VEST, MOLLE POUCHES & SHOULDER BEACONS
    # =========================================================================
    # Inner Combat BDU Shirt
    b.add_box((0, 1.15, 0.02), (0.42, 0.50, 0.25), UV_CAMO, rot_deg=(7, 0, 0))

    # Heavy Plate Carrier Front Armor Plate
    b.add_box((0, 1.18, 0.11), (0.40, 0.44, 0.12), UV_VEST, rot_deg=(7, 0, 0))

    # Heavy Plate Carrier Back Armor Plate
    b.add_box((0, 1.18, -0.08), (0.39, 0.44, 0.09), UV_VEST, rot_deg=(7, 0, 0))

    # Side Cummerbund Straps
    b.add_box((-0.20, 1.14, 0.02), (0.04, 0.26, 0.22), UV_VEST)
    b.add_box((0.20, 1.14, 0.02), (0.04, 0.26, 0.22), UV_VEST)

    # 3x STANAG 5.56 Ammo Pouches Across Stomach
    for px in [-0.12, 0.0, 0.12]:
        b.add_box((px, 1.02, 0.18), (0.095, 0.15, 0.065), UV_VEST, rot_deg=(7, 0, 0))
        # Pouch Flap
        b.add_box((px, 1.09, 0.185), (0.10, 0.035, 0.07), UV_GEAR, rot_deg=(7, 0, 0))

    # Tactical Duty Belt around waist
    b.add_box((0, 0.90, 0.02), (0.43, 0.09, 0.28), UV_GEAR)
    # Tactical Belt Buckle
    b.add_box((0, 0.90, 0.165), (0.07, 0.06, 0.02), UV_GUN)

    # Glowing Red Shoulder Squad Beacon LEDs (Image 3)
    b.add_box((-0.25, 1.39, 0.03), (0.045, 0.035, 0.06), UV_BEACON)
    b.add_box((0.25, 1.39, 0.03), (0.045, 0.035, 0.06), UV_BEACON)

    # =========================================================================
    # 3. TWO-HANDED RIFLE FIRING STANCE ARMS & TACTICAL GLOVED HANDS
    # =========================================================================
    # --- RIGHT ARM (Trigger Hand & Grip) ---
    # Deltoid / Shoulder Pad
    b.add_sphere((0.25, 1.36, 0.04), 0.082, 12, 14, UV_CAMO)
    # Upper Arm / Bicep
    b.add_cylinder((0.25, 1.36, 0.04), (0.22, 1.18, 0.22), 0.066, 0.058, 12, UV_CAMO)
    # Elbow
    b.add_sphere((0.22, 1.18, 0.22), 0.058, 10, 12, UV_CAMO)
    # Forearm
    b.add_cylinder((0.22, 1.18, 0.22), (0.11, 1.16, 0.40), 0.056, 0.048, 12, UV_CAMO)
    # Gloved Right Hand (Gripping pistol grip & trigger)
    b.add_box((0.10, 1.16, 0.44), (0.07, 0.075, 0.10), UV_GEAR, rot_deg=(-18, 0, 0))

    # --- LEFT ARM (Support Hand Under Handguard) ---
    # Deltoid / Shoulder Pad
    b.add_sphere((-0.25, 1.36, 0.04), 0.082, 12, 14, UV_CAMO)
    # Upper Arm / Bicep
    b.add_cylinder((-0.25, 1.36, 0.04), (-0.21, 1.16, 0.24), 0.066, 0.058, 12, UV_CAMO)
    # Elbow
    b.add_sphere((-0.21, 1.16, 0.24), 0.058, 10, 12, UV_CAMO)
    # Forearm (reaching across chest)
    b.add_cylinder((-0.21, 1.16, 0.24), (0.03, 1.16, 0.52), 0.056, 0.048, 12, UV_CAMO)
    # Gloved Left Hand (Cupping handguard from below)
    b.add_box((0.05, 1.16, 0.58), (0.075, 0.068, 0.095), UV_GEAR, rot_deg=(12, 15, 0))

    # =========================================================================
    # 4. TACTICAL M4 ASSAULT RIFLE (HELD AT CHEST HEIGHT: Y = 1.21m)
    # =========================================================================
    # Telescoping Crane Stock (Tucked against chest/bicep)
    b.add_box((0.09, 1.22, 0.24), (0.046, 0.115, 0.16), UV_GUN)
    # Buffer Tube
    b.add_cylinder((0.09, 1.21, 0.24), (0.09, 1.21, 0.36), 0.016, 0.016, 10, UV_GUN)
    # Receiver (Upper & Lower)
    b.add_box((0.09, 1.21, 0.46), (0.050, 0.082, 0.22), UV_GUN)
    # Pistol Grip (Held by right hand)
    b.add_box((0.09, 1.12, 0.41), (0.036, 0.12, 0.055), UV_GUN, rot_deg=(-22, 0, 0))
    # Curved 30-round STANAG Magazine
    b.add_box((0.09, 1.09, 0.50), (0.034, 0.17, 0.075), UV_GUN, rot_deg=(15, 0, 0))

    # Picatinny Top Rail
    b.add_box((0.09, 1.258, 0.54), (0.036, 0.016, 0.44), UV_GUN)

    # EOTech Holographic Weapon Sight
    b.add_box((0.09, 1.295, 0.46), (0.046, 0.060, 0.092), UV_GUN)
    # Red Holographic Reticle inside optic hood
    b.add_cylinder((0.09, 1.295, 0.43), (0.09, 1.295, 0.49), 0.018, 0.018, 12, UV_RETICLE, capped=True)

    # Quad-Rail Handguard (Supported by left hand)
    b.add_box((0.09, 1.21, 0.68), (0.056, 0.065, 0.24), UV_GUN)

    # PEQ-15 Tactical Laser / Illuminator module on front rail
    b.add_box((0.125, 1.22, 0.68), (0.024, 0.026, 0.07), UV_GEAR)
    # Red laser emitter dot
    b.add_cylinder((0.125, 1.22, 0.71), (0.125, 1.22, 0.72), 0.008, 0.008, 8, UV_LENS)

    # Steel Barrel
    b.add_cylinder((0.09, 1.21, 0.78), (0.09, 1.21, 1.02), 0.013, 0.013, 12, UV_GUN)
    # Front Sight Post / Gas Block
    b.add_box((0.09, 1.238, 0.92), (0.024, 0.055, 0.035), UV_GUN)
    # Birdcage Flash Hider / Muzzle Brake
    b.add_cylinder((0.09, 1.21, 1.02), (0.09, 1.21, 1.065), 0.019, 0.019, 12, UV_GUN)

    # =========================================================================
    # 5. PELVIS, COMBAT CARGO PANTS, HARD-SHELL KNEEPADS, HOLSTER & BOOTS
    # =========================================================================
    # Pelvis / Groin
    b.add_box((0, 0.83, 0.01), (0.36, 0.18, 0.23), UV_CAMO)

    # --- RIGHT LEG (Forward Stride) ---
    # Thigh (Angled forward into combat run)
    b.add_cylinder((0.13, 0.77, 0.03), (0.16, 0.48, 0.16), 0.086, 0.070, 14, UV_CAMO)
    # Thigh Cargo Pocket
    b.add_box((0.22, 0.63, 0.09), (0.05, 0.14, 0.11), UV_CAMO, rot_deg=(16, 0, 0))
    # Drop-Leg Molded Tactical Holster (Image 3)
    b.add_box((0.24, 0.68, 0.11), (0.06, 0.17, 0.095), UV_GEAR, rot_deg=(16, 0, 0))
    # Pistol Grip in Holster
    b.add_box((0.24, 0.78, 0.09), (0.03, 0.07, 0.04), UV_GUN, rot_deg=(-20, 0, 0))

    # Right Knee
    b.add_sphere((0.16, 0.48, 0.16), 0.070, 10, 12, UV_CAMO)
    # HARD-SHELL TACTICAL KNEEPAD (Black protective armor plate - Image 3)
    b.add_box((0.16, 0.48, 0.22), (0.13, 0.14, 0.055), UV_GEAR, rot_deg=(16, 0, 0))

    # Calf / Shin
    b.add_cylinder((0.16, 0.48, 0.16), (0.16, 0.18, 0.14), 0.068, 0.054, 14, UV_CAMO)

    # Combat Boot (Forward foot)
    b.add_box((0.16, 0.09, 0.18), (0.12, 0.14, 0.25), UV_GEAR)
    # Boot Lugged Sole
    b.add_box((0.16, 0.015, 0.18), (0.13, 0.03, 0.27), UV_GEAR)

    # --- LEFT LEG (Trailing Stride) ---
    # Thigh (Angled backwards in run)
    b.add_cylinder((-0.13, 0.77, 0.01), (-0.16, 0.49, -0.15), 0.086, 0.070, 14, UV_CAMO)
    # Thigh Cargo Pocket
    b.add_box((-0.22, 0.64, -0.07), (0.05, 0.14, 0.11), UV_CAMO, rot_deg=(-18, 0, 0))

    # Left Knee
    b.add_sphere((-0.16, 0.49, -0.15), 0.070, 10, 12, UV_CAMO)
    # HARD-SHELL TACTICAL KNEEPAD (Black protective armor plate - Image 3)
    b.add_box((-0.16, 0.49, -0.10), (0.13, 0.14, 0.055), UV_GEAR, rot_deg=(-18, 0, 0))

    # Calf / Shin
    b.add_cylinder((-0.16, 0.49, -0.15), (-0.16, 0.18, -0.27), 0.068, 0.054, 14, UV_CAMO)

    # Combat Boot (Trailing foot)
    b.add_box((-0.16, 0.09, -0.31), (0.12, 0.14, 0.25), UV_GEAR, rot_deg=(15, 0, 0))
    # Boot Lugged Sole
    b.add_box((-0.16, 0.015, -0.31), (0.13, 0.03, 0.27), UV_GEAR, rot_deg=(15, 0, 0))

    # Save OBJ to Assets
    obj_paths = [
        "Assets/Models/Soldier_Tactical.obj",
        "Assets/Resources/Models/Soldier_Tactical.obj"
    ]
    for p in obj_paths:
        os.makedirs(os.path.dirname(p), exist_ok=True)
        b.write_obj(p)

if __name__ == "__main__":
    generate_soldier_obj()
    print("SUCCESS: Soldier 3D Model generated!")
