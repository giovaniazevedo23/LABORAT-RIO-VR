import os
import math
import random
from PIL import Image, ImageDraw

textures_dir = r"c:\Users\giova\LaboratorioVR\Assets\Textures"
resources_tex_dir = r"c:\Users\giova\LaboratorioVR\Assets\Resources\Textures"
os.makedirs(textures_dir, exist_ok=True)
os.makedirs(resources_tex_dir, exist_ok=True)

def create_soldier_face_01():
    # Rosto humano realista de soldado: pele, olhos, sobrancelhas, barba rala, tinta de guerra camuflada
    size = (512, 512)
    img = Image.new("RGBA", size, (198, 150, 122, 255)) # Tom de pele
    draw = ImageDraw.Draw(img)
    
    # Sombras faciais e volume
    draw.ellipse([80, 50, 432, 480], fill=(210, 160, 130, 255))
    
    # Pintura de guerra tática (listras camufladas verdes e pretas nas bochechas)
    # Bochecha esquerda
    draw.polygon([(90, 220), (220, 250), (210, 290), (80, 260)], fill=(40, 55, 35, 230))
    draw.polygon([(100, 270), (230, 300), (220, 330), (90, 300)], fill=(30, 30, 30, 220))
    # Bochecha direita
    draw.polygon([(422, 220), (292, 250), (302, 290), (432, 260)], fill=(40, 55, 35, 230))
    draw.polygon([(412, 270), (282, 300), (292, 330), (422, 300)], fill=(30, 30, 30, 220))
    
    # Sobrancelhas grossas escuras
    draw.polygon([(130, 170), (230, 160), (240, 175), (140, 185)], fill=(45, 35, 25, 255))
    draw.polygon([(382, 170), (282, 160), (272, 175), (372, 185)], fill=(45, 35, 25, 255))
    
    # Olhos expressivos e focados
    # Olho esquerdo
    draw.ellipse([145, 185, 225, 225], fill=(245, 245, 245, 255), outline=(40, 30, 25, 255), width=3)
    draw.ellipse([170, 188, 205, 222], fill=(60, 95, 120, 255)) # Íris azul/cinza
    draw.ellipse([180, 198, 195, 212], fill=(15, 15, 15, 255)) # Pupila
    draw.ellipse([175, 192, 182, 198], fill=(255, 255, 255, 255)) # Brilho
    # Pálpebra
    draw.arc([140, 180, 230, 215], 180, 360, fill=(70, 45, 35, 255), width=4)
    
    # Olho direito
    draw.ellipse([287, 185, 367, 225], fill=(245, 245, 245, 255), outline=(40, 30, 25, 255), width=3)
    draw.ellipse([307, 188, 342, 222], fill=(60, 95, 120, 255))
    draw.ellipse([317, 198, 332, 212], fill=(15, 15, 15, 255))
    draw.ellipse([312, 192, 319, 198], fill=(255, 255, 255, 255))
    draw.arc([282, 180, 372, 215], 180, 360, fill=(70, 45, 35, 255), width=4)
    
    # Nariz com sombreamento e narinas
    draw.line([256, 175, 246, 275], fill=(160, 115, 90, 255), width=5)
    draw.ellipse([230, 270, 282, 295], fill=(185, 135, 105, 255))
    draw.ellipse([236, 280, 248, 292], fill=(50, 25, 20, 255)) # Narina esq
    draw.ellipse([264, 280, 276, 292], fill=(50, 25, 20, 255)) # Narina dir
    
    # Barba rala tática (pontilhado escuro no queixo e bochechas)
    for _ in range(600):
        bx = random.randint(140, 372)
        by = random.randint(310, 450)
        draw.point((bx, by), fill=(55, 45, 35, 200))
        draw.point((bx+1, by), fill=(45, 38, 30, 180))
        
    # Boca cerrada determinada
    draw.line([210, 345, 302, 345], fill=(110, 60, 50, 255), width=5)
    draw.arc([220, 340, 292, 360], 0, 180, fill=(150, 95, 80, 255), width=4)
    
    img.save(os.path.join(textures_dir, "TEX_SoldierFace_01.png"))
    img.save(os.path.join(resources_tex_dir, "TEX_SoldierFace_01.png"))
    print("TEX_SoldierFace_01.png created")

