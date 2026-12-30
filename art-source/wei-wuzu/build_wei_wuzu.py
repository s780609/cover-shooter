"""
戰國初期 魏武卒 重裝步兵 —— 程序化建模 + 骨架
執行方式:
    blender -b -P build_wei_wuzu.py          (一般 Blender)
    python build_wei_wuzu.py                 (pip 安裝的 bpy 模組)
輸出: wei_wuzu.blend / wei_wuzu.glb

座標: Z 向上, 角色面向 -Y, 角色左手邊 = +X, 單位公尺。
Rest pose 為 T-pose; 每個身體部位是獨立物件並綁在各自的骨頭上 (bone parent)。
"""
import bpy, bmesh, math, random, bisect, os
from math import sin, cos, pi, radians
from mathutils import Vector, Matrix

random.seed(11)
OUT_DIR = os.path.dirname(os.path.abspath(__file__))
I3 = Matrix.Identity(3)
I4 = Matrix.Identity(4)


def Rx(d, n=3): return Matrix.Rotation(radians(d), n, 'X')
def Ry(d, n=3): return Matrix.Rotation(radians(d), n, 'Y')
def Rz(d, n=3): return Matrix.Rotation(radians(d), n, 'Z')
def T(*v): return Matrix.Translation(Vector(v[0]) if len(v) == 1 else Vector(v))
def MX(s): return Matrix.Diagonal((s, 1, 1, 1))


def frame(origin, zdir, xhint=(1, 0, 0)):
    """4x4: local Z -> zdir, local X ~ xhint"""
    z = Vector(zdir).normalized()
    x = Vector(xhint)
    x = (x - x.project(z)).normalized()
    y = z.cross(x)
    m = Matrix((x, y, z)).transposed().to_4x4()
    m.translation = Vector(origin)
    return m


# ----------------------------------------------------------------------------
# 尺寸 / 骨架定義
# ----------------------------------------------------------------------------
AZ = 1.36            # T-pose 手臂高度
SH = 0.215           # 肩關節 x
EL = SH + 0.27       # 肘
WR = EL + 0.24       # 腕
GX = WR + 0.072      # 握把中心 x
GZ = AZ - 0.040      # 握把中心 z
HIPX = 0.10

BONES = {}           # name -> (head, tail, parent)


def bone(name, head, tail, parent):
    BONES[name] = (Vector(head), Vector(tail), parent)


bone('root', (0, 0, 0), (0, 0.25, 0), None)
bone('hips', (0, 0, 0.93), (0, 0, 1.03), 'root')
bone('spine', (0, 0, 1.03), (0, 0, 1.19), 'hips')
bone('chest', (0, 0, 1.19), (0, 0, 1.40), 'spine')
bone('neck', (0, 0, 1.40), (0, 0, 1.47), 'chest')
bone('head', (0, 0, 1.47), (0, 0, 1.72), 'neck')
bone('plume', (0, 0.0, 1.78), (0, 0.12, 1.92), 'head')
bone('quiver', (-0.17, 0.215, 1.50), (0.10, 0.20, 1.00), 'chest')
bone('flap_front', (0, -0.15, 0.98), (0, -0.20, 0.62), 'hips')
bone('flap_back', (0, 0.15, 0.98), (0, 0.20, 0.62), 'hips')
bone('scabbard', (0.275, -0.14, 0.985), (0.275, 0.44, 0.59), 'hips')
bone('bag', (-0.20, 0.17, 1.00), (-0.215, 0.19, 0.80), 'hips')
for s, sfx in ((1, '.L'), (-1, '.R')):
    bone('shoulder' + sfx, (s * 0.03, 0, 1.385), (s * SH, 0, 1.365), 'chest')
    bone('upper_arm' + sfx, (s * SH, 0, AZ), (s * EL, 0, AZ), 'shoulder' + sfx)
    bone('pauldron' + sfx, (s * (SH - 0.03), 0, AZ + 0.06), (s * (SH + 0.22), 0, AZ + 0.06), 'upper_arm' + sfx)
    bone('forearm' + sfx, (s * EL, 0, AZ), (s * WR, 0, AZ), 'upper_arm' + sfx)
    bone('hand' + sfx, (s * WR, 0, AZ), (s * (WR + 0.09), 0, AZ), 'forearm' + sfx)
    bone('fingers' + sfx, (s * (WR + 0.10), 0, AZ - 0.005), (s * (WR + 0.105), 0, AZ - 0.06), 'hand' + sfx)
    bone('thumb' + sfx, (s * (WR + 0.035), -0.045, AZ - 0.01), (s * (WR + 0.04), -0.06, AZ - 0.05), 'hand' + sfx)
    bone('prop' + sfx, (s * GX, 0, GZ), (s * GX, -0.18, GZ), 'hand' + sfx)
    bone('thigh' + sfx, (s * HIPX, 0, 0.93), (s * HIPX, -0.005, 0.50), 'hips')
    bone('tasset' + sfx, (s * 0.12, 0, 0.99), (s * 0.20, 0, 0.56), 'thigh' + sfx)
    bone('shin' + sfx, (s * HIPX, -0.005, 0.50), (s * HIPX, 0, 0.09), 'thigh' + sfx)
    bone('foot' + sfx, (s * HIPX, 0, 0.09), (s * HIPX, -0.16, 0.02), 'shin' + sfx)

G_L = Vector((GX, 0, GZ))      # 左手握把中心 (rest)
G_R = Vector((-GX, 0, GZ))     # 右手握把中心 (rest)


# ----------------------------------------------------------------------------
# 姿勢工具: 每根骨頭的旋轉 D 以「T-pose 的世界軸」表示, 沿骨架鏈相乘
# ----------------------------------------------------------------------------
def fk(pose):
    out = {}
    for name, (h, t, par) in BONES.items():
        L = T(h) @ pose.get(name, I3).to_4x4() @ T(-h)
        if name == 'hips' and 'hips_loc' in pose:
            L = T(pose['hips_loc']) @ L
        out[name] = (out[par] @ L) if par else L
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
    """最小旋轉, 讓 rest_dir 指向 world_dir"""
    tgt = parent_rot(pose, name).inverted() @ Vector(world_dir).normalized()
    pose[name] = Vector(rest_dir).normalized().rotation_difference(tgt).to_matrix()


