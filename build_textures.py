import math
import os
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

from build_builder import ObjMeshBuilder

def create_soldier_textures():
    size = 2048
    diffuse = Image.new("RGBA", (size, size), (40, 45, 42, 255))
    emission = Image.new("RGBA", (size, size), (0, 0, 0, 255))
    draw_d = ImageDraw.Draw(diffuse)
    draw_e = ImageDraw.Draw(emission)

    # 1. ZONE 1 (0..1024, 1024..2048): CAMOUFLAGE COMBAT UNIFORM (Pants & Sleeves)
    # Generate multi-scale camo pattern
    np.random.seed(42)
    camo_colors = [
        (65, 75, 60),    # Olive drab
        (45, 52, 42),    # Deep forest green
        (95, 88, 72),    # Khaki tan
        (35, 38, 34),    # Dark earth
        (110, 105, 90)   # Light dry grass
    ]
    
    # Base tan/green
    draw_d.rectangle([0, 1024, 1024, 2048], fill=(70, 75, 65))
    for _ in range(350):
        cx = np.random.randint(0, 1024)
        cy = np.random.randint(1024, 2048)
        rad = np.random.randint(25, 95)
        col = camo_colors[np.random.randint(len(camo_colors))]
        # Draw organic blob
        draw_d.ellipse([cx - rad, cy - rad*0.7, cx + rad, cy + rad*0.7], fill=col)
        # Smaller splatter
        for _ in range(3):
            sx = cx + np.random.randint(-rad, rad)
            sy = cy + np.random.randint(-int(rad*0.7), int(rad*0.7))
            srad = np.random.randint(8, 25)
            draw_d.ellipse([sx - srad, sy - srad, sx + srad, sy + srad], fill=col)

    # Add fabric cross-hatch micro-noise to camo
    for y in range(1024, 2048, 8):
        draw_d.line([(0, y), (1024, y)], fill=(30, 32, 28, 40), width=1)
    for x in range(0, 1024, 8):
        draw_d.line([(x, 1024), (x, 2048)], fill=(30, 32, 28, 40), width=1)

    # 2. ZONE 2 (1024..2048, 1024..2048): TACTICAL VEST, KEVLAR & MOLLE WEBBING
    draw_d.rectangle([1024, 1024, 2048, 2048], fill=(28, 30, 33)) # Tactical matte black/charcoal
    # Molle webbing rows
    for y in range(1040, 2040, 48):
        draw_d.rectangle([1030, y, 2040, y + 26], fill=(38, 42, 46))
        draw_d.line([(1030, y), (2040, y)], fill=(18, 20, 22), width=2)
        draw_d.line([(1030, y + 26), (2040, y + 26)], fill=(50, 55, 60), width=2)
        # Vertical stitches
        for x in range(1040, 2040, 60):
            draw_d.line([(x, y), (x, y + 26)], fill=(15, 16, 18), width=3)
            draw_d.line([(x + 2, y), (x + 2, y + 26)], fill=(65, 70, 75), width=1)

    # 3. ZONE 3 (0..1024, 0..1024): MATTE GUN STEEL (M4 Rifle, Barrel, Receiver)
    draw_d.rectangle([0, 0, 1024, 1024], fill=(24, 26, 29))
    # Bevel lines & mechanical receiver details
    for y in range(20, 1000, 70):
        draw_d.line([(0, y), (1024, y)], fill=(15, 16, 18), width=3)
        draw_d.line([(0, y + 3), (1024, y + 3)], fill=(45, 50, 56), width=1)
    # Picatinny rail teeth simulation
    for x in range(20, 1000, 35):
        draw_d.rectangle([x, 400, x + 18, 600], fill=(16, 18, 20))
        draw_d.rectangle([x + 18, 400, x + 35, 600], fill=(36, 40, 45))

    # 4. ZONE 4 (1024..1536, 0..1024): COMBAT BOOTS, KNEEPADS, GLOVES, BELT
    draw_d.rectangle([1024, 0, 1536, 1024], fill=(20, 21, 23)) # Deep black leather/hard polymer
    # Kneepad curved shell highlights
    draw_d.ellipse([1060, 200, 1500, 600], outline=(48, 52, 58), width=8)
    draw_d.ellipse([1080, 220, 1480, 580], outline=(38, 41, 46), width=4)
    # Boot tread sole ridges
    for y in range(650, 1000, 30):
        draw_d.rectangle([1030, y, 1530, y + 15], fill=(12, 13, 14))
        draw_d.rectangle([1030, y + 15, 1530, y + 30], fill=(30, 32, 35))

    # 5. ZONE 5 (1536..2048, 0..1024): GLOWING EMISSIVE OPTICS, NVG LENSES, BEACONS
    # Diffuse base for lenses (dark glass frame)
    draw_d.rectangle([1536, 0, 2048, 1024], fill=(22, 10, 10))
    
    # Circular Red NVG Lenses in Diffuse & Emission
    # Lens 1 center (1680, 300), Lens 2 center (1900, 300)
    for cx in [1680, 1900]:
        cy = 300
        # Diffuse: glowing core with dark rim
        draw_d.ellipse([cx - 80, cy - 80, cx + 80, cy + 80], fill=(180, 20, 10))
        draw_d.ellipse([cx - 65, cy - 65, cx + 65, cy + 65], fill=(255, 60, 30))
        draw_d.ellipse([cx - 35, cy - 35, cx + 35, cy + 35], fill=(255, 200, 160))
        draw_d.ellipse([cx - 85, cy - 85, cx + 85, cy + 85], outline=(35, 38, 42), width=10)

        # Emission: pure brilliant red/orange core
        draw_e.ellipse([cx - 80, cy - 80, cx + 80, cy + 80], fill=(255, 20, 0, 255))
        draw_e.ellipse([cx - 60, cy - 60, cx + 60, cy + 60], fill=(255, 65, 20, 255))
        draw_e.ellipse([cx - 30, cy - 30, cx + 30, cy + 30], fill=(255, 180, 120, 255))

    # Shoulder Beacon LEDs (1680, 700) and (1900, 700)
    for cx in [1680, 1900]:
        cy = 700
        # Diffuse
        draw_d.rectangle([cx - 70, cy - 40, cx + 70, cy + 40], fill=(240, 25, 10))
        draw_d.rectangle([cx - 50, cy - 25, cx + 50, cy + 25], fill=(255, 120, 60))
        draw_d.rectangle([cx - 75, cy - 45, cx + 75, cy + 45], outline=(40, 42, 45), width=8)

        # Emission
        draw_e.rectangle([cx - 70, cy - 40, cx + 70, cy + 40], fill=(255, 25, 0, 255))
        draw_e.rectangle([cx - 45, cy - 20, cx + 45, cy + 20], fill=(255, 140, 60, 255))

    # EOTech Holographic Red Reticle (1790, 920)
    draw_d.ellipse([1790 - 45, 920 - 45, 1790 + 45, 920 + 45], outline=(255, 40, 10), width=6)
    draw_d.ellipse([1790 - 8, 920 - 8, 1790 + 8, 920 + 8], fill=(255, 60, 20))
    draw_e.ellipse([1790 - 45, 920 - 45, 1790 + 45, 920 + 45], outline=(255, 30, 0, 255), width=6)
    draw_e.ellipse([1790 - 8, 920 - 8, 1790 + 8, 920 + 8], fill=(255, 60, 10, 255))

    # Save to Textures directories
    paths = [
        ("Assets/Textures/TEX_Soldier_Tactical_Diffuse.png", diffuse),
        ("Assets/Textures/TEX_Soldier_Tactical_Emission.png", emission),
        ("Assets/Resources/Textures/TEX_Soldier_Tactical_Diffuse.png", diffuse),
        ("Assets/Resources/Textures/TEX_Soldier_Tactical_Emission.png", emission)
    ]
    for p, img in paths:
        os.makedirs(os.path.dirname(p), exist_ok=True)
        img.save(p)
        print(f"Saved texture: {p}")

print("Texture generator ready.")
