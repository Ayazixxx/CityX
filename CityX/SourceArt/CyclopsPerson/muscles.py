"""The cyclops's muscles, laid on our own body: each a ribbon between its two ends, given by the lines its sides (and middle) run along. Few and big,
as a cartoon draws them (owner, 2026-12-15: "the meat skin looks too realistic make it less detailed more cartoony").

A place on the body is (which limb, round it, along it). Round: 0 the front, 90 outward, 180 the back, -90 inward. Only the left half is written;
the right is its mirror. Blender's axes: the body faces -Y, its left is +X.
    T(round, height)   the trunk             U, F, L, S(round, 0 to 1)   upper arm, forearm, thigh, shin, from joint to joint
    V(round, up)       the shoulder's cap    Z(x, y)  the shoulders from inside upward     B, I(y, height)  the hand's back, its palm
"""
ARM, ELBOW, WRIST = (.35, 0, 1.90), (.465, 0, 1.39), (.545, 0, 1.033)
HIP, KNEE, ANKLE = (.17, 0, .90), (.17, 0, .518), (.17, 0, .135)


def T(a, z): return ("T", a, z)
def U(a, t): return ("U", a, t)
def F(a, t): return ("F", a, t)
def L(a, t): return ("L", a, t)
def S(a, t): return ("S", a, t)
def V(a, e): return ("V", a, e)
def Z(x, y): return ("Z", x, y)
def B(y, z): return ("B", y, z)
def I(y, z): return ("I", y, z)


MUSCLES = []


def muscle(name, layer, bulge, *rails, strokes=0, cord=False, square=2.6):
    """layer, bulge: millimetres it lies over what is round it, and its belly over its edges. strokes: how many lines are drawn along it.
    cord: a bone's cap or a tendon, a lighter red."""
    MUSCLES.append(dict(name=name, layer=layer, bulge=bulge, rails=rails, strokes=strokes, cord=cord, square=square))


# ---- the trunk, front
muscle("chest", 4, 16, [T(2.5, 1.83), T(30, 1.85), T(54, 1.82), U(10, .22)], [T(2.5, 1.66), T(32, 1.65), T(58, 1.69), U(-8, .26)], [T(3, 1.50), T(28, 1.465), T(54, 1.51), T(76, 1.63)], strokes=4)
for k, (top, low) in enumerate(((1.468, 1.352), (1.345, 1.228), (1.221, 1.10))):
    muscle("belly%d" % k, 3, 13, [T(2, top), T(2, low)], [T(15, top + .004), T(15, low + .004)], [T(28, top - .004), T(27.5, low - .004)], square=4)
muscle("belly3", 3, 11, [T(2, 1.093), T(2, .98), T(1.5, .83)], [T(14, 1.095), T(12, .98), T(7, .83)], [T(27, 1.09), T(24, .98), T(12, .83)], strokes=1, square=3.5)
muscle("side", 2, 11, [T(34, 1.43), T(33, 1.22), T(30, 1.04), T(24, .95)], [T(62, 1.30), T(64, 1.18), T(56, 1.04), T(44, .95)], [T(112, 1.20), T(104, 1.11), T(86, 1.04), T(64, .97)], strokes=3)
for k in range(3):
    z = 1.49 - .078 * k
    muscle("rib%d" % k, 4, 10, [T(52 + 3 * k, z), T(70, z + .05), T(90, z + .08)], [T(50 + 3 * k, z - .064), T(70, z - .018), T(90, z + .018)])
muscle("groin", 2, 10, [T(27, .95), T(34, .86), L(-6, .06)], [T(46, .95), T(50, .88), L(20, .04)], [T(62, .95), T(70, .88), L(42, .05)])
muscle("collar", 3, 9, [T(3, 1.88), T(30, 1.90), Z(.31, -.09)], [T(3, 1.835), T(30, 1.855), T(52, 1.83)])
muscle("neck", 5, 9, [T(6, 1.87), T(40, 1.95), T(84, 2.03)], [T(26, 1.87), T(64, 1.945), T(112, 2.03)])

