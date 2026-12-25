import os
import math
from PIL import Image, ImageDraw

textures_dir = r"c:\Users\giova\LaboratorioVR\Assets\Textures"

def create_physics_diagram():
    size = (600, 320)
    img = Image.new("RGBA", size, (10, 18, 30, 240))
    draw = ImageDraw.Draw(img)
    
    # Borda sutil com cantos cortados
    draw.rectangle([2, 2, 597, 317], outline=(0, 160, 230, 200), width=2)
    
    # Título do Card
    draw.rectangle([10, 10, 590, 42], fill=(15, 35, 60, 220))
    draw.text((20, 16), "LANÇAMENTO OBLÍQUO E GRAVIDADE", fill=(255, 255, 255, 255), font_size=16)
    draw.text((20, 48), "A gravidade reduz o alcance do projétil.", fill=(180, 205, 230, 255), font_size=13)
    
    # Silhueta branca do soldado atirando (lado esquerdo)
    sx, sy = 70, 175
    # Cabeça / capacete
    draw.ellipse([sx-10, sy-35, sx+10, sy-15], fill=(240, 245, 250, 255))
    # Tronco
    draw.polygon([(sx-12, sy-15), (sx+14, sy-15), (sx+10, sy+25), (sx-10, sy+25)], fill=(240, 245, 250, 255))
    # Pernas em postura de tiro
    draw.line([sx-6, sy+25, sx-14, sy+65], fill=(240, 245, 250, 255), width=7)
    draw.line([sx+6, sy+25, sx+16, sy+65], fill=(240, 245, 250, 255), width=7)
    # Braços empunhando o fuzil
    draw.line([sx, sy-5, sx+35, sy-2], fill=(240, 245, 250, 255), width=6)
    # Fuzil
    draw.line([sx+20, sy-2, sx+55, sy-8], fill=(255, 200, 50, 255), width=4)
    # Ponto de disparo / faísca
    fx, fy = sx + 55, sy - 8
    draw.ellipse([fx-3, fy-3, fx+3, fy+3], fill=(255, 240, 100, 255))
    
    # Linha do solo
    ground_y = sy + 65
    draw.line([30, ground_y, 570, ground_y], fill=(70, 90, 110, 200), width=2)
    
    # 3 Trajetórias de ângulos diferentes
    # 1. 0° (Raso) - Azul ciano
    # x(t) = fx + vx * t, y(t) = fy - vy * t + 0.5 * g * t^2
    pts_0 = []
    for step in range(50):
        t = step / 49.0
        x = fx + t * 240
        y = fy + t * t * (ground_y - fy)
        if y > ground_y: break
        pts_0.append((x, y))
    for i in range(len(pts_0)-1):
        draw.line([pts_0[i], pts_0[i+1]], fill=(0, 180, 255, 255), width=3)
    draw.ellipse([pts_0[-1][0]-4, pts_0[-1][1]-4, pts_0[-1][0]+4, pts_0[-1][1]+4], fill=(0, 180, 255, 255))
    
    # 2. 45° (Ideal) - Laranja
    pts_45 = []
    for step in range(60):
        t = step / 59.0
        x = fx + t * 440
        # Arco parabólico
        h = 100 * math.sin(t * math.pi)
        y = fy - h + t * (ground_y - fy)
        if y > ground_y: break
        pts_45.append((x, y))
    for i in range(len(pts_45)-1):
        draw.line([pts_45[i], pts_45[i+1]], fill=(255, 140, 20, 255), width=3)
    draw.ellipse([pts_45[-1][0]-5, pts_45[-1][1]-5, pts_45[-1][0]+5, pts_45[-1][1]+5], fill=(255, 140, 20, 255))
    
    # 3. 75° (Alto) - Verde Neon
    pts_75 = []
    for step in range(50):
        t = step / 49.0
        x = fx + t * 210
        h = 135 * math.sin(t * math.pi)
        y = fy - h + t * (ground_y - fy)
        if y > ground_y: break
        pts_75.append((x, y))
    for i in range(len(pts_75)-1):
        draw.line([pts_75[i], pts_75[i+1]], fill=(50, 230, 80, 255), width=3)
    draw.ellipse([pts_75[-1][0]-4, pts_75[-1][1]-4, pts_75[-1][0]+4, pts_75[-1][1]+4], fill=(50, 230, 80, 255))
    
    # Legenda dos ângulos no canto superior direito
    draw.line([490, 75, 520, 75], fill=(0, 180, 255, 255), width=3)
    draw.text((526, 68), "0° (Raso)", fill=(220, 235, 250, 255), font_size=12)
    
    draw.line([490, 95, 520, 95], fill=(255, 140, 20, 255), width=3)
    draw.text((526, 88), "45° (Ideal)", fill=(220, 235, 250, 255), font_size=12)
    
    draw.line([490, 115, 520, 115], fill=(50, 230, 80, 255), width=3)
    draw.text((526, 108), "75° (Alto)", fill=(220, 235, 250, 255), font_size=12)
    
    # Caixa de chamada explicativa no rodapé
    draw.text((80, 275), "Com 45°, o alcance é maior. Com a gravidade, o projétil cai mais rápido.", fill=(200, 220, 240, 255), font_size=13)
    
    img.save(os.path.join(textures_dir, "TEX_PhysicsDiagram.png"))
    print("TEX_PhysicsDiagram.png created")

def create_rifle_icon():
    size = (256, 128)
    img = Image.new("RGBA", size, (0, 0, 0, 0))
    draw = ImageDraw.Draw(img)
    
    # Silhueta branca do fuzil de assalto
    # Receptor
    draw.rectangle([70, 50, 160, 72], fill=(240, 245, 250, 255))
    # Cano
    draw.rectangle([160, 54, 230, 62], fill=(240, 245, 250, 255))
    # Mira reflex superior
    draw.rectangle([95, 38, 125, 50], fill=(240, 245, 250, 255))
    # Carregador curvo
    draw.polygon([(110, 72), (125, 72), (135, 110), (120, 112)], fill=(240, 245, 250, 255))
    # Empunhadura
    draw.polygon([(82, 72), (94, 72), (88, 105), (76, 105)], fill=(240, 245, 250, 255))
    # Coronha
    draw.polygon([(25, 50), (70, 50), (70, 68), (30, 78), (20, 85)], fill=(240, 245, 250, 255))
    
    img.save(os.path.join(textures_dir, "TEX_WeaponIcon.png"))
    print("TEX_WeaponIcon.png created")

create_physics_diagram()
create_rifle_icon()
