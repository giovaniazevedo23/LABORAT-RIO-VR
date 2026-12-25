import os
import math
from PIL import Image, ImageDraw, ImageFont

textures_dir = r"c:\Users\giova\LaboratorioVR\Assets\Textures"
os.makedirs(textures_dir, exist_ok=True)

def create_wood_crate_texture():
    size = (512, 512)
    img = Image.new("RGBA", size, (138, 92, 52, 255))
    draw = ImageDraw.Draw(img)
    
    # Pranchas de madeira horizontais
    plank_h = 512 // 5
    for i in range(5):
        y = i * plank_h
        col = (130 + (i % 2) * 15, 85 + (i % 2) * 10, 48 + (i % 2) * 8, 255)
        draw.rectangle([0, y, 512, y + plank_h], fill=col)
        # Linhas de separação e textura
        draw.line([0, y, 512, y], fill=(60, 40, 20, 255), width=3)
        draw.line([0, y+plank_h-1, 512, y+plank_h-1], fill=(45, 30, 15, 255), width=2)
        
    # Moldura metálica e cantoneiras de aço tático
    border_w = 40
    metal_col = (45, 48, 52, 255)
    rivet_col = (180, 185, 190, 255)
    
    # Bordas
    draw.rectangle([0, 0, 512, border_w], fill=metal_col)
    draw.rectangle([0, 512-border_w, 512, 512], fill=metal_col)
    draw.rectangle([0, 0, border_w, 512], fill=metal_col)
    draw.rectangle([512-border_w, 0, 512, 512], fill=metal_col)
    
    # Travessão diagonal de reforço
    draw.line([border_w, border_w, 512-border_w, 512-border_w], fill=metal_col, width=32)
    
    # Rebites metálicos nos cantos
    rivet_positions = [
        (20, 20), (256, 20), (492, 20),
        (20, 256), (492, 256),
        (20, 492), (256, 492), (492, 492),
        (128, 128), (384, 384)
    ]
    for rx, ry in rivet_positions:
        draw.ellipse([rx-6, ry-6, rx+6, ry+6], fill=rivet_col)
        draw.ellipse([rx-4, ry-4, rx+2, ry+2], fill=(220, 225, 230, 255))
        
    # Estêncil militar amarelo/branco
    draw.rectangle([110, 210, 400, 290], fill=(25, 25, 25, 200))
    draw.text((125, 225), "MILITARY MUNITIONS", fill=(240, 200, 40, 255))
    draw.text((150, 250), "7.62 x 51mm NATO // CLASS 1", fill=(220, 220, 220, 255))
    
    img.save(os.path.join(textures_dir, "TEX_MilitaryCrate.png"))
    print("TEX_MilitaryCrate.png created")

def create_military_banner_texture():
    size = (1024, 512)
    img = Image.new("RGBA", size, (25, 28, 30, 255))
    draw = ImageDraw.Draw(img)
    
    # Textura de lona militar escura com borda costurada
    draw.rectangle([10, 10, 1014, 502], outline=(55, 60, 65, 255), width=6)
    draw.rectangle([20, 20, 1004, 492], outline=(150, 120, 40, 255), width=3)
    
    # Ilhoses de fixação nos cantos
    grommet_col = (190, 195, 200, 255)
    for gx in [30, 512, 994]:
        for gy in [30, 482]:
            draw.ellipse([gx-12, gy-12, gx+12, gy+12], fill=grommet_col)
            draw.ellipse([gx-6, gy-6, gx+6, gy+6], fill=(15, 18, 20, 255))
            
    # Linhas de detalhe tático
    draw.line([120, 120, 904, 120], fill=(255, 60, 40, 220), width=4)
    draw.line([120, 390, 904, 390], fill=(255, 60, 40, 220), width=4)
    
    # Tipografia Militar Grande: "LABORATÓRIO VR"
    # Desenho geométrico sólido de destaque
    draw.text((160, 150), "LABORATÓRIO VR", fill=(255, 255, 255, 255), font_size=74)
    draw.text((280, 260), "— Aprender Jogando —", fill=(245, 70, 50, 255), font_size=44)
    draw.text((220, 335), "BALÍSTICA TÁTICA // FÍSICA EM AÇÃO // PICO 4", fill=(170, 190, 210, 255), font_size=24)
    
    img.save(os.path.join(textures_dir, "TEX_MilitaryBanner.png"))
    print("TEX_MilitaryBanner.png created")