# ---- the trunk, back
muscle("neck to shoulder", 5, 11, [Z(.12, -.09), Z(.21, -.07), Z(.33, -.035)], [Z(.12, .03), Z(.22, .03), Z(.34, .03)], [T(170, 1.98), T(148, 1.91), V(176, 55)], strokes=1)
muscle("between the blades", 5, 10, [T(178, 1.97), T(162, 1.90), T(146, 1.84), V(176, 45)], [T(178, 1.66), T(164, 1.70), T(146, 1.76), V(178, 32)], [T(178, 1.34), T(172, 1.48), T(150, 1.72)], strokes=3)
muscle("shoulder blade", 3, 13, [T(160, 1.70), T(146, 1.74), T(134, 1.765)], [T(154, 1.62), T(138, 1.66), T(124, 1.69)], [T(148, 1.545), T(132, 1.575), T(114, 1.62)], strokes=1)
muscle("back", 3, 13, [T(171, 1.50), T(148, 1.54), T(120, 1.565), T(98, 1.655)], [T(166, 1.28), T(142, 1.38), T(110, 1.48), T(91, 1.62)], [T(165, 1.08), T(138, 1.15), T(108, 1.32), T(84, 1.59)], strokes=3)
muscle("spine", 5, 10, [T(178, 1.0), T(178, 1.18), T(178, 1.36)], [T(164, 1.0), T(163, 1.18), T(170, 1.40)])

# ---- the hips
muscle("buttock", 4, 18, [T(168, 1.05), T(140, 1.03), T(112, .94), L(96, .20)], [T(178, .95), T(152, .91), T(124, .84), L(104, .34)], [T(178, .81), T(160, .77), L(152, .30), L(118, .46)], strokes=2)
muscle("hip", 2, 12, [T(132, 1.08), T(112, 1.0), T(98, .90)], [T(96, 1.10), T(95, 1.0), T(93, .89)], [T(60, 1.04), T(74, .96), T(84, .88)], strokes=1)

# ---- the thigh
muscle("thigh front", 4, 15, [L(-20, .12), L(-22, .48), L(-12, .87)], [L(4, .08), L(2, .48), L(1, .88)], [L(34, .10), L(27, .48), L(13, .87)], strokes=2)
muscle("thigh outer", 3, 14, [L(35, .12), L(28, .48), L(16, .92)], [L(66, .08), L(60, .5), L(36, .94)], [L(98, .16), L(92, .5), L(62, .95)], strokes=2)
muscle("thigh inner", 5, 15, [L(-13, .46), L(-23, .62), L(-14, .93)], [L(-44, .50), L(-52, .74), L(-32, .97)], [L(-62, .60), L(-80, .80), L(-52, 1.0)], strokes=1)
muscle("thigh inside", 2, 11, [L(-24, .08), L(-40, .36), L(-60, .62)], [L(-70, .06), L(-80, .40), L(-86, .84)], [L(-118, .14), L(-112, .45), L(-100, .92)], strokes=2)
muscle("ham outer", 3, 16, [L(102, .40), L(100, .7), S(96, .05)], [L(142, .40), L(142, .68), S(116, .05)], [L(178, .38), L(174, .62), S(134, .0)], strokes=2)
muscle("ham inner", 3, 15, [L(182, .38), L(184, .62), S(222, .0)], [L(212, .36), L(214, .68), S(238, .05)], [L(244, .30), L(254, .68), S(258, .05)], strokes=2)

# ---- the knee and the shin
muscle("kneecap", 8, 10, [L(-19, .90), L(-23, .98), S(-12, .08)], [L(19, .90), L(23, .98), S(12, .08)], cord=True)
muscle("shin", 4, 14, [S(-4, .12), S(-8, .42), S(-10, .94)], [S(44, .08), S(42, .40), S(20, .94)], strokes=2)
muscle("shin side", 3, 12, [S(47, .08), S(45, .45), S(24, .94)], [S(95, .06), S(95, .48), S(84, .94)], strokes=1)
muscle("shin inside", 3, 10, [S(-7, .14), S(-11, .45), S(-14, .94)], [S(-92, .08), S(-92, .45), S(-96, .94)], strokes=1)
muscle("calf outer", 6, 20, [S(100, .06), S(98, .28), S(134, .60)], [S(138, .0), S(138, .28), S(152, .62)], [S(177, .02), S(177, .28), S(174, .62)], strokes=1)
muscle("calf inner", 6, 21, [S(183, .02), S(183, .30), S(184, .68)], [S(222, .0), S(222, .30), S(206, .68)], [S(262, .08), S(264, .30), S(226, .65)], strokes=1)
muscle("heel", 4, 8, [S(146, .64), S(162, .80), S(156, 1.04)], [S(214, .68), S(198, .80), S(204, 1.04)], cord=True)

