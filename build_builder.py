import math
import os
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

class ObjMeshBuilder:
    def __init__(self):
        self.vertices = []
        self.uvs = []
        self.normals = []
        self.faces = [] # list of [(v_idx, vt_idx, vn_idx), ...]

    def add_vertex(self, x, y, z):
        self.vertices.append((float(x), float(y), float(z)))
        return len(self.vertices)

    def add_uv(self, u, v):
        self.uvs.append((float(u), float(v)))
        return len(self.uvs)

    def add_normal(self, nx, ny, nz):
        length = math.sqrt(nx*nx + ny*ny + nz*nz)
        if length > 1e-6:
            nx /= length
            ny /= length
            nz /= length
        else:
            nx, ny, nz = 0.0, 1.0, 0.0
        self.normals.append((float(nx), float(ny), float(nz)))
        return len(self.normals)

    def add_quad(self, v1, v2, v3, v4, uv1, uv2, uv3, uv4, n1, n2, n3, n4):
        # Two triangles: (v1, v2, v3) and (v1, v3, v4)
        self.faces.append([(v1, uv1, n1), (v2, uv2, n2), (v3, uv3, n3)])
        self.faces.append([(v1, uv1, n1), (v3, uv3, n3), (v4, uv4, n4)])

    def add_tri(self, v1, v2, v3, uv1, uv2, uv3, n1, n2, n3):
        self.faces.append([(v1, uv1, n1), (v2, uv2, n2), (v3, uv3, n3)])

    def add_box(self, center, size, uv_rect, rot_deg=(0,0,0)):
        cx, cy, cz = center
        sx, sy, sz = size[0]*0.5, size[1]*0.5, size[2]*0.5
        u0, v0, u1, v1 = uv_rect

        # 8 corners local
        raw_corners = [
            (-sx, -sy, -sz), (sx, -sy, -sz), (sx, sy, -sz), (-sx, sy, -sz),
            (-sx, -sy, sz),  (sx, -sy, sz),  (sx, sy, sz),  (-sx, sy, sz)
        ]

        rx, ry, rz = [math.radians(a) for a in rot_deg]
        # Rotation matrix ZYX
        cosX, sinX = math.cos(rx), math.sin(rx)
        cosY, sinY = math.cos(ry), math.sin(ry)
        cosZ, sinZ = math.cos(rz), math.sin(rz)

        def rotate_pt(pt):
            x, y, z = pt
            # Rx
            y1 = y*cosX - z*sinX
            z1 = y*sinX + z*cosX
            # Ry
            x2 = x*cosY + z1*sinY
            z2 = -x*sinY + z1*cosY
            # Rz
            x3 = x2*cosZ - y1*sinZ
            y3 = x2*sinZ + y1*cosZ
            return (x3 + cx, y3 + cy, z2 + cz)

        world_pts = [rotate_pt(c) for c in raw_corners]
        v_idx = [self.add_vertex(*p) for p in world_pts]

        # 6 face normals
        face_normals_local = [
            (0, 0, -1), (0, 0, 1), (-1, 0, 0), (1, 0, 0), (0, 1, 0), (0, -1, 0)
        ]
        face_normals_world = []
        for n in face_normals_local:
            x, y, z = n
            y1 = y*cosX - z*sinX
            z1 = y*sinX + z*cosX
            x2 = x*cosY + z1*sinY
            z2 = -x*sinY + z1*cosY
            x3 = x2*cosZ - y1*sinZ
            y3 = x2*sinZ + y1*cosZ
            face_normals_world.append(self.add_normal(x3, y3, z2))

        # UV corners
        uv_bl = self.add_uv(u0, v0)
        uv_br = self.add_uv(u1, v0)
        uv_tr = self.add_uv(u1, v1)
        uv_tl = self.add_uv(u0, v1)

        # Faces: Front, Back, Left, Right, Top, Bottom
        faces_def = [
            # Front (Z-): 0, 3, 2, 1
            (v_idx[0], v_idx[3], v_idx[2], v_idx[1], face_normals_world[0]),
            # Back (Z+): 5, 6, 7, 4
            (v_idx[5], v_idx[6], v_idx[7], v_idx[4], face_normals_world[1]),
            # Left (X-): 4, 7, 3, 0
            (v_idx[4], v_idx[7], v_idx[3], v_idx[0], face_normals_world[2]),
            # Right (X+): 1, 2, 6, 5
            (v_idx[1], v_idx[2], v_idx[6], v_idx[5], face_normals_world[3]),
            # Top (Y+): 3, 7, 6, 2
            (v_idx[3], v_idx[7], v_idx[6], v_idx[2], face_normals_world[4]),
            # Bottom (Y-): 4, 0, 1, 5
            (v_idx[4], v_idx[0], v_idx[1], v_idx[5], face_normals_world[5])
        ]

        for p1, p2, p3, p4, n_idx in faces_def:
            self.add_quad(p1, p2, p3, p4, uv_bl, uv_tl, uv_tr, uv_br, n_idx, n_idx, n_idx, n_idx)

    def add_cylinder(self, p1, p2, r1, r2, segments, uv_rect, capped=True):
        p1 = np.array(p1, dtype=float)
        p2 = np.array(p2, dtype=float)
        axis = p2 - p1
        length = np.linalg.norm(axis)
        if length < 1e-6: return
        dir_z = axis / length

        # Construct orthogonal frame
        ref = np.array([0, 1, 0]) if abs(dir_z[1]) < 0.9 else np.array([1, 0, 0])
        dir_x = np.cross(dir_z, ref)
        dir_x /= np.linalg.norm(dir_x)
        dir_y = np.cross(dir_x, dir_z)

        u0, v0, u1, v1 = uv_rect
        ring1_v, ring1_n, ring1_uv = [], [], []
        ring2_v, ring2_n, ring2_uv = [], [], []

        for i in range(segments + 1):
            theta = 2.0 * math.pi * (i % segments) / segments
            cos_t, sin_t = math.cos(theta), math.sin(theta)
            n_vec = dir_x * cos_t + dir_y * sin_t
            norm_idx = self.add_normal(n_vec[0], n_vec[1], n_vec[2])

            pos1 = p1 + dir_x * (r1 * cos_t) + dir_y * (r1 * sin_t)
            pos2 = p2 + dir_x * (r2 * cos_t) + dir_y * (r2 * sin_t)

            v1_idx = self.add_vertex(pos1[0], pos1[1], pos1[2])
            v2_idx = self.add_vertex(pos2[0], pos2[1], pos2[2])

            u = u0 + (u1 - u0) * (i / segments)
            uv1_idx = self.add_uv(u, v0)
            uv2_idx = self.add_uv(u, v1)

            ring1_v.append(v1_idx)
            ring1_n.append(norm_idx)
            ring1_uv.append(uv1_idx)

            ring2_v.append(v2_idx)
            ring2_n.append(norm_idx)
            ring2_uv.append(uv2_idx)

        for i in range(segments):
            self.add_quad(
                ring1_v[i], ring2_v[i], ring2_v[i+1], ring1_v[i+1],
                ring1_uv[i], ring2_uv[i], ring2_uv[i+1], ring1_uv[i+1],
                ring1_n[i], ring2_n[i], ring2_n[i+1], ring1_n[i+1]
            )

        if capped:
            c1_v = self.add_vertex(p1[0], p1[1], p1[2])
            n1_idx = self.add_normal(-dir_z[0], -dir_z[1], -dir_z[2])
            c1_uv = self.add_uv((u0+u1)*0.5, v0)

            c2_v = self.add_vertex(p2[0], p2[1], p2[2])
            n2_idx = self.add_normal(dir_z[0], dir_z[1], dir_z[2])
            c2_uv = self.add_uv((u0+u1)*0.5, v1)

            for i in range(segments):
                self.add_tri(c1_v, ring1_v[i+1], ring1_v[i], c1_uv, ring1_uv[i+1], ring1_uv[i], n1_idx, n1_idx, n1_idx)
                self.add_tri(c2_v, ring2_v[i], ring2_v[i+1], c2_uv, ring2_uv[i], ring2_uv[i+1], n2_idx, n2_idx, n2_idx)

    def add_sphere(self, center, radius, rings, sectors, uv_rect, hemi_only=False):
        cx, cy, cz = center
        u0, v0, u1, v1 = uv_rect
        v_grid = []
        n_grid = []
        uv_grid = []

        max_ring = rings // 2 if hemi_only else rings
        for r in range(max_ring + 1):
            phi = math.pi * float(r) / rings
            if hemi_only:
                phi = 0.5 * math.pi * float(r) / max_ring
            sin_p, cos_p = math.sin(phi), math.cos(phi)
            row_v, row_n, row_uv = [], [], []

            for s in range(sectors + 1):
                theta = 2.0 * math.pi * float(s) / sectors
                sin_t, cos_t = math.sin(theta), math.cos(theta)

                nx = sin_p * cos_t
                ny = cos_p
                nz = sin_p * sin_t

                px = cx + radius[0] * nx if isinstance(radius, (list, tuple)) else cx + radius * nx
                py = cy + radius[1] * ny if isinstance(radius, (list, tuple)) else cy + radius * ny
                pz = cz + radius[2] * nz if isinstance(radius, (list, tuple)) else cz + radius * nz

                row_v.append(self.add_vertex(px, py, pz))
                row_n.append(self.add_normal(nx, ny, nz))

                u = u0 + (u1 - u0) * (s / sectors)
                v = v0 + (v1 - v0) * (r / max_ring)
                row_uv.append(self.add_uv(u, v))

            v_grid.append(row_v)
            n_grid.append(row_n)
            uv_grid.append(row_uv)

        for r in range(max_ring):
            for s in range(sectors):
                v1 = v_grid[r][s]
                v2 = v_grid[r+1][s]
                v3 = v_grid[r+1][s+1]
                v4 = v_grid[r][s+1]

                uv1 = uv_grid[r][s]
                uv2 = uv_grid[r+1][s]
                uv3 = uv_grid[r+1][s+1]
                uv4 = uv_grid[r][s+1]

                n1 = n_grid[r][s]
                n2 = n_grid[r+1][s]
                n3 = n_grid[r+1][s+1]
                n4 = n_grid[r][s+1]

                self.add_quad(v1, v2, v3, v4, uv1, uv2, uv3, uv4, n1, n2, n3, n4)

    def write_obj(self, filename, mat_name="Soldier_Mat"):
        with open(filename, 'w') as f:
            f.write(f"# Realistic Soldier 3D Model\n")
            f.write(f"o Soldier_Tactical\n")
            for vx, vy, vz in self.vertices:
                f.write(f"v {vx:.5f} {vy:.5f} {vz:.5f}\n")
            for u, v in self.uvs:
                f.write(f"vt {u:.5f} {v:.5f}\n")
            for nx, ny, nz in self.normals:
                f.write(f"vn {nx:.5f} {ny:.5f} {nz:.5f}\n")
            f.write(f"usemtl {mat_name}\n")
            f.write("s 1\n")
            for face in self.faces:
                f.write("f " + " ".join([f"{v}/{vt}/{vn}" for v, vt, vn in face]) + "\n")
        print(f"Wrote OBJ: {filename} ({len(self.vertices)} verts, {len(self.faces)} faces)")

print("ObjMeshBuilder class defined successfully.")