def p_orient(pose, name, ra, wa, rb, wb):
    """完整定向: rest 軸 ra->wa, rb->wb(取垂直分量)"""
    pose[name] = parent_rot(pose, name).inverted() @ frame3(wa, wb) @ frame3(ra, rb).transposed()


def p_world(pose, name, Q):
    """在目前姿勢上再疊加一個世界空間旋轉 Q"""
    Rp = parent_rot(pose, name)
    pose[name] = Rp.inverted() @ Q @ Rp @ pose.get(name, I3)


def arm_pose(pose, s, upper_dir, fore_dir, grip_dir, roll=0.0):
    """用世界方向擺手臂: upper_dir 上臂, fore_dir 前臂, grip_dir 武器前端方向"""
    sfx = '.L' if s > 0 else '.R'
    p_point(pose, 'upper_arm' + sfx, (s, 0, 0), upper_dir)
    p_orient(pose, 'forearm' + sfx, (s, 0, 0), fore_dir, (0, -1, 0), grip_dir)
    p_point(pose, 'hand' + sfx, (0, -1, 0), grip_dir)
    if roll:
        p_world(pose, 'prop' + sfx, Matrix.Rotation(radians(roll), 3, Vector(grip_dir).normalized()))


def base_stance(spread=7.0, toe=10.0):
    p = {'hips_loc': Vector((0, 0, -0.84 * (1 - cos(radians(spread)))))}
    p['thigh.L'] = Ry(-spread); p['thigh.R'] = Ry(spread)
    p['foot.L'] = Ry(spread) @ Rz(toe); p['foot.R'] = Ry(-spread) @ Rz(-toe)
    return p


def pose_ready():
    """三視圖的站姿: 左手持戈拄地, 右手提弩"""
    p = base_stance()
    arm_pose(p, 1, (0.30, 0.10, -1.0), (0.45, -0.85, 0.20), (0, 0, 1))
    # 讓戈的援(刃)朝角色左側 (+X), 和設定圖一致
    b = fk(p)['prop.L'].to_3x3() @ Vector((0, 0, 1))
    p_world(p, 'prop.L', Rz(-math.degrees(math.atan2(b.y, b.x))))
    arm_pose(p, -1, (-0.42, -0.05, -1.0), (-0.22, -0.18, -1.0), (-0.30, -0.80, -0.52))
    p['head'] = Rz(0)
    return p


READY = pose_ready()
# 戈的握點高度 -> 決定握點以下的柄長, 讓鐏剛好拄地
GE_BUTT = (fk(READY)['hand.L'] @ G_L).z

# ----------------------------------------------------------------------------
# 材質
# ----------------------------------------------------------------------------
bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
scene.unit_settings.system = 'METRIC'
MATS = {}


