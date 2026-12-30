"""用 SDF 雕出有機部位 (頭/臉、鬍鬚眉毛、手臂、手、靴), 存成 organic/*.npz 給 build_wei_wuzu.py 使用。
需要: numpy scipy scikit-image bpy      用法: python build_organic.py [head hair arm hand boot]
"""
import sys, os
import numpy as np
import bpy, bmesh
from sdf_tools import *
from dims import *

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, 'organic')
os.makedirs(OUT, exist_ok=True)
SKIN = np.array([0.42, 0.25, 0.16], dtype=F)       # 線性色: 日曬過的膚色


def decimate(v, f, target, smooth=0):
    me = bpy.data.meshes.new('tmp')
    me.from_pydata(v.tolist(), [], f.tolist())
    if smooth:
        bm = bmesh.new()
        bm.from_mesh(me)
        for _ in range(smooth):
            bmesh.ops.smooth_vert(bm, verts=bm.verts[:], factor=0.5, use_axis_x=True, use_axis_y=True, use_axis_z=True)
        bm.to_mesh(me)
        bm.free()
    ob = bpy.data.objects.new('tmp', me)
    bpy.context.scene.collection.objects.link(ob)
    if target < len(f):
        m = ob.modifiers.new('d', 'DECIMATE')
        m.ratio = target / len(f)
    em = ob.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh()
    vv = np.empty(len(em.vertices) * 3, dtype=F)
    em.vertices.foreach_get('co', vv)
    em.calc_loop_triangles()
    ff = np.empty(len(em.loop_triangles) * 3, dtype=np.int32)
    em.loop_triangles.foreach_get('vertices', ff)
    bpy.data.objects.remove(ob)
    return vv.reshape(-1, 3), ff.reshape(-1, 3)


# =============================================================================
# 頭 (局部座標, 真實尺寸; 原點在兩眼中心高度)
# =============================================================================
def eye_lens(AX, Y, Z):
    """杏仁形眼裂 (兩球交集), 外眼角略上揚"""
    u, w = AX - EYE[0], Z - EYE[2] + 0.0010
    th = np.radians(6.0)
    u2, w2 = u * np.cos(th) + w * np.sin(th), -u * np.sin(th) + w * np.cos(th)
    yy = Y + 0.0745
    a, R = 0.0119, 0.0163
    return np.maximum(L(u2, yy, w2 - a) - R, L(u2, yy, w2 + a) - R)


