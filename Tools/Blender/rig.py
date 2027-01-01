# Bones for the Meshy animals (Mixamo only knows people).  blender -b -P Tools/Blender/rig.py -- [names]   -> Assets/_Project/Art/Animals/<name>/<name>.fbx + textures
# Coordinates are (y, z) in the model's own measure (views.py); animals face -y. "x" = distance of the left / right pair from the middle.
import bpy, sys, os, shutil, math
from mathutils import Vector
R=os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
A={
 'mammal':dict(src='c_mammal',length=2.4,
  mid=[('hips',None,(.27,.12),(.05,.13)),('spine','hips',(.05,.13),(-.22,.12)),('chest','spine',(-.22,.12),(-.45,.12)),('neck','chest',(-.45,.12),(-.60,.17)),('head','neck',(-.60,.17),(-.93,.17)),
       ('tail1','hips',(.36,-.08),(.47,-.23)),('tail2','tail1',(.47,-.23),(.62,-.31)),('tail3','tail2',(.62,-.31),(.78,-.31)),('tail4','tail3',(.78,-.31),(.92,-.20)),('tail5','tail4',(.92,-.20),(.84,-.02))],
  pair=[('armU','chest',(.13,-.42,.02),(.14,-.33,-.13)),('armL','armU',(.14,-.33,-.13),(.14,-.41,-.29)),('hand','armL',(.14,-.41,-.29),(.17,-.56,-.33)),
        ('legU','hips',(.14,.24,.0),(.17,.08,-.12)),('legL','legU',(.17,.08,-.12),(.16,.20,-.28)),('foot','legL',(.16,.20,-.28),(.21,.0,-.33))]),
 'raptor':dict(src='c_raptor',length=17,
  mid=[('hips',None,(.0,.17),(-.18,.17)),('spine','hips',(-.18,.17),(-.36,.16)),('chest','spine',(-.36,.16),(-.50,.16)),('neck','chest',(-.50,.16),(-.59,.28)),('neck2','neck',(-.59,.28),(-.65,.39)),('head','neck2',(-.65,.39),(-.94,.35)),
       ('tail1','hips',(.03,.20),(.2,.24)),('tail2','tail1',(.2,.24),(.4,.29)),('tail3','tail2',(.4,.29),(.6,.33)),('tail4','tail3',(.6,.33),(.94,.36))],
  pair=[('armU','chest',(.10,-.44,.10),(.16,-.30,.0)),('armL','armU',(.16,-.30,.0),(.17,-.45,-.06)),('hand','armL',(.17,-.45,-.06),(.17,-.36,-.26))],
  left=[('legU','hips',(.09,-.13,.10),(.10,-.17,-.10)),('legL','legU',(.10,-.17,-.10),(.09,.01,-.22)),('meta','legL',(.09,.01,-.22),(.09,-.01,-.41)),('foot','meta',(.09,-.01,-.41),(.16,-.12,-.45))],
  right=[('legU','hips',(-.09,-.16,.10),(-.10,-.25,-.10)),('legL','legU',(-.10,-.25,-.10),(-.09,-.13,-.24)),('meta','legL',(-.09,-.13,-.24),(-.10,-.21,-.41)),('foot','meta',(-.10,-.21,-.41),(-.16,-.32,-.45))]),
 'rex':dict(src='c_rex',length=122,jaw=dict(hinge=(-.693,.2368),front=(-.947,.2025),teeth=.0115),
  mid=[('hips',None,(-.0,.12),(-.18,.12)),('spine','hips',(-.18,.12),(-.36,.12)),('chest','spine',(-.36,.12),(-.50,.14)),('neck','chest',(-.50,.14),(-.60,.22)),('head','neck',(-.60,.22),(-.94,.24)),
       ('tail1','hips',(.05,.13),(.24,.13)),('tail2','tail1',(.24,.13),(.44,.12)),('tail3','tail2',(.44,.12),(.64,.11)),('tail4','tail3',(.64,.11),(.94,.01))],
  pair=[('armU','chest',(.08,-.46,.06),(.10,-.42,-.01)),('armL','armU',(.10,-.42,-.01),(.10,-.44,-.10)),
        ('legU','hips',(.12,-.10,.08),(.13,-.14,-.09)),('legL','legU',(.13,-.14,-.09),(.12,-.02,-.23)),('meta','legL',(.12,-.02,-.23),(.12,-.05,-.36)),('foot','meta',(.12,-.05,-.36),(.16,-.19,-.38))]),
 'trike':dict(src='c_trike',length=82,
  mid=[('hips',None,(.28,.10),(.05,.10)),('spine','hips',(.05,.10),(-.18,.08)),('chest','spine',(-.18,.08),(-.36,.07)),('neck','chest',(-.36,.07),(-.46,.08)),('head','neck',(-.46,.08),(-.85,.0)),
       ('tail1','hips',(.42,.05),(.56,-.05)),('tail2','tail1',(.56,-.05),(.72,-.14)),('tail3','tail2',(.72,-.14),(.94,-.18))],
  pair=[('armU','chest',(.14,-.24,.0),(.15,-.20,-.20)),('armL','armU',(.15,-.20,-.20),(.15,-.23,-.38)),('hand','armL',(.15,-.23,-.38),(.16,-.32,-.43)),
        ('legU','hips',(.14,.20,.08),(.16,.16,-.16)),('legL','legU',(.16,.16,-.16),(.15,.27,-.37)),('foot','legL',(.15,.27,-.37),(.17,.17,-.43))]),
 'didelphodon':dict(src='c_didelphodon_s',length=9,
  mid=[('hips',None,(.30,.18),(.08,.17)),('spine','hips',(.08,.17),(-.18,.15)),('chest','spine',(-.18,.15),(-.44,.15)),('neck','chest',(-.44,.15),(-.62,.17)),('head','neck',(-.62,.17),(-.97,.12)),
       ('tail1','hips',(.38,.17),(.54,.09)),('tail2','tail1',(.54,.09),(.70,.02)),('tail3','tail2',(.70,.02),(.86,-.02)),('tail4','tail3',(.86,-.02),(1.06,-.02))],
  pair=[('armU','chest',(.18,-.40,.08),(.22,-.34,-.12)),('armL','armU',(.22,-.34,-.12),(.21,-.43,-.30)),('hand','armL',(.21,-.43,-.30),(.21,-.56,-.35)),
        ('legU','hips',(.18,.26,.08),(.23,.20,-.12)),('legL','legU',(.23,.20,-.12),(.23,.33,-.29)),('foot','legL',(.23,.33,-.29),(.25,.19,-.35))]),
 'bird':dict(src='c_bird',length=11,
  mid=[('hips',None,(.09,.02),(.03,.14)),('spine','hips',(.03,.14),(-.03,.25)),('chest','spine',(-.03,.25),(-.07,.35)),('neck','chest',(-.07,.35),(-.11,.44)),('head','neck',(-.11,.44),(-.31,.45)),
       ('tail1','hips',(.13,-.02),(.20,-.16)),('tail2','tail1',(.20,-.16),(.30,-.35))],
  pair=[('wing1','chest',(.13,.03,.30),(.30,.02,.31)),('wing2','wing1',(.30,.02,.31),(.48,.0,.33)),('wing3','wing2',(.48,.0,.33),(.70,.03,.26)),('wing4','wing3',(.70,.03,.26),(.95,.03,.20)),
        ('legU','hips',(.09,.03,.04),(.14,.03,-.16)),('legL','legU',(.14,.03,-.16),(.20,-.05,-.36)),('foot','legL',(.20,-.05,-.36),(.23,-.15,-.52))]),
 'edmonto':dict(src='c_edmontosaurus',length=115,
  mid=[('hips',None,(.02,.13),(-.16,.13)),('spine','hips',(-.16,.13),(-.34,.12)),('chest','spine',(-.34,.12),(-.50,.10)),('neck','chest',(-.50,.10),(-.60,.15)),('neck2','neck',(-.60,.15),(-.69,.24)),('head','neck2',(-.69,.24),(-.94,.23)),
       ('tail1','hips',(.06,.13),(.26,.14)),('tail2','tail1',(.26,.14),(.48,.13)),('tail3','tail2',(.48,.13),(.70,.11)),('tail4','tail3',(.70,.11),(.94,.08))],
  pair=[('armU','chest',(.12,-.44,.05),(.14,-.44,-.10)),('armL','armU',(.14,-.44,-.10),(.14,-.48,-.27)),('hand','armL',(.14,-.48,-.27),(.15,-.53,-.34)),
        ('legU','hips',(.13,-.10,.08),(.15,-.14,-.10)),('legL','legU',(.15,-.14,-.10),(.15,-.02,-.25)),('foot','legL',(.15,-.02,-.25),(.17,-.09,-.34))]),
 'tiktaalik':dict(src='c_tiktaalik_s',length=8.98,
  mid=[('hips',None,(.36,-.10),(.10,-.09)),('spine','hips',(.10,-.09),(-.16,-.06)),('chest','spine',(-.16,-.06),(-.45,-.03)),('neck','chest',(-.45,-.03),(-.62,.02)),('head','neck',(-.62,.02),(-.96,.09)),
       ('tail1','hips',(.40,-.10),(.58,-.11)),('tail2','tail1',(.58,-.11),(.76,-.13)),('tail3','tail2',(.76,-.13),(.94,-.13)),('tail4','tail3',(.94,-.13),(1.15,-.145))],
  left=[('armU','chest',(.13,-.56,.0),(.23,-.56,-.06)),('armL','armU',(.23,-.56,-.06),(.29,-.57,-.14)),('hand','armL',(.29,-.57,-.14),(.40,-.59,-.19)),
        ('legU','hips',(.10,.31,-.09),(.18,.31,-.11)),('legL','legU',(.18,.31,-.11),(.23,.31,-.155)),('foot','legL',(.23,.31,-.155),(.32,.31,-.19))],
  right=[('armU','chest',(-.14,-.59,.0),(-.23,-.61,-.06)),('armL','armU',(-.23,-.61,-.06),(-.28,-.63,-.14)),('hand','armL',(-.28,-.63,-.14),(-.37,-.68,-.19)),
        ('legU','hips',(-.10,.31,-.09),(-.17,.30,-.11)),('legL','legU',(-.17,.30,-.11),(-.23,.29,-.155)),('foot','legL',(-.23,.29,-.155),(-.33,.28,-.19))]),
 'hyneria':dict(src='c_hyneria',length=30,
  mid=[('hips',None,(.28,.03),(.05,.04)),('spine','hips',(.05,.04),(-.20,.04)),('chest','spine',(-.20,.04),(-.45,.04)),('neck','chest',(-.45,.04),(-.60,.03)),('head','neck',(-.60,.03),(-.95,.02)),
       ('tail1','hips',(.30,.03),(.44,.02)),('tail2','tail1',(.44,.02),(.58,.01)),('tail3','tail2',(.58,.01),(.72,.0)),('tail4','tail3',(.72,.0),(.95,.0))],
  pair=[('armU','chest',(.07,-.60,-.08),(.11,-.51,-.17)),('hand','armU',(.11,-.51,-.17),(.18,-.37,-.28)),('legU','hips',(.06,.13,-.09),(.10,.24,-.18)),('foot','legU',(.10,.24,-.18),(.18,.39,-.28))]),
 'thrinaxodon':dict(src='c_thrinaxodon',length=4.8,
  mid=[('hips',None,(.27,.10),(.08,.10)),('spine','hips',(.08,.10),(-.17,.07)),('chest','spine',(-.17,.07),(-.43,.07)),('neck','chest',(-.43,.07),(-.60,.14)),('head','neck',(-.60,.14),(-.93,.15)),
       ('tail1','hips',(.33,.10),(.47,.05)),('tail2','tail1',(.47,.05),(.62,.02)),('tail3','tail2',(.62,.02),(.78,.01)),('tail4','tail3',(.78,.01),(.94,.01))],
  pair=[('armU','chest',(.13,-.42,.04),(.22,-.37,-.08)),('armL','armU',(.22,-.37,-.08),(.21,-.43,-.21)),('hand','armL',(.21,-.43,-.21),(.23,-.56,-.255)),
        ('legU','hips',(.12,.18,.05),(.21,.20,-.08)),('legL','legU',(.21,.20,-.08),(.21,.33,-.21)),('foot','legL',(.21,.33,-.21),(.25,.22,-.255))]),
 'proterosuchus':dict(src='c_proterosuchus_s',jaw=dict(hinge=(-.690,.226),front=(-.915,.207),teeth=.008,beak=-.9265),length=27.5,
  mid=[('hips',None,(.06,.07),(-.10,.06)),('spine','hips',(-.10,.06),(-.28,.04)),('chest','spine',(-.28,.04),(-.46,.05)),('neck','chest',(-.46,.05),(-.58,.14)),('neck2','neck',(-.58,.14),(-.66,.24)),('head','neck2',(-.66,.24),(-.96,.23)),
       ('tail1','hips',(.12,.07),(.32,.05)),('tail2','tail1',(.32,.05),(.54,.03)),('tail3','tail2',(.54,.03),(.78,.03)),('tail4','tail3',(.78,.03),(1.08,.03))],
  left=[('armU','chest',(.09,-.45,.03),(.19,-.39,-.07)),('armL','armU',(.19,-.39,-.07),(.19,-.46,-.26)),('hand','armL',(.19,-.46,-.26),(.25,-.55,-.30)),
        ('legU','hips',(.07,.06,.06),(.18,.07,-.08)),('legL','legU',(.18,.07,-.08),(.18,.15,-.25)),('foot','legL',(.18,.15,-.25),(.25,.06,-.29))],
  right=[('armU','chest',(-.09,-.49,.03),(-.21,-.46,-.07)),('armL','armU',(-.21,-.46,-.07),(-.20,-.54,-.26)),('hand','armL',(-.20,-.54,-.26),(-.19,-.68,-.30)),
        ('legU','hips',(-.07,.06,.06),(-.18,.07,-.08)),('legL','legU',(-.18,.07,-.08),(-.18,.15,-.25)),('foot','legL',(-.18,.15,-.25),(-.25,.06,-.29))]),
 'teilhardina':dict(src='c_teilhardina_s',length=2.3,
  mid=[('hips',None,(.05,.16),(-.12,.17)),('spine','hips',(-.12,.17),(-.32,.18)),('chest','spine',(-.32,.18),(-.52,.15)),('neck','chest',(-.52,.15),(-.63,.23)),('head','neck',(-.63,.23),(-.96,.23)),
       ('tail1','hips',(.11,.17),(.36,.13)),('tail2','tail1',(.36,.13),(.62,.14)),('tail3','tail2',(.62,.14),(.88,.18)),('tail4','tail3',(.88,.18),(1.16,.22))],
  left=[('armU','chest',(.10,-.53,.11),(.12,-.50,-.11)),('armL','armU',(.12,-.50,-.11),(.12,-.59,-.35)),('hand','armL',(.12,-.59,-.35),(.14,-.70,-.395)),
        ('legU','hips',(.08,-.02,.10),(.20,-.07,-.06)),('legL','legU',(.20,-.07,-.06),(.21,.11,-.27)),('foot','legL',(.21,.11,-.27),(.33,-.05,-.39))],
  right=[('armU','chest',(-.11,-.55,.11),(-.15,-.57,-.11)),('armL','armU',(-.15,-.57,-.11),(-.15,-.63,-.35)),('hand','armL',(-.15,-.63,-.35),(-.16,-.74,-.395)),
        ('legU','hips',(-.09,-.04,.10),(-.17,-.13,-.06)),('legL','legU',(-.17,-.13,-.06),(-.17,.04,-.27)),('foot','legL',(-.17,.04,-.27),(-.22,-.10,-.39))]),
 'owl':dict(src='c_owl',length=14,
  mid=[('hips',None,(.06,-.02),(.0,.10)),('spine','hips',(.0,.10),(-.02,.24)),('chest','spine',(-.02,.24),(-.03,.36)),('neck','chest',(-.03,.36),(-.05,.46)),('head','neck',(-.05,.46),(-.19,.50)),
       ('tail1','hips',(.12,.02),(.18,-.10)),('tail2','tail1',(.18,-.10),(.24,-.26))],
  pair=[('wing1','chest',(.15,.06,.30),(.35,.10,.33)),('wing2','wing1',(.35,.10,.33),(.55,.15,.33)),('wing3','wing2',(.55,.15,.33),(.75,.19,.30)),('wing4','wing3',(.75,.19,.30),(.93,.22,.26)),
        ('legU','hips',(.12,-.05,.0),(.17,-.04,-.20)),('legL','legU',(.17,-.04,-.20),(.19,-.07,-.44)),('foot','legL',(.19,-.07,-.44),(.26,-.20,-.58))]),
 'vulpavus':dict(src='c_vulpavus',length=7.6,
  mid=[('hips',None,(.12,.12),(-.06,.12)),('spine','hips',(-.06,.12),(-.26,.10)),('chest','spine',(-.26,.10),(-.46,.09)),('neck','chest',(-.46,.09),(-.64,.18)),('head','neck',(-.64,.18),(-.94,.15)),
       ('tail1','hips',(.16,.10),(.36,.04)),('tail2','tail1',(.36,.04),(.55,.0)),('tail3','tail2',(.55,.0),(.75,-.01)),('tail4','tail3',(.75,-.01),(.94,-.02))],
  pair=[('armU','chest',(.11,-.45,.04),(.16,-.42,-.10)),('armL','armU',(.16,-.42,-.10),(.17,-.46,-.24)),('hand','armL',(.17,-.46,-.24),(.19,-.57,-.285)),
        ('legU','hips',(.10,.06,.08),(.16,.06,-.08)),('legL','legU',(.16,.06,-.08),(.17,.18,-.23)),('foot','legL',(.17,.18,-.23),(.19,.08,-.285))]),
 # upright: length is the height; the hands have their own finger bones, because you see them from your own eyes
 'australopithecus':dict(src='c_australopithecus',length=13.5,
  mid=[('hips',None,(.05,.0),(.04,.17)),('spine','hips',(.04,.17),(.04,.35)),('chest','spine',(.04,.35),(.04,.55)),('neck','chest',(.04,.55),(.01,.67)),('head','neck',(.01,.67),(-.02,.94))],
  pair=[('armU','chest',(.18,.06,.57),(.41,.05,.27)),('armL','armU',(.41,.05,.27),(.60,.015,-.035)),('hand','armL',(.60,.015,-.035),(.655,.0,-.14)),('fingers','hand',(.655,.0,-.14),(.70,-.015,-.255)),('thumb','hand',(.655,-.01,-.06),(.735,-.03,-.10)),
        ('legU','hips',(.10,.04,.03),(.17,.05,-.44)),('legL','legU',(.17,.05,-.44),(.165,.07,-.855)),('foot','legL',(.165,.07,-.855),(.17,-.20,-.925))]),
 'dinofelis':dict(src='c_dinofelis_s',length=14,jaw=dict(hinge=(-1.045,.240),front=(-1.205,.2755),teeth=.0095,cx=.043,sabre=.052,whiskers=True),
  mid=[('hips',None,(.55,.26),(.25,.22)),('spine','hips',(.25,.22),(-.05,.20)),('chest','spine',(-.05,.20),(-.45,.22)),('neck','chest',(-.45,.22),(-.80,.33)),('head','neck',(-.80,.33),(-1.22,.36)),
       ('tail1','hips',(.62,.28),(.75,.15)),('tail2','tail1',(.75,.15),(.90,.0)),('tail3','tail2',(.90,.0),(1.05,-.08)),('tail4','tail3',(1.05,-.08),(1.19,-.02))],
  left=[('armU','chest',(.18,-.69,.18),(.20,-.53,-.13)),('armL','armU',(.20,-.53,-.13),(.18,-.71,-.48)),('hand','armL',(.18,-.71,-.48),(.17,-.93,-.63)),
        ('legU','hips',(.14,.41,.18),(.19,.43,-.18)),('legL','legU',(.19,.43,-.18),(.17,.70,-.33)),('foot','legL',(.17,.70,-.33),(.16,.57,-.64))],
  right=[('armU','chest',(-.18,-.60,.18),(-.20,-.44,-.13)),('armL','armU',(-.20,-.44,-.13),(-.18,-.58,-.48)),('hand','armL',(-.18,-.58,-.48),(-.19,-.68,-.63)),
        ('legU','hips',(-.14,.28,.18),(-.19,.25,-.18)),('legL','legU',(-.19,.25,-.18),(-.17,.48,-.31)),('foot','legL',(-.17,.48,-.31),(-.17,.24,-.64))]),
 # Homo erectus: length is the height again (1.75 m)
 'homo_erectus':dict(src='c_homo_erectus',length=17.5,
  mid=[('hips',None,(.03,-.02),(.03,.14)),('spine','hips',(.03,.14),(.03,.34)),('chest','spine',(.03,.34),(.04,.60)),('neck','chest',(.04,.60),(.02,.70)),('head','neck',(.02,.70),(.0,.94))],
  pair=[('armU','chest',(.21,.05,.54),(.41,.06,.325)),('armL','armU',(.41,.06,.325),(.545,-.03,.125)),('hand','armL',(.545,-.03,.125),(.60,-.06,.03)),('fingers','hand',(.60,-.06,.03),(.635,-.075,-.085)),('thumb','hand',(.575,-.05,.09),(.655,-.07,.085)),
        ('legU','hips',(.10,.04,.0),(.135,.04,-.43)),('legL','legU',(.135,.04,-.43),(.19,.065,-.83)),('foot','legL',(.19,.065,-.83),(.19,-.17,-.925))]),
 # the ice age: a modern human (1.68 m) in sewn furs, the mammoth, the cave lion
 'homo_sapiens':dict(src='c_ice_age_human',length=16.8,
  mid=[('hips',None,(.01,-.02),(.01,.15)),('spine','hips',(.01,.15),(.01,.35)),('chest','spine',(.01,.35),(.02,.61)),('neck','chest',(.02,.61),(.0,.72)),('head','neck',(.0,.72),(-.02,.94))],
  pair=[('armU','chest',(.17,.02,.55),(.345,.0,.335)),('armL','armU',(.345,.0,.335),(.485,-.045,.12)),('hand','armL',(.485,-.045,.12),(.545,-.085,.0)),('fingers','hand',(.545,-.085,.0),(.595,-.125,-.09)),('thumb','hand',(.52,-.07,.075),(.615,-.13,.015)),
        ('legU','hips',(.09,.01,.0),(.16,.01,-.45)),('legL','legU',(.16,.01,-.45),(.21,.04,-.83)),('foot','legL',(.21,.04,-.83),(.225,-.17,-.925))]),
 'mammoth':dict(src='c_mammoth_s',length=44.6,stiff=lambda c:c.y<-.62 and abs(c.x)>.075,
  mid=[('hips',None,(.78,.19),(.44,.27)),('spine','hips',(.44,.27),(.10,.305)),('chest','spine',(.10,.305),(-.19,.32)),('neck','chest',(-.19,.32),(-.36,.35)),('head','neck',(-.36,.35),(-.74,.26)),
       ('trunk1','head',(-.775,.19),(-.88,-.06)),('trunk2','trunk1',(-.88,-.06),(-.935,-.25)),('trunk3','trunk2',(-.935,-.25),(-.97,-.46)),
       ('tail1','hips',(1.0,.13),(1.10,-.07)),('tail2','tail1',(1.10,-.07),(1.16,-.26))],
  left=[('armU','chest',(.17,-.12,.12),(.19,-.08,-.25)),('armL','armU',(.19,-.08,-.25),(.205,-.08,-.50)),('hand','armL',(.205,-.08,-.50),(.205,-.17,-.64)),
        ('legU','hips',(.18,.72,.10),(.20,.74,-.25)),('legL','legU',(.20,.74,-.25),(.225,.80,-.50)),('foot','legL',(.225,.80,-.50),(.225,.74,-.64))],
  right=[('armU','chest',(-.15,-.03,.12),(-.15,.0,-.25)),('armL','armU',(-.15,.0,-.25),(-.15,.0,-.50)),('hand','armL',(-.15,.0,-.50),(-.15,-.06,-.64)),
        ('legU','hips',(-.11,.68,.10),(-.10,.70,-.25)),('legL','legU',(-.10,.70,-.25),(-.11,.715,-.50)),('foot','legL',(-.11,.715,-.50),(-.11,.63,-.64))]),
 'cave_lion':dict(src='c_cave_lion_s',length=25.5,jaw=dict(hinge=(-.930,.2775),front=(-1.055,.2425),teeth=.0085,sabre=.026,whiskers=True),
  mid=[('hips',None,(.47,.30),(.22,.28)),('spine','hips',(.22,.28),(-.08,.27)),('chest','spine',(-.08,.27),(-.46,.27)),('neck','chest',(-.46,.27),(-.79,.38)),('head','neck',(-.79,.38),(-1.09,.35)),
       ('tail1','hips',(.567,.277),(.71,.02)),('tail2','tail1',(.71,.02),(.79,-.10)),('tail3','tail2',(.79,-.10),(.90,-.22)),('tail4','tail3',(.90,-.22),(1.08,-.27))],
  left=[('armU','chest',(.14,-.53,.12),(.155,-.50,-.17)),('armL','armU',(.155,-.50,-.17),(.15,-.50,-.50)),('hand','armL',(.15,-.50,-.50),(.16,-.66,-.61)),
        ('legU','hips',(.11,.42,.18),(.15,.36,-.15)),('legL','legU',(.15,.36,-.15),(.12,.52,-.40)),('foot','legL',(.12,.52,-.40),(.14,.40,-.61))],
  right=[('armU','chest',(-.14,-.53,.12),(-.155,-.53,-.17)),('armL','armU',(-.155,-.53,-.17),(-.12,-.55,-.50)),('hand','armL',(-.12,-.55,-.50),(-.14,-.66,-.61)),
        ('legU','hips',(-.11,.36,.18),(-.16,.22,-.15)),('legL','legU',(-.16,.22,-.15),(-.17,.33,-.40)),('foot','legL',(-.17,.33,-.40),(-.19,.18,-.61))]),
 # the early ape: no tail; hands with fingers of their own, because you see them hold on
 'ekembo':dict(src='c_ekembo_s',length=7.6,blunt=.90,
  mid=[('hips',None,(.88,.50),(.55,.50)),('spine','hips',(.55,.50),(.12,.50)),('chest','spine',(.12,.50),(-.35,.54)),('neck','chest',(-.35,.54),(-.62,.62)),('head','neck',(-.62,.62),(-1.0,.55))],
  left=[('armU','chest',(.27,-.40,.50),(.42,-.40,-.10)),('armL','armU',(.42,-.40,-.10),(.36,-.48,-.72)),('hand','armL',(.36,-.48,-.72),(.40,-.60,-.83)),('fingers','hand',(.40,-.60,-.83),(.45,-.77,-.88)),('thumb','hand',(.34,-.52,-.80),(.28,-.63,-.87)),
        ('legU','hips',(.14,.68,.45),(.22,.62,-.10)),('legL','legU',(.22,.62,-.10),(.22,.76,-.76)),('foot','legL',(.22,.76,-.76),(.28,.47,-.87))],
  right=[('armU','chest',(-.20,-.32,.48),(-.30,-.14,-.10)),('armL','armU',(-.30,-.14,-.10),(-.22,-.20,-.72)),('hand','armL',(-.22,-.20,-.72),(-.27,-.35,-.83)),('fingers','hand',(-.27,-.35,-.83),(-.36,-.54,-.88)),('thumb','hand',(-.20,-.27,-.80),(-.12,-.36,-.87)),
        ('legU','hips',(-.14,.75,.42),(-.32,.78,-.12)),('legL','legU',(-.32,.78,-.12),(-.42,.90,-.76)),('foot','legL',(-.42,.90,-.76),(-.47,.58,-.87))]),
 'hyainailouros':dict(src='c_hyainailouros_s',length=29,jaw=dict(hinge=(-.745,.262),front=(-.955,.222),teeth=.011,sabre=.034,whiskers=True),
  mid=[('hips',None,(.44,.24),(.20,.22)),('spine','hips',(.20,.22),(-.10,.20)),('chest','spine',(-.10,.20),(-.45,.20)),('neck','chest',(-.45,.20),(-.68,.32)),('head','neck',(-.68,.32),(-.98,.29)),
       ('tail1','hips',(.48,.26),(.62,.12)),('tail2','tail1',(.62,.12),(.74,-.04)),('tail3','tail2',(.74,-.04),(.86,-.13)),('tail4','tail3',(.86,-.13),(.99,-.15))],
  left=[('armU','chest',(.13,-.42,.12),(.15,-.36,-.12)),('armL','armU',(.15,-.36,-.12),(.14,-.40,-.38)),('hand','armL',(.14,-.40,-.38),(.14,-.52,-.46)),
        ('legU','hips',(.10,.40,.15),(.14,.34,-.08)),('legL','legU',(.14,.34,-.08),(.14,.49,-.24)),('foot','legL',(.14,.49,-.24),(.14,.35,-.46))],
  right=[('armU','chest',(-.14,-.48,.12),(-.16,-.46,-.12)),('armL','armU',(-.16,-.46,-.12),(-.16,-.52,-.38)),('hand','armL',(-.16,-.52,-.38),(-.17,-.62,-.46)),
        ('legU','hips',(-.11,.33,.15),(-.15,.22,-.06)),('legL','legU',(-.15,.22,-.06),(-.15,.31,-.24)),('foot','legL',(-.15,.31,-.24),(-.16,.16,-.46))]),
 # the coal swamps: one of the first reptiles (20 cm), and the hunter in the water, whose picture has the mouth open already
 'hylonomus':dict(src='c_hylonomus',length=2.0,
  mid=[('hips',None,(-.18,.05),(-.33,.045)),('spine','hips',(-.33,.045),(-.48,.045)),('chest','spine',(-.48,.045),(-.66,.055)),('neck','chest',(-.66,.055),(-.76,.12)),('head','neck',(-.76,.12),(-.94,.13)),
       ('tail1','hips',(-.14,.05),(.08,.015)),('tail2','tail1',(.08,.015),(.32,-.01)),('tail3','tail2',(.32,-.01),(.60,-.015)),('tail4','tail3',(.60,-.015),(.93,-.01))],
  pair=[('armU','chest',(.06,-.63,.03),(.165,-.60,-.02)),('armL','armU',(.165,-.60,-.02),(.18,-.67,-.15)),('hand','armL',(.18,-.67,-.15),(.25,-.75,-.18)),
        ('legU','hips',(.06,-.22,.03),(.175,-.25,-.01)),('legL','legU',(.175,-.25,-.01),(.19,-.17,-.14)),('foot','legL',(.19,-.17,-.14),(.29,-.17,-.18))]),
 'dendrerpeton':dict(src='c_dendrerpeton',length=10,openjaw=dict(hinge=(-.690,.0862),knee=-.82,front=(-.945,.075)),
  mid=[('hips',None,(.16,.06),(-.02,.06)),('spine','hips',(-.02,.06),(-.22,.05)),('chest','spine',(-.22,.05),(-.46,.05)),('neck','chest',(-.46,.05),(-.62,.08)),('head','neck',(-.62,.08),(-.94,.13)),
       ('tail1','hips',(.20,.06),(.38,.04)),('tail2','tail1',(.38,.04),(.56,.02)),('tail3','tail2',(.56,.02),(.75,.0)),('tail4','tail3',(.75,.0),(.94,-.01))],
  left=[('armU','chest',(.11,-.46,.03),(.22,-.45,-.04)),('armL','armU',(.22,-.45,-.04),(.22,-.53,-.17)),('hand','armL',(.22,-.53,-.17),(.28,-.60,-.195)),
        ('legU','hips',(.10,.11,.03),(.22,.12,-.03)),('legL','legU',(.22,.12,-.03),(.25,.08,-.16)),('foot','legL',(.25,.08,-.16),(.31,.02,-.195))],
  right=[('armU','chest',(-.11,-.49,.03),(-.24,-.49,-.04)),('armL','armU',(-.24,-.49,-.04),(-.22,-.58,-.17)),('hand','armL',(-.22,-.58,-.17),(-.25,-.68,-.195)),
        ('legU','hips',(-.10,.13,.03),(-.20,.15,-.03)),('legL','legU',(-.20,.15,-.03),(-.22,.21,-.16)),('foot','legL',(-.22,.21,-.16),(-.30,.17,-.195))]),
 # a horse walks on its toes: the arm bends at the wrist, the leg at the heel
 # the plains of Africa: antelope, three-toed horse, grass-eating monkey, elephant
 'antelope':dict(src='c_antelope_s',length=12,
  mid=[('hips',None,(.50,.11),(.23,.11)),('spine','hips',(.23,.11),(0,.10)),('chest','spine',(0,.10),(-.24,.09)),('neck','chest',(-.24,.09),(-.40,.31)),('neck2','neck',(-.40,.31),(-.47,.53)),('head','neck2',(-.47,.53),(-.75,.36)),
       ('tail1','hips',(.63,.09),(.68,-.06)),('tail2','tail1',(.68,-.06),(.70,-.18)),('tail3','tail2',(.70,-.18),(.735,-.31))],
  pair=[('armU','chest',(.10,-.22,.0),(.12,-.17,-.485)),('armL','armU',(.12,-.17,-.485),(.12,-.17,-.83)),('hand','armL',(.12,-.17,-.83),(.12,-.24,-.935)),
        ('legU','hips',(.11,.43,.06),(.12,.59,-.43)),('legL','legU',(.12,.59,-.43),(.13,.59,-.84)),('foot','legL',(.13,.59,-.84),(.13,.52,-.935))]),
 'eurygnathohippus':dict(src='c_horse',length=20.7,
  mid=[('hips',None,(.50,.25),(.25,.26)),('spine','hips',(.25,.26),(-.02,.24)),('chest','spine',(-.02,.24),(-.32,.22)),('neck','chest',(-.32,.22),(-.53,.45)),('neck2','neck',(-.53,.45),(-.68,.64)),('head','neck2',(-.68,.64),(-.92,.40)),
       ('tail1','hips',(.62,.33),(.78,.17)),('tail2','tail1',(.78,.17),(.87,-.08)),('tail3','tail2',(.87,-.08),(.94,-.36))],
  pair=[('armU','chest',(.12,-.36,.11),(.125,-.26,-.33)),('armL','armU',(.125,-.26,-.33),(.17,-.25,-.67)),('hand','armL',(.17,-.25,-.67),(.18,-.30,-.78)),
        ('legU','hips',(.12,.51,.14),(.15,.59,-.31)),('legL','legU',(.15,.59,-.31),(.18,.60,-.67)),('foot','legL',(.18,.60,-.67),(.18,.56,-.78))]),
 'theropithecus':dict(src='c_theropithecus_s',length=10.5,
  mid=[('hips',None,(.55,.31),(.26,.31)),('spine','hips',(.26,.31),(-.03,.28)),('chest','spine',(-.03,.28),(-.42,.35)),('neck','chest',(-.42,.35),(-.62,.51)),('head','neck',(-.62,.51),(-.93,.38)),
       ('tail1','hips',(.61,.38),(.86,.23)),('tail2','tail1',(.86,.23),(.94,-.06)),('tail3','tail2',(.94,-.06),(.97,-.43))],
  pair=[('armU','chest',(.20,-.49,.23),(.22,-.47,-.16)),('armL','armU',(.22,-.47,-.16),(.20,-.47,-.58)),('hand','armL',(.20,-.47,-.58),(.20,-.65,-.68)),
        ('legU','hips',(.17,.52,.23),(.20,.47,-.30)),('legL','legU',(.20,.47,-.30),(.20,.58,-.59)),('foot','legL',(.20,.58,-.59),(.19,.31,-.68))]),
 'palaeoloxodon':dict(src='c_elephant_s',length=66,
  mid=[('hips',None,(.67,.36),(.295,.43)),('spine','hips',(.295,.43),(-.045,.45)),('chest','spine',(-.045,.45),(-.28,.45)),('neck','chest',(-.28,.45),(-.42,.45)),('head','neck',(-.42,.45),(-.70,.20)),
       ('tail1','hips',(.855,.30),(.97,.04)),('tail2','tail1',(.97,.04),(1.02,-.18)),('tail3','tail2',(1.02,-.18),(1.03,-.35))],
  pair=[('armU','chest',(.15,-.06,.18),(.155,-.08,-.265)),('armL','armU',(.155,-.08,-.265),(.155,-.095,-.50)),('hand','armL',(.155,-.095,-.50),(.155,-.16,-.61)),
        ('legU','hips',(.16,.70,.14),(.16,.65,-.265)),('legL','legU',(.16,.65,-.265),(.16,.65,-.50)),('foot','legL',(.16,.65,-.50),(.16,.53,-.61))]),
 'sifrhippus':dict(src='c_sifrhippus',length=5.6,
  mid=[('hips',None,(.42,.30),(.12,.28)),('spine','hips',(.12,.28),(-.12,.24)),('chest','spine',(-.12,.24),(-.34,.22)),('neck','chest',(-.34,.22),(-.48,.42)),('neck2','neck',(-.48,.42),(-.60,.58)),('head','neck2',(-.60,.58),(-.93,.40)),
       ('tail1','hips',(.62,.33),(.76,.15)),('tail2','tail1',(.76,.15),(.86,-.08)),('tail3','tail2',(.86,-.08),(.94,-.34))],
  pair=[('armU','chest',(.12,-.26,.10),(.15,-.24,-.33)),('armL','armU',(.15,-.24,-.33),(.19,-.18,-.67)),('hand','armL',(.19,-.18,-.67),(.22,-.28,-.78)),
        ('legU','hips',(.12,.46,.15),(.15,.62,-.27)),('legL','legU',(.15,.62,-.27),(.19,.60,-.67)),('foot','legL',(.19,.60,-.67),(.22,.50,-.78))]),
 'indohyus':dict(src='c_indohyus',length=7,
  mid=[('hips',None,(.37,.22),(.12,.20)),('spine','hips',(.12,.20),(-.12,.17)),('chest','spine',(-.12,.17),(-.35,.17)),('neck','chest',(-.35,.17),(-.62,.36)),('head','neck',(-.62,.36),(-.94,.25)),
       ('tail1','hips',(.42,.28),(.57,.17)),('tail2','tail1',(.57,.17),(.72,.08)),('tail3','tail2',(.72,.08),(.94,.03))],
  pair=[('armU','chest',(.11,-.34,.08),(.135,-.36,-.26)),('armL','armU',(.135,-.36,-.26),(.15,-.39,-.47)),('hand','armL',(.15,-.39,-.47),(.155,-.47,-.535))],
  left=[('legU','hips',(.11,.30,.15),(.14,.42,-.24)),('legL','legU',(.14,.42,-.24),(.15,.37,-.48)),('foot','legL',(.15,.37,-.48),(.16,.31,-.54))],
  right=[('legU','hips',(-.11,.26,.15),(-.14,.33,-.26)),('legL','legU',(-.14,.33,-.26),(-.15,.24,-.48)),('foot','legL',(-.15,.24,-.48),(-.16,.17,-.54))]),
 # Meshy made its whiskers into spikes: they are snipped off
 'ambulocetus':dict(src='c_ambulocetus',length=30,jaw=dict(hinge=(-.700,.1445),front=(-.930,.118),teeth=.0125),snip=lambda c:c.y<-.80 and (abs(c.x)>.054 or c.z<.082),
  mid=[('hips',None,(.14,.07),(-.06,.05)),('spine','hips',(-.06,.05),(-.24,.05)),('chest','spine',(-.24,.05),(-.42,.06)),('neck','chest',(-.42,.06),(-.60,.12)),('head','neck',(-.60,.12),(-.94,.11)),
       ('tail1','hips',(.20,.06),(.38,.05)),('tail2','tail1',(.38,.05),(.56,.02)),('tail3','tail2',(.56,.02),(.74,.0)),('tail4','tail3',(.74,.0),(.95,-.005))],
  pair=[('armU','chest',(.10,-.42,.04),(.15,-.38,-.05)),('armL','armU',(.15,-.38,-.05),(.17,-.47,-.19)),('hand','armL',(.17,-.47,-.19),(.19,-.57,-.235)),
        ('legU','hips',(.10,.09,.06),(.15,.18,-.09)),('legL','legU',(.15,.18,-.09),(.17,.17,-.20)),('foot','legL',(.17,.17,-.20),(.24,.05,-.235))]),
 'dorudon':dict(src='c_dorudon',length=50,jaw=dict(hinge=(-.690,.0945),front=(-.943,.089),teeth=.011),
  mid=[('hips',None,(.10,.07),(-.10,.06)),('spine','hips',(-.10,.06),(-.28,.055)),('chest','spine',(-.28,.055),(-.46,.06)),('neck','chest',(-.46,.06),(-.62,.08)),('head','neck',(-.62,.08),(-.95,.095)),
       ('tail1','hips',(.14,.07),(.32,.07)),('tail2','tail1',(.32,.07),(.50,.065)),('tail3','tail2',(.50,.065),(.66,.05)),('tail4','tail3',(.66,.05),(.82,.045)),('tail5','tail4',(.82,.045),(.95,.08))],
  pair=[('armU','chest',(.11,-.39,.02),(.23,-.37,-.06)),('armL','armU',(.23,-.37,-.06),(.35,-.35,-.13)),('hand','armL',(.35,-.35,-.13),(.47,-.33,-.20))]),
 'basilosaurus':dict(src='c_basilosaurus',length=160,jaw=dict(hinge=(-.781,.007),front=(-.930,-.037),have=True), # its picture has the mouth open already
  mid=[('hips',None,(.12,.05),(-.10,.045)),('spine','hips',(-.10,.045),(-.32,.04)),('chest','spine',(-.32,.04),(-.54,.04)),('neck','chest',(-.54,.04),(-.70,.05)),('head','neck',(-.70,.05),(-.95,.01)),
       ('tail1','hips',(.16,.05),(.34,.05)),('tail2','tail1',(.34,.05),(.50,.055)),('tail3','tail2',(.50,.055),(.66,.055)),('tail4','tail3',(.66,.055),(.84,.06)),('tail5','tail4',(.84,.06),(.95,.08))],
  pair=[('armU','chest',(.10,-.49,.01),(.20,-.485,-.05)),('armL','armU',(.20,-.485,-.05),(.29,-.48,-.10)),('hand','armL',(.29,-.48,-.10),(.39,-.47,-.14))]),
}
# South Africa, 252 million years ago: two pictures have the mouth open already; the long teeth hang past the lower jaw and stay with the head
A.update({
 'inostrancevia':dict(src='c_inostrancevia',length=30,openjaw=dict(hinge=(-.690,.190),knee=-.800,front=(-.930,.120),sabre=lambda c:abs(c.x)>.031 and -.915+max(0,.10-c.z)*.55<c.y<-.868+max(0,.10-c.z)*.20 and c.z>.02),
  mid=[('hips',None,(.24,.10),(.03,.10)),('spine','hips',(.03,.10),(-.22,.09)),('chest','spine',(-.22,.09),(-.46,.11)),('neck','chest',(-.46,.11),(-.63,.21)),('head','neck',(-.63,.21),(-.95,.20)),
       ('tail1','hips',(.28,.11),(.45,.10)),('tail2','tail1',(.45,.10),(.62,.09)),('tail3','tail2',(.62,.09),(.78,.075)),('tail4','tail3',(.78,.075),(.95,.06))],
  left=[('armU','chest',(.12,-.42,.08),(.21,-.33,-.06)),('armL','armU',(.21,-.33,-.06),(.20,-.40,-.25)),('hand','armL',(.20,-.40,-.25),(.22,-.53,-.33)),
        ('legU','hips',(.10,.16,.06),(.17,.09,-.08)),('legL','legU',(.17,.09,-.08),(.19,.27,-.23)),('foot','legL',(.19,.27,-.23),(.27,.20,-.33))],
  right=[('armU','chest',(-.12,-.48,.08),(-.23,-.48,-.06)),('armL','armU',(-.23,-.48,-.06),(-.20,-.58,-.25)),('hand','armL',(-.20,-.58,-.25),(-.19,-.71,-.33)),
        ('legU','hips',(-.10,.17,.06),(-.17,.11,-.08)),('legL','legU',(-.17,.11,-.08),(-.19,.26,-.23)),('foot','legL',(-.19,.26,-.23),(-.24,.15,-.33))]),
 'daptocephalus':dict(src='c_daptocephalus',length=20,
  mid=[('hips',None,(.58,.10),(.34,.12)),('spine','hips',(.34,.12),(.05,.12)),('chest','spine',(.05,.12),(-.28,.13)),('neck','chest',(-.28,.13),(-.53,.24)),('head','neck',(-.53,.24),(-.93,.27)),
       ('tail1','hips',(.66,.10),(.74,.05)),('tail2','tail1',(.74,.05),(.81,.02)),('tail3','tail2',(.81,.02),(.88,-.01)),('tail4','tail3',(.88,-.01),(.95,-.04))],
  pair=[('armU','chest',(.24,-.26,.05),(.40,-.22,-.17)),('armL','armU',(.40,-.22,-.17),(.40,-.30,-.40)),('hand','armL',(.40,-.30,-.40),(.38,-.48,-.49)),
        ('legU','hips',(.20,.54,.08),(.31,.47,-.12)),('legL','legU',(.31,.47,-.12),(.28,.60,-.38)),('foot','legL',(.28,.60,-.38),(.28,.46,-.49))]),
 'pareiasaurus':dict(src='c_pareiasaurus',length=25,jaw=dict(hinge=(-.838,.126),front=(-.946,.1355),teeth=.006),
  mid=[('hips',None,(.30,.09),(.10,.11)),('spine','hips',(.10,.11),(-.16,.11)),('chest','spine',(-.16,.11),(-.48,.10)),('neck','chest',(-.48,.10),(-.70,.15)),('head','neck',(-.70,.15),(-.95,.17)),
       ('tail1','hips',(.34,.08),(.50,.05)),('tail2','tail1',(.50,.05),(.66,.02)),('tail3','tail2',(.66,.02),(.80,.0)),('tail4','tail3',(.80,.0),(.94,-.01))],
  pair=[('armU','chest',(.15,-.46,.07),(.27,-.46,-.10)),('armL','armU',(.27,-.46,-.10),(.26,-.55,-.25)),('hand','armL',(.26,-.55,-.25),(.25,-.63,-.32)),
        ('legU','hips',(.11,.22,.08),(.21,.19,-.10)),('legL','legU',(.21,.19,-.10),(.21,.29,-.25)),('foot','legL',(.21,.29,-.25),(.23,.18,-.32))]),
 'moschorhinus':dict(src='c_moschorhinus_s',length=15,openjaw=dict(hinge=(-.640,.145),knee=-.765,front=(-.940,.112),sabre=lambda c:abs(c.x)>.034 and -.93<c.y<-.884 and c.z>.055),
  mid=[('hips',None,(.32,.10),(.12,.11)),('spine','hips',(.12,.11),(-.14,.09)),('chest','spine',(-.14,.09),(-.42,.09)),('neck','chest',(-.42,.09),(-.61,.18)),('head','neck',(-.61,.18),(-.95,.20)),
       ('tail1','hips',(.40,.10),(.56,.08)),('tail2','tail1',(.56,.08),(.71,.05)),('tail3','tail2',(.71,.05),(.86,.025)),('tail4','tail3',(.86,.025),(1.0,.0))],
  left=[('armU','chest',(.14,-.34,.07),(.25,-.23,-.07)),('armL','armU',(.25,-.23,-.07),(.26,-.37,-.26)),('hand','armL',(.26,-.37,-.26),(.28,-.50,-.325)),
        ('legU','hips',(.12,.22,.07),(.22,.19,-.09)),('legL','legU',(.22,.19,-.09),(.25,.35,-.25)),('foot','legL',(.25,.35,-.25),(.36,.27,-.325))],
  right=[('armU','chest',(-.13,-.42,.07),(-.26,-.42,-.07)),('armL','armU',(-.26,-.42,-.07),(-.21,-.53,-.26)),('hand','armL',(-.21,-.53,-.26),(-.19,-.65,-.325)),
        ('legU','hips',(-.10,.24,.07),(-.19,.20,-.09)),('legL','legU',(-.19,.20,-.09),(-.19,.38,-.25)),('foot','legL',(-.19,.38,-.25),(-.28,.29,-.325))])})
