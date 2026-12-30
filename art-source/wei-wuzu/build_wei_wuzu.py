"""
戰國初期 魏武卒 重裝步兵 —— 寫實版: 程序化建模 + 骨架 + 蒙皮
執行:  blender -b -P build_wei_wuzu.py      或      python build_wei_wuzu.py (pip 的 bpy)
需要同資料夾的 dims.py 與 organic/*.npz (由 build_organic.py 雕出的臉、手、靴等有機部位)。
輸出: wei_wuzu.blend (含程序化材質) / wei_wuzu.glb (純色材質 + 頂點色)

座標: Z 向上, 角色面向 -Y, 角色左手邊 = +X, 單位公尺。Rest pose = T-pose。
硬質部位 (甲、盔、武器) 以 bone parent 綁在骨頭上; 皮膚、布料、靴子用 Armature 蒙皮, 關節處連續彎曲。
"""
import bpy, bmesh, math, random, bisect, os, sys
from math import sin, cos, pi, radians
from mathutils import Vector, Matrix
import numpy as np

OUT_DIR = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, OUT_DIR)
from dims import *

random.seed(11)
I3 = Matrix.Identity(3)
I4 = Matrix.Identity(4)


def Rx(d, n=3): return Matrix.Rotation(radians(d), n, 'X')
def Ry(d, n=3): return Matrix.Rotation(radians(d), n, 'Y')
def Rz(d, n=3): return Matrix.Rotation(radians(d), n, 'Z')
def T(*v): return Matrix.Translation(Vector(v[0]) if len(v) == 1 else Vector(v))
def MX(s): return Matrix.Diagonal((s, 1, 1, 1))


def sstep(a, b, x):
    t = min(1.0, max(0.0, (x - a) / (b - a)))
    return t * t * (3 - 2 * t)


def lerp_tab(tab, x):
    """tab: [(x, y...)], x 遞增或遞減皆可; 線性內插"""
    if tab[0][0] > tab[-1][0]:
        tab = tab[::-1]
    if x <= tab[0][0]:
        return tab[0][1:]
    for a, b in zip(tab, tab[1:]):
        if x <= b[0]:
            t = (x - a[0]) / (b[0] - a[0])
            return tuple(a[k] + (b[k] - a[k]) * t for k in range(1, len(a)))
    return tab[-1][1:]


def frame(origin, zdir, xhint=(1, 0, 0)):
    z = Vector(zdir).normalized()
    x = Vector(xhint)
    x = (x - x.project(z)).normalized()
    m = Matrix((x, z.cross(x), z)).transposed().to_4x4()
    m.translation = Vector(origin)
    return m


# ----------------------------------------------------------------------------
# 骨架定義
# ----------------------------------------------------------------------------
G_L = Vector(GRIP)
G_R = Vector((-GRIP[0], GRIP[1], GRIP[2]))
HC = Vector(HEAD_C)
BONES = {}


def bone(name, head, tail, parent):
    BONES[name] = (Vector(head), Vector(tail), parent)


bone('root', (0, 0, 0), (0, 0.25, 0), None)
bone('hips', (0, 0, 0.93), (0, 0, 1.03), 'root')
bone('spine', (0, 0, 1.03), (0, 0, 1.20), 'hips')
bone('chest', (0, 0, 1.20), (0, 0, 1.43), 'spine')
bone('neck', (0, 0.012, 1.44), (0, 0.012, 1.50), 'chest')
bone('head', (0, 0.012, 1.50), (0, 0.012, 1.72), 'neck')
bone('plume', (0, 0.004, 1.775), (0, 0.11, 1.89), 'head')
bone('quiver', (-0.16, 0.21, 1.50), (0.09, 0.195, 1.03), 'chest')
bone('flap_front', (0, -0.13, 0.99), (0, -0.17, 0.64), 'hips')
bone('flap_back', (0, 0.13, 0.99), (0, 0.17, 0.64), 'hips')
bone('scabbard', (0.238, -0.13, 0.985), (0.238, 0.43, 0.60), 'hips')
bone('bag', (-0.17, 0.15, 1.00), (-0.19, 0.17, 0.82), 'hips')
for s, sfx in ((1, '.L'), (-1, '.R')):
    bone('shoulder' + sfx, (s * 0.03, 0, 1.42), (s * SH, 0, AZ), 'chest')
    bone('upper_arm' + sfx, (s * SH, 0, AZ), (s * EL, 0, AZ), 'shoulder' + sfx)
    bone('pauldron' + sfx, (s * (SH - 0.03), 0, AZ + 0.06), (s * (SH + 0.20), 0, AZ + 0.06), 'upper_arm' + sfx)
    bone('forearm' + sfx, (s * EL, 0, AZ), (s * WR, 0, AZ), 'upper_arm' + sfx)
    bone('hand' + sfx, (s * WR, 0, AZ), (s * (WR + 0.09), 0, AZ), 'forearm' + sfx)
    bone('fingers' + sfx, (s * (GRIP[0] + 0.020), 0, GRIP[2] + 0.037), (s * (GRIP[0] + 0.034), 0, GRIP[2] - 0.004), 'hand' + sfx)
    bone('thumb' + sfx, (s * (WR + 0.030), -0.034, AZ - 0.014), (s * (GRIP[0] - 0.029), -0.046, GRIP[2] + 0.017), 'hand' + sfx)
    bone('prop' + sfx, (s * GRIP[0], 0, GRIP[2]), (s * GRIP[0], -0.18, GRIP[2]), 'hand' + sfx)
    bone('thigh' + sfx, (s * HIPX, 0, HIPZ), (s * HIPX, -0.008, KNEEZ), 'hips')
    bone('tasset' + sfx, (s * 0.11, 0, 0.99), (s * 0.18, 0, 0.56), 'thigh' + sfx)
    bone('shin' + sfx, (s * HIPX, -0.008, KNEEZ), (s * HIPX, 0, ANKLEZ), 'thigh' + sfx)
    bone('foot' + sfx, (s * HIPX, 0, ANKLEZ), (s * HIPX, -0.17, 0.02), 'shin' + sfx)


# ----------------------------------------------------------------------------
# 姿勢工具: 每根骨頭的旋轉 D 以「T-pose 的世界軸」表示, 沿骨架鏈相乘
# ----------------------------------------------------------------------------
def fk(pose):
    out = {}
    for name, (h, t, par) in BONES.items():
        Lm = T(h) @ pose.get(name, I3).to_4x4() @ T(-h)
        if name == 'hips' and 'hips_loc' in pose:
            Lm = T(pose['hips_loc']) @ Lm
        out[name] = (out[par] @ Lm) if par else Lm
    return out


def parent_rot(pose, name):
    par = BONES[name][2]
    return fk(pose)[par].to_3x3() if par else I3.copy()


def frame3(a, b):
    a = Vector(a).normalized()
    b = Vector(b)
    b = (b - b.project(a)).normalized()
    return Matrix((a, b, a.cross(b))).transposed()


def p_point(pose, name, rest_dir, world_dir):
    tgt = parent_rot(pose, name).inverted() @ Vector(world_dir).normalized()
    pose[name] = Vector(rest_dir).normalized().rotation_difference(tgt).to_matrix()


def p_orient(pose, name, ra, wa, rb, wb):
    pose[name] = parent_rot(pose, name).inverted() @ frame3(wa, wb) @ frame3(ra, rb).transposed()


def p_world(pose, name, Q):
    Rp = parent_rot(pose, name)
    pose[name] = Rp.inverted() @ Q @ Rp @ pose.get(name, I3)


def arm_pose(pose, s, upper_dir, fore_dir, grip_dir, roll=0.0):
    """用世界方向擺手臂: 上臂方向、前臂方向、武器前端方向"""
    sfx = '.L' if s > 0 else '.R'
    p_point(pose, 'upper_arm' + sfx, (s, 0, 0), upper_dir)
    p_orient(pose, 'forearm' + sfx, (s, 0, 0), fore_dir, (0, -1, 0), grip_dir)
    p_point(pose, 'hand' + sfx, (0, -1, 0), grip_dir)
    if roll:
        p_world(pose, 'prop' + sfx, Matrix.Rotation(radians(roll), 3, Vector(grip_dir).normalized()))


def base_stance(spread=6.0, toe=10.0):
    p = {'hips_loc': Vector((0, 0, -(HIPZ - 0.06) * (1 - cos(radians(spread)))))}
    p['thigh.L'] = Ry(-spread); p['thigh.R'] = Ry(spread)
    p['foot.L'] = Ry(spread) @ Rz(toe); p['foot.R'] = Ry(-spread) @ Rz(-toe)
    return p


def pose_ready():
    """三視圖的站姿: 左手持戈拄地, 右手提弩"""
    p = base_stance()
    arm_pose(p, 1, (0.26, 0.12, -1.0), (0.42, -0.85, 0.22), (0, 0, 1))
    b = fk(p)['prop.L'].to_3x3() @ Vector((0, 0, 1))
    p_world(p, 'prop.L', Rz(-math.degrees(math.atan2(b.y, b.x))))       # 援(刃)朝角色左側
    arm_pose(p, -1, (-0.36, -0.03, -1.0), (-0.24, -0.20, -1.0), (-0.30, -0.80, -0.52))
    return p


READY = pose_ready()
GE_BUTT = (fk(READY)['hand.L'] @ G_L).z        # 握點離地高度 -> 握點以下的柄長, 讓鐏剛好拄地

# ----------------------------------------------------------------------------
# 材質 (先建純色版; 存 .blend 前再升級成程序化節點)
# ----------------------------------------------------------------------------
bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
scene.unit_settings.system = 'METRIC'
MATS = {}
MAT_BASE = {}