def head_skin(X, Y, Z, parts=None):
    AX = np.abs(X)
    d = ell(X, Y, Z, (0, 0.008, 0.035), (0.076, 0.090, 0.088))                          # 顱
    d = smin(d, ell(X, Y, Z, (0, -0.028, -0.040), (0.060, 0.058, 0.068)), 0.030)        # 中臉
    d = smin(d, ell(X, Y, Z, (0, -0.032, -0.082), (0.043, 0.050, 0.035)), 0.022)        # 下顎
    d = smin(d, sph(AX, Y, Z, (0.041, -0.002, -0.074), 0.015), 0.022)                   # 下顎角
    d = smin(d, ell(X, Y, Z, (0, -0.069, -0.100), (0.025, 0.020, 0.020)), 0.018)        # 下巴
    d = smin(d, ell(AX, Y, Z, (0.049, -0.047, -0.022), (0.020, 0.018, 0.014)), 0.020)   # 顴骨
    d = smin(d, cap(AX, Y, Z, (0.010, -0.077, 0.019), (0.046, -0.067, 0.021), 0.009, 0.008), 0.012)   # 眉弓
    d = smin(d, sph(X, Y, Z, (0, -0.076, 0.017), 0.010), 0.010)                         # 眉間
    d = smax(d, -sph(AX, Y, Z, (0.032, -0.089, -0.002), 0.014), 0.010)                  # 眼窩
    d = smin(d, sph(AX, Y, Z, EYE, 0.0142), 0.005)                                      # 眼瞼
    # 鼻
    d = smin(d, cap(X, Y, Z, (0, -0.073, 0.004), (0, -0.102, -0.035), 0.0068, 0.0092), 0.010)
    d = smin(d, sph(X, Y, Z, (0, -0.1040, -0.0385), 0.0092), 0.008)
    d = smin(d, ell(AX, Y, Z, (0.0125, -0.0915, -0.0425), (0.0080, 0.0100, 0.0070)), 0.008)
    nostril = ell(AX, Y, Z, (0.0072, -0.097, -0.0492), (0.0042, 0.0062, 0.0036))
    d = smax(d, -nostril, 0.003)
    # 口 (嘴角略下垂)
    ZM = Z + 4.5 * X * X
    d = smin(d, ell(X, Y, Z, (0, -0.068, -0.070), (0.030, 0.024, 0.024)), 0.020)
    lips = np.minimum(ell(X, Y, ZM, (0, -0.0875, -0.0664), (0.0235, 0.0085, 0.0048)),
                      ell(X, Y, ZM, (0, -0.0865, -0.0752), (0.0185, 0.0085, 0.0058)))
    d = smin(d, lips, 0.004)
    slit = ell(X, Y, ZM, (0, -0.095, -0.0708), (0.027, 0.009, 0.0011))
    d = smax(d, -slit, 0.0015)
    # 頸 / 耳
    d = smin(d, cap(X, Y, Z, (0, 0.012, -0.05), (0, 0.030, -0.24), 0.050, 0.056), 0.030)
    d = smin(d, ell(AX, Y, Z, (0.074, 0.012, -0.010), (0.007, 0.016, 0.030)), 0.006)
    # 細部凹凸
    d = d + 0.0016 * gauss(cap(AX, Y, Z, (0.017, -0.087, -0.046), (0.031, -0.076, -0.075), 0), 0.0035)   # 法令紋
    d = d + 0.0010 * gauss(cap(X, Y, Z, (0, -0.094, -0.054), (0, -0.095, -0.062), 0), 0.0028)            # 人中
    d = d + 0.0012 * gauss(cap(AX, Y, Z, (0.018, -0.077, -0.013), (0.041, -0.069, -0.016), 0), 0.0040)   # 淚溝
    d = d + 0.0010 * gauss(cap(AX, Y, Z, (0.0045, -0.086, 0.010), (0.0050, -0.086, 0.024), 0), 0.0020)   # 皺眉紋
    d = d + 0.0030 * gauss(sph(AX, Y, Z, (0.045, -0.050, -0.058), 0), 0.016)                             # 頰凹
    d = d + 0.0020 * gauss(sph(AX, Y, Z, (0.062, -0.040, 0.020), 0), 0.015)                              # 太陽穴
    lens = eye_lens(AX, Y, Z)
    d = smax(d, -lens, 0.0008)
    if parts is not None:
        parts.update(lips=lips, slit=slit, nostril=nostril, lens=lens)
    return d


def head_colors(v):
    X, Y, Z = v[:, 0], v[:, 1], v[:, 2]
    AX = np.abs(X)
    p = {}
    head_skin(X, Y, Z, p)
    col = np.tile(SKIN, (len(v), 1))

    def mix(mask, c, amt=1.0):
        m = np.clip(mask * amt, 0, 1)[:, None]
        col[:] = col * (1 - m) + np.array(c, dtype=F) * m

    n1 = fbm(X, Y, Z, 180, 3)
    col *= (1 + 0.10 * n1)[:, None]
    mix(gauss(sph(AX, Y, Z, (0.040, -0.062, -0.030), 0), 0.022), (0.46, 0.21, 0.14), 0.35)       # 臉頰紅
    mix(gauss(sph(X, Y, Z, (0, -0.105, -0.038), 0), 0.014), (0.46, 0.20, 0.14), 0.40)            # 鼻頭
    mix(gauss(sph(AX, Y, Z, (0.074, 0.012, -0.010), 0), 0.02), (0.44, 0.20, 0.14), 0.4)          # 耳
    mix(gauss(sph(AX, Y, Z, (0.032, -0.078, -0.002), 0), 0.017), (0.27, 0.15, 0.10), 0.45)       # 眼周
    # 鬍渣
    stub = sstep(-0.045, -0.060, Z) * sstep(-0.010, -0.040, Y) * (1 - sstep(-0.118, -0.135, Z))
    stub = np.maximum(stub, gauss(cap(AX, Y, Z, (0.0, -0.094, -0.058), (0.028, -0.084, -0.064), 0), 0.008))
    stub *= 0.55 + 0.9 * (noise(X, Y, Z, 900, 900, 900) + 0.5)
    mix(stub, (0.12, 0.09, 0.075), 0.45)
    mix(1 - sstep(0.0, 0.0012, p['lips']), (0.33, 0.13, 0.10), 0.85)                             # 唇
    mix(1 - sstep(-0.0004, 0.0006, p['slit']), (0.07, 0.03, 0.025), 1.0)                         # 口縫
    mix(1 - sstep(-0.0005, 0.0008, p['nostril']), (0.06, 0.03, 0.02), 1.0)                       # 鼻孔
    upper = sstep(-0.001, 0.002, Z - EYE[2])
    mix((1 - sstep(0.0, 0.0014, np.abs(p['lens']))) * (0.45 + 0.55 * upper), (0.03, 0.02, 0.015), 0.9)   # 睫毛線
    mix(1 - sstep(-0.002, 0.0, p['lens'] + 0.0012), (0.30, 0.12, 0.10), 0.8)                     # 眼角內側
    return np.clip(col, 0, 1)