# China, 518 million years ago. 'warp' straightens a picture that was bent to one side; 'eyes' sets two more small eyes on the head; 'low' also writes a small mesh without bones, for a whole school
def flaps():
    ys=[.456,.372,.296,.204,.104,-.008,-.132,-.248,-.348,-.444]; tip=[.16,.23,.27,.30,.32,.33,.32,.31,.28,.22]; root=[.05,.055,.06,.07,.08,.09,.10,.11,.11,.11]; r=[]
    for i,(y,t,w) in enumerate(zip(ys,tip,root)): z=.02-.17*(y+.5); par='chest' if y<-.27 else 'spine' if y<-.10 else 'hips' if y<.15 else 'tail1' if y<.25 else 'tail2' if y<.34 else 'tail3'; r.append((f'flap{i}',par,(w,y,z-.01),(t,y+.03,z-.03)))
    return r
def stilts():
    Y=[(-.52,-.66),(-.37,-.38),(-.16,-.22),(.05,.06),(.30,.33),(.51,.56),(.76,.88)]; r=[]
    for i,(a,b) in enumerate(Y): par='chest' if a<-.3 else 'spine' if a<-.0 else 'hips' if a<.2 else 'tail1' if a<.45 else 'tail2'; m=(a*.55+b*.45); r+=[(f'leg{i}U',par,(.07,a,-.10),(.17,m,-.38)),(f'leg{i}L',f'leg{i}U',(.17,m,-.38),(.25,b,-.67))]
    return r