def create_concrete_barrier_texture():
    size = (512, 512)
    img = Image.new("RGBA", size, (75, 80, 85, 255))
    draw = ImageDraw.Draw(img)
    
    # Listras diagonais de perigo (Hazard Stripes Amarelo / Preto) no terço superior
    stripe_w = 40
    stripe_h = 120
    for x in range(-stripe_h, 512 + stripe_h, stripe_w * 2):
        points = [
            (x, 0),
            (x + stripe_w, 0),
            (x + stripe_w - stripe_h, stripe_h),
            (x - stripe_h, stripe_h)
        ]
        draw.polygon(points, fill=(235, 185, 30, 255))
        
    for x in range(-stripe_h + stripe_w, 512 + stripe_h, stripe_w * 2):
        points = [
            (x, 0),
            (x + stripe_w, 0),
            (x + stripe_w - stripe_h, stripe_h),
            (x - stripe_h, stripe_h)
        ]
        draw.polygon(points, fill=(25, 28, 30, 255))
        
    draw.line([0, stripe_h, 512, stripe_h], fill=(40, 42, 45, 255), width=4)
    
    # Concreto desgastado na parte inferior
    draw.rectangle([0, stripe_h, 512, 512], fill=(68, 72, 78, 255))
    draw.line([0, 500, 512, 500], fill=(45, 48, 52, 255), width=8)
    
    # Estêncil tático
    draw.text((80, 280), "CAUTION // BALLISTIC BARRIER", fill=(190, 195, 200, 255), font_size=22)
    draw.text((180, 320), "SECTOR B // ZONE 04", fill=(230, 180, 30, 255), font_size=18)
    
    img.save(os.path.join(textures_dir, "TEX_ConcreteBarrier.png"))
    print("TEX_ConcreteBarrier.png created")

def create_oil_drum_texture():
    # Tambor vermelho de combustível / perigo
    size = (512, 512)
    img = Image.new("RGBA", size, (165, 32, 25, 255))
    draw = ImageDraw.Draw(img)
    
    # Ranhuras horizontais do metal
    for y in [80, 180, 320, 420]:
        draw.line([0, y-4, 512, y-4], fill=(210, 60, 50, 255), width=3)
        draw.line([0, y, 512, y], fill=(80, 15, 10, 255), width=6)
        draw.line([0, y+4, 512, y+4], fill=(210, 60, 50, 255), width=2)
        
    # Losango de perigo inflamável
    cx, cy = 256, 250
    rw = 75
    draw.polygon([(cx, cy-rw), (cx+rw, cy), (cx, cy+rw), (cx-rw, cy)], fill=(240, 240, 240, 255), outline=(25, 25, 25, 255))
    draw.polygon([(cx, cy-rw+8), (cx+rw-8, cy), (cx, cy+rw-8), (cx-rw+8, cy)], fill=(200, 30, 25, 255))
    draw.text((cx-38, cy-12), "FLAMMABLE", fill=(255, 255, 255, 255), font_size=13)
    draw.text((cx-10, cy+18), "3", fill=(255, 255, 255, 255), font_size=24)
    
    img.save(os.path.join(textures_dir, "TEX_OilDrumRed.png"))
    print("TEX_OilDrumRed.png created")