def face_hair(X, Y, Z):
    AX = np.abs(X)
    sd = head_skin(X, Y, Z)
    nb = noise(X, Y, Z, 260, 1100, 1100, 3.0)        # 沿 x 的條紋 (眉)
    nm = noise(X, Y, Z, 420, 900, 1100, 5.0)
    nv = noise(X, Y, Z, 1100, 1100, 260, 9.0)        # 垂直條紋 (鬚)
    brow = poly(AX, Y, Z, [(0.009, -0.085, 0.0140, 0.0030), (0.022, -0.086, 0.0190, 0.0036),
                           (0.036, -0.082, 0.0205, 0.0030), (0.050, -0.072, 0.0160, 0.0012)])
    h = np.maximum(sd - (0.0009 + nb * 0.0014), brow)
    mus = poly(AX, Y, Z, [(0.000, -0.096, -0.0590, 0.0048), (0.015, -0.094, -0.0610, 0.0060),
                          (0.027, -0.086, -0.0670, 0.0050), (0.033, -0.079, -0.0800, 0.0022)])
    h = np.minimum(h, np.maximum(sd - (0.0032 + nm * 0.0040), mus))
    goat = np.minimum(ell(X, Y, Z, (0, -0.080, -0.101), (0.022, 0.024, 0.021)),
                      ell(X, Y, Z, (0, -0.088, -0.0850), (0.0075, 0.006, 0.0050)))
    h = np.minimum(h, np.maximum(sd - (0.0045 + nv * 0.0050), goat))
    tuft = cap(X, Y, Z, (0, -0.079, -0.108), (0, -0.074, -0.146), 0.0135, 0.0035) + nv * 0.0055
    h = smin(h, tuft, 0.004)
    return np.maximum(h, -(sd + 0.0025))


def to_world(v):
    return (np.array(HEAD_C, dtype=F) + HEAD_S * v).astype(F)


def build_head():
    z0 = (1.445 - HEAD_C[2]) / HEAD_S
    v, f = mesh(head_skin, (-0.095, -0.125, z0), (0.095, 0.110, 0.130), 0.0008)
    print('head raw', len(v), len(f))
    v, f = decimate(v, f, 26000)
    np.savez_compressed(os.path.join(OUT, 'head.npz'), v=to_world(v), f=f, col=head_colors(v))
    print('head', len(v), len(f))


def build_hair():
    v, f = mesh(face_hair, (-0.058, -0.112, -0.152), (0.058, -0.045, 0.030), 0.0005)
    print('hair raw', len(v), len(f))
    v, f = decimate(v, f, 16000)
    np.savez_compressed(os.path.join(OUT, 'hair.npz'), v=to_world(v), f=f)
    print('hair', len(v), len(f))