def create_soldier_face_balaclava():
    # Máscara tática Balaclava preta com óculos táticos de combate
    size = (512, 512)
    img = Image.new("RGBA", size, (28, 30, 34, 255)) # Tecido tático preto
    draw = ImageDraw.Draw(img)
    
    # Textura de malha / tecido da balaclava
    for y in range(0, 512, 8):
        draw.line([0, y, 512, y], fill=(38, 42, 46, 255), width=2)
        
    # Abertura dos olhos recortada
    draw.ellipse([110, 160, 402, 270], fill=(185, 135, 105, 255))
    draw.ellipse([105, 155, 407, 275], outline=(15, 18, 20, 255), width=10)
    
    # Olhos severos dentro da máscara
    # Olho esquerdo
    draw.ellipse([145, 190, 225, 235], fill=(245, 245, 245, 255), outline=(30, 25, 20, 255), width=3)
    draw.ellipse([172, 192, 205, 230], fill=(110, 65, 30, 255)) # Íris castanho
    draw.ellipse([182, 202, 195, 220], fill=(10, 10, 10, 255))
    # Olho direito
    draw.ellipse([287, 190, 367, 235], fill=(245, 245, 245, 255), outline=(30, 25, 20, 255), width=3)
    draw.ellipse([307, 192, 340, 230], fill=(110, 65, 30, 255))
    draw.ellipse([317, 202, 330, 220], fill=(10, 10, 10, 255))
    
    # Armação dos óculos balísticos / goggles na testa
    draw.rectangle([80, 60, 432, 145], fill=(20, 22, 25, 255), outline=(60, 65, 70, 255), width=6)
    # Lentes polarizadas âmbar/laranja
    draw.rectangle([95, 75, 240, 130], fill=(230, 130, 25, 230))
    draw.rectangle([272, 75, 417, 130], fill=(230, 130, 25, 230))
    # Brilho reflexivo nas lentes
    draw.line([110, 80, 160, 125], fill=(255, 230, 180, 220), width=6)
    draw.line([287, 80, 337, 125], fill=(255, 230, 180, 220), width=6)
    
    # Costuras táticas da balaclava
    draw.line([256, 270, 256, 512], fill=(15, 18, 20, 255), width=6)
    
    img.save(os.path.join(textures_dir, "TEX_SoldierFace_02.png"))
    img.save(os.path.join(resources_tex_dir, "TEX_SoldierFace_02.png"))
    print("TEX_SoldierFace_02.png created")

def create_sandbag_texture():
    size = (512, 512)
    img = Image.new("RGBA", size, (168, 142, 102, 255)) # Tecido de juta / lona de saco de areia
    draw = ImageDraw.Draw(img)
    
    # Camadas empilhadas de sacos de areia
    bag_h = 100
    for row in range(5):
        y = row * bag_h + 10
        offset = (row % 2) * 128
        for col in range(-1, 5):
            x = col * 256 + offset
            # Saco arredondado
            draw.rectangle([x+10, y, x+246, y+bag_h-12], fill=(158 + (row%2)*12, 132 + (row%2)*10, 92 + (row%2)*8, 255))
            draw.line([x+10, y, x+246, y], fill=(195, 170, 130, 255), width=4)
            draw.line([x+10, y+bag_h-12, x+246, y+bag_h-12], fill=(95, 75, 50, 255), width=6)
            draw.line([x+10, y, x+10, y+bag_h-12], fill=(95, 75, 50, 255), width=5)
            draw.line([x+246, y, x+246, y+bag_h-12], fill=(95, 75, 50, 255), width=5)
            # Costura do saco
            draw.line([x+20, y+bag_h//2, x+236, y+bag_h//2], fill=(130, 105, 75, 180), width=2)
            
    img.save(os.path.join(textures_dir, "TEX_Sandbags.png"))
    img.save(os.path.join(resources_tex_dir, "TEX_Sandbags.png"))
    print("TEX_Sandbags.png created")

def create_warzone_banner_texture():
    # Banner militar de zona de guerra pura (sem aspecto de laboratório escolar)
    size = (1024, 512)
    img = Image.new("RGBA", size, (22, 24, 26, 255))
    draw = ImageDraw.Draw(img)
    
    # Borda camuflada desgastada com marcas de combate
    draw.rectangle([10, 10, 1014, 502], outline=(65, 70, 60, 255), width=8)
    draw.rectangle([20, 20, 1004, 492], outline=(180, 40, 30, 255), width=4)
    
    # Faixas de perigo nos cantos
    draw.line([40, 110, 984, 110], fill=(220, 45, 35, 240), width=6)
    draw.line([40, 400, 984, 400], fill=(220, 45, 35, 240), width=6)
    
    # Tipografia Militar Intensa
    draw.text((150, 140), "ZONA DE COMBATE", fill=(255, 255, 255, 255), font_size=80)
    draw.text((250, 250), "— OPERAÇÃO BALÍSTICA REAL —", fill=(245, 70, 50, 255), font_size=42)
    draw.text((210, 330), "SETOR TÁTICO MILITAR // FOGO REAL // COMBATENTES ATIVOS", fill=(210, 190, 80, 255), font_size=24)
    
    img.save(os.path.join(textures_dir, "TEX_WarzoneBanner.png"))
    img.save(os.path.join(resources_tex_dir, "TEX_WarzoneBanner.png"))
    print("TEX_WarzoneBanner.png created")

def create_enemy_tracer_texture():
    size = (128, 128)
    img = Image.new("RGBA", size, (0, 0, 0, 0))
    draw = ImageDraw.Draw(img)
    
    # Bala traçante amarela/laranja brilhante
    draw.ellipse([20, 40, 108, 88], fill=(255, 120, 20, 255))
    draw.ellipse([40, 50, 88, 78], fill=(255, 240, 120, 255))
    draw.ellipse([50, 55, 78, 73], fill=(255, 255, 255, 255))
    
    img.save(os.path.join(textures_dir, "TEX_EnemyBulletTracer.png"))
    img.save(os.path.join(resources_tex_dir, "TEX_EnemyBulletTracer.png"))
    print("TEX_EnemyBulletTracer.png created")

create_soldier_face_01()
create_soldier_face_balaclava()
create_sandbag_texture()
create_warzone_banner_texture()
create_enemy_tracer_texture()
print("All warzone & character face textures generated!")
