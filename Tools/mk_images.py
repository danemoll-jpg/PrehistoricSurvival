"""Writes Tools/art_images.json (every image prompt in one place)."""
import json, pathlib
TILE = ("Seamless tileable PBR albedo texture photograph, perfectly flat orthographic top-down view filling the entire frame edge to edge, even diffuse overcast light, "
        "no shadows from outside, no perspective, no border, no text, ultra sharp macro detail, photorealistic. Subject: ")
CUT = ("Botanical macro photograph of one isolated specimen lying flat, seen exactly from above, fully inside the frame with margin, plain pure white background, soft shadowless light, "
       "photorealistic, sharp, natural colour. Subject: ")
ONE = "Studio product photograph of one single object centred on a plain light grey background, three-quarter view, soft even light, no cropping, photorealistic, sharp. Subject: "
CRE = ("Photorealistic museum-quality palaeoart life reconstruction, one single animal, full body, neutral standing pose with all four limbs clearly separated and visible, mouth closed, "
       "three-quarter side view, plain light grey studio background, soft even light, nothing cropped, no props, no text. Subject: ")
S = {
 "look_target": dict(aspect="16:9", prompt="Photorealistic first-person view through the eyes of a tiny rat-sized Late Cretaceous mammal, just stepping out of a dark hollow inside a giant ancient tree onto a "
    "broad mossy limb high in a misty humid subtropical forest at dawn. Two small furry brown forepaws with tiny claws in the lower foreground gripping the bark. A little cache of ginkgo seeds and small conifer cones "
    "beside the hollow's edge. Shallow depth of field, golden shafts of light through dawn redwoods and broadleaf trees, drifting pollen, ferns far below, a huge Tyrannosaurus blurred by mist far down between the trunks. "
    "Wildlife documentary cinematography, wide lens, natural colour, no text."),
 "bark": dict(prompt=TILE + "deeply furrowed fibrous reddish-brown dawn redwood bark, vertical ridges running straight up and down, small patches of pale lichen"),
 "bark_moss": dict(prompt=TILE + "old tree limb bark, grey-brown, rough, heavily overgrown with patches of vivid green cushion moss and pale lichen, vertical grain"),
 "wood_inside": dict(prompt=TILE + "inside wall of an old tree hollow, dry decayed heartwood, warm brown vertical fibres, cracks, crumbly rot, a few beetle bore holes"),
 "moss": dict(prompt=TILE + "dense lush green feather moss and cushion moss carpet with tiny brown needles caught in it"),
 "litter": dict(prompt=TILE + "damp prehistoric forest floor, decaying broad brown leaves, reddish conifer needles, small twigs, dark soil, bits of moss, no grass, no acorns"),
 "nest": dict(prompt=TILE + "animal nest lining, shredded dry bark fibres, dry leaves and soft plant down, tangled, warm straw brown"),
 "sprig_redwood": dict(cutout=True, prompt=CUT + "one flat feathery spray of dawn redwood (Metasequoia) with many opposite soft green needles"),
 "sprig_laurel": dict(cutout=True, prompt=CUT + "one leafy twig of a laurel tree with nine glossy dark green elliptical leaves"),
 "sprig_plane": dict(cutout=True, prompt=CUT + "one twig with five broad three-lobed fresh green sycamore-like leaves"),
 "sprig_ginkgo": dict(cutout=True, prompt=CUT + "one ginkgo twig with eight bright green fan-shaped leaves"),
 "fern": dict(cutout=True, prompt=CUT + "one single complete long green fern frond, straight, stem at the bottom of the picture, tip at the top"),
 "lichen": dict(cutout=True, prompt=CUT + "one hanging tuft of pale grey-green beard lichen (Usnea), hanging downwards"),
 "ginkgo_seed": dict(prompt=ONE + "a single ripe ginkgo seed, smooth pale tan almond-shaped nut with a slight ridge"),
 "cone": dict(prompt=ONE + "a single small round dawn redwood cone, brown, woody, with opposite scales slightly open"),
 "fruit": dict(prompt=ONE + "a single small dark purple laurel drupe berry with a little green cup and short stalk"),
 "beetle": dict(prompt=ONE + "a single fat metallic green-black scarab beetle, whole insect, legs spread, seen from above at an angle"),
 "grub": dict(prompt=ONE + "a single plump cream-coloured beetle grub, curled in a C shape, brown head"),
 "fungus": dict(prompt=ONE + "a cluster of three woody bracket fungi growing out of a small piece of bark, brown and cream bands"),
 "moss_tuft": dict(cutout=True, prompt=CUT.replace("lying flat, seen exactly from above","seen exactly from the side, growing upwards") + "one small dense tuft of green moss: about thirty thin upright leafy moss stems with a few brown spore stalks, side view, straight bottom edge"),
 "dead_leaf": dict(cutout=True, prompt=CUT + "one dry curled brown fallen broad leaf with three lobes, veins visible"),
 "dead_ginkgo": dict(cutout=True, prompt=CUT + "one fallen yellow ginkgo leaf, fan shaped, slightly browned edges"),
 "dead_redwood": dict(cutout=True, prompt=CUT + "one fallen rust-brown dry dawn redwood needle spray"),
 "nest_fibre": dict(cutout=True, prompt=CUT + "one loose wispy bundle of shredded dry straw-coloured bark fibres and plant down, frayed ends"),
 "cycad": dict(cutout=True, prompt=CUT + "one single complete long stiff cycad frond with many narrow leaflets, straight, stem at the bottom of the picture, tip at the top"),
 "c_mammal": dict(aspect="4:3", prompt=CRE + "Cimolodon, a squirrel-sized Late Cretaceous multituberculate mammal: stocky rodent-like body, blunt rounded snout, two large lower incisors barely visible, large dark eyes, "
    "small rounded ears, dense short brown fur with paler belly, grasping five-toed paws with small claws, long slim furred tail, wary expression, not a squirrel and not a rat"),
 "c_rex": dict(aspect="16:9", prompt=CRE + "adult Tyrannosaurus rex, scientifically accurate: massive deep skull with lips covering the teeth, thick neck, tiny two-fingered arms, horizontal back and tail, "
    "dark grey-brown pebbly scaly skin with subtle stripes, scars, strictly side view, feet directly on the seamless studio floor, no plinth, no platform, no base"),
 "c_raptor": dict(aspect="4:3", prompt=CRE + "Acheroraptor, a small dromaeosaurid dinosaur, scientifically accurate: fully feathered like a hawk, long winged arms folded, slender toothed snout, raised sickle claw on each foot, "
    "long stiff feathered tail held horizontal, mottled brown and cream camouflage plumage, yellow eyes"),
 "c_trike": dict(aspect="16:9", prompt=CRE + "adult Triceratops horridus, scientifically accurate: huge skull with two long brow horns, short nose horn, solid bony frill, bulky body, four sturdy column legs, "
    "olive-brown scaly hide with large scales, strictly side view"),
 "c_snake": dict(aspect="4:3", prompt=CRE.replace("neutral standing pose with all four limbs clearly separated and visible, ", "stretched out in a gentle S curve, ") +
    "a muscular two-metre Late Cretaceous tree snake, primitive, mottled bark brown and olive scales, broad head"),
}
pathlib.Path(__file__).with_name("art_images.json").write_text(json.dumps(S, indent=1), encoding="utf-8")