# =============================================================================
# 手臂 / 手 (左側, T-pose 世界座標; 手心向下, 握把軸沿 Y)
# =============================================================================
def arm(X, Y, Z):
    z = Z - AZ
    d = cap(X, Y, z, (SH - 0.03, 0, 0), (EL, 0, 0), 0.047, 0.040)
    d = smin(d, ell(X, Y, z, (SH + 0.16, -0.016, 0.0), (0.10, 0.030, 0.038)), 0.02)      # 二頭
    d = smin(d, ell(X, Y, z, (SH + 0.14, 0.018, 0.0), (0.12, 0.030, 0.038)), 0.02)       # 三頭
    d = smin(d, sph(X, Y, z, (EL - 0.004, 0.030, 0.0), 0.019), 0.015)                    # 鷹嘴
    d = smin(d, sph(X, Y, z, (EL, -0.002, 0.034), 0.015), 0.015)
    d = smin(d, sph(X, Y, z, (EL, -0.002, -0.034), 0.015), 0.015)
    d = smin(d, cap(X, Y, z, (EL, 0, 0), (WR, 0, 0), 0.038, 0.024), 0.02)
    d = smin(d, ell(X, Y, z, (EL + 0.085, -0.008, 0.012), (0.10, 0.034, 0.034)), 0.02)   # 肱橈肌/伸肌
    d = smin(d, ell(X, Y, z, (EL + 0.080, 0.006, -0.014), (0.10, 0.034, 0.032)), 0.02)   # 屈肌
    d = smin(d, ell(X, Y, z, (WR - 0.012, 0, 0), (0.036, 0.030, 0.019)), 0.012)          # 腕
    d = smin(d, sph(X, Y, z, (WR - 0.014, 0.026, 0.008), 0.008), 0.008)                  # 尺骨莖突
    return d


def _pol(ang, r, y):
    """握把軸周圍的極座標點 (0 度在上, 往 +X 轉)"""
    a = np.radians(ang)
    return (GRIP[0] + r * np.sin(a), y, GRIP[2] - AZ + r * np.cos(a))


FINGERS = [(-0.0300, 0.96, 0.0096), (-0.0100, 1.00, 0.0099), (0.0100, 0.95, 0.0094), (0.0285, 0.80, 0.0083)]


def hand(X, Y, Z, parts=None):
    z = Z - AZ
    gx, gz = GRIP[0], GRIP[2] - AZ
    d = ell(X, Y, z, (WR - 0.012, 0, 0), (0.036, 0.030, 0.019))
    d = smin(d, cap(X, Y, z, (WR - 0.08, 0, 0), (WR - 0.01, 0, 0), 0.027, 0.023), 0.01)
    d = smin(d, rbox(X, Y, z, (WR + 0.050, -0.001, -0.001), (0.047, 0.041, 0.0145), 0.012), 0.012)
    d = smin(d, ell(X, Y, z, (WR + 0.036, -0.030, -0.012), (0.030, 0.017, 0.014)), 0.010)       # 大魚際
    d = smin(d, ell(X, Y, z, (WR + 0.042, 0.033, -0.009), (0.036, 0.011, 0.012)), 0.008)        # 小魚際
    fing = None
    for yk, sc, ra in FINGERS:
        mcp = (gx + 0.020, yk, gz + 0.037)
        rr = GRIP_R + ra + 0.0005
        A = lambda a: 28 + (a - 28) * sc
        pip_, dip, tip = _pol(A(96), rr + 0.004, yk * 0.97), _pol(A(152), rr + 0.001, yk * 0.95), _pol(A(206), rr, yk * 0.94)
        fd = cap(X, Y, z, mcp, pip_, ra + 0.0006, ra)
        fd = smin(fd, cap(X, Y, z, pip_, dip, ra, ra * 0.93), 0.004)
        fd = smin(fd, cap(X, Y, z, dip, tip, ra * 0.93, ra * 0.82), 0.004)
        fd = smin(fd, sph(X, Y, z, pip_, ra + 0.0008), 0.003)                                   # 指節
        fd = smin(fd, sph(X, Y, z, mcp, ra + 0.0016), 0.004)
        fing = fd if fing is None else smin(fing, fd, 0.002)
    cmc, mcp = (WR + 0.022, -0.028, -0.012), (gx - 0.029, -0.046, gz + 0.017)
    ip, tip = (gx - 0.023, -0.050, gz - 0.016), (gx + 0.003, -0.050, gz - 0.027)
    th = cap(X, Y, z, cmc, mcp, 0.0135, 0.0118)
    th = smin(th, cap(X, Y, z, mcp, ip, 0.0118, 0.0105), 0.005)
    th = smin(th, cap(X, Y, z, ip, tip, 0.0105, 0.0088), 0.004)
    palm = d
    d = smin(smin(d, fing, 0.006), th, 0.007)
    d = smax(d, -(L(X - gx, z - gz) - (GRIP_R - 0.0003)), 0.002)                                # 握把孔
    if parts is not None:
        parts.update(palm=palm, fing=fing, thumb=th)
    return d