def mat(name, rgb, rough=0.6, metal=0.0):
    m = bpy.data.materials.new(name)
    try:
        m.use_nodes = True
    except Exception:
        pass
    bsdf = next((n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED'), None)
    if bsdf is None:
        nt = m.node_tree
        bsdf = nt.nodes.new('ShaderNodeBsdfPrincipled')
        out = nt.nodes.new('ShaderNodeOutputMaterial')
        nt.links.new(bsdf.outputs[0], out.inputs[0])
    bsdf.inputs['Base Color'].default_value = (*rgb, 1)
    bsdf.inputs['Roughness'].default_value = rough
    bsdf.inputs['Metallic'].default_value = metal
    m.diffuse_color = (*rgb, 1)
    m.roughness = rough
    m.metallic = metal
    MATS[name] = m


mat('skin', (0.50, 0.30, 0.19), 0.65)
mat('lacq1', (0.21, 0.035, 0.028), 0.42)       # 髹漆皮甲片
mat('lacq2', (0.16, 0.030, 0.025), 0.45)
mat('lacq3', (0.26, 0.050, 0.035), 0.40)
mat('lacing', (0.07, 0.03, 0.025), 0.8)        # 甲片下的編繩/襯底
mat('cloth', (0.50, 0.43, 0.29), 0.9)          # 麻布衣
mat('trousers', (0.25, 0.23, 0.14), 0.9)
mat('leather', (0.20, 0.10, 0.05), 0.7)
mat('leather_dark', (0.13, 0.07, 0.04), 0.75)
mat('sash', (0.07, 0.09, 0.13), 0.85)
mat('patina', (0.15, 0.26, 0.19), 0.55, 0.75)  # 青銅綠鏽
mat('bronze', (0.55, 0.40, 0.16), 0.38, 0.9)
mat('blade', (0.60, 0.58, 0.50), 0.30, 1.0)
mat('wood', (0.24, 0.12, 0.06), 0.6)
mat('wood_dark', (0.13, 0.07, 0.04), 0.55)
mat('scabbard', (0.20, 0.04, 0.035), 0.4)
mat('hair', (0.03, 0.025, 0.02), 0.7)
mat('plume', (0.22, 0.17, 0.09), 0.8)
mat('eye_white', (0.85, 0.82, 0.76), 0.4)
mat('eye_dark', (0.03, 0.02, 0.02), 0.3)
mat('fletch', (0.80, 0.77, 0.68), 0.9)
mat('string', (0.70, 0.64, 0.48), 0.8)
mat('sack', (0.55, 0.47, 0.32), 0.95)
LACQ = ['lacq1', 'lacq1', 'lacq1', 'lacq2', 'lacq3']


# ----------------------------------------------------------------------------
# 幾何工具
# ----------------------------------------------------------------------------
class Part:
    def __init__(self, name, bone, group):
        self.name, self.bone, self.group = name, bone, group
        self.bm = bmesh.new()
        self.mats = []

    def mi(self, m):
        if m not in self.mats:
            self.mats.append(m)
        return self.mats.index(m)


PARTS = {}


def part(name, bone=None, group='Body'):
    if name not in PARTS:
        PARTS[name] = Part(name, bone, group)
    return PARTS[name]


def sgnpow(v, e):
    return math.copysign(abs(v) ** e, v)


def se(theta, rx, ry, n=2.0):
    """超橢圓截面上的點 (n=2 橢圓, n>2 偏方, n=1 菱形)"""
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


def loft(p, rings, mat_name, seg=16, M=None, caps=(True, True), n=2.0, smooth=True,
         a0=0.0, a1=2 * pi, jitter_last=0.0):
    """rings: [(cx, cy, cz, rx, ry)], 截面在 local XY, 沿 local Z 堆疊"""
    bm = p.bm
    M = I4 if M is None else M
    full = abs((a1 - a0) - 2 * pi) < 1e-6
    cnt = seg if full else seg + 1
    loops = []
    for ri, (cx, cy, cz, rx, ry) in enumerate(rings):
        loop = []
        for i in range(cnt):
            t = a0 + (a1 - a0) * i / seg
            x, y = se(t, rx, ry, n)
            dz = random.uniform(-jitter_last, jitter_last) if (jitter_last and ri == len(rings) - 1) else 0.0
            loop.append(bm.verts.new(M @ Vector((cx + x, cy + y, cz + dz))))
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


def band(p, c, z0, z1, rx, ry, mat_name, M=None, seg=16, n=2.0):
    return loft(p, [(c[0], c[1], z0, rx, ry), (c[0], c[1], z1, rx, ry)], mat_name, seg=seg, M=M, n=n, smooth=False)


def sphere(p, c, r, mat_name, seg=12, rings=7, scale=(1, 1, 1), M=None):
    rr = []
    for k in range(rings + 1):
        phi = 0.18 + (pi - 0.36) * k / rings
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
    up = (M.to_3x3() @ Vector(up))
    loops = []
    nrm = None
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
    return tube(p, pts, [r] * len(pts), mat_name, seg=4, normals=normals, phase=pi / 4,
                smooth=False, closed=closed, M=M)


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


def lamellar(p, S, u0, u1, nu, v0, v1, nv, inside, th=0.007, gap=0.86, overlap=1.16, tilt=0.10, mats=LACQ):
    """在曲面 S(u,v) 上鋪甲片; v 增加的方向為「下」(上片壓下片)"""
    bm = p.bm
    du = (u1 - u0) / nu
    dv = (v1 - v0) / nv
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
            w, h = tu.length * gap / 2, tv.length * overlap / 2
            vs = []
            for k, o in ((1.0, 0.0), (0.72, th)):
                for a, b in ((-1, -1), (1, -1), (1, 1), (-1, 1)):
                    vs.append(bm.verts.new(c + eu * (a * w * k) + ev * (b * h * (k if k < 1 else 1.0) * (0.9 if k < 1 else 1))
                                           + nrm * (o + tilt * h * b + 0.002)))
            idx = [(3, 2, 1, 0), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)]
            _finish(p, [bm.faces.new([vs[q] for q in f]) for f in idx], random.choice(mats), False)


def rivets(p, pts, r, mat_name):
    for q in pts:
        sphere(p, q, r, mat_name, seg=6, rings=3)


# ----------------------------------------------------------------------------
# 軀幹 (三屬之甲: 上身甲)
# ----------------------------------------------------------------------------
NT = 2.5
TORSO = [(1.437, 0.088, 0.082, 0.0), (1.388, 0.204, 0.136, 0.0), (1.302, 0.216, 0.152, -0.008),
         (1.216, 0.212, 0.155, -0.010), (1.130, 0.203, 0.150, -0.006), (1.044, 0.197, 0.144, -0.002),
         (0.950, 0.196, 0.142, 0.0)]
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


# 胸甲 (chest 骨)
P = part('Torso_Chest', 'chest')
loft(P, rings_of(TORSO, 0, 3), 'lacing', seg=28, n=NT)
lamellar(P, S_TORSO, 0, 1, 28, 0, 1, 2, axis_z)
lamellar(P, S_TORSO, 0, 1, 28, 1, 3, 4, axis_z)
loft(P, [(0, 0, 1.425, 0.090, 0.086), (0, 0, 1.452, 0.074, 0.074), (0, 0, 1.468, 0.066, 0.068)], 'cloth', seg=16)  # 衣領
# 腹甲 (spine 骨)
P = part('Torso_Abdomen', 'spine')
loft(P, [(0, -0.008, 1.25, 0.200, 0.142)] + rings_of(TORSO, 3, 6, 0.003), 'lacing', seg=28, n=NT)
lamellar(P, S_TORSO, 0, 1, 28, 3, 5, 4, axis_z)

# 箭箙背帶: 右肩 -> 左腰, 繞背一圈 (chest 骨)
P = part('Quiver_Strap', 'chest', 'Gear')
pts, nrms = [], []


def _strap(u, z):
    q = torso_at(u, z, 0.017)
    pts.append(q)
    nrms.append(Vector((q.x, q.y, 0)).normalized())


for i in range(13):                       # 胸前斜下
    t = i / 12
    _strap(0.645 + 0.355 * t, 1.375 - 0.305 * t)
for i in range(1, 13):                    # 背後斜上
    t = i / 12
    _strap(0.0 + 0.375 * t, 1.07 + 0.305 * t)
pts.append(Vector((-0.135, 0.02, 1.437))); nrms.append(Vector((-0.4, 0, 1)).normalized())   # 過肩
ribbon(P, pts, nrms, 0.036, 0.007, 'leather', closed=True)

# 頸 (neck 骨)
P = part('Neck', 'neck')
loft(P, [(0, 0.005, 1.39, 0.054, 0.056), (0, 0.0, 1.49, 0.050, 0.054)], 'skin', seg=12)

# ----------------------------------------------------------------------------
# 頭 + 兜鍪 (head 骨)
# ----------------------------------------------------------------------------
P = part('Head', 'head')
loft(P, [(0, -0.012, 1.455, 0.040, 0.046), (0, -0.012, 1.475, 0.062, 0.072), (0, -0.006, 1.51, 0.074, 0.088),
         (0, 0, 1.56, 0.082, 0.098), (0, 0, 1.62, 0.084, 0.100), (0, 0, 1.67, 0.078, 0.094),
         (0, 0, 1.71, 0.055, 0.068), (0, 0, 1.725, 0.025, 0.03)], 'skin', seg=20)
box(P, (0, -0.101, 1.562), (0.027, 0.030, 0.052), 'skin', taper=0.55, smooth=True)                 # 鼻
for s in (1, -1):
    sphere(P, (s * 0.033, -0.089, 1.598), 0.012, 'eye_white', seg=10, rings=5, scale=(1.3, 0.55, 0.62))
    sphere(P, (s * 0.032, -0.0945, 1.598), 0.0062, 'eye_dark', seg=8, rings=4, scale=(1, 0.5, 1))
    box(P, (0, 0, 0), (0.036, 0.012, 0.009), 'hair', M=T(s * 0.033, -0.094, 1.612) @ Ry(s * -16, 4))  # 眉
    box(P, (0, 0, 0), (0.036, 0.012, 0.010), 'hair', M=T(s * 0.020, -0.097, 1.527) @ Ry(s * -22, 4))  # 鬍
    sphere(P, (s * 0.083, 0.0, 1.575), 0.02, 'skin', seg=8, rings=4, scale=(0.4, 0.8, 1.2))          # 耳
box(P, (0, -0.094, 1.512), (0.036, 0.008, 0.006), 'eye_dark')                                        # 嘴
sphere(P, (0, -0.074, 1.468), 0.03, 'hair', seg=10, rings=5, scale=(1.0, 0.85, 1.15))                # 山羊鬍
tube(P, [(-0.072, -0.03, 1.512), (-0.052, -0.066, 1.482), (0, -0.086, 1.468), (0.052, -0.066, 1.482),
         (0.072, -0.03, 1.512)], 0.011, 'hair', seg=6)                                               # 下頷鬍

P = part('Helmet', 'head')
HC = 0.004
loft(P, [(0, HC, 1.640, 0.100, 0.116), (0, HC, 1.680, 0.099, 0.114), (0, HC, 1.715, 0.089, 0.103),
         (0, HC, 1.745, 0.068, 0.078), (0, HC, 1.762, 0.038, 0.044), (0, HC, 1.770, 0.012, 0.014)],
     'patina', seg=24, caps=(False, True))
band(P, (0, HC), 1.632, 1.652, 0.105, 0.121, 'bronze', seg=24)                                       # 盔緣
tube(P, [(0, HC - 0.117, 1.652), (0, HC - 0.104, 1.715), (0, HC - 0.062, 1.756), (0, HC, 1.772),
         (0, HC + 0.062, 1.756), (0, HC + 0.104, 1.715), (0, HC + 0.117, 1.652)],
     [(0.004, 0.011)] * 7, 'bronze', seg=6, up=(0, -1, 0))                                           # 盔脊
rivets(P, [(0.101 * cos(a), HC + 0.116 * sin(a), 1.672) for a in [radians(18 + 36 * k) for k in range(10)]], 0.006, 'bronze')
rivets(P, [(0.074 * cos(a), HC + 0.085 * sin(a), 1.738) for a in [radians(36 * k) for k in range(10) if k not in (2, 7)]], 0.005, 'bronze')
# 後腦 / 護頰 (青銅)
loft(P, [(0, HC, 1.640, 0.102, 0.118), (0, HC, 1.572, 0.106, 0.121)], 'patina', seg=20, a0=radians(-32), a1=radians(212))
for s, a0, a1 in ((1, -52, -8), (-1, 188, 232)):
    loft(P, [(0, HC, 1.640, 0.1025, 0.1185), (0, HC, 1.56, 0.102, 0.116), (0, HC, 1.505, 0.094, 0.106)],
         'patina', seg=5, a0=radians(a0), a1=radians(a1))
    loft(P, [(0, HC, 1.508, 0.096, 0.108), (0, HC, 1.497, 0.094, 0.106)], 'bronze', seg=5,
         a0=radians(a0), a1=radians(a1), smooth=False)
# 頓項 (護頸甲片)
NECKG = [(1.578, 0.108, 0.123, HC + 0.004), (1.455, 0.136, 0.150, HC + 0.014)]
loft(P, [(0, cy, z, rx, ry) for (z, rx, ry, cy) in NECKG], 'lacing', seg=20, a0=radians(-14), a1=radians(194))
lamellar(P, prof_surface(NECKG, 2.0), -0.035, 0.535, 16, 0, 1, 3, axis_z, th=0.006)
# 盔頂 + 馬尾纓 (plume 骨)
loft(P, [(0, HC, 1.765, 0.016, 0.016), (0, HC, 1.790, 0.012, 0.012), (0, HC, 1.800, 0.018, 0.018)], 'bronze', seg=10)
P = part('Plume', 'plume')
for k in range(12):
    ox = random.uniform(-0.026, 0.026)
    oy = random.uniform(-0.012, 0.012)
    L = random.uniform(0.85, 1.12)
    path = [(0, 0.0, 1.795), (ox * 0.5, 0.006 + oy, 1.795 + 0.07 * L), (ox, 0.045 + oy, 1.795 + 0.125 * L),
            (ox * 1.3, 0.10 + oy, 1.795 + 0.135 * L), (ox * 1.5, 0.155 + oy, 1.795 + 0.10 * L),
            (ox * 1.6, 0.195 + oy, 1.795 + 0.03 * L), (ox * 1.7, 0.215 + oy, 1.795 - 0.06 * L)]
    tube(P, [(x, y + HC, z) for x, y, z in path], [0.012, 0.019, 0.023, 0.022, 0.018, 0.012, 0.003], 'plume', seg=6)

# ----------------------------------------------------------------------------
# 腰帶 / 骨盆 / 前後甲裙片 (hips 骨)
# ----------------------------------------------------------------------------
P = part('Hips_Belt', 'hips')
loft(P, [(0, 0, 1.0, 0.185, 0.132), (0, 0, 0.87, 0.175, 0.125), (0, 0, 0.81, 0.11, 0.09), (0, 0, 0.79, 0.05, 0.05)],
     'trousers', seg=16, n=NT)
loft(P, [(0, 0, 0.952, 0.207, 0.153), (0, 0, 0.995, 0.211, 0.157), (0, 0, 1.042, 0.208, 0.154)], 'sash', seg=28, n=NT)
band(P, (0, 0), 0.980, 1.012, 0.216, 0.162, 'leather', seg=28, n=NT)
box(P, (0, -0.166, 0.996), (0.052, 0.012, 0.042), 'bronze')                                          # 帶扣
box(P, (0, -0.172, 0.996), (0.026, 0.006, 0.020), 'patina')
box(P, (0, 0, 0), (0.075, 0.036, 0.085), 'leather', M=T(0.125, -0.168, 0.948) @ Rz(22, 4), taper=0.85)   # 腰包
box(P, (0, 0, 0), (0.079, 0.040, 0.03), 'leather_dark', M=T(0.125, -0.168, 0.985) @ Rz(22, 4))

SKIRT = [(0.990, 0.203, 0.150, 0.0), (0.800, 0.228, 0.178, -0.005), (0.540, 0.252, 0.205, -0.010)]
for nm, bn, uc, cy_s in (('Flap_Front', 'flap_front', 0.75, -1), ('Flap_Back', 'flap_back', 0.25, 1)):
    P = part(nm, bn)
    prof = [(0.985, 0.203, 0.150, 0.0), (0.800, 0.228, 0.178, -0.005), (0.655, 0.242, 0.193, -0.008)]
    Sf = prof_surface(prof, NT, 0.016)
    a_c = -pi / 2 if cy_s < 0 else pi / 2
    loft(P, [(0, cy, z, rx + 0.013, ry + 0.013) for (z, rx, ry, cy) in prof], 'lacing', seg=6, n=NT,
         a0=a_c - 0.42, a1=a_c + 0.42)
    lamellar(P, Sf, uc - 0.085, uc + 0.085, 6, 0, 2, 7, axis_z)
    # 衣襬中片 (遮住左右甲裙之間的縫)
    loft(P, [(0, 0, 0.96, 0.190, 0.140), (0, -0.005, 0.70, 0.215, 0.170), (0, -0.01, 0.475, 0.236, 0.192)],
         'cloth', seg=6, n=NT, a0=a_c - 0.50, a1=a_c + 0.50, jitter_last=0.012)

# ----------------------------------------------------------------------------
# 左右對稱部位
# ----------------------------------------------------------------------------
def build_side(s):
    sfx = '.L' if s > 0 else '.R'
    mx = MX(s)
    A = mx @ T(0, 0, AZ) @ Ry(90, 4)       # 手臂座標: local z = 沿手臂向外, local x = 向下, local y = 世界 y

    # --- 上臂 (袖) ---
    P = part('UpperArm' + sfx, 'upper_arm' + sfx)
    loft(P, [(0, 0, SH - 0.05, 0.060, 0.062), (0, 0, SH + 0.0, 0.068, 0.070), (0, 0, SH + 0.12, 0.064, 0.066),
             (0, 0, SH + 0.235, 0.067, 0.069)], 'cloth', seg=14, M=A, jitter_last=0.006)
    loft(P, [(0, 0, SH + 0.15, 0.048, 0.050), (0, 0, EL + 0.01, 0.046, 0.047)], 'skin', seg=12, M=A)

    # --- 披膊 (肩甲) ---
    P = part('Pauldron' + sfx, 'pauldron' + sfx)
    z0, z1 = SH - 0.055, SH + 0.215

    def S_p(u, v):
        t = radians(78 + 204 * u)
        r = 0.081 + 0.008 * v
        return A @ Vector((r * cos(t), r * sin(t) * 1.04, z0 + (z1 - z0) * v))
    loft(P, [(0, 0, z0, 0.078, 0.081), (0, 0, z1, 0.086, 0.089)], 'lacing', seg=10, M=A, a0=radians(78), a1=radians(282))
    lamellar(P, S_p, 0, 1, 7, 0, 1, 6, lambda c: Vector((c.x, 0, AZ)))
    loft(P, [(0, 0, z1 - 0.004, 0.091, 0.094), (0, 0, z1 + 0.036, 0.094, 0.097)], 'patina', seg=10, M=A,
         a0=radians(78), a1=radians(282), smooth=False)                                              # 青銅包邊
    rivets(P, [A @ Vector((0.096 * cos(radians(a)), 0.099 * sin(radians(a)), z1 + 0.016)) for a in range(95, 270, 28)],
           0.006, 'bronze')

    # --- 前臂 + 護臂 ---
    P = part('Forearm' + sfx, 'forearm' + sfx)
    sphere(P, (0, 0, EL), 0.048, 'skin', M=A)
    loft(P, [(0, 0, EL, 0.046, 0.046), (0, 0, EL + 0.06, 0.050, 0.048), (0, 0, WR, 0.034, 0.037)], 'skin', seg=12, M=A)
    loft(P, [(0, 0, EL + 0.085, 0.054, 0.052), (0, 0, WR - 0.012, 0.041, 0.044)], 'leather', seg=12, M=A)
    for k, f in enumerate((0.105, 0.155, 0.205)):
        r = 0.055 - 0.011 * (f - 0.085) / 0.143
        band(P, (0, 0), EL + f - 0.008, EL + f + 0.008, r + 0.002, r + 0.002, 'leather_dark', M=A, seg=12)

    # --- 手掌 / 四指 / 拇指 (握拳, 中間留握把孔) ---
    P = part('Hand' + sfx, 'hand' + sfx)
    loft(P, [(0, 0, WR - 0.012, 0.016, 0.030), (0, 0, WR + 0.03, 0.017, 0.043), (0, 0, WR + 0.10, 0.016, 0.043),
             (0, 0, WR + 0.108, 0.010, 0.040)], 'skin', seg=12, M=A, n=2.8)
    Gc = Vector((GX, 0, GZ))
    P = part('Fingers' + sfx, 'fingers' + sfx)
    for k in range(4):
        y = -0.031 + k * 0.0205
        path = [mx @ (Gc + Vector((0.031 * sin(radians(a)), y, 0.031 * cos(radians(a))))) for a in range(15, 256, 30)]
        tube(P, path, 0.0098, 'skin', seg=6, up=(0, 1, 0))
    P = part('Thumb' + sfx, 'thumb' + sfx)
    path = [mx @ (Gc + Vector((0.032 * sin(radians(a)), -0.054, 0.032 * cos(radians(a))))) for a in range(-35, -206, -34)]
    tube(P, path, 0.0115, 'skin', seg=6, up=(0, 1, 0))

    # --- 大腿 (褲) ---
    P = part('Thigh' + sfx, 'thigh' + sfx)
    loft(P, [(HIPX, 0, 0.965, 0.082, 0.095), (HIPX + 0.005, 0, 0.80, 0.092, 0.098), (HIPX, -0.005, 0.62, 0.080, 0.085),
             (HIPX, -0.005, 0.50, 0.072, 0.075)], 'trousers', seg=14, M=mx)

    # --- 髀褌 (大腿甲裙, 跟著 thigh 動) ---
    P = part('Tasset' + sfx, 'tasset' + sfx)
    a0, a1 = (-pi / 2, pi / 2) if s > 0 else (pi / 2, 3 * pi / 2)
    u0, u1 = (-0.25, 0.25) if s > 0 else (0.25, 0.75)
    loft(P, [(0, cy, z, rx, ry) for (z, rx, ry, cy) in SKIRT], 'lacing', seg=14, n=NT, a0=a0, a1=a1)
    lamellar(P, prof_surface(SKIRT, NT), u0, u1, 16, 0, 2, 10, axis_z)
    loft(P, [(0, -0.008, 0.60, 0.240, 0.192), (0, -0.01, 0.48, 0.250, 0.203)], 'cloth', seg=14, n=NT,
         a0=a0, a1=a1, jitter_last=0.012)                                                            # 衣襬

    # --- 小腿 (褲腳 + 靴筒 = 脛繳) ---
    P = part('Shin' + sfx, 'shin' + sfx)
    sphere(P, (HIPX, -0.005, 0.50), 0.074, 'trousers', M=mx)
    loft(P, [(HIPX, -0.005, 0.50, 0.072, 0.075), (HIPX, 0, 0.42, 0.081, 0.083), (HIPX, 0, 0.355, 0.066, 0.068)],
         'trousers', seg=14, M=mx)
    loft(P, [(HIPX, 0, 0.385, 0.071, 0.073), (HIPX, 0, 0.365, 0.069, 0.071), (HIPX, 0.002, 0.25, 0.059, 0.063),
             (HIPX, 0.004, 0.10, 0.050, 0.056)], 'leather', seg=14, M=mx)
    band(P, (HIPX, 0), 0.352, 0.372, 0.073, 0.075, 'leather_dark', M=mx, seg=14)
    band(P, (HIPX, 0.003), 0.135, 0.155, 0.054, 0.059, 'leather_dark', M=mx, seg=14)
    box(P, (HIPX, -0.076, 0.36), (0.022, 0.012, 0.03), 'leather_dark', M=mx)

    # --- 腳 (靴) ---
    P = part('Foot' + sfx, 'foot' + sfx)
    F = mx @ T(HIPX, 0, 0) @ Rx(90, 4)     # local z = 前, local y = 上
    loft(P, [(0, 0.040, -0.078, 0.028, 0.040), (0, 0.050, -0.05, 0.046, 0.050), (0, 0.056, 0.0, 0.052, 0.056),
             (0, 0.044, 0.07, 0.053, 0.044), (0, 0.033, 0.14, 0.051, 0.033), (0, 0.026, 0.19, 0.041, 0.026),
             (0, 0.020, 0.215, 0.020, 0.016)], 'leather', seg=14, M=F, n=2.5)
    loft(P, [(0, 0.008, -0.08, 0.030, 0.008), (0, 0.008, -0.05, 0.049, 0.008), (0, 0.008, 0.07, 0.056, 0.008),
             (0, 0.008, 0.19, 0.044, 0.008), (0, 0.008, 0.218, 0.022, 0.008)], 'leather_dark', seg=14, M=F, n=2.5)


build_side(1)
build_side(-1)

# ----------------------------------------------------------------------------
# 裝備: 箭箙 / 劍 / 乾糧袋
# ----------------------------------------------------------------------------
P = part('Quiver', 'quiver', 'Gear')
QB, QT = Vector((0.10, 0.20, 1.00)), Vector((-0.17, 0.215, 1.50))
QL = (QT - QB).length
MQ = frame(QB, QT - QB, (1, 0, 0.4))
loft(P, [(0, 0, 0.0, 0.040, 0.034), (0, 0, 0.02, 0.052, 0.044), (0, 0, QL - 0.03, 0.058, 0.048),
         (0, 0, QL, 0.061, 0.050)], 'leather', seg=14, M=MQ)
for z in (0.06, QL * 0.5, QL - 0.035):
    band(P, (0, 0), z - 0.012, z + 0.012, 0.056 + 0.006 * z / QL, 0.047 + 0.004 * z / QL, 'leather_dark', M=MQ, seg=14)
for k in range(8):
    ang = 2 * pi * k / 8 + random.uniform(-0.3, 0.3)
    rr = random.uniform(0.012, 0.036)
    Ma = MQ @ T(rr * cos(ang), rr * 0.75 * sin(ang), 0.25) @ Rx(random.uniform(-4, 4), 4) @ Ry(random.uniform(-4, 4), 4)
    alen = QL - 0.25 + random.uniform(0.13, 0.21)
    loft(P, [(0, 0, 0, 0.0035, 0.0035), (0, 0, alen, 0.0035, 0.0035)], 'wood', seg=5, M=Ma)
    for q in range(3):
        box(P, (0, 0.009, alen - 0.06), (0.0015, 0.015, 0.085), 'fletch', M=Ma @ Rz(120 * q + 20 * k, 4), taper=0.7)

P = part('Scabbard', 'scabbard', 'Gear')
SG, ST = BONES['scabbard'][0], BONES['scabbard'][1]
MS = frame(SG, ST - SG, (1, 0, 0))          # local z = 鞘尖方向, local x = 刃厚, local y = 刃寬
loft(P, [(0, 0, 0.0, 0.011, 0.026), (0, 0, 0.60, 0.010, 0.021), (0, 0, 0.69, 0.008, 0.016)], 'scabbard', seg=10, M=MS, n=2.6)
band(P, (0, 0), -0.002, 0.045, 0.013, 0.029, 'bronze', M=MS, seg=10, n=2.6)
band(P, (0, 0), 0.14, 0.17, 0.013, 0.027, 'bronze', M=MS, seg=10, n=2.6)
loft(P, [(0, 0, 0.63, 0.011, 0.021), (0, 0, 0.695, 0.010, 0.018), (0, 0, 0.71, 0.006, 0.010)], 'bronze', seg=10, M=MS, n=2.6)
tube(P, [MS @ Vector((-0.012, -0.02, 0.155)), Vector((0.20, -0.035, 0.99))], 0.006, 'leather_dark', seg=5)   # 佩帶

P = part('Sword', 'scabbard', 'Weapons')     # 青銅長劍 (可另行 parent 到 prop 骨拔出)
loft(P, [(0, 0, 0.0, 0.0035, 0.022), (0, 0, 0.50, 0.003, 0.018), (0, 0, 0.64, 0.002, 0.012), (0, 0, 0.68, 0.001, 0.002)],
     'blade', seg=8, M=MS, n=1.0, smooth=False)
box(P, (0, 0, -0.010), (0.022, 0.074, 0.018), 'bronze', M=MS)
loft(P, [(0, 0, -0.018, 0.012, 0.014), (0, 0, -0.15, 0.011, 0.013)], 'leather_dark', seg=10, M=MS)
for z in (-0.06, -0.105):
    band(P, (0, 0), z - 0.005, z + 0.005, 0.014, 0.016, 'bronze', M=MS, seg=10)
loft(P, [(0, 0, -0.150, 0.013, 0.015), (0, 0, -0.158, 0.024, 0.026), (0, 0, -0.168, 0.022, 0.024)], 'bronze', seg=12, M=MS)

P = part('RationBag', 'bag', 'Gear')
BC = (-0.215, 0.19)
loft(P, [(BC[0], BC[1], 0.785, 0.02, 0.018), (BC[0], BC[1], 0.805, 0.062, 0.052), (BC[0], BC[1], 0.86, 0.076, 0.064),
         (BC[0], BC[1], 0.915, 0.062, 0.052), (BC[0] + 0.004, BC[1] - 0.004, 0.948, 0.022, 0.020),
         (BC[0] + 0.006, BC[1] - 0.006, 0.975, 0.036, 0.032)], 'sack', seg=12)
band(P, (BC[0] + 0.004, BC[1] - 0.004), 0.942, 0.954, 0.025, 0.023, 'leather_dark', seg=10)
tube(P, [(BC[0] + 0.005, BC[1] - 0.005, 0.95), (-0.185, 0.14, 1.0)], 0.005, 'leather_dark', seg=5)

# ----------------------------------------------------------------------------
# 戰國長戈 (prop.L 骨) —— local z = 柄的前端方向, local y = 援(刃)方向
# ----------------------------------------------------------------------------
P = part('Ge_Halberd', 'prop.L', 'Weapons')
MG = T(G_L) @ Rx(90, 4)
TOP = 0.56
loft(P, [(0, 0, -GE_BUTT + 0.06, 0.0155, 0.0155), (0, 0, TOP, 0.0150, 0.0150)], 'wood', seg=10, M=MG)
loft(P, [(0, 0, -GE_BUTT, 0.005, 0.005), (0, 0, -GE_BUTT + 0.05, 0.018, 0.018), (0, 0, -GE_BUTT + 0.09, 0.0185, 0.0185)],
     'patina', seg=10, M=MG)                                                                         # 鐏
loft(P, [(0, 0, TOP - 0.02, 0.0185, 0.0185), (0, 0, TOP + 0.06, 0.013, 0.013)], 'patina', seg=10, M=MG)   # 矛骹
loft(P, [(0, 0, TOP + 0.05, 0.006, 0.012), (0, 0, TOP + 0.10, 0.006, 0.030), (0, 0, TOP + 0.19, 0.0045, 0.023),
         (0, 0, TOP + 0.265, 0.002, 0.004)], 'blade', seg=8, M=MG, n=1.0, smooth=False)              # 矛刺
GEZ = TOP - 0.075
MB = MG @ T(0, 0, GEZ) @ Rx(-97, 4)          # 援: 橫出, 略上翹
loft(P, [(0, 0, -0.085, 0.003, 0.016), (0, 0, -0.022, 0.004, 0.021), (0, 0, 0.022, 0.005, 0.030),
         (0, -0.004, 0.10, 0.005, 0.030), (0, -0.002, 0.19, 0.004, 0.022), (0, 0.004, 0.245, 0.0015, 0.004)],
     'blade', seg=8, M=MB, n=1.0, smooth=False)
box(P, (0, 0.021, GEZ - 0.085), (0.006, 0.014, 0.13), 'blade', M=MG)                                 # 胡
for z in (GEZ - 0.13, GEZ - 0.095, GEZ - 0.055, GEZ + 0.045):
    band(P, (0, 0), z - 0.009, z + 0.009, 0.019, 0.019, 'leather_dark', M=MG, seg=10)                # 纏繩
for k, (dx, dy) in enumerate(((0.019, 0.004), (-0.017, 0.008))):
    tube(P, [MG @ Vector((dx, dy, GEZ - 0.14)), MG @ Vector((dx * 1.5, dy * 2, GEZ - 0.22)),
             MG @ Vector((dx * 1.3, dy * 3, GEZ - 0.30 - 0.03 * k))], [0.004, 0.004, 0.002], 'leather', seg=5)

# ----------------------------------------------------------------------------
# 十二石強弩 (prop.R 骨) —— local z = 前, local y = 弩臂上方, local x = 弓展方向
# ----------------------------------------------------------------------------
P = part('Crossbow', 'prop.R', 'Weapons')
MC = Matrix(((0, 1, 0), (0, 0, -1), (-1, 0, 0))).to_4x4()   # 欄: X=(0,0,-1) Y=(1,0,0) Z=(0,-1,0)
MC.translation = G_R
loft(P, [(0, 0, -0.125, 0.014, 0.016), (0, 0, -0.105, 0.019, 0.021), (0, 0, -0.03, 0.017, 0.018),
         (0, 0, 0.045, 0.017, 0.018), (0, 0.004, 0.075, 0.018, 0.024), (0, 0.006, 0.50, 0.017, 0.023),
         (0, 0.006, 0.515, 0.012, 0.017)], 'wood', seg=10, M=MC, n=2.6)                              # 弩臂
box(P, (0, 0.036, 0.105), (0.022, 0.018, 0.060), 'bronze', M=MC)                                     # 弩機
box(P, (0, 0.052, 0.085), (0.008, 0.030, 0.010), 'bronze', M=MC)                                     # 望山
box(P, (0, 0.047, 0.118), (0.012, 0.014, 0.012), 'bronze', M=MC)                                     # 牙
box(P, (0, 0, 0), (0.008, 0.040, 0.011), 'bronze', M=MC @ T(0, -0.032, 0.085) @ Rx(-20, 4))          # 懸刀 (扳機)
BZ, HALF, SWEEP = 0.43, 0.36, 0.14
bow_pts, bow_r = [], []
for i in range(-12, 13):
    f = i / 12
    bow_pts.append((HALF * f, 0.006, BZ - SWEEP * abs(f) ** 1.7 + 0.035 * max(0, abs(f) - 0.8) / 0.2))
    bow_r.append((0.016 - 0.007 * abs(f), 0.010 - 0.004 * abs(f)))
tube(P, bow_pts, bow_r, 'wood_dark', seg=8, up=(0, 1, 0), M=MC)                                      # 弓
for f in (-0.97, -0.5, 0.5, 0.97):
    i = int(round(f * 12)) + 12
    q = Vector(bow_pts[i])
    box(P, q, (0.03, 0.034 - 0.012 * abs(f), 0.026 - 0.008 * abs(f)), 'leather', M=MC)
band(P, (0, 0.006), BZ - 0.035, BZ + 0.035, 0.021, 0.027, 'leather_dark', M=MC, seg=10, n=2.6)       # 縛弓
tipz = bow_pts[0][2]
tube(P, [(-HALF, 0.006, tipz), (0, 0.031, tipz + 0.012), (HALF, 0.006, tipz)], 0.0028, 'string', seg=5, M=MC)   # 弦
tube(P, [(-0.03, 0.004, 0.505), (-0.04, 0.004, 0.56), (-0.03, 0.004, 0.60), (0.03, 0.004, 0.60), (0.04, 0.004, 0.56),
         (0.03, 0.004, 0.505)], 0.0065, 'patina', seg=6, up=(0, 1, 0), M=MC)                         # 前端銅環
loft(P, [(0, 0.034, 0.13, 0.004, 0.004), (0, 0.034, 0.50, 0.004, 0.004)], 'wood', seg=5, M=MC)       # 弩矢
loft(P, [(0, 0.034, 0.50, 0.006, 0.006), (0, 0.034, 0.555, 0.001, 0.001)], 'bronze', seg=5, M=MC, n=1.0, smooth=False)

# ----------------------------------------------------------------------------
# 骨架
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
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    head = BONES[P.bone][0]
    bmesh.ops.translate(bm, verts=bm.verts[:], vec=-head)
    me = bpy.data.meshes.new(P.name)
    bm.to_mesh(me)
    bm.free()
    for m in P.mats:
        me.materials.append(MATS[m])
    ob = bpy.data.objects.new(P.name, me)
    colls[P.group].objects.link(ob)
    b = arm_data.bones[P.bone]
    ob.parent = arm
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
    p = base_stance(9, 12)
    p['hips_loc'] = p['hips_loc'] + Vector((0, 0.03, -0.02))
    p['spine'] = Rz(10) @ Rx(6)
    p['chest'] = Rz(16) @ Rx(6)
    p['head'] = Rz(-22) @ Rx(-8)
    p['thigh.R'] = Ry(9) @ Rx(-14); p['shin.R'] = Rx(26); p['foot.R'] = Rx(-12) @ Ry(-9) @ Rz(-12)
    p['thigh.L'] = Ry(-9) @ Rx(10); p['shin.L'] = Rx(8); p['foot.L'] = Rx(-18) @ Ry(9) @ Rz(25)
    arm_pose(p, 1, (0.75, 0.45, 0.35), (-0.25, 0.10, 1.0), (0.10, 0.55, 0.85), roll=90)
    arm_pose(p, -1, (-0.50, -0.30, -0.85), (-0.30, -0.80, -0.30), (0.45, -0.85, -0.10))
    return p


def pose_strike_hit():
    p = base_stance(9, 12)
    p['hips_loc'] = p['hips_loc'] + Vector((0, -0.10, -0.07))
    p['spine'] = Rz(-12) @ Rx(-12)
    p['chest'] = Rz(-18) @ Rx(-12)
    p['head'] = Rz(22) @ Rx(14)
    p['thigh.L'] = Ry(-6) @ Rx(-38); p['shin.L'] = Rx(42); p['foot.L'] = Rx(-4) @ Rz(8)
    p['thigh.R'] = Ry(9) @ Rx(22); p['shin.R'] = Rx(14); p['foot.R'] = Rx(-36) @ Rz(-30)
    arm_pose(p, 1, (0.30, -0.85, -0.35), (0.05, -0.90, -0.45), (-0.10, -0.80, 0.55), roll=90)
    arm_pose(p, -1, (-0.55, 0.40, -0.75), (-0.50, 0.10, -0.85), (-0.50, -0.80, -0.30))
    return p


arm.animation_data_create()
ACTIONS = [
    make_action('Strike_Ge', [(1, READY), (10, pose_strike_windup()), (15, pose_strike_hit()),
                              (20, pose_strike_hit()), (32, READY)]),
    make_action('TPose', [(1, {})]),
    make_action('Stand_Ready', [(1, READY)]),
]
scene.frame_start, scene.frame_end = 1, 32
scene.frame_set(1)

if __name__ == '__main__':
    blend = os.path.join(OUT_DIR, 'wei_wuzu.blend')
    bpy.ops.wm.save_as_mainfile(filepath=blend)
    print('saved', blend)
    try:
        bpy.ops.export_scene.gltf(filepath=os.path.join(OUT_DIR, 'wei_wuzu.glb'), export_format='GLB',
                                  export_animations=True, export_animation_mode='ACTIONS', export_yup=True)
        print('exported glb')
    except Exception as e:
        print('GLB export failed:', e)
    tris = sum(len(p.vertices) - 2 for o in bpy.data.objects if o.type == 'MESH' for p in o.data.polygons)
    print('objects', len([o for o in bpy.data.objects if o.type == 'MESH']), 'tris', tris, 'bones', len(arm_data.bones))