A.update({
 'haikouichthys':dict(src='c_haikouichthys',length=6,eyes=(-.905,.0135,.0095),low=.16,
  mid=[('hips',None,(.14,-.02),(-.05,-.025)),('spine','hips',(-.05,-.025),(-.25,-.03)),('chest','spine',(-.25,-.03),(-.45,-.03)),('neck','chest',(-.45,-.03),(-.66,-.02)),('head','neck',(-.66,-.02),(-.94,-.02)),
       ('tail1','hips',(.16,-.02),(.32,-.02)),('tail2','tail1',(.32,-.02),(.48,-.015)),('tail3','tail2',(.48,-.015),(.64,-.01)),('tail4','tail3',(.64,-.01),(.79,-.01)),('tail5','tail4',(.79,-.01),(.94,-.01))]),
 'innovatiocaris':dict(src='c_innovatiocaris',length=36,warp=lambda c:c.x-(.34*max(0,c.y)**2),joints=True,
  mid=[('hips',None,(.06,-.03),(-.10,0)),('spine','hips',(-.10,0),(-.26,.02)),('chest','spine',(-.26,.02),(-.44,.035)),('neck','chest',(-.44,.035),(-.56,.05)),('head','neck',(-.56,.05),(-.72,.06)),
       ('tail1','hips',(.08,-.035),(.20,-.05)),('tail2','tail1',(.20,-.05),(.32,-.06)),('tail3','tail2',(.32,-.06),(.44,-.07)),('tail4','tail3',(.44,-.07),(.56,-.07)),('tail5','tail4',(.56,-.07),(.93,.12))],
  pair=[('armU','head',(.07,-.66,.05),(.17,-.74,.0)),('armL','armU',(.17,-.74,.0),(.195,-.84,-.06)),('hand','armL',(.195,-.84,-.06),(.15,-.94,-.13))]+flaps()),
 'eoredlichia':dict(src='c_eoredlichia',length=26,joints=True,spike=((0,.40),(1.22,.17),.016), # the long spine on the ninth ring, which the picture leaves out
 
  mid=[('hips',None,(.10,.0),(-.08,.02)),('spine','hips',(-.08,.02),(-.22,.03)),('chest','spine',(-.22,.03),(-.34,.04)),('head','chest',(-.34,.04),(-.49,.02)),('tail1','hips',(.12,-.01),(.38,-.03)),('tail2','tail1',(.38,-.03),(.66,-.06)),('tail3','tail2',(.66,-.06),(.93,-.10))],
  left=[('ant1','head',(.06,-.49,.0),(.16,-.68,.0)),('ant2','ant1',(.16,-.68,.0),(.37,-.80,-.06))],
  right=[('ant1','head',(-.07,-.49,.0),(-.12,-.68,.0)),('ant2','ant1',(-.12,-.68,.0),(-.21,-.93,-.06))]),
 'hallucigenia':dict(src='c_hallucigenia',length=8,joints=True,
  mid=[('hips',None,(.15,.0),(-.05,.0)),('spine','hips',(-.05,.0),(-.28,-.02)),('chest','spine',(-.28,-.02),(-.52,-.03)),('neck','chest',(-.52,-.03),(-.74,-.03)),('head','neck',(-.74,-.03),(-.94,-.05)),
       ('tail1','hips',(.17,-.02),(.42,-.03)),('tail2','tail1',(.42,-.03),(.68,-.04)),('tail3','tail2',(.68,-.04),(.94,-.03))],
  pair=stilts()),
})
def mouth(ob,j):
    """Cuts the lower jaw free along the line of the lips, closes both halves with gum and sets teeth. Material slots: 0 skin, 1 gum, 2 teeth. Returns {vertex: weight of the jaw}."""
    import bmesh; hy,hz=j['hinge']; fy,fz=j['front']; b=bmesh.new(); b.from_mesh(ob.data); d=Vector((0,fy-hy,fz-hz)).normalized(); up=Vector((0,-d.z,d.y)); up=up if up.z>0 else -up; at=Vector((0,hy,hz)); above=lambda c:(c-at).dot(up)
    if j.get('have'): W={v.index:(lambda t:t*t*(3-2*t))(max(0,min(1,(hy-v.co.y)/.045))) for v in b.verts if v.co.y<hy and above(v.co)<0}; b.free(); print('JAW ready made',len(W)); return W
    f=[q for q in b.faces if min(v.co.y for v in q.verts)<hy and min(v.co.z for v in q.verts)<hz+.05 and all(v.co.y<hy+.03 for v in q.verts)]; g=list({x for q in f for x in list(q.verts)+list(q.edges)}|set(f)); bmesh.ops.bisect_plane(b,geom=g,plane_co=at,plane_no=up,dist=1e-5); beak=j.get('beak',-9)
    if beak>-9: f=[q for q in b.faces if above(q.calc_center_median())<0 and min(v.co.y for v in q.verts)<beak+.02 and min(v.co.y for v in q.verts)>beak-.05 and all(v.co.z>.1 for v in q.verts)]; bmesh.ops.bisect_plane(b,geom=list({x for q in f for x in list(q.verts)+list(q.edges)}|set(f)),plane_co=Vector((0,beak,0)),plane_no=Vector((0,1,0)),dist=1e-5)
    def low(q): c=q.calc_center_median(); return above(c)<0 and c.y<hy and c.y>beak
    b.normal_update(); lower={q for q in b.faces if low(q)}; cut=[e for e in b.edges if len(e.link_faces)==2 and (e.link_faces[0] in lower)!=(e.link_faces[1] in lower) and (all(abs(above(v.co))<4e-4 for v in e.verts) or all(abs(v.co.y-beak)<4e-4 for v in e.verts))]
    if j.get('whiskers'): # they cross the line of the lips too: only the longest cut is the mouth, the rest stays whole and stays with the head
        left=set(cut); parts=[]
        while left:
            st=[left.pop()]; part=[]
            while st:
                e=st.pop(); part.append(e)
                for v in e.verts:
                    for o in v.link_edges:
                        if o in left: left.discard(o); st.append(o)
            parts.append(part)
        parts.sort(key=lambda q:-sum(e.calc_length() for e in q)); cut=parts[0]; print('cuts',[len(q) for q in parts][:12])
    lay=b.verts.layers.int.new('jaw'); lips={tuple(v.co) for e in cut for v in e.verts}; bmesh.ops.split_edges(b,edges=cut); lower={q for q in b.faces if low(q)}
    if j.get('whiskers'):
        st=[q for q in lower if any(tuple(v.co) in lips for v in q.verts)]; seen=set(st)
        while st:
            q=st.pop()
            for e in q.edges:
                for o in e.link_faces:
                    if o in lower and o not in seen: seen.add(o); st.append(o)
        lower=seen
    for q in lower:
        for v in q.verts: v[lay]=1
    for k in (1,2):
        ob.data.materials.append(bpy.data.materials.new(['','gum','teeth'][k]))
    rim={0:[],1:[]}
    for v in b.verts:
        if v.is_boundary and abs(above(v.co))<4e-4 and v.co.y<hy+.002 and v.co.y>beak-.002 and (not j.get('whiskers') or tuple(v.co) in lips): rim[1 if any(q in lower for q in v.link_faces) else 0].append(v)
    for side in (0,1):
        r=rim[side]; L=sorted([v for v in r if v.co.x>0],key=lambda v:-v.co.y); Rr=sorted([v for v in r if v.co.x<=0],key=lambda v:v.co.y); ring=L+Rr; nv=[b.verts.new(v.co) for v in ring]
        for v in nv: v[lay]=side
        # not a flat lid: gum, then a hollow; the lower half has a tongue in it, the upper one an arched palate
        hw=max(abs(v.co.x) for v in ring); fr=min(v.co.y for v in ring); prev=nv; sg=1 if side else -1
        for s_,dep in (((.80,0),(.64,-.24),(.50,-.10),(.30,.03)) if side else ((.80,0),(.62,-.20),(.34,-.32))):
            cur=[]
            for v in ring:
                near=max(0,1-(v.co.y-fr)/(hw*1.2)); back=max(0,min(1,(hy-v.co.y)/(hw*1.5))); local=min(hw,max(abs(wx) for wx in [q.co.x for q in ring if abs(q.co.y-v.co.y)<hw*.5]))
                c=Vector((v.co.x*s_,v.co.y+(1-s_)*hw*1.1*near,v.co.z)); c=c-up*above(c)+up*(dep*local*back*sg); w_=b.verts.new(c); w_[lay]=side; cur.append(w_)
            for i in range(len(ring)):
                j2=(i+1)%len(ring); fc=b.faces.new((prev[i],prev[j2],cur[j2],cur[i])); fc.material_index=1; fc.smooth=True; fc.normal_update()
                if (fc.normal.dot(up)>0)!=(side==1): fc.normal_flip()
            prev=cur
        q=b.faces.new(prev); q.normal_update()
        if (q.normal.dot(up)>0)!=(side==1): q.normal_flip()
        q.material_index=1; q.smooth=True; bmesh.ops.triangulate(b,faces=[q])
        # teeth: along both edges, longer towards the front, a little inside the lip
        s=j['teeth']; front=min(v.co.y for v in ring); wide=lambda y,sg:min((v for v in ring if v.co.x*sg>0),key=lambda v:abs(v.co.y-y)).co.x; y=front+.006; i=0
        while y<hy-(.085 if j.get('whiskers') else .03):
            t=(y-front)/(hy-front); h=s*(1.35-.6*t)*(1 if i%2 else .8)*(1.25 if .04<t<.16 else 1); w=h*.27
            for sg in (1,-1):
                x=wide(y+(.003 if side else 0),sg); x-=sg*(w*1.25+(.005 if j.get('whiskers') else .0008))
                if x*sg<.002: continue
                yy=y+(s*.45 if side else 0); z=hz+(yy-hy)*(fz-hz)/(fy-hy); dn=1 if side else -1; c=Vector((x,yy,z)); tip=b.verts.new(c+Vector((0,h*.12,dn*h))); base=[b.verts.new(c+Vector((math.cos(a)*w*.8,math.sin(a)*w,-dn*.002))) for a in (0,1.047,2.094,3.142,4.189,5.236)]
                for v in base+[tip]: v[lay]=side
                for k in range(6):
                    fc=b.faces.new((base[k],base[(k+1)%6],tip)); fc.normal_update(); fc.material_index=2
                    if fc.normal.dot(fc.calc_center_median()-c)<0: fc.normal_flip()
            y+=s*1.05; i+=1
        if side==0 and 'sabre' in j: # the two long upper canines: bent back, seen outside the lower lip when the mouth is shut
            H_=j['sabre']; yy=front+.022
            for sg in (1,-1):
                x=wide(yy,sg)-sg*.0015; z=hz+(yy-hy)*(fz-hz)/(fy-hy); rows=[]
                for k in range(8):
                    t=k/7; c=Vector((x-sg*.002*t,yy+.010*t*t,z+.012-(H_+.012)*t)); w=.0078*(1-t)**.62+.0004; row=[b.verts.new(c+Vector((math.cos(q)*w*.72,math.sin(q)*w,0))) for q in [m*math.pi/5 for m in range(10)]]; rows.append(row)
                    for v in row: v[lay]=0
                for k in range(7):
                    for m in range(10):
                        fc=b.faces.new((rows[k][m],rows[k+1][m],rows[k+1][(m+1)%10],rows[k][(m+1)%10])); fc.normal_update(); fc.material_index=2; fc.smooth=True
                        if fc.normal.dot(fc.calc_center_median()-Vector((x,yy,fc.calc_center_median().z)))<0: fc.normal_flip()
    if beak>-9: # the front of the lower jaw behind the overhanging beak
        for side in (0,1):
            r=[v for v in b.verts if v.is_boundary and abs(v.co.y-beak)<4e-4 and above(v.co)<4e-4 and (any(q in lower for q in v.link_faces))==(side==1)]
            if len(r)<3: continue
            c=sum((v.co for v in r),Vector())/len(r); r.sort(key=lambda v:math.atan2(v.co.z-c.z,v.co.x-c.x)); nv=[b.verts.new(v.co) for v in r]
            for v in nv: v[lay]=side
            q=b.faces.new(nv); q.normal_update(); q.material_index=1
            if (q.normal.y<0)!=(side==1): q.normal_flip()
            bmesh.ops.triangulate(b,faces=[q])
    b.verts.index_update(); W={}
    for v in b.verts:
        if v[lay]: t=max(0,min(1,(hy-v.co.y)/.045)); W[v.index]=t*t*(3-2*t)
    print('JAW cut edges',len(cut),'lower faces',len(lower),'rim',len(rim[0]),len(rim[1])); b.to_mesh(ob.data); b.free(); return W