def skin_colors(v, extra=None):
    X, Y, Z = v[:, 0], v[:, 1], v[:, 2]
    col = np.tile(SKIN, (len(v), 1)) * (1 + 0.10 * fbm(X, Y, Z, 150, 3))[:, None]
    if extra is not None:
        m = np.clip(extra, 0, 1)[:, None]
        col = col * (1 - m) + np.array((0.45, 0.20, 0.14), dtype=F) * m
    return np.clip(col, 0, 1).astype(F)


def build_arm():
    v, f = mesh(arm, (SH - 0.07, -0.075, AZ - 0.075), (WR - 0.045, 0.075, AZ + 0.075), 0.001)
    v, f = decimate(v, f, 9000)
    red = 0.35 * gauss(sph(v[:, 0], v[:, 1], v[:, 2], (EL, 0.03, AZ), 0), 0.03)
    np.savez_compressed(os.path.join(OUT, 'arm.npz'), v=v, f=f, col=skin_colors(v, red))
    print('arm', len(v), len(f))


def build_hand():
    v, f = mesh(hand, (WR - 0.050, -0.072, AZ - 0.085), (WR + 0.135, 0.060, AZ + 0.035), 0.0006)
    print('hand raw', len(v), len(f))
    v, f = decimate(v, f, 14000)
    p = {}
    hand(v[:, 0], v[:, 1], v[:, 2], p)
    w = sstep(0.001, 0.011, p['palm'])
    wf = np.where(p['fing'] < p['thumb'], w, 0).astype(F)
    wt = np.where(p['fing'] < p['thumb'], 0, w).astype(F)
    red = 0.30 * (1 - sstep(0.0, 0.004, np.abs(p['fing'] - 0.0)) * 0 - 1) * 0     # (保留)
    kn = np.zeros(len(v), dtype=F)
    for yk, sc, ra in FINGERS:
        kn = np.maximum(kn, gauss(sph(v[:, 0], v[:, 1], v[:, 2], (GRIP[0] + 0.020, yk, GRIP[2] + 0.047), 0), 0.010))
    np.savez_compressed(os.path.join(OUT, 'hand.npz'), v=v, f=f, col=skin_colors(v, 0.35 * kn), w_fingers=wf, w_thumb=wt)
    print('hand', len(v), len(f))


# =============================================================================
# 靴 (左腳, 世界座標)
# =============================================================================
BOOT_TOP = 0.405