# ---- the shoulder and the arm
muscle("shoulder", 9, 19, [Z(.30, -.075), U(4, .12), U(32, .33), U(80, .56)], [V(90, 70), U(90, .05), U(90, .30), U(90, .58)], [V(170, 55), U(178, .14), U(150, .35), U(100, .56)], strokes=4)
muscle("biceps", 5, 21, [U(22, .26), U(32, .58), U(5, .97)], [U(-14, .24), U(-12, .58), U(-9, .98)], [U(-50, .28), U(-56, .58), U(-24, .97)], strokes=2)
muscle("under biceps", 2, 12, [U(37, .46), U(34, .72), U(16, 1.02)], [U(74, .54), U(70, .74), U(42, 1.0)])
muscle("triceps outer", 4, 18, [U(78, .58), U(92, .70), U(138, .96)], [U(116, .40), U(124, .62), U(148, .95)], [U(156, .34), U(162, .56), U(164, .90)], strokes=1)
muscle("triceps", 4, 18, [U(164, .26), U(168, .54), U(172, .92)], [U(198, .24), U(204, .54), U(194, .96)], [U(240, .26), U(244, .55), U(222, .97)], strokes=2)
muscle("arm inside", 2, 11, [U(-60, .22), U(-60, .60), U(-30, 1.0)], [U(-110, .22), U(-110, .60), U(-100, 1.0)], strokes=1)

# ---- the forearm: the palm faces the thigh, the thumb is in front
muscle("thumb side", 6, 16, [U(46, .80), F(14, .10), F(-10, .50), F(-12, .95)], [U(62, .78), F(34, .12), F(14, .50), F(6, .95)], [U(86, .84), F(60, .12), F(38, .50), F(24, .95)], strokes=2)
muscle("flexor front", 4, 15, [F(8, .10), F(-13, .5), F(-16, .95)], [F(-26, .04), F(-38, .5), F(-38, .95)], [F(-58, .03), F(-66, .5), F(-62, .95)], strokes=2)
muscle("flexor back", 4, 15, [F(-61, .03), F(-69, .5), F(-65, .95)], [F(-88, .03), F(-94, .5), F(-96, .95)], [F(-124, .05), F(-124, .5), F(-128, .95)], strokes=2)
muscle("extensor front", 5, 15, [F(64, .02), F(41, .5), F(28, .95)], [F(90, -.04), F(66, .5), F(54, .95)], [F(118, -.02), F(92, .5), F(84, .95)], strokes=2)
muscle("extensor back", 4, 15, [F(122, -.02), F(95, .5), F(87, .95)], [F(150, .02), F(124, .5), F(116, .95)], [F(184, .06), F(168, .5), F(160, .95)], strokes=2)
muscle("elbow side", 3, 12, [F(188, .06), F(171, .5), F(163, .95)], [F(228, .06), F(232, .5), F(228, .95)], strokes=1)

# ---- the hand
muscle("thumb pad", 4, 12, [I(-.07, 1.0), I(-.085, .955), I(-.095, .93)], [I(-.015, 1.01), I(-.02, .955), I(-.055, .915)])
muscle("little pad", 4, 10, [I(.02, 1.01), I(.045, .95), I(.065, .905)], [I(.075, 1.0), I(.10, .95), I(.105, .905)])
for k, (y, at) in enumerate(((-.087, 42), (-.029, 68), (.029, 92), (.087, 118))):
    muscle("cord%d" % k, 5, 7, [F(at - 9, .97), B(y * .72 - .010, .965), B(y - .011, .895)], [F(at + 9, .97), B(y * .72 + .010, .965), B(y + .011, .895)])