names=sys.argv[sys.argv.index('--')+1:] or list(A)
for n in names:
    a=A[n]; bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.gltf(filepath=f"{R}/SourceArt/Meshy/{a['src']}/model.glb")
    ob=[o for o in bpy.data.objects if o.type=='MESH'][0]; bpy.context.view_layer.objects.active=ob; ob.select_set(True); m=ob.matrix_world.copy(); ob.parent=None; ob.matrix_world=m; bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
    for o in list(bpy.data.objects):
        if o!=ob: bpy.data.objects.remove(o)
    bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.mesh.remove_doubles(threshold=1e-5); bpy.ops.mesh.customdata_custom_splitnormals_clear(); bpy.ops.object.mode_set(mode='OBJECT')
    if 'snip' in a:
        import bmesh; b=bmesh.new(); b.from_mesh(ob.data); v=[q for q in b.verts if a['snip'](q.co)]; print('SNIPPED',len(v)); bmesh.ops.delete(b,geom=v,context='VERTS'); bmesh.ops.holes_fill(b,edges=[e for e in b.edges if e.is_boundary],sides=60); bmesh.ops.triangulate(b,faces=[f for f in b.faces if len(f.verts)>3]); b.to_mesh(ob.data); b.free()
    if 'blunt' in a: # a stump of a tail pressed flat
        for v in ob.data.vertices:
            if v.co.y>a['blunt']: v.co.y=a['blunt']+(v.co.y-a['blunt'])*.22
    if 'warp' in a:
        for v in ob.data.vertices: v.co.x=a['warp'](v.co)
    if 'spike' in a:
        import bmesh; (x0,y0),(y1,z1),r0=a['spike']; b=bmesh.new(); b.from_mesh(ob.data); uv=b.loops.layers.uv.active; from mathutils.bvhtree import BVHTree; hit,_,fi,_=BVHTree.FromBMesh(b).ray_cast(Vector((x0,y0,1)),Vector((0,0,-1))); b.faces.ensure_lookup_table(); u=b.faces[fi].loops[0][uv].uv.copy(); rows=[]
        for k in range(9):
            t=k/8; c=Vector((x0,y0+(y1-y0)*t,hit.z-.012+(z1-hit.z)*t**1.3)); w=r0*(1-t)**.8+.0015; rows.append([b.verts.new(c+Vector((math.cos(q)*w,0,math.sin(q)*w))) for q in [m*math.pi/4 for m in range(8)]])
        for k in range(8):
            for m in range(8):
                fc=b.faces.new((rows[k][m],rows[k+1][m],rows[k+1][(m+1)%8],rows[k][(m+1)%8])); fc.smooth=True; fc.normal_update()
                if fc.normal.dot(fc.calc_center_median()-(rows[k][0].co+rows[k][4].co)/2)<0: fc.normal_flip()
                for l in fc.loops: l[uv].uv=u
        b.to_mesh(ob.data); b.free()
    if 'eyes' in a: # as black as the eye the picture has: the darkest spot of the skin on the head
        import bmesh; y0,x0,r0=a['eyes']; im=[i for i in bpy.data.images if i.size[0]>0][0]; im=[i for i in bpy.data.images if 'base' in i.name.lower() or 'color' in i.name.lower()] or [im]; im=im[0]; px=list(im.pixels); w_,h_=im.size; ul=ob.data.uv_layers.active.data; best=(9,None)
        for q in ob.data.polygons:
            if q.center.y<-.84:
                u=sum((ul[l].uv for l in q.loop_indices),Vector((0,0)))/len(q.loop_indices); k=(int(u.y%1*h_)%h_*w_+int(u.x%1*w_)%w_)*4; lu=sum(px[k:k+3])
                if lu<best[0]: best=(lu,u.copy(),tuple(q.center))
        print('EYE COLOUR',best,im.name); b=bmesh.new(); b.from_mesh(ob.data); uv=b.loops.layers.uv.active; from mathutils.bvhtree import BVHTree; T=BVHTree.FromBMesh(b)
        for sg in (1,-1):
            hit=T.ray_cast(Vector((sg*x0,y0,1)),Vector((0,0,-1)))[0]; g=bmesh.ops.create_icosphere(b,subdivisions=2,radius=r0,matrix=__import__('mathutils').Matrix.Translation(hit-Vector((0,0,r0*.25))))['verts']; fs={q for v in g for q in v.link_faces}
            for q in fs:
                q.smooth=True
                for l in q.loops: l[uv].uv=best[1]
        b.to_mesh(ob.data); b.free()
    ob.data.use_auto_smooth=False
    for p in ob.data.polygons: p.use_smooth=True
    if 'low' in a:
        lo=ob.copy(); lo.data=ob.data.copy(); bpy.context.collection.objects.link(lo); md=lo.modifiers.new('d','DECIMATE'); md.ratio=a['low']; bpy.ops.object.select_all(action='DESELECT'); lo.select_set(True); bpy.context.view_layer.objects.active=lo; bpy.ops.object.modifier_apply(modifier='d'); lk=a['length']/1.9; lo.scale=(lk,lk,lk); bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
        os.makedirs(f"{R}/Assets/_Project/Art/Food/{n}_low",exist_ok=True); bpy.ops.export_scene.fbx(filepath=f"{R}/Assets/_Project/Art/Food/{n}_low/{n}_low.fbx",use_selection=True,bake_anim=False,mesh_smooth_type='FACE',apply_scale_options='FBX_SCALE_ALL',path_mode='STRIP'); print('LOW',len(lo.data.polygons)); bpy.data.objects.remove(lo); ob.select_set(True); bpy.context.view_layer.objects.active=ob
    ad=bpy.data.armatures.new(n); ar=bpy.data.objects.new(n,ad); bpy.context.collection.objects.link(ar); bpy.context.view_layer.objects.active=ar; bpy.ops.object.mode_set(mode='EDIT'); eb=ad.edit_bones
    def bone(name,par,h,t): b=eb.new(name); b.head=h; b.tail=t; b.parent=eb.get(par) if par else None; return b
    for name,par,h,t in a['mid']: bone(name,par,(0,*h),(0,*t))
    P={'hips','chest','spine'}|({'head','tail1','tail2','tail3'} if a.get('joints') else set())
    if 'openjaw' in a: bone('jaw','head',(0,*a['openjaw']['hinge']),(0,a['openjaw']['front'][0],a['openjaw']['front'][1]-.03))
    if 'jaw' in a: bone('jaw','head',(0,*a['jaw']['hinge']),(0,a['jaw']['front'][0],a['jaw']['front'][1]-.02))
    for name,par,h,t in a.get('pair',[]):
        for s,k in(('.L',1),('.R',-1)): bone(name+s,par if par in P else par+s,(h[0]*k,h[1],h[2]),(t[0]*k,t[1],t[2]))
    for side,s in(('left','.L'),('right','.R')):
        for name,par,h,t in a.get(side,[]): bone(name+s,par if par in P else par+s,h,t)
    bpy.ops.object.mode_set(mode='OBJECT'); bpy.ops.object.select_all(action='DESELECT'); ob.select_set(True); ar.select_set(True); bpy.context.view_layer.objects.active=ar; bpy.ops.object.parent_set(type='ARMATURE_AUTO')
    # anything the heat method missed (whiskers, loose feathers) goes to the nearest bone; legs keep to their own side
    seg=[(b.name,b.head_local,b.tail_local) for b in ad.bones]; miss=0
    for v in ob.data.vertices:
        if sum(g.weight for g in v.groups)>.01: continue
        miss+=1; best=min(seg,key=lambda s:(v.co-(s[1]+(s[2]-s[1])*max(0,min(1,(v.co-s[1]).dot(s[2]-s[1])/(s[2]-s[1]).length_squared)))).length); (ob.vertex_groups.get(best[0]) or ob.vertex_groups.new(name=best[0])).add([v.index],1,'REPLACE')
    if 'stiff' in a: # tusks never bend
        for v in ob.data.vertices:
            if a['stiff'](v.co):
                for g in [x.group for x in v.groups]: ob.vertex_groups[g].remove([v.index])
                ob.vertex_groups['head'].add([v.index],1,'REPLACE')
    if 'openjaw' in a: # everything below the gap, in front of the corner of the mouth
        (hy,hz),(fy,fz)=a['openjaw']['hinge'],a['openjaw']['front']; kn=a['openjaw']['knee']; J=ob.vertex_groups.get('jaw') or ob.vertex_groups.new(name='jaw'); H=ob.vertex_groups['head']; long=set(); low=set()
        for v in ob.data.vertices:
            y,z=v.co.y,v.co.z
            if z<hz-.25: continue # a forefoot under the chin
            old=sum(g.weight for g in v.groups if g.group==J.index); J.remove([v.index]); t=max(0,min(1,(hy+.03-y)/.09)); w=t*t*(3-2*t) if z<hz+(fz-hz)*max(0,kn-y)/(kn-fy) and y<hy+.03 else 0
            if 'sabre' in a['openjaw']: # long teeth stay with the head, and the cheek stretches softly
                if y>kn: u=max(0,min(1,(hz+.015-z)/.05)); w=t*t*(3-2*t)*u*u*(3-2*u)
                if a['openjaw']['sabre'](v.co): w=0; long.add(v.index)
                elif w>.5: low.add(v.index)
                elif w<=0 and y<kn-.03: long.add(v.index)
            if y<hy-.03:
                for g in [x.group for x in v.groups]: ob.vertex_groups[g].remove([v.index])
                if w<1: H.add([v.index],1-w,'REPLACE')
                if w>0: J.add([v.index],w,'REPLACE')
            else:
                if old>0: H.add([v.index],old,'ADD')
                if w>0:
                    for g in v.groups: g.weight*=1-w
                    J.add([v.index],w,'REPLACE')
    if 'openjaw' in a and long: # where a long tooth touches the lower jaw, the two are cut apart
        import bmesh; b=bmesh.new(); b.from_mesh(ob.data); f=[q for q in b.faces if any(v.index in long for v in q.verts) and any(v.index in low for v in q.verts)]; print('CUT APART',len(f)); bmesh.ops.delete(b,geom=f,context='FACES_ONLY')
        uv=b.loops.layers.uv.active; E=[e for e in b.edges if e.is_boundary]; U={v:l[uv].uv.copy() for e in E for v in e.verts for l in v.link_loops}; M=f[0].material_index if 0 else 0
        g=bmesh.ops.holes_fill(b,edges=E,sides=0)['faces']; g=bmesh.ops.triangulate(b,faces=g)['faces']; b.normal_update()
        for q in g:
            q.material_index=M; q.smooth=True; u=U[q.verts[0]]
            for l in q.loops: l[uv].uv=U[l.vert] if (U[l.vert]-u).length<.03 else u
        b.to_mesh(ob.data); b.free()
    if 'jaw' in a:
        cx=a['jaw'].get('cx',0) # a head that looks a little to one side: its middle is moved to 0 for the cutting
        for v in ob.data.vertices: v.co.x-=cx
        jaw=mouth(ob,a['jaw'])
        for v in ob.data.vertices: v.co.x+=cx
        # only now: the bones find their skin best on a closed mesh
        J=ob.vertex_groups.get('jaw') or ob.vertex_groups.new(name='jaw'); H=ob.vertex_groups['head']; hy=a['jaw']['hinge'][0]
        for v in ob.data.vertices:
            old=sum(g.weight for g in v.groups if g.group==J.index); J.remove([v.index])
            if v.co.y<hy+.02:
                for g in [x.group for x in v.groups]: ob.vertex_groups[g].remove([v.index])
                w=jaw.get(v.index,0); H.add([v.index],1-w,'REPLACE')
                if w>0: J.add([v.index],w,'REPLACE')
            elif old>0: H.add([v.index],old,'ADD')
    k=a['length']/1.9; ar.scale=(k,k,k); bpy.ops.object.select_all(action='SELECT'); bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
    out=f"{R}/Assets/_Project/Art/Animals/{n}"; os.makedirs(out,exist_ok=True); ob.name=n+'_mesh'
    bpy.ops.export_scene.fbx(filepath=f"{out}/{n}.fbx",use_selection=True,object_types={'ARMATURE','MESH'},add_leaf_bones=False,bake_anim=False,mesh_smooth_type='FACE',apply_scale_options='FBX_SCALE_ALL',path_mode='STRIP')
    print("RIGGED",n,"verts",len(ob.data.vertices),"unweighted fixed",miss,"bones",len(ad.bones))
