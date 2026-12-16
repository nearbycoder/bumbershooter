"""You, seen from outside for the only time in the game: small, mustard mac, odd wellies, one arm up. And the arm Nan shades her eyes with. Run: blender -b -P art/cast_you.py"""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from cast_folk import *

GRIP = (-.150, -.060, 1.420)                                                          # where the umbrella's handle goes through your fist


def arm(points, radii, grip, sleeve, cuff, skin_, thumb):
    f = path(points, radii, .05); lo = np.min(points, 0) - .14; hi = np.max(points, 0) + .14; out = [sculpt(f, lo, hi, .012, 130, sleeve)]
    a, b = Vector(points[-2]), Vector(points[-1]); d = (b - a).normalized(); out.append(move_m(lathe([(.044, -.020), (.062, -.018), (.064, .014), (.040, .020)], seg=9, caps=False, color=cuff), Matrix.Translation(b) @ Vector((0, 0, 1)).rotation_difference(d).to_matrix().to_4x4()))
    g = np.array(grip, float); out.append(sculpt(melt(.015, ell(g, (.042, .040, .044)), cap(g + (0, -.012, .012), g + thumb, .015, .012)), g - .09, g + .09, .008, 96, skin_)); return out


def you():
    start("you"); Y, YD, LIN, NAVY, SKIN, HAIR = hexc("F2B233"), hexc("C97F1C"), hexc("FFD98A"), hexc("35477A"), hexc("F7C7A2"), hexc("5A3428"); body = []
    f = coat([(.268, .400), (.252, .500), (.226, .640), (.192, .800), (.168, .905), (.098, .990)], squash=(1, .84), folds=8, deep=.011, top=.80)
    body += garment(f, .455, 460, Y, band=(YD, .030), wave=.010, k=5); body += buttons(f, [(.012, -.3, z) for z in (.56, .68, .80)], .019, hexc("6E4128")); body += back_belt(f, .700, .30, LIN, hexc("6E4128"))
    body.append(ribbon(f, [(-.010, -.3, z) for z in (.47, .62, .78, .93)], .007, YD, steps=2))
    for s in (1, -1): body.append(ribbon(f, [(s * .105, -.3, .600), (s * .150, -.28, .594), (s * .190, -.25, .600)], .050, LIN, steps=2, thick=.006))
    hood = melt(.03, ell((0, .075, .985), (.150, .098, .066)), both(ell((.090, -.020, .985), (.056, .070, .040)))); lo, hi = span(hood); body.append(sculpt(hood, lo, hi, .013, 190, Y, [(lambda p: np.sqrt((p[:, 0] / .105) ** 2 + ((p[:, 1] - .030) / .075) ** 2) - 1 + 8 * np.clip(1.005 - p[:, 2], 0, 1), hexc("9C5A1C"))]))
    body.append(lit(tube([(0, .0, .95), (0, -.004, 1.06)], .048, SKIN, 8), .7))
    h = melt(.035, ell((0, -.010, 1.165), (.132, .126, .130)), ell((0, -.050, 1.115), (.092, .078, .064))); head = [lit(cloth(h, 260, SKIN, h=.011), .84)]; head += features(h, (.050, .022), (0, -.16, 1.150), .0150, .029, smile=.040, mouth=-.040, brow=HAIR, drop=-.048); head.append(bead((0, -.146, 1.150), (.016, .015, .014), color=hexc("F2A184"), seg=7))
    hair = melt(.030, ell((0, .030, 1.190), (.152, .140, .136)), ell((.060, -.090, 1.268), (.085, .055, .040), (0, 14, 0)), ell((-.060, -.080, 1.262), (.075, .052, .042), (0, -18, 0)), ell((0, .085, 1.085), (.118, .062, .075)), cap((-.050, .020, 1.318), (.055, .040, 1.335), .030, .022))
    lo, hi = span(hair); V, T, C = mold(hair, lo, hi, .011, 340, HAIR, [(lambda p: np.maximum(np.sqrt((p[:, 0] / .112) ** 2 + ((p[:, 2] - 1.135) / .098) ** 2) - 1, p[:, 1] + .02), None, .03)]); head.append(skin(V, T, C, normals(hair, V)))
    head += [ribbon(hair, [(s * .02, -.2, 1.285), (s * .075, -.16, 1.290), (s * .135, -.05, 1.245)], .006, hexc("8A543A"), steps=3, widths=[.002, .007, .002]) for s in (1, -1)]
    R = arm([(-.145, .0, .915), (-.205, -.020, 1.140), (-.160, -.052, 1.340)], [.064, .056, .050], GRIP, Y, YD, SKIN, (.030, -.030, .014)); L = arm([(.150, .0, .915), (.235, -.020, .780), (.275, -.070, .655)], [.064, .056, .050], (.288, -.094, .590), Y, YD, SKIN, (-.026, -.026, .006))
    parts = {"body": body, "head": head, "armR": R, "armL": L}
    for s, n, rub, trim in ((-1, "legR", hexc("3F9E6A"), hexc("F4E3C1")), (1, "legL", hexc("FFC23D"), hexc("6E4128"))):
        both_ = legs(0, .0, .50, NAVY, rub, trim, .058, 1.18); parts[n] = [move(o, (s * .085, 0, 0)) for o in (both_[:3] if s > 0 else both_[3:])]
        for o in both_[3:] if s > 0 else both_[:3]: bpy.data.objects.remove(o)
    enlarge(head, (0, 0, 1.02), 1.18); [move(o, (0, 0, -.030)) for o in head]; print("   ", [sum(tris(o) for o in p) for p in parts.values()])
    finish("you", parts, {"head": (0, 0, 1.00), "armR": (-.145, 0, .915), "armL": (.150, 0, .915), "legR": (-.080, .01, .52), "legL": (.080, .01, .52)}, {n: "body" for n in ("head", "armR", "armL", "legR", "legL")}, budget=4200, dist=.35)
    shots("you_views", [(-25, 6, 1.15), (25, -18, 1.15), (160, 12, 1.1)], size=800)


def nanarm():
    """In her own space, with her head tipped back: elbow out, hand flat over her glasses."""
    start("nanarm"); CARD, CD, SKIN = hexc("E86A8A"), hexc("B8426A"), hexc("F7C9AC")
    A = path([(-.150, .0, .885), (-.330, -.070, 1.030), (-.196, -.186, 1.236)], [.056, .052, .040], .04); out = [sculpt(A, (-.42, -.27, .80), (-.05, .08, 1.30), .011, 130, CARD)]
    out.append(move_m(lathe([(.036, -.018), (.050, -.014), (.050, .014), (.036, .018)], seg=9, caps=False, color=CD), Matrix.Translation((-.204, -.180, 1.226)) @ Vector((0, 0, 1)).rotation_difference(Vector((.5, -.5, .75))).to_matrix().to_4x4()))
    out.append(sculpt(melt(.014, ell((-.165, -.205, 1.268), (.038, .034, .026), (0, 20, 0)), ell((-.098, -.222, 1.288), (.056, .036, .015), (0, 8, 0)), cap((-.150, -.190, 1.262), (-.120, -.178, 1.240), .013, .011)), (-.23, -.28, 1.19), (-.02, -.14, 1.33), .008, 110, SKIN))
    finish("nanarm", {"armS": out}, {"armS": (-.155, 0, .880)}, {}, budget=500, dist=.3)


if __name__ == "__main__": you(); nanarm()