def boot(X, Y, Z, parts=None):
    x = X - HIPX
    shaft = cap(x, Y, Z, (0, 0.004, 0.10), (0, 0.0, BOOT_TOP + 0.05), 0.047, 0.058)
    shaft = smin(shaft, ell(x, Y, Z, (0, 0.020, 0.300), (0.056, 0.060, 0.105)), 0.03)            # 小腿肚
    d = smin(shaft, ell(x, Y, Z, (0, 0.032, 0.058), (0.036, 0.044, 0.052)), 0.02)                # 踵
    d = smin(d, cap(x, Y, Z, (0, 0.0, 0.105), (0.004, -0.125, 0.048), 0.044, 0.032), 0.02)       # 腳背
    d = smin(d, ell(x, Y, Z, (0.004, -0.060, 0.040), (0.047, 0.105, 0.040)), 0.02)
    d = smin(d, ell(x, Y, Z, (0.007, -0.152, 0.031), (0.046, 0.055, 0.029)), 0.02)               # 趾
    # 皺褶 (踝) 與皮革起伏
    fold = np.sin(Z * 230 + 6 * noise(X, Y, Z, 30, 30, 30)) * gauss(Z - 0.135, 0.045) * sstep(0.03, -0.03, Y - 0.02 + 0 * Z)
    d = d + 0.0022 * fold + 0.0018 * fbm(X, Y, Z, 45, 2, 2.0)
    d = smax(d, Z - BOOT_TOP, 0.003)                                                             # 靴口
    d = smax(d, -Z + 0.004, 0.004)                                                               # 底
    out2 = smin(L(x, Y - 0.036) - 0.036, ell(x, Y, 0 * Z, (0.006, -0.10, 0.0), (0.050, 0.110, 1.0)), 0.03)
    sole = np.maximum(out2 - 0.0035, np.abs(Z - 0.007) - 0.007)
    d = smin(d, sole, 0.002)
    straps = np.minimum(np.abs(Z - 0.385), np.abs(Z - 0.150)) - 0.011
    band = np.maximum(shaft - 0.0045, straps)
    knot = np.minimum(sph(x, Y, Z, (0, -0.058, 0.385), 0.011), sph(x, Y, Z, (0.012, -0.049, 0.150), 0.010))
    band = np.minimum(band, knot)
    d = smin(d, band, 0.0015)
    if parts is not None:
        parts.update(sole=sole, band=band)
    return d


def build_boot():
    v, f = mesh(boot, (HIPX - 0.075, -0.225, -0.004), (HIPX + 0.075, 0.095, BOOT_TOP + 0.006), 0.001)
    print('boot raw', len(v), len(f))
    v, f = decimate(v, f, 14000)
    c = v[f].mean(axis=1)
    p = {}
    boot(c[:, 0], c[:, 1], c[:, 2], p)
    mat = np.where((p['sole'] < 0.0012) | (p['band'] < 0.0012), 1, 0).astype(np.int32)
    np.savez_compressed(os.path.join(OUT, 'boot.npz'), v=v, f=f, mat=mat)
    print('boot', len(v), len(f))

def bracer(X, Y, Z, parts=None):
    """護臂: 直接從手臂曲面往外長一層皮, 所以一定貼合"""
    a = arm(X, Y, Z)
    x0, x1 = EL + 0.085, WR - 0.014
    body = np.maximum(a - 0.0045 + 0.0008 * fbm(X, Y, Z, 60, 2, 4.0), np.maximum(x0 - X, X - x1))
    sx = np.minimum(np.minimum(np.abs(X - (x0 + 0.020)), np.abs(X - (x0 + x1) / 2)), np.abs(X - (x1 - 0.018))) - 0.0085
    band = np.maximum(a - 0.0078, sx)
    for xs in (x0 + 0.020, (x0 + x1) / 2, x1 - 0.018):
        band = np.minimum(band, rbox(X, Y, Z, (xs, 0.0, AZ + 0.045 - 0.08 * (xs - x0)), (0.011, 0.009, 0.006), 0.002))
    rim = np.maximum(a - 0.0065, np.minimum(np.abs(X - x0), np.abs(X - x1)) - 0.004)
    band = np.minimum(band, rim)
    if parts is not None:
        parts.update(band=band)
    return smin(body, band, 0.001)


def build_bracer():
    v, f = mesh(bracer, (EL + 0.07, -0.07, AZ - 0.07), (WR, 0.07, AZ + 0.07), 0.0008)
    v, f = decimate(v, f, 9000)
    c = v[f].mean(axis=1)
    p = {}
    bracer(c[:, 0], c[:, 1], c[:, 2], p)
    np.savez_compressed(os.path.join(OUT, 'bracer.npz'), v=v, f=f, mat=(p['band'] < 0.001).astype(np.int32))
    print('bracer', len(v), len(f))


if __name__ == '__main__':
    which = [a for a in sys.argv[1:] if not a.startswith('-')] or ['head', 'hair', 'arm', 'hand', 'boot', 'bracer']
    for w in which:
        globals()['build_' + w]()
