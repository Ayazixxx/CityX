"""A human's lines, laid on our own body: the few a cartoon draws on a bare chest, belly, back and limbs (owner, 2026-12-17: "the human should have
some slight ab and chest lines/imprints like the cyclops body does ... not at detailed ... just slightly more detailed and human resembling"; then, on
the pictures: "those kinda read as boobs make it obviously masculine", "raise the chest a tiny bit higher", the collarbones as he drew them, and
pictures of cartoon bellies: each block apart, a shadow under it).

Where a place on the body is, and how one is written: ../SpeciesTools/places.py.
"""
from places import T, U, F, L, S

LINES = []


def line(name, places, dark, deep, wide=.007, fade=(.25, .25), ledge=None, shade=None):
    """dark: the share of the paint's light the line takes at its darkest. deep: the dip under it, millimetres. wide: half its width, metres.
    fade: how much of each end thins away. ledge (millimetres, metres): what is above the line stands out so far over it, as far up as that.
    shade (share, metres, 1 above or -1 below): a soft shadow along one side of it."""
    LINES.append(dict(name=name, places=places, dark=dark, deep=deep, wide=wide, fade=fade, ledge=ledge, shade=shade))


# ---- the chest: two flat plates, their lower edge level and turning up into the armpit (curved, it read as breasts)
line("chest", [T(2, 1.522), T(14, 1.522), T(27, 1.524), T(38, 1.534), T(47, 1.562), T(54, 1.612), T(59, 1.665)], .32, 3.0, .0075, (.03, .30), ledge=(3.0, .045), shade=(.10, .030, -1))
line("breastbone", [T(0, 1.522), T(0, 1.64), T(0, 1.74)], .16, 2.0, .008, (.0, .50))
line("collarbone", [T(21, 1.822), T(46, 1.845), T(64, 1.868), T(72, 1.888), T(76, 1.902)], .24, 0.0, .009, (.12, .14))      # (no dip: up there a texel of the paint is too coarse for one)

# ---- the belly: six blocks and what is under them
line("belly, down the middle", [T(0, 1.478), T(0, 1.30), T(0, 1.118)], .22, 2.2, .007, (.06, .06))
line("ribs' arch", [T(2, 1.482), T(11, 1.474), T(20, 1.455), T(26.5, 1.42)], .14, 1.5, .007, (.05, .35))
line("belly, upper cross", [T(1.5, 1.364), T(8, 1.353), T(15, 1.350), T(23.5, 1.358)], .18, 1.6, .0065, (.03, .30), ledge=(1.2, .030), shade=(.06, .022, 1))
line("belly, lower cross", [T(1.5, 1.242), T(8, 1.231), T(15, 1.228), T(22.5, 1.235)], .18, 1.6, .0065, (.03, .30), ledge=(1.2, .030), shade=(.06, .022, 1))
line("belly, under", [T(3, 1.122), T(8, 1.112), T(14, 1.110), T(20.5, 1.118)], .13, 1.2, .0065, (.10, .35), ledge=(1.0, .030), shade=(.05, .022, 1))
line("belly, its side", [T(27.5, 1.43), T(27.5, 1.30), T(26, 1.17), T(22, 1.06)], .14, 1.4, .008, (.20, .30))
line("navel", [T(0, 1.094), T(0, 1.072)], .36, 2.5, .0075, (.0, .0))
for k, z in enumerate((1.468, 1.405)):
    line("rib %d" % k, [T(35, z), T(41, z - .010), T(47, z - .030)], .11, 1.0, .006, (.30, .30))

# ---- the back
line("spine", [T(180, 1.06), T(180, 1.45), T(180, 1.84)], .20, 3.0, .010, (.20, .20))
line("shoulder blade", [T(159, 1.70), T(152, 1.61), T(141, 1.558), T(126, 1.585)], .13, 1.6, .009, (.30, .40))

# ---- the shoulder and the arm: the palm faces the thigh, the thumb is in front
line("shoulder, its lower edge", [U(15, .30), U(50, .40), U(90, .47), U(130, .40), U(165, .30)], .15, 1.5, .007, (.25, .25))
line("upper arm", [U(40, .50), U(38, .70), U(28, .90)], .10, 1.0, .006, (.25, .35))
line("forearm", [F(58, .08), F(44, .32), F(34, .60)], .10, 1.0, .006, (.25, .40))
line("elbow", [F(150, .0), F(180, .04), F(210, .0)], .10, 1.0, .006, (.25, .25))

# ---- the hips and the legs (short: the thigh is under the trunk down to 0.65 of its length)
line("groin", [T(52, 1.00), T(38, .90), T(26, .81), T(17, .75)], .15, 1.4, .008, (.25, .45))
line("buttock, under", [L(192, .535), L(165, .55), L(138, .55), L(114, .50)], .14, 0.0, .008, (.30, .30))
line("thigh, outside", [L(40, .35), L(36, .62), L(26, .88)], .10, 1.0, .006, (.30, .30))
line("thigh, over the knee", [L(-30, .70), L(-36, .82), L(-22, .93)], .11, 1.0, .006, (.30, .25))
line("knee, over", [L(-22, .95), L(0, .915), L(22, .95)], .15, 1.4, .007, (.20, .20))
line("knee, under", [S(-18, .07), S(0, .10), S(18, .07)], .13, 1.2, .007, (.20, .20))
line("shin", [S(-6, .18), S(-9, .45), S(-7, .78)], .09, 1.0, .006, (.25, .35))
line("calf", [S(150, .42), S(180, .50), S(210, .42)], .12, 1.2, .007, (.25, .25))
line("ankle", [S(68, .90), S(90, .93), S(112, .90)], .11, 1.0, .006, (.25, .25))