def create_camo_texture():
    size = (256, 256)
    img = Image.new("RGBA", size, (55, 62, 58, 255))
    draw = ImageDraw.Draw(img)
    
    # Padrão digital camouflage (pixels de cinza escuro, verde oliva e bege tático)
    colors = [
        (35, 40, 38, 255),
        (75, 82, 70, 255),
        (105, 110, 95, 255),
        (25, 28, 26, 255)
    ]
    step = 16
    for x in range(0, 256, step):
        for y in range(0, 256, step):
            if ((x * 13 + y * 17) % 7) > 2:
                col = colors[((x * 7 + y * 11) // step) % len(colors)]
                draw.rectangle([x, y, x+step, y+step], fill=col)
                
    img.save(os.path.join(textures_dir, "TEX_SoldierCamo.png"))
    print("TEX_SoldierCamo.png created")

def create_radar_texture():
    size = (512, 512)
    img = Image.new("RGBA", size, (0, 0, 0, 0))
    draw = ImageDraw.Draw(img)
    
    cx, cy = 256, 256
    r = 230
    
    # Fundo circular escuro translúcido
    draw.ellipse([cx-r, cy-r, cx+r, cy+r], fill=(12, 18, 24, 230), outline=(0, 200, 255, 255), width=4)
    
    # Anéis concêntricos de alcance (Range Rings)
    for ring_r in [60, 120, 180, 230]:
        draw.ellipse([cx-ring_r, cy-ring_r, cx+ring_r, cy+ring_r], outline=(0, 160, 220, 140), width=2)
        
    # Eixos cardeais (Crosshair)
    draw.line([cx-r, cy, cx+r, cy], fill=(0, 180, 240, 160), width=2)
    draw.line([cx, cy-r, cx, cy+r], fill=(0, 180, 240, 160), width=2)
    
    # Marcador de Norte
    draw.text((cx-8, cy-r+10), "N", fill=(0, 240, 255, 255), font_size=20)
    
    # Seta do Jogador no centro (branca apontando para cima)
    draw.polygon([(cx, cy-16), (cx+10, cy+10), (cx, cy+4), (cx-10, cy+10)], fill=(255, 255, 255, 255))
    
    # Pontos vermelhos dos inimigos (Blips)
    enemy_blips = [
        (cx - 50, cy - 80),
        (cx + 80, cy - 130),
        (cx - 30, cy - 170),
        (cx + 120, cy - 90),
        (cx + 20, cy - 140)
    ]
    for ex, ey in enemy_blips:
        draw.ellipse([ex-8, ey-8, ex+8, ey+8], fill=(255, 40, 30, 255))
        draw.ellipse([ex-14, ey-14, ex+14, ey+14], outline=(255, 80, 60, 160), width=2)
        
    img.save(os.path.join(textures_dir, "TEX_RadarScreen.png"))
    print("TEX_RadarScreen.png created")

def create_holo_reticle_texture():
    size = (256, 256)
    img = Image.new("RGBA", size, (0, 0, 0, 0))
    draw = ImageDraw.Draw(img)
    
    cx, cy = 128, 128
    r = 75
    reticle_col = (255, 35, 20, 255)
    glow_col = (255, 60, 40, 120)
    
    # Anel externo brilhante com 4 traços externos (Estilo EOTech XPS3)
    draw.ellipse([cx-r-2, cy-r-2, cx+r+2, cy+r+2], outline=glow_col, width=6)
    draw.ellipse([cx-r, cy-r, cx+r, cy+r], outline=reticle_col, width=4)
    
    # 4 Traços de mira cardeais
    draw.line([cx-r-16, cy, cx-r+10, cy], fill=reticle_col, width=4)
    draw.line([cx+r-10, cy, cx+r+16, cy], fill=reticle_col, width=4)
    draw.line([cx, cy-r-16, cx, cy-r+10], fill=reticle_col, width=4)
    draw.line([cx, cy+r-10, cx, cy+r+16], fill=reticle_col, width=4)
    
    # Ponto vermelho central (1 MOA dot)
    draw.ellipse([cx-5, cy-5, cx+5, cy+5], fill=glow_col)
    draw.ellipse([cx-3, cy-3, cx+3, cy+3], fill=(255, 240, 220, 255))
    
    img.save(os.path.join(textures_dir, "TEX_HoloReticle.png"))
    print("TEX_HoloReticle.png created")

def create_skull_flag_texture():
    size = (256, 512)
    img = Image.new("RGBA", size, (190, 25, 20, 255))
    draw = ImageDraw.Draw(img)
    
    # Bandeira vermelha com caveira tática branca no centro
    cx, cy = 128, 200
    
    # Crânio
    draw.ellipse([cx-50, cy-50, cx+50, cy+25], fill=(255, 255, 255, 255))
    draw.rectangle([cx-30, cy+10, cx+30, cy+50], fill=(255, 255, 255, 255))
    
    # Órbitas oculares e nariz
    draw.ellipse([cx-35, cy-15, cx-10, cy+15], fill=(190, 25, 20, 255))
    draw.ellipse([cx+10, cy-15, cx+35, cy+15], fill=(190, 25, 20, 255))
    draw.polygon([(cx, cy+10), (cx-8, cy+26), (cx+8, cy+26)], fill=(190, 25, 20, 255))
    
    # Dentes
    for dx in [-20, -10, 0, 10, 20]:
        draw.line([cx+dx, cy+35, cx+dx, cy+50], fill=(190, 25, 20, 255), width=2)
        
    # Ossos cruzados sob o crânio
    draw.line([cx-60, cy+80, cx+60, cy+30], fill=(255, 255, 255, 255), width=12)
    draw.line([cx-60, cy+30, cx+60, cy+80], fill=(255, 255, 255, 255), width=12)
    
    # Rasgos e desgastes na barra da bandeira
    for x in range(0, 256, 20):
        draw.polygon([(x, 512), (x+10, 480), (x+20, 512)], fill=(0, 0, 0, 0))
        
    img.save(os.path.join(textures_dir, "TEX_SkullFlag.png"))
    print("TEX_SkullFlag.png created")

def create_ground_texture():
    size = (512, 512)
    img = Image.new("RGBA", size, (48, 44, 40, 255))
    draw = ImageDraw.Draw(img)
    
    # Detalhes de terra, cascalho e asfalto quebrado
    import random
    random.seed(42)
    for _ in range(800):
        gx = random.randint(0, 511)
        gy = random.randint(0, 511)
        rad = random.randint(2, 6)
        c = random.randint(25, 75)
        draw.ellipse([gx-rad, gy-rad, gx+rad, gy+rad], fill=(c+5, c+2, c, 255))
        
    # Marcas de pneus de veículos militares
    for track_x in [140, 180, 320, 360]:
        for y in range(0, 512, 16):
            draw.line([track_x-8, y, track_x+8, y+6], fill=(28, 25, 22, 255), width=4)
            
    img.save(os.path.join(textures_dir, "TEX_BattlefieldGround.png"))
    print("TEX_BattlefieldGround.png created")

create_wood_crate_texture()
create_military_banner_texture()
create_concrete_barrier_texture()
create_oil_drum_texture()
create_camo_texture()
create_radar_texture()
create_holo_reticle_texture()
create_skull_flag_texture()
create_ground_texture()
print("All tactical textures generated successfully!")