def principled(m):
    try:
        m.use_nodes = True
    except Exception:
        pass
    b = next((n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED'), None)
    if b is None:
        b = m.node_tree.nodes.new('ShaderNodeBsdfPrincipled')
        o = m.node_tree.nodes.new('ShaderNodeOutputMaterial')
        m.node_tree.links.new(b.outputs[0], o.inputs[0])
    return b


def mat(name, rgb, rough=0.6, metal=0.0, vcol=False):
    m = bpy.data.materials.new(name)
    b = principled(m)
    b.inputs['Base Color'].default_value = (*rgb, 1)
    b.inputs['Roughness'].default_value = rough
    b.inputs['Metallic'].default_value = metal
    if vcol:
        b.inputs['Base Color'].default_value = (1, 1, 1, 1)
        vc = m.node_tree.nodes.new('ShaderNodeVertexColor')
        vc.layer_name = 'Col'
        m.node_tree.links.new(vc.outputs[0], b.inputs['Base Color'])
    m.diffuse_color = (*rgb, 1)
    m.roughness, m.metallic = rough, metal
    MATS[name] = m
    MAT_BASE[name] = (rgb, rough, metal)


mat('skin', (0.42, 0.25, 0.16), 0.55, vcol=True)
mat('lacq1', (0.085, 0.014, 0.012), 0.42)       # 髹漆皮甲片
mat('lacq2', (0.060, 0.012, 0.011), 0.46)
mat('lacq3', (0.110, 0.020, 0.014), 0.40)
mat('cord', (0.040, 0.010, 0.008), 0.85)        # 編甲的絲繩
mat('lacing', (0.045, 0.022, 0.018), 0.85)      # 甲片下的皮襯
mat('cloth', (0.27, 0.23, 0.16), 0.92)          # 麻布深衣
mat('trousers', (0.10, 0.095, 0.06), 0.92)
mat('leather', (0.10, 0.05, 0.025), 0.62)
mat('leather_dark', (0.04, 0.022, 0.013), 0.68)
mat('sash', (0.030, 0.036, 0.055), 0.9)
mat('patina', (0.05, 0.10, 0.07), 0.6, 0.6)    # 青銅綠鏽
mat('bronze', (0.24, 0.15, 0.05), 0.40, 1.0)
mat('blade', (0.30, 0.25, 0.16), 0.24, 1.0)
mat('wood', (0.11, 0.055, 0.025), 0.55)
mat('wood_dark', (0.07, 0.035, 0.02), 0.5)
mat('scabbard', (0.07, 0.012, 0.012), 0.36)
mat('hair', (0.012, 0.010, 0.008), 0.55)
mat('plume', (0.10, 0.07, 0.035), 0.6)
mat('eye_white', (0.50, 0.46, 0.42), 0.18)
mat('iris', (0.045, 0.02, 0.009), 0.08)
mat('pupil', (0.004, 0.004, 0.004), 0.05)
mat('fletch', (0.45, 0.43, 0.37), 0.9)
mat('string', (0.50, 0.44, 0.30), 0.85)
mat('sack', (0.25, 0.21, 0.14), 0.95)
LACQ = ['lacq1', 'lacq1', 'lacq1', 'lacq2', 'lacq3']


# ----------------------------------------------------------------------------
# 幾何工具
# ----------------------------------------------------------------------------
class Part:
    """一個獨立物件。bone 給定 -> 硬綁在該骨頭; wfn 給定 -> 蒙皮 (位置 -> {骨頭: 權重})"""

    def __init__(self, name, bone, group, wfn):
        self.name, self.bone, self.group, self.wfn = name, bone, group, wfn
        self.bm = bmesh.new()
        self.mats, self.groups = [], []
        self.dl = self.bm.verts.layers.deform.verify()
        self.cl = self.bm.verts.layers.float_color.new('Col')

    def mi(self, m):
        if m not in self.mats:
            self.mats.append(m)
        return self.mats.index(m)

    def gi(self, g):
        if g not in self.groups:
            self.groups.append(g)
        return self.groups.index(g)


PARTS = {}


def part(name, bone=None, group='Body', wfn=None):
    if name not in PARTS:
        PARTS[name] = Part(name, bone, group, wfn)
    return PARTS[name]


def sgnpow(v, e):
    return math.copysign(abs(v) ** e, v)


def se(theta, rx, ry, n=2.0):
    e = 2.0 / n
    return sgnpow(cos(theta), e) * rx, sgnpow(sin(theta), e) * ry


_arc_cache = {}


def se_arc(frac, rx, ry, n):
    """依弧長比例 (0..1, 0 = +X, 0.25 = +Y) 取超橢圓上的點"""
    key = (round(rx, 4), round(ry, 4), n)
    tab = _arc_cache.get(key)
    if tab is None:
        N = 360
        pts = [se(2 * pi * i / N, rx, ry, n) for i in range(N + 1)]
        cum = [0.0]
        for a, b in zip(pts, pts[1:]):
            cum.append(cum[-1] + math.hypot(b[0] - a[0], b[1] - a[1]))
        tab = (pts, cum)
        _arc_cache[key] = tab
    pts, cum = tab
    target = (frac % 1.0) * cum[-1]
    i = min(bisect.bisect_right(cum, target) - 1, len(pts) - 2)
    seg = cum[i + 1] - cum[i]
    t = (target - cum[i]) / seg if seg > 0 else 0.0
    return (pts[i][0] + (pts[i + 1][0] - pts[i][0]) * t, pts[i][1] + (pts[i + 1][1] - pts[i][1]) * t)


def _finish(p, faces, mat_name, smooth):
    mi = p.mi(mat_name)
    for f in faces:
        f.material_index = mi
        f.smooth = smooth
    return faces


def loft(p, rings, mat_name, seg=24, M=None, caps=(True, True), n=2.0, smooth=True, a0=0.0, a1=2 * pi):
    """rings: [(cx, cy, cz, rx, ry)], 截面在 local XY, 沿 local Z 堆疊"""
    bm = p.bm
    M = I4 if M is None else M
    full = abs((a1 - a0) - 2 * pi) < 1e-6
    cnt = seg if full else seg + 1
    loops = []
    for (cx, cy, cz, rx, ry) in rings:
        loop = []
        for i in range(cnt):
            x, y = se(a0 + (a1 - a0) * i / seg, rx, ry, n)
            loop.append(bm.verts.new(M @ Vector((cx + x, cy + y, cz))))
        loops.append(loop)
    faces = []
    for a, b in zip(loops, loops[1:]):
        for i in range(seg):
            j = (i + 1) % cnt
            faces.append(bm.faces.new((a[i], a[j], b[j], b[i])))
    if full:
        if caps[0]:
            faces.append(bm.faces.new(loops[0][::-1]))
        if caps[1]:
            faces.append(bm.faces.new(loops[-1]))
    return _finish(p, faces, mat_name, smooth)


def band(p, c, z0, z1, rx, ry, mat_name, M=None, seg=24, n=2.0):
    return loft(p, [(c[0], c[1], z0, rx, ry), (c[0], c[1], z1, rx, ry)], mat_name, seg=seg, M=M, n=n, smooth=False)


def sphere(p, c, r, mat_name, seg=12, rings=7, scale=(1, 1, 1), M=None):
    rr = []
    for k in range(rings + 1):
        phi = 0.15 + (pi - 0.30) * k / rings
        rr.append((c[0], c[1], c[2] - r * scale[2] * cos(phi), r * scale[0] * sin(phi), r * scale[1] * sin(phi)))
    return loft(p, rr, mat_name, seg=seg, M=M)


def box(p, c, size, mat_name, M=None, taper=1.0, smooth=False):
    bm = p.bm
    M = I4 if M is None else M
    c = Vector(c)
    sx, sy, sz = size[0] / 2, size[1] / 2, size[2] / 2
    vs = []
    for z, k in ((-sz, 1.0), (sz, taper)):
        for x, y in ((-sx, -sy), (sx, -sy), (sx, sy), (-sx, sy)):
            vs.append(bm.verts.new(M @ (c + Vector((x * k, y * k, z)))))
    idx = [(3, 2, 1, 0), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)]
    return _finish(p, [bm.faces.new([vs[i] for i in f]) for f in idx], mat_name, smooth)


def tube(p, pts, radii, mat_name, seg=8, caps=True, up=(0, 0, 1), smooth=True, closed=False,
         normals=None, phase=0.0, M=None):
    """沿路徑的管; radii 可為單值或每點 (rn, rb)"""
    bm = p.bm
    M = I4 if M is None else M
    pts = [M @ Vector(q) for q in pts]
    n = len(pts)
    if isinstance(radii, (int, float)):
        radii = [radii] * n
    up = M.to_3x3() @ Vector(up)
    loops, nrm = [], None
    for i in range(n):
        if closed:
            t = (pts[(i + 1) % n] - pts[(i - 1) % n]).normalized()
        else:
            t = (pts[min(i + 1, n - 1)] - pts[max(i - 1, 0)]).normalized()
        if normals is not None:
            nrm = M.to_3x3() @ Vector(normals[i])
        elif nrm is None:
            nrm = up.copy()
            if (nrm - nrm.project(t)).length < 1e-4:
                nrm = Vector((1, 0, 0))
        nrm = (nrm - nrm.project(t)).normalized()
        b = t.cross(nrm)
        r = radii[i]
        rn, rb = r if isinstance(r, (tuple, list)) else (r, r)
        loops.append([bm.verts.new(pts[i] + nrm * cos(phase + 2 * pi * k / seg) * rn
                                   + b * sin(phase + 2 * pi * k / seg) * rb) for k in range(seg)])
    faces = []
    pairs = list(zip(loops, loops[1:])) + ([(loops[-1], loops[0])] if closed else [])
    for a, b in pairs:
        for i in range(seg):
            j = (i + 1) % seg
            faces.append(bm.faces.new((a[i], a[j], b[j], b[i])))
    if caps and not closed:
        faces.append(bm.faces.new(loops[0][::-1]))
        faces.append(bm.faces.new(loops[-1]))
    return _finish(p, faces, mat_name, smooth)


def ribbon(p, pts, normals, width, thick, mat_name, closed=False, M=None):
    r = (thick / 2 * math.sqrt(2), width / 2 * math.sqrt(2))
    return tube(p, pts, [r] * len(pts), mat_name, seg=4, normals=normals, phase=pi / 4, smooth=False, closed=closed, M=M)


def sheet(p, S, nu, nv, mat_name, closed_u=False, thick=0.0, smooth=True):
    """參數曲面 S(u, v) (u, v 皆 0..1) -> 四邊形網格; thick != 0 時沿法線加厚成有厚度的布/皮"""
    bm = p.bm
    cols = nu if closed_u else nu + 1

    def grid(off):
        g = []
        for j in range(nv + 1):
            row = []
            for i in range(cols):
                u, v = i / nu, j / nv
                q = S(u, v)
                if off:
                    e = 2e-3
                    q = q + (S(u + e, v) - S(u - e, v)).cross(S(u, v + e) - S(u, v - e)).normalized() * off
                row.append(bm.verts.new(q))
            g.append(row)
        return g

    def quads(g):
        return [bm.faces.new((g[j][i], g[j][(i + 1) % cols], g[j + 1][(i + 1) % cols], g[j + 1][i]))
                for j in range(nv) for i in range(nu)]

    g0 = grid(0)
    faces = quads(g0)
    if thick:
        g1 = grid(thick)
        faces += quads(g1)
        for j in (0, nv):
            for i in range(nu):
                i2 = (i + 1) % cols
                faces.append(bm.faces.new((g0[j][i], g0[j][i2], g1[j][i2], g1[j][i])))
        if not closed_u:
            for i in (0, nu):
                for j in range(nv):
                    faces.append(bm.faces.new((g0[j][i], g0[j + 1][i], g1[j + 1][i], g1[j][i])))
    return _finish(p, faces, mat_name, smooth)


def folds(theta, z, k, seed=0.0):
    """布料的縱向皺褶 (-1..1)"""
    return (0.55 * sin(k * theta + 2.5 * sin(z * 9 + seed) + seed)
            + 0.30 * sin((2 * k + 1) * theta + seed * 2.1 + z * 14)
            + 0.15 * sin((4 * k + 1) * theta + seed * 3.7 - z * 23))


def prof_surface(profile, n, off=0.0, M=None):
    """profile: [(z, rx, ry, cy)] 由上到下; 回傳 S(u, v): u=弧長比例, v=profile 浮點索引"""
    def S(u, v):
        v = max(0.0, min(len(profile) - 1.0, v))
        i = min(int(v), len(profile) - 2)
        t = v - i
        z, rx, ry, cy = [profile[i][k] + (profile[i + 1][k] - profile[i][k]) * t for k in range(4)]
        x, y = se_arc(u, rx + off, ry + off, n)
        q = Vector((x, cy + y, z))
        return q if M is None else M @ q
    return S


OUTLINE = [(-1, -0.72), (-0.78, -1), (0.78, -1), (1, -0.72), (1, 0.80), (0.84, 1), (-0.84, 1), (-1, 0.80)]


def lamellar(p, S, u0, u1, nu, v0, v1, nv, inside, th=0.0034, wf=0.585, hf=0.62, cords=True, mats=LACQ):
    """在曲面 S(u,v) 上鋪甲片: 削角矩形、左右與上下互相壓疊、每片兩道編繩。v 增加的方向為「下」。"""
    bm = p.bm
    du, dv = (u1 - u0) / nu, (v1 - v0) / nv
    for j in range(nv):
        v = v0 + (j + 0.5) * dv
        for i in range(nu):
            u = u0 + (i + 0.5) * du
            c = S(u, v)
            tu = S(u + du * 0.5, v) - S(u - du * 0.5, v)
            tv = S(u, v + dv * 0.5) - S(u, v - dv * 0.5)
            eu, ev = tu.normalized(), tv.normalized()
            nrm = eu.cross(ev).normalized()
            if nrm.dot(c - inside(c)) < 0:
                nrm = -nrm
            rot = random.uniform(-0.035, 0.035)
            eu, ev = (eu + ev * rot).normalized(), (ev - eu * rot).normalized()
            w, h = tu.length * wf, tv.length * hf
            jit = random.uniform(0, 0.0008)

            def lift(a, b):
                return 0.0012 + jit + th * 0.55 * (a * 0.5 + 0.5) + th * 0.95 * (b * 0.5 + 0.5)

            base = [bm.verts.new(c + eu * (a * w) + ev * (b * h) + nrm * lift(a, b)) for a, b in OUTLINE]
            top = [bm.verts.new(c + eu * (a * w * 0.93) + ev * (b * h * 0.95) + nrm * (lift(a, b) + th)) for a, b in OUTLINE]
            ctr = bm.verts.new(c + nrm * (lift(0, 0) + th + 0.0016))                     # 中央微凸
            faces = [bm.faces.new((top[k], top[(k + 1) % 8], ctr)) for k in range(8)]
            faces += [bm.faces.new((base[k], base[(k + 1) % 8], top[(k + 1) % 8], top[k])) for k in range(8)]
            _finish(p, faces, random.choice(mats), True)
            for k in range(8):
                bm.edges.get((top[k], top[(k + 1) % 8])).smooth = False
                bm.edges.get((base[k], top[k])).smooth = False
            if cords:                                                                    # 編繩結 (上二下二)
                for a, b in ((-0.42, -0.50), (0.42, -0.50), (-0.42, 0.42), (0.42, 0.42)):
                    cc = c + eu * (a * w) + ev * (b * h)
                    z0 = lift(a, b) + th + 0.0010
                    ring = [bm.verts.new(cc + (eu * cos(q) + ev * sin(q) * 1.5) * 0.0021 + nrm * (z0 - 0.0006)) for q in [pi / 3 * i for i in range(6)]]
                    tip = bm.verts.new(cc + nrm * (z0 + 0.0012))
                    _finish(p, [bm.faces.new((ring[i], ring[(i + 1) % 6], tip)) for i in range(6)], 'cord', True)


def rivets(p, pts, r, mat_name, M=None):
    for q in pts:
        sphere(p, q, r, mat_name, seg=8, rings=4, M=M)


def add_mesh(p, d, mat_name, mats=None, fmask=None, mirror=False, weights=None, col=True):
    """把 npz 網格 (v, f, 可選 col/mat) 加進部件。mirror: 鏡射到右側。weights: {骨頭: 每頂點權重}"""
    bm = p.bm
    V, Fc = d['v'], d['f']
    C = d['col'] if (col and 'col' in d) else None
    fm = d['mat'] if (mats and 'mat' in d) else None
    vmap = {}
    faces_by_mat = {}
    for fi in range(len(Fc)):
        if fmask is not None and not fmask[fi]:
            continue
        vs = []
        for vi in Fc[fi]:
            vi = int(vi)
            bv = vmap.get(vi)
            if bv is None:
                x, y, z = V[vi]
                bv = bm.verts.new((-x if mirror else x, y, z))
                if C is not None:
                    bv[p.cl] = (C[vi][0] * 0.74, C[vi][1] * 0.68, C[vi][2] * 0.62, 1.0)
                if weights:
                    for g, w in weights.items():
                        if w[vi] > 1e-4:
                            bv[p.dl][p.gi(g)] = float(w[vi])
                vmap[vi] = bv
            vs.append(bv)
        if mirror:
            vs = vs[::-1]
        try:
            f = bm.faces.new(vs)
        except ValueError:
            continue
        faces_by_mat.setdefault(mats[int(fm[fi])] if fm is not None else mat_name, []).append(f)
    for m, fs in faces_by_mat.items():
        _finish(p, fs, m, True)


def load(name):
    return np.load(os.path.join(OUT_DIR, 'organic', name + '.npz'))


# ----------------------------------------------------------------------------
# 蒙皮權重函式 (依 rest 位置)
# ----------------------------------------------------------------------------
def arm_w(sfx):
    def w(co):
        x = abs(co.x)
        ts = sstep(SH - 0.04, SH + 0.04, x)
        te = sstep(EL - 0.035, EL + 0.035, x)
        tw = sstep(WR - 0.012, WR + 0.020, x)
        return {'shoulder' + sfx: 1 - ts, 'upper_arm' + sfx: ts * (1 - te), 'forearm' + sfx: te * (1 - tw), 'hand' + sfx: tw}
    return w


def leg_w(sfx):
    def w(co):
        th = sstep(HIPZ - 0.03, HIPZ + 0.05, co.z)
        tk = sstep(KNEEZ - 0.05, KNEEZ + 0.05, co.z)
        ta = sstep(ANKLEZ - 0.02, ANKLEZ + 0.04, co.z)
        return {'hips': th, 'thigh' + sfx: (1 - th) * tk, 'shin' + sfx: (1 - tk) * ta, 'foot' + sfx: 1 - ta}
    return w


def head_w(co):
    s = co.z + 1.2 * max(0.0, -co.y - 0.02)
    th = sstep(1.490, 1.535, s)
    tc = 1 - sstep(1.445, 1.490, s)
    return {'head': th, 'chest': (1 - th) * tc, 'neck': (1 - th) * (1 - tc)}


# ----------------------------------------------------------------------------
# 軀幹 (三屬之甲: 上身甲)
# ----------------------------------------------------------------------------
NT = 2.4
TORSO = [(1.468, 0.072, 0.072, 0.014), (1.432, 0.174, 0.112, 0.006), (1.345, 0.190, 0.135, -0.004),
         (1.260, 0.186, 0.140, -0.008), (1.175, 0.176, 0.134, -0.006), (1.090, 0.170, 0.130, -0.002),
         (1.005, 0.172, 0.130, 0.0), (0.960, 0.174, 0.132, 0.0)]
S_TORSO = prof_surface(TORSO, NT)


def torso_at(u, z, off=0.0):
    for i in range(len(TORSO) - 1):
        if TORSO[i][0] >= z >= TORSO[i + 1][0]:
            t = (TORSO[i][0] - z) / (TORSO[i][0] - TORSO[i + 1][0])
            return prof_surface(TORSO, NT, off)(u, i + t)
    return prof_surface(TORSO, NT, off)(u, len(TORSO) - 1)


def axis_z(c):
    return Vector((0, 0, c.z))


def rings_of(profile, i0, i1, shrink=0.0):
    return [(0, cy, z, rx - shrink, ry - shrink) for (z, rx, ry, cy) in profile[i0:i1 + 1]]


P = part('Torso_Chest', 'chest')
loft(P, rings_of(TORSO, 0, 3), 'lacing', seg=40, n=NT)
lamellar(P, S_TORSO, 0, 1, 24, 0.06, 1, 3, axis_z)                 # 肩
lamellar(P, S_TORSO, 0, 1, 28, 1, 3, 4, axis_z)                    # 胸
tube(P, [Vector((0.076 * cos(a), 0.014 + 0.076 * sin(a), 1.469)) for a in [2 * pi * k / 28 for k in range(28)]],
     [(0.006, 0.0075)] * 28, 'leather_dark', seg=6, closed=True)   # 領口包邊
# 交領右衽: 左襟壓右襟
for s, off in ((-1, 0.0), (1, 0.005)):
    pts, nrms = [], []
    for k in range(15):
        t = k / 14
        a = radians(90 - s * (10 + 215 * t))
        r = 0.064 + off + 0.014 * t * t
        q = Vector((r * cos(a), 0.022 + r * 0.98 * sin(a), 1.497 - 0.058 * t ** 1.3))
        pts.append(q)
        nrms.append(Vector((cos(a), sin(a), 0.5)).normalized())
    ribbon(P, pts, nrms, 0.034, 0.006, 'cloth')

P = part('Torso_Abdomen', 'spine')
loft(P, [(0, -0.006, 1.30, 0.176, 0.128)] + rings_of(TORSO, 3, 7, 0.003), 'lacing', seg=40, n=NT)
lamellar(P, S_TORSO, 0, 1, 28, 3, 6, 6, axis_z)

# 箭箙背帶: 右肩 -> 左腰, 繞背一圈
P = part('Quiver_Strap', 'chest', 'Gear')
pts, nrms = [], []


def _strap(u, z):
    q = torso_at(u, z, 0.013)
    pts.append(q)
    nrms.append(Vector((q.x, q.y, 0)).normalized())


for i in range(17):
    t = i / 16
    _strap(0.645 + 0.355 * t, 1.415 - 0.325 * t)
for i in range(1, 17):
    t = i / 16
    _strap(0.375 * t, 1.09 + 0.325 * t)
pts.append(Vector((-0.118, 0.012, 1.458))); nrms.append(Vector((-0.45, 0, 1)).normalized())
ribbon(P, pts, nrms, 0.034, 0.006, 'leather', closed=True)
q = torso_at(0.80, 1.415 - 0.325 * (0.155 / 0.355), 0.018)
box(P, (0, 0, 0), (0.044, 0.008, 0.034), 'bronze', M=T(q) @ Rz(math.degrees(math.atan2(q.y, q.x)) + 90, 4) @ Ry(-38, 4))   # 帶扣

# ----------------------------------------------------------------------------
# 頭 / 眼 / 鬚眉 / 兜鍪
# ----------------------------------------------------------------------------
P = part('Head', group='Body', wfn=head_w)
add_mesh(P, load('head'), 'skin')
P = part('FaceHair', 'head')
add_mesh(P, load('hair'), 'hair')
P = part('Eyes', 'head')
ER = EYE_R * HEAD_S
for s in (1, -1):
    ME = T(HC + Vector((s * EYE[0], EYE[1], EYE[2])) * HEAD_S) @ Rx(90, 4)      # local z = 視線方向 (-Y)

    def ring(deg, k=1.0):
        return (0, 0, ER * k * cos(radians(deg)), ER * k * sin(radians(deg)), ER * k * sin(radians(deg)))
    loft(P, [ring(175), ring(150), ring(120), ring(90), ring(65), ring(45), ring(31)], 'eye_white', seg=20, M=ME, caps=(True, False))
    loft(P, [ring(31), ring(28, 1.004), ring(20, 1.008), ring(10, 1.010)], 'iris', seg=20, M=ME, caps=(False, False))
    loft(P, [ring(10, 1.010), ring(5, 1.011), ring(1, 1.011)], 'pupil', seg=20, M=ME, caps=(False, True))

# 兜鍪原本以 1.15 倍的頭設計, 用 HM 縮放對到寫實頭型
HM = T(HC + Vector((0, 0, 0.006))) @ Matrix.Scale(HEAD_S / 1.15, 4) @ T(0, 0, -1.602)
P = part('Helmet', 'head')
HY = 0.004
loft(P, [(0, HY, 1.640, 0.100, 0.116), (0, HY, 1.680, 0.099, 0.114), (0, HY, 1.715, 0.089, 0.103),
         (0, HY, 1.745, 0.068, 0.078), (0, HY, 1.762, 0.038, 0.044), (0, HY, 1.770, 0.012, 0.014)],
     'patina', seg=40, caps=(False, True), M=HM)
loft(P, [(0, HY, 1.632, 0.1020, 0.1180), (0, HY, 1.635, 0.1040, 0.1200), (0, HY, 1.647, 0.1040, 0.1200), (0, HY, 1.650, 0.1015, 0.1175)],
     'bronze', seg=40, M=HM, caps=(False, False))                                                    # 盔緣
tube(P, [(0, HY - 0.118, 1.652), (0, HY - 0.110, 1.690), (0, HY - 0.093, 1.728), (0, HY - 0.062, 1.756), (0, HY, 1.772),
         (0, HY + 0.062, 1.756), (0, HY + 0.093, 1.728), (0, HY + 0.110, 1.690), (0, HY + 0.118, 1.652)],
     [(0.004, 0.011)] * 9, 'bronze', seg=8, up=(0, -1, 0), M=HM)                                     # 盔脊
rivets(P, [(0.101 * cos(a), HY + 0.116 * sin(a), 1.672) for a in [radians(18 + 36 * k) for k in range(10)]], 0.005, 'bronze', HM)
rivets(P, [(0.074 * cos(a), HY + 0.085 * sin(a), 1.738) for a in [radians(36 * k) for k in range(10) if k not in (2, 7)]], 0.0045, 'bronze', HM)
loft(P, [(0, HY, 1.640, 0.102, 0.118), (0, HY, 1.572, 0.106, 0.121)], 'patina', seg=32, a0=radians(-32), a1=radians(212), M=HM)
for s, a0, a1 in ((1, -54, -8), (-1, 188, 234)):                                                     # 護頰
    loft(P, [(0, HY, 1.640, 0.1025, 0.1185), (0, HY, 1.56, 0.102, 0.116), (0, HY, 1.515, 0.096, 0.109), (0, HY, 1.497, 0.089, 0.101)],
         'patina', seg=8, a0=radians(a0), a1=radians(a1), M=HM)
    loft(P, [(0, HY, 1.500, 0.0915, 0.1035), (0, HY, 1.490, 0.089, 0.101)], 'bronze', seg=8, a0=radians(a0), a1=radians(a1), smooth=False, M=HM)
NECKG = [(1.578, 0.108, 0.123, HY + 0.004), (1.462, 0.134, 0.148, HY + 0.014)]
loft(P, [(0, cy, z, rx, ry) for (z, rx, ry, cy) in NECKG], 'lacing', seg=28, a0=radians(-14), a1=radians(194), M=HM)
lamellar(P, prof_surface(NECKG, 2.0, M=HM), -0.035, 0.535, 18, 0, 1, 3, lambda c: Vector((HC.x, HC.y, c.z)), th=0.003)   # 頓項
loft(P, [(0, HY, 1.765, 0.016, 0.016), (0, HY, 1.790, 0.011, 0.011), (0, HY, 1.800, 0.017, 0.017), (0, HY, 1.806, 0.012, 0.012)],
     'bronze', seg=14, M=HM)
P = part('Plume', 'plume')                                                                           # 馬尾纓
for k in range(80):
    ox, oy = random.gauss(0, 0.016), random.gauss(0, 0.009)
    Lk = random.uniform(0.75, 1.15)
    path = [(ox * 0.15, HY + oy * 0.2, 1.800), (ox * 0.5, HY + 0.006 + oy, 1.800 + 0.07 * Lk), (ox, HY + 0.045 + oy, 1.800 + 0.125 * Lk),
            (ox * 1.3, HY + 0.10 + oy, 1.800 + 0.135 * Lk), (ox * 1.5, HY + 0.155 + oy, 1.800 + 0.10 * Lk),
            (ox * 1.7, HY + 0.195 + oy, 1.800 + 0.03 * Lk), (ox * 1.9, HY + 0.215 + oy * 2, 1.800 - 0.07 * Lk)]
    tube(P, path, [0.0045, 0.0050, 0.0050, 0.0045, 0.0040, 0.0030, 0.0008], 'plume', seg=5, M=HM)

# ----------------------------------------------------------------------------
# 腰帶 / 骨盆 / 前後甲裙片
# ----------------------------------------------------------------------------
P = part('Hips_Belt', 'hips')
loft(P, [(0, 0, 1.0, 0.165, 0.120), (0, 0, 0.87, 0.165, 0.118), (0, 0, 0.80, 0.10, 0.085), (0, 0, 0.78, 0.045, 0.045)],
     'trousers', seg=24, n=NT)


def S_sash(u, v):
    z = 0.972 + 0.075 * v
    rx, ry = 0.184, 0.142
    th = 2 * pi * u
    k = 1 + 0.012 * sin(z * 260 + 3 * sin(th * 3)) + 0.006 * sin(th * 23)        # 橫向纏繞皺褶
    x, y = se(th, rx * k, ry * k, NT)
    return Vector((x, y, z))


sheet(P, S_sash, 72, 14, 'sash', closed_u=True, thick=-0.004)
band(P, (0, 0), 0.997, 1.027, 0.192, 0.150, 'leather', seg=48, n=NT)
box(P, (0, -0.154, 1.012), (0.050, 0.010, 0.040), 'bronze')                                          # 帶扣
box(P, (0, -0.160, 1.012), (0.024, 0.006, 0.018), 'patina')
MP = T(0.115, -0.150, 0.955) @ Rz(24, 4)                                                             # 腰包
box(P, (0, 0, 0), (0.072, 0.034, 0.082), 'leather', M=MP, taper=0.88)
box(P, (0, -0.003, 0.028), (0.076, 0.038, 0.034), 'leather_dark', M=MP)
box(P, (0, -0.022, 0.016), (0.012, 0.006, 0.012), 'bronze', M=MP)

SKIRT = [(1.000, 0.176, 0.134, 0.0), (0.800, 0.200, 0.160, -0.004), (0.520, 0.222, 0.185, -0.008)]


def hem_surface(a0, a1, z0, z1, seed, shrink=0.012):
    """深衣下襬: 沿甲裙內側垂下的麻布, 帶縱向皺褶與不齊的下緣"""
    def S(u, v):
        th = a0 + (a1 - a0) * u
        z = z0 + (z1 - z0) * v
        rx, ry, cy = lerp_tab(SKIRT, z) if z >= 0.52 else lerp_tab([(0.52, 0.222, 0.185, -0.008), (0.40, 0.232, 0.196, -0.010)], z)
        k = 1 + (0.02 + 0.05 * v) * folds(th, z, 9, seed)
        x, y = se(th, (rx - shrink) * k, (ry - shrink) * k, NT)
        return Vector((x, cy + y, z - 0.012 * v * (0.5 + 0.5 * sin(th * 7 + seed))))
    return S


for nm, bn, uc, a_c in (('Flap_Front', 'flap_front', 0.75, -pi / 2), ('Flap_Back', 'flap_back', 0.25, pi / 2)):
    P = part(nm, bn)
    prof = [(0.992, 0.176, 0.134, 0.0), (0.800, 0.200, 0.160, -0.004), (0.640, 0.213, 0.175, -0.006)]
    loft(P, [(0, cy, z, rx + 0.011, ry + 0.011) for (z, rx, ry, cy) in prof], 'lacing', seg=10, n=NT, a0=a_c - 0.40, a1=a_c + 0.40)
    lamellar(P, prof_surface(prof, NT, 0.013), uc - 0.075, uc + 0.075, 5, 0, 2, 8, axis_z)
    sheet(P, hem_surface(a_c - 0.55, a_c + 0.55, 0.97, 0.445, 3.0 + a_c, 0.022), 20, 20, 'cloth', thick=-0.003)

# ----------------------------------------------------------------------------
# 左右對稱部位
# ----------------------------------------------------------------------------
ARM, HAND, BOOT, BRACER = load('arm'), load('hand'), load('boot'), load('bracer')
_ac = ARM['v'][ARM['f']].mean(axis=1)
_bc = BOOT['v'][BOOT['f']].mean(axis=1)
_hf = HAND['f']
_hw = (HAND['w_fingers'][_hf].mean(axis=1), HAND['w_thumb'][_hf].mean(axis=1))
TROUSER_R = [(0.96, 0.086, 0.0, 0.03), (0.80, 0.088, 0.0, 0.045), (0.62, 0.078, -0.004, 0.05), (0.50, 0.069, -0.008, 0.06),
             (0.445, 0.074, -0.004, 0.10), (0.415, 0.071, 0.002, 0.10), (0.392, 0.050, 0.006, 0.04), (0.37, 0.046, 0.006, 0.0)]


def build_side(s):
    sfx = '.L' if s > 0 else '.R'
    mir = s < 0
    mx = MX(s)
    A = mx @ T(0, 0, AZ) @ Ry(90, 4)       # 手臂座標: local z = 沿手臂向外, local x = 向下, local y = 世界 y
    aw, lw = arm_w(sfx), leg_w(sfx)

    # --- 上臂: 皮膚 + 麻布袖 (有厚度、有皺褶) ---
    P = part('UpperArm' + sfx, wfn=aw)
    add_mesh(P, ARM, 'skin', fmask=_ac[:, 0] < EL, mirror=mir)
    x0, x1 = SH - 0.065, EL - 0.040

    def S_sleeve(u, v):
        th = 2 * pi * u
        x = x0 + (x1 - x0) * v
        r = 0.057 + 0.006 * v * v
        k = 1 + (0.035 + 0.03 * v) * folds(th, x * 2, 4, 1.3 * s) + 0.02 * sin(x * 75 + 2 * sin(th * 2)) * (1 - v)
        return mx @ Vector((x + 0.006 * v * sin(th * 3 + s), r * k * sin(th) * 1.02, AZ - 0.004 - r * k * cos(th)))
    sheet(P, S_sleeve, 40, 22, 'cloth', closed_u=True, thick=0.0035 * s)

    # --- 披膊 (肩甲) ---
    P = part('Pauldron' + sfx, 'pauldron' + sfx)
    z0, z1 = SH - 0.030, SH + 0.215

    def S_p(u, v):
        t = radians(76 + 208 * u)
        r = 0.071 + 0.007 * v
        return A @ Vector((r * cos(t), r * sin(t) * 1.04, z0 + (z1 - z0) * v))
    loft(P, [(0, 0, z0, 0.069, 0.072), (0, 0, z1, 0.076, 0.079)], 'lacing', seg=18, M=A, a0=radians(76), a1=radians(284))
    lamellar(P, S_p, 0, 1, 7, 0, 1, 5, lambda c: Vector((c.x, 0, AZ)))
    loft(P, [(0, 0, z1 - 0.006, 0.0805, 0.0835), (0, 0, z1 + 0.030, 0.0830, 0.0860)], 'patina', seg=18, M=A,
         a0=radians(76), a1=radians(284), smooth=False)                                              # 青綠包邊
    rivets(P, [A @ Vector((0.0845 * cos(radians(a)), 0.0875 * sin(radians(a)), z1 + 0.012)) for a in range(92, 272, 22)], 0.0045, 'bronze')

    # --- 前臂: 皮膚 + 護臂 ---
    P = part('Forearm' + sfx, wfn=aw)
    add_mesh(P, ARM, 'skin', fmask=_ac[:, 0] >= EL, mirror=mir)
    add_mesh(P, BRACER, 'leather', mats=['leather', 'leather_dark'], mirror=mir)

    # --- 手掌 / 四指 / 拇指 ---
    hw = {'fingers' + sfx: HAND['w_fingers'], 'thumb' + sfx: HAND['w_thumb']}
    hx = HAND['v'][:, 0]
    tw = np.clip((hx - (WR - 0.012)) / 0.032, 0, 1)
    tw = tw * tw * (3 - 2 * tw)
    rest = 1 - HAND['w_fingers'] - HAND['w_thumb']
    hw['hand' + sfx] = rest * tw
    hw['forearm' + sfx] = rest * (1 - tw)
    add_mesh(part('Hand' + sfx, wfn=aw), HAND, 'skin', fmask=(_hw[0] < 0.5) & (_hw[1] < 0.5), mirror=mir, weights=hw)
    add_mesh(part('Fingers' + sfx, wfn=aw), HAND, 'skin', fmask=_hw[0] >= 0.5, mirror=mir, weights=hw)
    add_mesh(part('Thumb' + sfx, wfn=aw), HAND, 'skin', fmask=_hw[1] >= 0.5, mirror=mir, weights=hw)

    # --- 褲 (大腿 / 小腿, 膝蓋處同一圈頂點 -> 彎曲連續) ---
    def S_trouser(z_a, z_b):
        def S(u, v):
            th = 2 * pi * u
            z = z_a + (z_b - z_a) * v
            r, cy, amp = lerp_tab(TROUSER_R, z)
            k = 1 + amp * folds(th, z, 5, 2.0 * s) + 0.018 * sin(z * 85 + 3 * sin(th * 2 + s)) * sstep(0.60, 0.50, z)
            return mx @ Vector((HIPX + r * k * cos(th), cy + r * 1.05 * k * sin(th), z))
        return S
    sheet(part('Thigh' + sfx, wfn=lw), S_trouser(0.96, KNEEZ), 36, 40, 'trousers', closed_u=True)
    P = part('Shin' + sfx, wfn=lw)
    sheet(P, S_trouser(KNEEZ, 0.37), 36, 22, 'trousers', closed_u=True)
    add_mesh(P, BOOT, 'leather', mats=['leather', 'leather_dark'], fmask=_bc[:, 2] >= 0.115, mirror=mir)     # 靴筒 (脛繳)
    add_mesh(part('Foot' + sfx, wfn=lw), BOOT, 'leather', mats=['leather', 'leather_dark'], fmask=_bc[:, 2] < 0.115, mirror=mir)

    # --- 髀褌 (大腿甲裙, 跟著 thigh 動) + 深衣下襬 ---
    P = part('Tasset' + sfx, 'tasset' + sfx)
    a0, a1 = (-pi / 2, pi / 2) if s > 0 else (pi / 2, 3 * pi / 2)
    u0, u1 = (-0.25, 0.25) if s > 0 else (0.25, 0.75)
    loft(P, [(0, cy, z, rx, ry) for (z, rx, ry, cy) in SKIRT], 'lacing', seg=22, n=NT, a0=a0, a1=a1)
    lamellar(P, prof_surface(SKIRT, NT), u0, u1, 16, 0, 2, 11, axis_z)
    loft(P, [(0, -0.008, 0.530, 0.2275, 0.1905), (0, -0.008, 0.512, 0.2285, 0.1915)], 'leather_dark', seg=22, n=NT, a0=a0, a1=a1, smooth=False)
    sheet(P, hem_surface(a0, a1, 0.62, 0.445, 1.7 * s), 44, 10, 'cloth', thick=-0.003)


build_side(1)
build_side(-1)

# ----------------------------------------------------------------------------
# 裝備: 箭箙 / 劍 / 乾糧袋
# ----------------------------------------------------------------------------
P = part('Quiver', 'quiver', 'Gear')
QT, QB = BONES['quiver'][0], BONES['quiver'][1]
QL = (QT - QB).length
MQ = frame(QB, QT - QB, (1, 0, 0.4))
loft(P, [(0, 0, 0.0, 0.030, 0.026), (0, 0, 0.012, 0.046, 0.038), (0, 0, 0.03, 0.050, 0.041), (0, 0, QL - 0.03, 0.055, 0.045),
         (0, 0, QL, 0.058, 0.047), (0, 0, QL - 0.004, 0.053, 0.042), (0, 0, QL - 0.06, 0.050, 0.040)], 'leather', seg=28, M=MQ, caps=(True, True))
for z in (0.07, QL * 0.5, QL - 0.04):
    band(P, (0, 0), z - 0.011, z + 0.011, 0.0535 + 0.005 * z / QL, 0.044 + 0.004 * z / QL, 'leather_dark', M=MQ, seg=28)
for k in range(9):
    ang = 2 * pi * k / 9 + random.uniform(-0.3, 0.3)
    rr = random.uniform(0.010, 0.034)
    Ma = MQ @ T(rr * cos(ang), rr * 0.72 * sin(ang), 0.25) @ Rx(random.uniform(-3.5, 3.5), 4) @ Ry(random.uniform(-3.5, 3.5), 4)
    alen = QL - 0.25 + random.uniform(0.13, 0.20)
    loft(P, [(0, 0, 0, 0.0034, 0.0034), (0, 0, alen, 0.0034, 0.0034), (0, 0, alen + 0.006, 0.0042, 0.0042)], 'wood', seg=6, M=Ma)
    for q in range(3):
        Mf = Ma @ Rz(120 * q + 20 * k, 4)
        vs = [P.bm.verts.new(Mf @ Vector(c)) for c in ((0, 0.0034, alen - 0.105), (0, 0.016, alen - 0.085), (0, 0.016, alen - 0.020), (0, 0.0034, alen - 0.008))]
        _finish(P, [P.bm.faces.new(vs)], 'fletch', False)                                            # 箭羽

P = part('Scabbard', 'scabbard', 'Gear')
SG, ST = BONES['scabbard'][0], BONES['scabbard'][1]
MS = frame(SG, ST - SG, (1, 0, 0))          # local z = 鞘尖方向, local x = 刃厚, local y = 刃寬
loft(P, [(0, 0, 0.0, 0.011, 0.026), (0, 0, 0.60, 0.010, 0.021), (0, 0, 0.69, 0.008, 0.016)], 'scabbard', seg=16, M=MS, n=2.6)
loft(P, [(0, 0, -0.002, 0.0125, 0.0280), (0, 0, 0.045, 0.0125, 0.0275)], 'bronze', M=MS, seg=16, n=2.6, smooth=False)
loft(P, [(0, 0, 0.14, 0.0125, 0.0265), (0, 0, 0.17, 0.0125, 0.0262)], 'bronze', M=MS, seg=16, n=2.6, smooth=False)
box(P, (0.016, 0, 0.155), (0.012, 0.018, 0.022), 'bronze', M=MS)
loft(P, [(0, 0, 0.63, 0.0112, 0.0212), (0, 0, 0.695, 0.010, 0.018), (0, 0, 0.712, 0.005, 0.009)], 'bronze', seg=16, M=MS, n=2.6)
tube(P, [MS @ Vector((0.020, 0, 0.155)), Vector((0.215, -0.06, 0.95)), Vector((0.188, -0.03, 1.005))], 0.0045, 'leather_dark', seg=6)   # 佩帶

P = part('Sword', 'scabbard', 'Weapons')     # 青銅長劍 (可另行綁到 prop 骨拔出)
loft(P, [(0, 0, 0.0, 0.0035, 0.022), (0, 0, 0.50, 0.003, 0.018), (0, 0, 0.64, 0.002, 0.012), (0, 0, 0.68, 0.001, 0.002)],
     'blade', seg=8, M=MS, n=1.0, smooth=False)
loft(P, [(0, 0, -0.020, 0.010, 0.030), (0, 0, -0.010, 0.012, 0.038), (0, 0, -0.001, 0.011, 0.030)], 'bronze', seg=12, M=MS, n=1.4, smooth=False)   # 劍格
loft(P, [(0, 0, -0.020, 0.0105, 0.0125), (0, 0, -0.15, 0.0100, 0.0120)], 'leather_dark', seg=14, M=MS)
for k in range(22):                                                                                  # 緱 (纏繩)
    z = -0.026 - k * 0.0056
    band(P, (0, 0), z - 0.0022, z + 0.0022, 0.0114, 0.0134, 'cord', M=MS, seg=14)
loft(P, [(0, 0, -0.150, 0.012, 0.014), (0, 0, -0.156, 0.023, 0.025), (0, 0, -0.166, 0.022, 0.024), (0, 0, -0.169, 0.014, 0.016)],
     'bronze', seg=20, M=MS)                                                                         # 劍首

P = part('RationBag', 'bag', 'Gear')
BC = Vector((-0.190, 0.172, 0.86))


def S_bag(u, v):
    th = 2 * pi * u
    z = 0.785 + 0.20 * v
    r = lerp_tab([(0.0, 0.012), (0.12, 0.058), (0.40, 0.074), (0.70, 0.058), (0.83, 0.020), (0.90, 0.018), (1.0, 0.036)], v)[0]
    k = 1 + (0.05 + 0.25 * sstep(0.6, 0.9, v)) * folds(th, z, 6, 0.7)
    sag = 0.012 * (1 - v) ** 2
    return Vector((BC.x + r * k * cos(th) + 0.01 * v, BC.y + r * 0.84 * k * sin(th) - 0.008 * v, z - sag * (1 + 0.3 * sin(th * 2))))


sheet(P, S_bag, 36, 24, 'sack', closed_u=True)
tube(P, [Vector((BC.x + 0.009, BC.y - 0.007, 0.955)) + Vector((0.021 * cos(a), 0.018 * sin(a), 0.002 * sin(3 * a))) for a in [2 * pi * k / 14 for k in range(14)]],
     0.004, 'leather_dark', seg=5, closed=True)
tube(P, [(BC.x + 0.009, BC.y - 0.007, 0.958), (-0.172, 0.150, 0.985), (-0.165, 0.138, 1.012)], 0.004, 'leather_dark', seg=5)

# ----------------------------------------------------------------------------
# 戰國長戈 (prop.L 骨) —— local z = 柄的前端方向, local y = 援(刃)方向
# ----------------------------------------------------------------------------
P = part('Ge_Halberd', 'prop.L', 'Weapons')
MG = T(G_L) @ Rx(90, 4)
TOP = 0.56
SR = GRIP_R - 0.001
loft(P, [(0, 0, -GE_BUTT + 0.06, SR, SR), (0, 0, TOP, SR - 0.001, SR - 0.001)], 'wood', seg=16, M=MG)
loft(P, [(0, 0, -GE_BUTT, 0.004, 0.004), (0, 0, -GE_BUTT + 0.05, SR + 0.002, SR + 0.002), (0, 0, -GE_BUTT + 0.085, SR + 0.0025, SR + 0.0025),
         (0, 0, -GE_BUTT + 0.09, SR + 0.0005, SR + 0.0005)], 'patina', seg=16, M=MG)                 # 鐏
loft(P, [(0, 0, TOP - 0.025, SR + 0.002, SR + 0.002), (0, 0, TOP + 0.06, 0.012, 0.012)], 'patina', seg=16, M=MG)   # 矛骹
loft(P, [(0, 0, TOP + 0.05, 0.006, 0.012), (0, 0, TOP + 0.10, 0.006, 0.030), (0, 0, TOP + 0.19, 0.0045, 0.023),
         (0, 0, TOP + 0.265, 0.0015, 0.003)], 'blade', seg=8, M=MG, n=1.0, smooth=False)             # 矛刺
GEZ = TOP - 0.075
MB = MG @ T(0, 0, GEZ) @ Rx(-97, 4)          # 援: 橫出, 略上翹
loft(P, [(0, 0, -0.085, 0.003, 0.016), (0, 0, -0.022, 0.004, 0.021), (0, 0, 0.022, 0.005, 0.030),
         (0, -0.004, 0.10, 0.005, 0.030), (0, -0.002, 0.19, 0.004, 0.022), (0, 0.004, 0.245, 0.0012, 0.003)],
     'blade', seg=8, M=MB, n=1.0, smooth=False)
loft(P, [(0, 0.021, GEZ - 0.150, 0.002, 0.004), (0, 0.021, GEZ - 0.12, 0.003, 0.008), (0, 0.021, GEZ - 0.02, 0.003, 0.008)],
     'blade', seg=8, M=MG, n=1.0, smooth=False)                                                      # 胡
for z in (GEZ - 0.13, GEZ - 0.095, GEZ - 0.055, GEZ + 0.045):                                        # 纏繩
    for k in range(4):
        zz = z - 0.008 + k * 0.0052
        tube(P, [MG @ Vector(((SR + 0.0018) * cos(a), (SR + 0.0018) * sin(a), zz + 0.0026 * a / pi)) for a in [2 * pi * q / 12 for q in range(13)]],
             0.0024, 'leather_dark', seg=5)
for k, (dx, dy) in enumerate(((0.019, 0.004), (-0.017, 0.008))):
    tube(P, [MG @ Vector((dx, dy, GEZ - 0.14)), MG @ Vector((dx * 1.5, dy * 2, GEZ - 0.22)),
             MG @ Vector((dx * 1.3, dy * 3, GEZ - 0.30 - 0.03 * k))], [(0.0015, 0.004), (0.0015, 0.004), (0.001, 0.002)], 'leather', seg=6)

# ----------------------------------------------------------------------------
# 十二石強弩 (prop.R 骨) —— local z = 前, local y = 弩臂上方, local x = 弓展方向
# ----------------------------------------------------------------------------
P = part('Crossbow', 'prop.R', 'Weapons')
MC = Matrix(((0, 1, 0), (0, 0, -1), (-1, 0, 0))).to_4x4()   # 欄: X=(0,0,-1) Y=(1,0,0) Z=(0,-1,0)
MC.translation = G_R
loft(P, [(0, 0, -0.130, 0.010, 0.012), (0, 0, -0.122, 0.018, 0.021), (0, 0, -0.100, 0.0195, 0.022), (0, 0, -0.045, SR, SR + 0.0005),
         (0, 0, 0.045, SR, SR + 0.0005), (0, 0.004, 0.080, 0.018, 0.024), (0, 0.006, 0.50, 0.017, 0.023), (0, 0.006, 0.515, 0.011, 0.016)],
     'wood', seg=20, M=MC, n=2.6)                                                                    # 弩臂
box(P, (0, 0.036, 0.110), (0.022, 0.018, 0.064), 'bronze', M=MC)                                     # 弩機 (郭)
box(P, (0, 0.054, 0.090), (0.007, 0.034, 0.010), 'bronze', M=MC, taper=0.7)                          # 望山
box(P, (0, 0.049, 0.124), (0.012, 0.014, 0.012), 'bronze', M=MC)                                     # 牙
box(P, (0, 0, 0), (0.007, 0.044, 0.011), 'bronze', M=MC @ T(0, -0.034, 0.088) @ Rx(-22, 4), taper=0.7)   # 懸刀 (扳機)
BZ, HALF, SWEEP = 0.43, 0.37, 0.14
bow_pts, bow_r = [], []
for i in range(-20, 21):
    f = i / 20
    bow_pts.append((HALF * f, 0.006, BZ - SWEEP * abs(f) ** 1.7 + 0.035 * max(0, abs(f) - 0.8) / 0.2))
    bow_r.append((0.016 - 0.008 * abs(f), 0.010 - 0.005 * abs(f)))
tube(P, bow_pts, bow_r, 'wood_dark', seg=10, up=(0, 1, 0), M=MC)                                     # 弓
for f in (-0.96, -0.5, 0.5, 0.96):                                                                   # 弓上纏繩
    i0 = int(round(f * 20)) + 20
    for k in range(-2, 3):
        i = max(1, min(39, i0 + k))
        a, b = Vector(bow_pts[i]), Vector(bow_pts[i + 1])
        r = bow_r[i]
        tube(P, [a, b], [(r[0] + 0.0015, r[1] + 0.0015)] * 2, 'leather_dark', seg=10, up=(0, 1, 0), M=MC)
band(P, (0, 0.006), BZ - 0.035, BZ + 0.035, 0.0205, 0.0265, 'leather_dark', M=MC, seg=20, n=2.6)     # 縛弓
tipz = bow_pts[0][2]
tube(P, [(-HALF, 0.006, tipz), (0, 0.031, tipz + 0.012), (HALF, 0.006, tipz)], 0.0022, 'string', seg=6, M=MC)   # 弦
tube(P, [(-0.026, 0.004, 0.505), (-0.040, 0.004, 0.530), (-0.040, 0.004, 0.575), (-0.028, 0.004, 0.600), (0.028, 0.004, 0.600),
         (0.040, 0.004, 0.575), (0.040, 0.004, 0.530), (0.026, 0.004, 0.505)], 0.0058, 'patina', seg=8, up=(0, 1, 0), M=MC)   # 前端銅環
loft(P, [(0, 0.034, 0.13, 0.0038, 0.0038), (0, 0.034, 0.50, 0.0038, 0.0038)], 'wood', seg=6, M=MC)   # 弩矢
loft(P, [(0, 0.034, 0.50, 0.006, 0.006), (0, 0.034, 0.555, 0.001, 0.001)], 'bronze', seg=6, M=MC, n=1.0, smooth=False)

# ----------------------------------------------------------------------------
# 骨架 + 物件
# ----------------------------------------------------------------------------
root_coll = bpy.data.collections.new('WeiWuzu')
scene.collection.children.link(root_coll)
colls = {}
for g in ('Body', 'Gear', 'Weapons'):
    colls[g] = bpy.data.collections.new('WeiWuzu_' + g)
    root_coll.children.link(colls[g])

arm_data = bpy.data.armatures.new('WeiWuzu_Rig')
arm = bpy.data.objects.new('WeiWuzu_Rig', arm_data)
root_coll.objects.link(arm)
bpy.context.view_layer.objects.active = arm
arm.select_set(True)
bpy.ops.object.mode_set(mode='EDIT')
for name, (h, t, par) in BONES.items():
    eb = arm_data.edit_bones.new(name)
    eb.head, eb.tail = h, t
    if par:
        eb.parent = arm_data.edit_bones[par]
    eb.use_connect = False
    d = (t - h).normalized()
    eb.align_roll(Vector((0, -1, 0)) if abs(d.z) > 0.6 else Vector((0, 0, 1)))
bpy.ops.object.mode_set(mode='OBJECT')
arm.show_in_front = True
arm_data.display_type = 'STICK'

for P in PARTS.values():
    bm = P.bm
    bm.verts.ensure_lookup_table()
    if P.wfn:                                    # 蒙皮: 沒有明確權重的頂點用位置函式
        for v in bm.verts:
            dv = v[P.dl]
            if len(dv) == 0:
                for g, w in P.wfn(v.co).items():
                    if w > 1e-4:
                        dv[P.gi(g)] = w
            tot = sum(dv.values())
            for k in dv.keys():
                dv[k] = dv[k] / tot
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    head = Vector((0, 0, 0)) if P.wfn else BONES[P.bone][0]
    rest = np.array([v.co[:] for v in bm.verts], dtype=np.float32)
    bmesh.ops.translate(bm, verts=bm.verts[:], vec=-head)
    me = bpy.data.meshes.new(P.name)
    bm.to_mesh(me)
    bm.free()
    ra = me.attributes.new('rest_pos', 'FLOAT_VECTOR', 'POINT')      # 材質用的固定座標 (不隨姿勢滑動)
    ra.data.foreach_set('vector', rest.ravel())
    if 'skin' not in P.mats:
        ca = me.color_attributes.get('Col')
        if ca:
            me.color_attributes.remove(ca)
    for m in P.mats:
        me.materials.append(MATS[m])
    ob = bpy.data.objects.new(P.name, me)
    colls[P.group].objects.link(ob)
    ob.parent = arm
    if P.wfn:
        for g in P.groups:
            ob.vertex_groups.new(name=g)
        md = ob.modifiers.new('Armature', 'ARMATURE')
        md.object = arm
    else:
        b = arm_data.bones[P.bone]
        ob.parent_type = 'BONE'
        ob.parent_bone = P.bone
        ob.matrix_parent_inverse = (b.matrix_local @ T(0, b.length, 0)).inverted()
        ob.location = head


# ----------------------------------------------------------------------------
# 姿勢 / 動作
# ----------------------------------------------------------------------------
def apply_pose(pose):
    for pb in arm.pose.bones:
        pb.rotation_mode = 'QUATERNION'
        R = pb.bone.matrix_local.to_3x3()
        pb.rotation_quaternion = (R.inverted() @ pose.get(pb.name, I3) @ R).to_quaternion()
        pb.location = (0, 0, 0)
    if 'hips_loc' in pose:
        pb = arm.pose.bones['hips']
        pb.location = pb.bone.matrix_local.to_3x3().inverted() @ Vector(pose['hips_loc'])


def make_action(name, keys):
    act = bpy.data.actions.new(name)
    act.use_fake_user = True
    arm.animation_data.action = act
    prev = {}
    for fr, pose in keys:
        apply_pose(pose)
        for pb in arm.pose.bones:
            q = pb.rotation_quaternion.copy()
            if pb.name in prev and prev[pb.name].dot(q) < 0:
                q.negate()
                pb.rotation_quaternion = q
            prev[pb.name] = q
            pb.keyframe_insert('rotation_quaternion', frame=fr)
        arm.pose.bones['hips'].keyframe_insert('location', frame=fr)
    return act


def pose_strike_windup():
    p = base_stance(8, 12)
    p['hips_loc'] = p['hips_loc'] + Vector((0, 0.03, -0.02))
    p['spine'] = Rz(10) @ Rx(6)
    p['chest'] = Rz(16) @ Rx(6)
    p['head'] = Rz(-22) @ Rx(-8)
    p['thigh.R'] = Ry(8) @ Rx(-14); p['shin.R'] = Rx(26); p['foot.R'] = Rx(-12) @ Ry(-8) @ Rz(-12)
    p['thigh.L'] = Ry(-8) @ Rx(10); p['shin.L'] = Rx(8); p['foot.L'] = Rx(-18) @ Ry(8) @ Rz(25)
    arm_pose(p, 1, (0.75, 0.45, 0.35), (-0.25, 0.10, 1.0), (0.10, 0.55, 0.85), roll=90)
    arm_pose(p, -1, (-0.50, -0.30, -0.85), (-0.30, -0.80, -0.30), (0.45, -0.85, -0.10))
    return p


def pose_strike_hit():
    p = base_stance(8, 12)
    p['hips_loc'] = p['hips_loc'] + Vector((0, -0.10, -0.07))
    p['spine'] = Rz(-12) @ Rx(-12)
    p['chest'] = Rz(-18) @ Rx(-12)
    p['head'] = Rz(22) @ Rx(14)
    p['thigh.L'] = Ry(-6) @ Rx(-38); p['shin.L'] = Rx(42); p['foot.L'] = Rx(-4) @ Rz(8)
    p['thigh.R'] = Ry(8) @ Rx(22); p['shin.R'] = Rx(14); p['foot.R'] = Rx(-36) @ Rz(-30)
    arm_pose(p, 1, (0.30, -0.85, -0.35), (0.05, -0.90, -0.45), (-0.10, -0.80, 0.55), roll=90)
    arm_pose(p, -1, (-0.55, 0.40, -0.75), (-0.50, 0.10, -0.85), (-0.50, -0.80, -0.30))
    return p


arm.animation_data_create()
make_action('Strike_Ge', [(1, READY), (10, pose_strike_windup()), (15, pose_strike_hit()), (20, pose_strike_hit()), (32, READY)])
make_action('TPose', [(1, {})])
make_action('Stand_Ready', [(1, READY)])
scene.frame_start, scene.frame_end = 1, 32
scene.frame_set(1)


# ----------------------------------------------------------------------------
# 程序化材質 (只用在 .blend / Cycles; GLB 匯出的是上面的純色版)
# ----------------------------------------------------------------------------
def _set(node, key, val):
    try:
        node.inputs[key].default_value = val
    except Exception:
        pass


def shade(name, var=0.18, nscale=35.0, bump=0.25, bscale=220.0, rvar=0.12, bevel=0.0, island=0.0,
          stretch=None, second=None, sss=0.0, dirt=0.0, mud=0.0):
    """var: 大尺度明暗變化; bump: 細凹凸; bevel: 圓角 (Cycles); island: 每片甲片亂數明暗;
    stretch: 紋理座標縮放 (木紋); second: (顏色, 粗糙, 金屬, 門檻) 第二種材質以雜訊混入 (銅鏽)"""
    m = MATS[name]
    rgb, rough, metal = MAT_BASE[name]
    nt = m.node_tree
    b = principled(m)
    L = nt.links.new
    co = nt.nodes.new('ShaderNodeAttribute')
    co.attribute_name = 'rest_pos'
    vec = co.outputs['Vector']
    if stretch:
        mp = nt.nodes.new('ShaderNodeMapping')
        mp.inputs['Scale'].default_value = stretch
        L(vec, mp.inputs['Vector'])
        vec = mp.outputs['Vector']

    def noise(scale, detail=5.0, rough_=0.6):
        n = nt.nodes.new('ShaderNodeTexNoise')
        _set(n, 'Scale', scale); _set(n, 'Detail', detail); _set(n, 'Roughness', rough_)
        L(vec, n.inputs['Vector'])
        return n.outputs[0]

    def maprange(src, lo, hi):
        r = nt.nodes.new('ShaderNodeMapRange')
        r.inputs[1].default_value, r.inputs[2].default_value = 0.25, 0.75
        r.inputs[3].default_value, r.inputs[4].default_value = lo, hi
        L(src, r.inputs[0])
        return r.outputs[0]

    def mix(fac, a, bcol):
        x = nt.nodes.new('ShaderNodeMix')
        x.data_type = 'RGBA'
        for sock, val in ((x.inputs[0], fac), (x.inputs[6], a), (x.inputs[7], bcol)):
            if hasattr(val, 'node'):
                L(val, sock)
            else:
                sock.default_value = val
        return x.outputs[2]

    n1 = noise(nscale)
    existing = b.inputs['Base Color'].links[0].from_socket if b.inputs['Base Color'].is_linked else None
    if existing is None:
        col = mix(maprange(n1, 0.0, 1.0), (*[c * (1 - var) for c in rgb], 1), (*[min(1, c * (1 + var)) for c in rgb], 1))
    else:
        col = existing
    val = None
    if island:
        geo = nt.nodes.new('ShaderNodeNewGeometry')
        r = nt.nodes.new('ShaderNodeMapRange')
        r.inputs[3].default_value, r.inputs[4].default_value = 1 - island, 1 + island
        L(geo.outputs['Random Per Island'], r.inputs[0])
        val = r.outputs[0]
    if dirt or val is not None or existing is not None:
        hsv = nt.nodes.new('ShaderNodeHueSaturation')
        L(col, hsv.inputs['Color'])
        if val is not None:
            L(val, hsv.inputs['Value'])
        elif existing is not None:
            L(maprange(n1, 1 - var, 1 + var), hsv.inputs['Value'])
        col = hsv.outputs[0]
    if dirt:
        col = mix(maprange(noise(nscale * 0.35, 6.0), 0.0, dirt), col, (0.05, 0.04, 0.03, 1))
    if mud:                                      # 越靠近地面越髒
        sx = nt.nodes.new('ShaderNodeSeparateXYZ')
        L(co.outputs['Vector'], sx.inputs[0])
        g = nt.nodes.new('ShaderNodeMapRange')
        g.inputs[1].default_value, g.inputs[2].default_value = mud, 0.0
        g.inputs[3].default_value, g.inputs[4].default_value = 0.0, 1.0
        L(sx.outputs['Z'], g.inputs[0])
        mm = nt.nodes.new('ShaderNodeMath'); mm.operation = 'MULTIPLY'
        L(g.outputs[0], mm.inputs[0]); L(maprange(noise(18.0, 7.0, 0.7), 0.2, 1.3), mm.inputs[1])
        col = mix(mm.outputs[0], col, (0.085, 0.065, 0.045, 1))
    rsrc = maprange(noise(nscale * 3.1), rough - rvar, rough + rvar)
    if second:
        c2, r2, m2, thr = second
        ramp = nt.nodes.new('ShaderNodeMapRange')
        ramp.inputs[1].default_value, ramp.inputs[2].default_value = thr - 0.06, thr + 0.06
        L(noise(nscale * 0.8, 8.0, 0.7), ramp.inputs[0])
        f = ramp.outputs[0]
        col = mix(f, col, (*c2, 1))
        mr = nt.nodes.new('ShaderNodeMapRange'); mr.inputs[1].default_value, mr.inputs[2].default_value = 0, 1
        mr.inputs[3].default_value, mr.inputs[4].default_value = metal, m2
        L(f, mr.inputs[0]); L(mr.outputs[0], b.inputs['Metallic'])
        rr = nt.nodes.new('ShaderNodeMix'); rr.data_type = 'FLOAT'
        L(f, rr.inputs[0]); L(rsrc, rr.inputs[2]); rr.inputs[3].default_value = r2
        rsrc = rr.outputs[0]
    L(col, b.inputs['Base Color'])
    L(rsrc, b.inputs['Roughness'])
    bp = nt.nodes.new('ShaderNodeBump')
    _set(bp, 'Strength', bump); _set(bp, 'Distance', 0.002)
    L(noise(bscale, 6.0, 0.65), bp.inputs['Height'])
    if bevel:
        bv = nt.nodes.new('ShaderNodeBevel')
        bv.samples = 4
        _set(bv, 'Radius', bevel)
        L(bv.outputs[0], bp.inputs['Normal'])
    L(bp.outputs[0], b.inputs['Normal'])
    if sss:
        _set(b, 'Subsurface Weight', sss)
        _set(b, 'Subsurface Radius', (0.012, 0.005, 0.003))
        _set(b, 'Subsurface Scale', 1.0)


def upgrade_materials():
    shade('skin', var=0.10, nscale=60, bump=0.28, bscale=1500, rvar=0.10, sss=0.03)
    for n in ('lacq1', 'lacq2', 'lacq3'):
        shade(n, var=0.25, nscale=90, bump=0.12, bscale=500, rvar=0.16, bevel=0.0010, island=0.14, dirt=0.45)
    shade('cord', var=0.2, nscale=400, bump=0.5, bscale=2500)
    shade('lacing', var=0.25, nscale=60, bump=0.4, bscale=400)
    shade('cloth', var=0.16, nscale=14, bump=0.6, bscale=1400, rvar=0.03, dirt=0.35, mud=0.75)
    shade('trousers', var=0.18, nscale=14, bump=0.6, bscale=1400, rvar=0.03, dirt=0.30, mud=0.60)
    shade('sash', var=0.18, nscale=20, bump=0.55, bscale=1500, rvar=0.03)
    shade('sack', var=0.18, nscale=25, bump=0.7, bscale=900, rvar=0.03, dirt=0.4)
    shade('leather', var=0.30, nscale=30, bump=0.40, bscale=320, rvar=0.16, bevel=0.0015, dirt=0.30, mud=0.30)
    shade('leather_dark', var=0.30, nscale=40, bump=0.40, bscale=320, rvar=0.16, bevel=0.0012, mud=0.25)
    shade('scabbard', var=0.2, nscale=40, bump=0.1, bscale=400, rvar=0.12, bevel=0.001, dirt=0.3)
    shade('patina', var=0.30, nscale=38, bump=0.35, bscale=260, rvar=0.14, bevel=0.0015, second=((0.20, 0.12, 0.04), 0.42, 1.0, 0.56))
    shade('bronze', var=0.25, nscale=45, bump=0.22, bscale=300, rvar=0.14, bevel=0.0012, second=((0.05, 0.11, 0.075), 0.65, 0.5, 0.60))
    shade('blade', var=0.22, nscale=70, bump=0.06, bscale=700, rvar=0.10, bevel=0.0008, second=((0.06, 0.10, 0.07), 0.6, 0.6, 0.72))
    shade('wood', var=0.32, nscale=60, bump=0.30, bscale=260, rvar=0.10, stretch=(1.0, 0.06, 1.0), bevel=0.001)
    shade('wood_dark', var=0.30, nscale=60, bump=0.30, bscale=260, rvar=0.10, stretch=(1.0, 1.0, 0.06))
    shade('hair', var=0.3, nscale=300, bump=0.3, bscale=1500, rvar=0.1)
    shade('plume', var=0.4, nscale=120, bump=0.2, bscale=900, rvar=0.1)
    shade('fletch', var=0.2, nscale=200, bump=0.5, bscale=1200, stretch=(1.0, 1.0, 0.1), dirt=0.3)
    shade('string', var=0.15, nscale=300, bump=0.5, bscale=2500)


if __name__ == '__main__':
    tris = sum(len(p.vertices) - 2 for o in bpy.data.objects if o.type == 'MESH' for p in o.data.polygons)
    print('objects', len([o for o in bpy.data.objects if o.type == 'MESH']), 'tris', tris, 'bones', len(arm_data.bones))
    try:
        bpy.ops.export_scene.gltf(filepath=os.path.join(OUT_DIR, 'wei_wuzu.glb'), export_format='GLB',
                                  export_animations=True, export_animation_mode='ACTIONS', export_yup=True)
        print('exported glb')
    except Exception as e:
        print('GLB export failed:', e)
    upgrade_materials()
    blend = os.path.join(OUT_DIR, 'wei_wuzu.blend')
    bpy.ops.wm.save_as_mainfile(filepath=blend)
    print('saved', blend)
