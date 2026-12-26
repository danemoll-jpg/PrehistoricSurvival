# The game's sounds, made with ElevenLabs. The key comes only from the environment (ELEVENLABS_API_KEY) and is never printed or stored.
#   python Tools/make_audio.py            makes what is missing or whose description changed (Tools/audio_manifest.json) -> Assets/_Project/Resources/Sfx
import hashlib, json, os, subprocess, sys, tempfile, urllib.request, urllib.error
from concurrent.futures import ThreadPoolExecutor
ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__))); OUT = os.path.join(ROOT, "Assets", "_Project", "Resources", "Sfx"); MAN = os.path.join(ROOT, "Tools", "audio_manifest.json")
# name: (what it sounds like, seconds, loop, loudness LUFS, variations)
S = {
 "branch_creak": ("a living tree branch as thick as an arm bending slowly under a heavy weight, wood fibres creaking and groaning, close, no music", 1.6, 0, -18, 3),
 "branch_crack": ("a thick tree branch cracking loudly and breaking off, then crashing down through leaves, close, no music", 2.4, 0, -11, 2),
 "ape_grip": ("a strong bare hand slapping on to tree bark and gripping it, one short dry sound, a little leaf rustle", .5, 0, -22, 3),
 "hyain_growl": ("a huge prehistoric predator the size of a bear growling very low in a forest, one long deep rumbling breath, menacing, no music", 2.6, 0, -14, 3),
 "hyain_roar": ("a huge prehistoric predator roaring as it charges through undergrowth, very deep, hoarse, sudden, no music", 2.0, 0, -10, 2),
 "hyain_snap": ("huge heavy jaws snapping shut, one hard bone clack with a short snarl, very close", .8, 0, -12, 2),
 "hyain_step": ("one heavy soft footstep of a very large animal on a forest floor with dead leaves", .6, 0, -20, 3),
 "ash_wind": ("a dead quiet forest while volcanic ash falls: soft steady hiss of fine ash on leaves, very low distant rumble of a volcano, no birds, no music", 22, 1, -27, 1),
 "ape_call": ("an ape calling to its group in open country: two short rising hoots, wah wah, natural, a chimpanzee like voice, no music", 1.4, 0, -16, 3),
 "ape_alarm": ("a chimpanzee like ape barking a sharp loud alarm, three quick harsh waa barks, outdoors, no music", 1.6, 0, -13, 3),
 "ape_mob": ("a group of six apes screaming and barking together in anger at a leopard, loud, outdoors, no music", 3.0, 0, -13, 2),
 "ape_child": ("a baby chimpanzee whimpering and calling for its mother, hoo hoo hoo, soft and worried, some distance away, outdoors", 1.8, 0, -18, 3),
 "ape_grunt": ("a chimpanzee grunting softly and contentedly while eating, two short low grunts, close", 1.0, 0, -22, 3),
 "ape_hurt": ("an ape crying out in sudden pain, one short scream, outdoors, no music", 1.0, 0, -14, 2),
 "cat_growl": ("a big leopard like cat growling low in the grass nearby, one long rumbling threat, no music", 2.0, 0, -16, 3),
 "cat_roar": ("a big cat snarling and roaring as it charges, close, sudden, terrifying, no music", 1.4, 0, -11, 2),
 "cat_hurt": ("a big cat yowling in pain, one short angry snarl", 1.0, 0, -14, 2),
 "cat_purr": ("a big cat purring and chuffing softly to its cubs, close, warm", 2.0, 0, -22, 2),
 "cat_pant": ("a leopard panting quickly after a sprint, close", 2.0, 0, -22, 1),
 "cub_mew": ("a leopard cub mewing for its mother, two short high chirping mews, outdoors", 1.0, 0, -18, 3),
 "cat_step": ("one soft step of a big cat's paw in dry grass, very quiet", .5, 0, -30, 3),
 "stone_throw": ("a quick effort of throwing: a short whoosh of an arm through the air", .6, 0, -22, 2),
 "stone_ground": ("a fist sized stone landing on dry hard soil and bouncing once", .7, 0, -20, 3),
 "stone_body": ("a stone hitting the flank of a big animal, one dull thud", .6, 0, -16, 2),
 "grass_step": ("one step of a bare foot in tall dry grass, soft swish", .6, 0, -26, 3),
 "grass_rush": ("something big running through tall dry grass, fast swishing, coming closer", 1.6, 0, -18, 2),
 "dig_stick": ("a wooden stick digging into hard dry soil and levering up a root, scrape and crack", 1.0, 0, -20, 3),
 "chew_root": ("chewing a crunchy raw root with the mouth open, two bites, close", 1.0, 0, -21, 3),
 "climb_tree": ("bare hands and feet climbing up rough tree bark, scraping, leaves rustling", 1.8, 0, -21, 2),
 "savanna_day": ("African savanna by day near a river: light wind in tall dry grass, a few doves and distant birds, a few insects, no people, steady, no music", 22, 1, -27, 1),
 "savanna_night": ("African savanna at night: steady crickets, a far nightjar, a very distant hyena once, light wind in grass, no people, no music", 22, 1, -27, 1),
 "sea_deep": ("deep under water in a wide warm ocean: soft low muffled rumble, slow surge of water, faint crackle of tiny shrimps far away, calm, spacious, steady, no music, no whales", 20, 1, -26, 1),
 "sea_top": ("floating at the surface of the open ocean on a calm warm day: small waves slapping and lapping softly, light wind, no gulls, no people, steady", 20, 1, -26, 1),
 "sea_rush": ("water rushing fast past the ears of a swimming dolphin, under water, steady smooth muffled stream, no bubbles bursting, no music", 12, 1, -24, 1),
 "sea_leap": ("a dolphin bursting up out of the sea at speed: a sharp wet burst of water and spray, then drops falling", 1.4, 0, -17, 2),
 "sea_crash": ("a whale falling back into the sea after a leap: one huge heavy splash, deep boom, water raining down", 2.4, 0, -13, 2),
 "sea_whoosh": ("something gigantic rushing past very close under water, deep fast whoosh with a trail of bubbles", 1.6, 0, -14, 2),
 "sea_thud": ("a heavy body ramming into a huge animal under water, one deep dull thud, muffled", 1.0, 0, -13, 2),
 "sea_gulp": ("a dolphin snapping up a whole mouthful of small fish under water, several quick crunches and a swirl of bubbles", 1.0, 0, -17, 3),
 "titan_groan": ("a gigantic sea monster groaning far away in the deep ocean, one long very low swelling growl, ominous, under water, no music", 4.0, 0, -16, 3),
 "titan_charge": ("a gigantic sea animal roaring under water just before it attacks: a rising deep guttural bellow, bubbles, close, terrifying, no music", 2.0, 0, -12, 2),
 "titan_hurt": ("a gigantic sea animal grunting in pain under water, one short deep bellow, bubbles", 1.4, 0, -14, 2),
 "whale_call": ("a young whale calling its family under water: two rising clear moaning notes, far echo in the ocean, natural, no music", 2.6, 0, -16, 2),
 "kin_song": ("a medium sized whale answering under water: one short soft creaking moan, warm, some distance away, natural, no music", 2.0, 0, -19, 4),
 "whale_song": ("humpback whales singing slowly in the distance at night in a deep ocean, long gentle moans with echo, peaceful, steady, no music", 22, 1, -24, 1),
 "bull_roar": ("a huge bull crocodile bellowing low in the water, deep rumbling threatening roar, open jaws, close, natural, no music", 2.2, 0, -14, 2),
 "horse_squeal": ("a small pony squealing in sudden fright, one short high whinny scream, outdoors", 1.2, 0, -16, 2),
 "indo_squeal": ("a small deer crying out in sudden fright, one short high bleat, outdoors, close", 1.0, 0, -16, 2),
 "whale_breath": ("a big sea mammal breaking the surface and blowing out one strong wet breath, then drawing air in", 1.6, 0, -18, 2),
 "whale_eat": ("a big dog crunching a raw bone with meat in its mouth, wet, loud, close", 1.2, 0, -18, 3),
 "mouth_day": ("a wide slow tropical river near the sea by day: water lapping at a mud bank, reeds rustling in a light wind, a few simple far bird calls, insects, no people, steady", 20, 1, -27, 1),
 "mouth_night": ("a tropical river bank at night: loud steady chorus of crickets and tree frogs, water lapping, distant surf, no people", 20, 1, -27, 1),
 "sea_waves": ("small warm waves breaking gently on a sandy beach, heard from the water, steady, no people, no gulls", 20, 1, -25, 1),
 "hoof_step": ("one light quick step of a small deer's hoof on damp forest soil and leaves", .5, 0, -25, 3),
 "eagle_cry": ("a large eagle screaming high above a forest, one long piercing falling cry, natural, outdoors", 1.8, 0, -16, 2),
 "ambulo_growl": ("a big crocodile-like animal lying in water draws breath and growls very low, water trembling on its back, threatening, natural, no music", 1.6, 0, -15, 2),
 "lunge_splash": ("a very heavy animal bursting out of the water at the river bank, one huge sudden splash, water falling back", 1.8, 0, -13, 2),
 "indo_call": ("a small deer calling its young: one short soft nasal bleat, warm, close, outdoors in a forest", .9, 0, -19, 3),
 "stream_day": ("a slow forest stream in a warm wet jungle by day: gentle water lapping at roots, soft insects, a few simple strange bird calls far off, leaves dripping, no people, steady", 20, 1, -27, 1),
 "horse_snort": ("a very small horse, no bigger than a cat, softly snorting through its nose once, light, outdoors at night, natural, no reverb", .8, 0, -22, 3),
 "horse_step": ("one very light quick small hoof step on dry leaves and soft forest soil", .5, 0, -25, 3),
 "sea_small": ("inside a microscopic drop of sea water: a deep soft muffled hum, slow gentle liquid movement, tiny faint ticks, calm, mysterious, steady, no music", 20, 1, -26, 1),
 "engulf": ("something very small being swallowed by soft jelly: one short wet gulp, muffled, under water", .6, 0, -21, 3),
 "guest": ("a warm soft glow heard as sound: one gentle low swelling tone under water with a faint heartbeat, wonder, no melody", 4.5, 0, -20, 1),
 "divide": ("thick jelly slowly stretching and parting in two, wet, soft, muffled, under water, ending in a gentle pop", 3.0, 0, -20, 1),
 "cell_dash": ("a short quick muffled whoosh through thick liquid", .6, 0, -22, 2),
 "cell_arm": ("soft jelly stretching quickly, one small wet elastic sound, under water", .5, 0, -24, 3),
 "cell_free": ("wet jelly tearing loose with a snap and a muffled rush, under water", .9, 0, -17, 1),
 "engulfer_near": ("something huge, soft and slow moving close by under water: a very low swelling groan of liquid, ominous, no music", 2.6, 0, -15, 1),
 "engulfer_reach": ("a great mass of jelly bulging and drawing itself tight under water, low wet creak, rising, about to strike", 1.2, 0, -16, 2),
 "canopy_night": ("high in a warm wet tropical forest canopy at night: many soft insects, a few small tree frogs, leaves moving, no birds, no people, steady", 20, 1, -27, 1),
 "canopy_dawn": ("high in a warm forest canopy at dawn: soft insects fading, a few strange far simple bird calls, light breeze in leaves, no people, steady", 20, 1, -27, 1),
 "owl_hoot": ("a very large owl calling at night in a forest, two deep slow hoots, some distance away, natural", 2.6, 0, -16, 2),
 "owl_wings": ("very soft air rushing as a big owl glides close by, almost silent wings, dark breathy whoosh", 1.8, 0, -20, 1),
 "owl_screech": ("a large owl's harsh hissing screech, sudden, close, natural", 1.0, 0, -15, 2),
 "stalker_growl": ("a cat-sized climbing carnivore like a coati or a civet: a low rough chattering growl, natural, no reverb", 1.4, 0, -17, 2),
 "stalker_hiss": ("a civet-like animal hissing and spitting sharply just before it pounces, close", .8, 0, -15, 1),
 "leap": ("a tiny animal's long jump through leaves: a quick push off bark and a soft rush of air", .8, 0, -23, 3),
 "grab": ("small hands clasping a leafy branch, a soft slap and leaves shaking", .6, 0, -22, 3),
 "snatch": ("a tiny quick hand snatching a moth from the air, one soft flutter and a pat", .5, 0, -22, 2),
 "prim_call": ("a tiny primate like a tarsier calling to its group: one thin high two-note chirp, friendly, clear, at night in a forest", .9, 0, -19, 3),
 "dig": ("a small animal's claws digging: one quick scrape and scoop of dry sandy earth, crumbs falling, close, dry", .6, 0, -21, 3),
 "dig_stone": ("small claws scraping uselessly on hard stone, one short scratch, close", .5, 0, -21, 2),
 "dig_wet": ("small paws scooping wet sand, one short wet squelch with trickling water, close", .7, 0, -21, 2),
 "step_sand": ("one tiny soft animal footstep on dry sand, close, dry", .5, 0, -29, 3),
 "drink": ("a small animal lapping water quickly several times, close", 1.6, 0, -20, 2),
 "desert_day": ("a hot dry open plain at noon: light wind over sand, a few sparse insects far away, no birds, steady", 18, 1, -30, 1),
 "desert_night": ("a wide dry riverbed at night: soft cool breeze and a few slow simple insect chirps, no birds, no frogs, steady", 18, 1, -30, 1),
 "dust_storm": ("inside a violent dust storm: roaring wind and sand hissing hard over the ground, steady", 18, 1, -16, 1),
 "storm_far": ("a dust storm heard from inside a small burrow: muffled deep wind roar, steady", 16, 1, -24, 1),
 "flood": ("muddy water gurgling and pouring into a small underground tunnel, rising, close, steady", 16, 1, -19, 1),
 "thunder": ("one heavy clap of thunder rolling away over an open plain", 5, 0, -14, 2),
 "earth_fall": ("wet earth collapsing in a small tunnel, soft heavy thump and crumbs, close", 1.6, 0, -18, 1),
 "protero_voice": ("a large crocodile-like reptile: a long low bubbling growl and hiss, menacing, realistic documentary, no reverb", 2.6, 0, -15, 2),
 "protero_hiss": ("a big crocodile-like reptile drawing in air and hissing, about to strike, close", 1.1, 0, -16, 1),
 "protero_snap": ("the long jaws of a big crocodile snapping shut hard, close", .6, 0, -14, 2),
 "protero_step": ("one heavy footstep of a crocodile-sized reptile on dry sandy ground with claws", .6, 0, -21, 3),
 "protero_snout": ("a big reptile pushing its snout into a hole in the ground, scraping earth and snorting hard, close", 1.8, 0, -17, 2),
 "protero_hurt": ("a crocodile-like reptile grunting and hissing in sudden pain, recoiling", 1.0, 0, -15, 1),
 "kin_call": ("a badger-sized early mammal ancestor calling softly to another: a short rough chirring grunt, friendly", 1.0, 0, -21, 2),
 "step_bark": ("one tiny quick scratch of a squirrel's claws on dry tree bark, close, dry, no voice, no ambience", .5, 0, -27, 3),
 "step_litter": ("one tiny animal footstep in dry fallen leaves, a small crisp rustle, close", .5, 0, -27, 3),
 "step_nest": ("one very soft tiny footstep on dry grass and moss bedding, muffled", .5, 0, -31, 2),
 "jump": ("a small animal springing off a branch: a quick claw scrape and a soft whoosh", .6, 0, -24, 2),
 "land": ("a small light animal landing on a mossy branch, soft thump with claws gripping bark", .6, 0, -21, 2),
 "pickup": ("a small seed plucked quickly from a twig, tiny snap and rustle", .5, 0, -22, 2),
 "store": ("several nuts and seeds dropped on to a pile of nuts inside a hollow tree", 1.0, 0, -20, 2),
 "sniff": ("a mouse-sized animal sniffing the air quickly three times, tiny, close, dry", .9, 0, -24, 2),
 "pup": ("three tiny baby mice squeaking eagerly for food in a nest, close, soft", 1.0, 0, -23, 2),
 "grown": ("a single warm low wooden marimba note with a soft breath of wind, gentle, hopeful", 2.0, 0, -22, 1),
 "quake": ("a massive earthquake: deep sub bass rumble, trees creaking and cracking, branches falling, the ground groaning", 11, 0, -13, 1),
 "sky_fire": ("the whole sky burning: a vast low roaring furnace wind with distant crackling forest fire, steady", 16, 1, -17, 1),
 "ember": ("a tiny red hot stone falling fast through leaves and hissing as it lands", .8, 0, -20, 3),
 "wind_dead": ("a bleak cold wind over an empty burnt landscape, hollow, lonely, no birds, no insects, steady", 16, 1, -26, 1),
 "eat": ("a small rodent gnawing and crunching a seed quickly, close up", 1.6, 0, -20, 2),
 "curl": ("a small animal turning round and settling into dry grass and moss bedding, soft rustle", 1.8, 0, -24, 1),
 "squeal": ("a short high frightened squeak of a small mammal", .6, 0, -18, 2),
 "hiss": ("a big snake's long low warning hiss, close", 1.8, 0, -18, 2),
 "snake_strike": ("a snake striking: sudden sharp hiss and a snap of jaws", .7, 0, -15, 1),
 "raptor_step": ("one footstep of a large bird-like animal on soft forest floor with leaves", .5, 0, -24, 3),
 "raptor_call": ("a feathered predatory dinosaur: a harsh rasping bird-like shriek with a low rattle, natural, no reverb", 1.6, 0, -14, 2),
 "raptor_snap": ("jaws of a large predatory bird snapping shut with a breathy growl", .7, 0, -15, 2),
 "giant_step": ("one enormous heavy dinosaur footstep on earth, deep sub bass thud, twigs cracking, leaves shaking", 1.6, 0, -13, 3),
 "rex_voice": ("a gigantic dinosaur, a deep closed-mouth rumbling boom like a huge crocodile and a distant bittern, very low, realistic documentary", 4.0, 0, -14, 2),
 "trike_voice": ("a huge horned dinosaur, a low resonant grunting bellow like a bison and a rhinoceros, realistic documentary", 3.0, 0, -15, 2),
 "thief_step": ("a heavy badger-sized animal's claws gripping and scraping rough tree bark, one step", .6, 0, -23, 3),
 "thief_sniff": ("a badger-sized animal sniffing hard at a hole, wet snuffling and a low grunt, close", 1.6, 0, -19, 2),
 "thief_growl": ("a badger-like marsupial: a low rough threatening growl like a Tasmanian devil, close, natural", 1.4, 0, -16, 2),
 "thief_snap": ("strong jaws of a badger-sized animal snapping shut with a snarl", .6, 0, -15, 1),
 "thief_yelp": ("a Tasmanian devil like animal yelping and snorting in surprise and pain", .8, 0, -16, 1),
 "bird_cry": ("a large primitive bird of prey: a piercing harsh descending scream, wild, natural, in a forest", 1.3, 0, -14, 2),
 "bird_pass": ("a hawk diving past very close: a fast rushing whoosh of air through feathers and one wing beat", 1.0, 0, -14, 2),
 "edmonto_voice": ("a huge duck-billed dinosaur, a deep hollow resonant honking call like a giant trombone and an elephant, realistic documentary", 3.0, 0, -16, 2),
 "forest_day": ("deep warm humid forest in the morning: soft insects, a few strange distant primitive bird calls, gentle leaves, no human sounds, no songbirds", 20, 1, -27, 1),
 "forest_night": ("deep warm forest at night: crickets, many frogs, distant low hoots, no human sounds", 20, 1, -27, 1),
 "rain": ("steady rain falling on broad leaves high in a forest", 15, 1, -23, 1),
 "den": ("inside a hollow tree: muffled quiet outside forest, faint wood creak, very soft and close", 12, 1, -32, 1),
 "heart": ("a small animal's fast heartbeat, close, deep and soft, steady, very quick", 4, 1, -20, 1),
 "under": ("under water in a warm slow river: a low muffled rumble, soft gurgles, tiny clicks, calm, steady", 18, 1, -25, 1),
 "river": ("a wide slow warm river lapping at mud banks, soft insects hum, a few drips, no birds, no frogs, no people", 20, 1, -26, 1),
 "river_night": ("a still river at night: gentle water lapping, soft distant insect trill, no frogs, no birds, no people", 20, 1, -28, 1),
 "haul": ("a heavy wet fish body dragging itself one short push over soft mud, wet squelch, close", .8, 0, -23, 3),
 "splash": ("a big fish sliding into shallow water, one medium splash", 1.2, 0, -19, 2),
 "dart": ("a fish darting off fast under water: a short muffled whoosh with bubbles", .8, 0, -21, 2),
 "gulp": ("a large fish breaking the surface and gulping air, one wet breath, close", 1.0, 0, -20, 2),
 "surface": ("water softly parting and dripping as something small lifts its head out", .8, 0, -26, 2),
 "dip": ("something slipping under water quietly, a soft plop with a few bubbles", .7, 0, -25, 2),
 "snap": ("small fish jaws snapping shut under water, a quick muffled click", .5, 0, -22, 2),
 "snap_fish": ("jaws snapping shut on a small fish under water, muffled crunch and a flutter of bubbles", .7, 0, -18, 2),
 "crunch": ("something crunching a crisp beetle in its mouth, wet, close", .8, 0, -20, 2),
 "feel": ("a soft low pulse travelling through water, deep, round, gentle, like a slow sonar without a beep", 1.6, 0, -23, 1),
 "eggs": ("many tiny soft wet bubbles settling on river weed under water, gentle", 5, 0, -25, 1),
 "hyneria_near": ("a deep ominous swell of water as something enormous turns under water, very low, no music", 2.4, 0, -15, 1),
 "hyneria_draw": ("a giant fish drawing back under water: a tight rising muffled rush and a low creak", .8, 0, -15, 1),
 "hyneria_strike": ("a giant fish striking under water: a violent muffled surge and huge jaws clapping shut", 1.0, 0, -12, 2),
 "hyneria_bite": ("a heavy muffled bite under water with a thud, a burst of bubbles", .9, 0, -12, 1),
 "hyneria_far": ("a very low distant groan and slow tail sweep of an enormous fish far away under water", 3.5, 0, -20, 2),
 "wind": ("soft wind through high tree tops, steady", 14, 1, -26, 1),
}
def main():
    key = os.environ.get("ELEVENLABS_API_KEY")
    if not key: sys.exit("ELEVENLABS_API_KEY is not set")
    os.makedirs(OUT, exist_ok=True); man = json.load(open(MAN)) if os.path.exists(MAN) else {}; jobs = []
    for n, (p, sec, loop, lu, k) in S.items():
        for i in range(k):
            f = n + ("" if i == 0 else f"_{i+1}"); h = hashlib.sha1(json.dumps([p, sec, loop, lu, i]).encode()).hexdigest()[:12]
            if man.get(f) != h or not os.path.exists(os.path.join(OUT, f + ".ogg")): jobs.append((f, h, p, sec, loop, lu))
    def one(j):
        f, h, p, sec, loop, lu = j; b = json.dumps({"text": p, "duration_seconds": max(.5, sec), "loop": bool(loop), "prompt_influence": .5, "model_id": "eleven_text_to_sound_v2"}).encode()
        for t in range(3):
            try:
                r = urllib.request.Request("https://api.elevenlabs.io/v1/sound-generation", b, {"xi-api-key": key, "Content-Type": "application/json"}); d = urllib.request.urlopen(r, timeout=180).read(); break
            except urllib.error.HTTPError as e:
                if t == 2: return f"FAIL {f} {e.code}"
            except Exception as e:
                if t == 2: return f"FAIL {f} {type(e).__name__}"
        tmp = os.path.join(tempfile.gettempdir(), "ps_" + f + ".mp3"); open(tmp, "wb").write(d)
        # short sounds lose the silence in front; loops are left whole so that they still join up
        # mean loudness to the target with a limiter: loudnorm needs 3 s and pumps on short sounds
        fl = "" if loop else "silenceremove=start_periods=1:start_threshold=-45dB,"
        def measure(fl): return subprocess.run(["ffmpeg", "-hide_banner", "-i", tmp, "-af", fl + "volumedetect", "-f", "null", "-"], capture_output=True, text=True).stderr
        q = measure(fl)
        if "mean_volume:" not in q: fl = ""; q = measure(fl)   # a very soft sound: keep it whole
        if "mean_volume:" not in q: return f"FAIL {f} silent"
        mean = float(q.split("mean_volume:")[1].split("dB")[0]); g = lu - mean
        r = subprocess.run(["ffmpeg", "-hide_banner", "-loglevel", "error", "-y", "-i", tmp, "-af", f"{fl}volume={g:.1f}dB,alimiter=limit=0.9:level=0", "-ac", "1" if not loop else "2", "-c:a", "libvorbis", "-q:a", "5", os.path.join(OUT, f + ".ogg")], capture_output=True, text=True); os.remove(tmp)
        if r.returncode: return f"FAIL {f} ffmpeg"
        man[f] = h; return f"ok {f} gain {g:.0f}"
    with ThreadPoolExecutor(3) as ex:
        for m in ex.map(one, jobs): print(m, flush=True); json.dump(man, open(MAN, "w"), indent=1)
    json.dump(man, open(MAN, "w"), indent=1)
main()
