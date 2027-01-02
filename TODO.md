# Active plan: Primal Legacy

## Round 33 (version 0.33.0): what Dan found in 0.32.0 (2027-01-02)
Dan played the early ape in VR (Quest 3, runs smoothly, text readable) and on the screen.
- VR showed no gauges and half a menu: on a 4K screen only the top left part of the page reached the headset. The page is now as big as the window (`Core/Vr.cs`). ALWAYS test VR at 3840x2160 too (`local/vr/any.sh ... 3840 2160`).
- Dan hates vignettes: none anywhere, and no comfort settings unless switched on (new keys vrTurnSteps, vrDarkRing).
- Messages (`Core/Words.cs`, `Game/Messages.cs`): stay until read, close with the right stick (Tab), cards wait for A, and everything can be read again on the pause page (X, E). Test: `-words <dir> [-wordsIn Ape,Rex]`.
- Climbing: pushing at a trunk from the ground goes up it in every climbing chapter (`Climber.Trunk`, `Ape.Foot`); nobody goes through wood (`Ape.Clear`); a limb no longer turns under you, because the feet land exactly where the step goes (`Exact`); no fall where two limbs touch (`Climber.Hold`); pressing A a moment after the mark is gone still steps over (`Ape.Keep`).
- Tests: `-feet` with any climbing chapter (trunks and limbs, before and now), `-chapter ape -part foot|steady|trees [-compare] [-falls]`.
- Early ape: fruit bigger, ripe red, the nearest one you need is always marked; clearer goals.

## Round 32 (version 0.32.0): VR, first version (2027-01-01)
Dan has a Quest 3 and streams from the PC (Virtual Desktop). Tested ONLY with Unity's pretend headset, never in a real one.
- On the title page Start (key V) goes into the headset and back; it never starts by itself. Everything is in `Core/Vr.cs` (`VrPageStart`, `VrPageEnd`, `Resources/Vr/`). The chapters know nothing of it: their camera is where the head is, and looking with the head turns the animal. The text and bars that `Paint` draws go onto a sheet in front of the eyes.
- Pause page in VR: press the left stick (turn in steps or smoothly), left grip (dark ring while moving), right grip (this direction is straight ahead). Kept in PlayerPrefs.
- Speed: 78 pictures a second or more in every chapter on a GTX 1660 Ti (shorter shadows, no contact shade, about 1.75 million pixels for each eye).
- Builds: `VrSetup.Mock` = with the pretend headset, only into `Builds/Mock`, NEVER release it; afterwards `VrSetup.Real` switches it off again. Tests: `-vrMock`, `-vrTurn <dir> [-vrIn Title,Cell,...]`, `-vrTwice <dir>`. Never connect a test to a real headset (`XR_RUNTIME_JSON` to a file that does not exist).
- Known: one `renderPassIndex` line in the log when a chapter loads in the pretend headset; the picture is right.
- To ask Dan: comfort, size of the text, speed, whether Touch buttons and gamepad both work.
- Promo: two shots again (`S_stalked` in `FilmSea.cs`, `S_lunge` in `FilmHost.cs`, forelegs `FilmClaws.cs`).

## Round 31 (version 0.31.0): nine new songs (2027-01-01)
Dan made them so that the music varies. `SourceArt/Music` (not in git) -> `Tools/make_music.py <names>` -> `Resources/Music`; the table is in `Core/Music.cs`.
- T. rex, owl, glider, coal swamp, last river and first fish have their own; mammoth and lion: Ice Age; megalodon and Basilosaurus: Deep Hunters; fire keeper and cave painter: Humans ("Early Humans" stays with the upright ape and the cat).
- `SourceArt/Music/promo_documentary.mp3` is only for the promo film.
- Promo film: 17 shots filmed (1920x1080, effects, no music) and given to the project files as `promo_NN_name.mp4`. Film code: `Scripts/Film/`, built only by `GameRig.Film` (never in the normal game build).

## Round 30 (version 0.30.0): the glider chapter (2027-01-01)
Dan: "I really want all three of these things. The glider, Megaladon and VR." He made the pictures: Maiopatagium, Anchiornis, Yi qi, Darwinopterus. Tested by the test player from beginning to end, never played by hand.
- China, 160 million years ago, above the burrow digger on the chapter page. Five parts (`GlideRules.D.step` 0-4): three glides behind your mother; six soft cones in trees that Yi qi guards (it pushes you off, nobody is hurt); away from Anchiornis, which climbs well but glides badly; across a lake over dead trees under Darwinopterus; a year later, with your young on your back, ahead of the hot ash to the cliff and one long glide into the green valley. Ending: the slab with the skeleton and the dark film of skin. Losing restarts only that part.
- 1 unit = 10 cm. You are `Player/Glider.cs` (a `Climber`): on bark the head turns freely, in the air you fly where you look, a trunk near the line of flight draws you a little, and the ring shows where the flight ends. Code: `World/GlideLand, GlideBody, Flutter, Soar` (mother, young), `Percher` (Anchiornis, Yi qi), `Ptero, GlideAir`, `Game/GlideRules, GlideHud, GlideCheck`, `Editor/GlideBuilder.cs` (`WorldBuilder.GlideMake` everything, `GlideAgain` without forest and ground). Leaves: `Tools/make_jurassic_leaves.py`.
- Test: `-chapter glide`, `-part views|photo|fly|mother|cones|hunt|lake|ash|end|clumsy|whole`. `whole` must run alone. About three to four minutes.
- To watch when Dan plays: whether aiming with the ring feels good on a controller, whether Yi qi is a nuisance, whether the ash gives enough time.
- Next: VR for the Quest 3, streamed from the PC.

## Round 29 (version 0.29.0): the megalodon chapter (2027-01-01)
Dan: "I really want all three of these things. The glider, Megaladon and VR. Do the two new levels first". He made four pictures: megalodon, Piscobalaena, Livyatan, Piscophoca. Tested by the test player from beginning to end, never played by hand.
- Peru, 9 million years ago, on the way back to the sea after the Basilosaurus. Seven parts (`MegaRules.D.step` 0-6): newborn in a bay, feel two rays under the sand; three more while a big shark hunts you, with clefts to hide in; grown, take two seals when they have to breathe; follow a smell; strike a small whale from far below and leap; eat while Livyatan rams and has to breathe; back to the bay, where your own young are born. Ending: a tooth sinks, and lies in the desert. Losing restarts only that part.
- 1 unit = 10 cm. You are `Player/Fluke.cs` with `shark` (no breath, tail from side to side). Code: `World/MegaLand, Stinger` (rays), `Prowl` (big shark), `Seal, Baleen` (small whales), `Levi, Scent`, `Game/MegaRules, MegaHud, MegaCheck`, `Editor/MegaBuilder.cs` (`WorldBuilder.MegaMake` everything, `MegaAgain` without sea floor and rocks).
- Test: `-chapter mega`, `-part views|photo|rays|hide|seals|smell|strike|levi|end|whole`. `whole` must run alone. About five and a half minutes.
- To watch when Dan plays: whether the strike from below is clear, whether the clicks are enough warning of Livyatan.
- Next: the glider of the Jurassic (pictures are here), then VR for the Quest 3.

## Round 28 (version 0.28.0): the Cambrian chapter (2027-01-01)
Dan made four pictures: Haikouichthys, Innovatiocaris, Eoredlichia, Hallucigenia. Tested by the test player from beginning to end, never played by hand.
- The sea at Chengjiang (China) 518 million years ago, between the cell and the walking fish; the cell chapter now leads into it. Five parts (`DawnRules.D.step`): eat with the others; hide from the hunter between sponges and cross from thicket to thicket; follow a trilobite in its cloud of mud; let the hunter strike into the spines of Hallucigenia three times; swim up and away from a mud slide. Ending: the fossil in the yellow stone. Losing restarts only that part.
- 1 unit = 5 mm. Code: `Player/Fry.cs` (you), `World/DawnLand, Claw` (hunter), `Flaps, Stilts, Plough, Specks, Mates, DawnAir, Drift`, `Game/DawnRules, DawnHud, DawnCheck`, `Editor/DawnBuilder.cs` (`WorldBuilder.DawnMake` everything, `DawnAgain` without sponges and ground).
- The Hallucigenia picture had eight pairs of spines, the real animal seven: one pair was removed before modelling (`SourceArt/Images/c_hallucigenia_seven.png`).
- Sponges, bags, comb jellies and lamp shells are made by code, textures by `Tools/make_sponge.py`, the fossil picture by `Tools/make_fossil.py` (our own drawing, not a real find).
- Test: `-chapter dawn`, `-part views|photo|feed|hide|mud|spines|slide|end|clumsy|whole`. `whole` must run alone. Under four minutes.
- To watch when Dan plays: whether waiting beside the spines is clear, whether the hiding part is too easy.
- Later list: Jurassic glider, Megalodon seas, VR.

## Round 27 (version 0.27.0): the gorgonopsian chapter (2027-01-01)
Dan made four pictures: Inostrancevia africana, Daptocephalus, Pareiasaurus, Moschorhinus. Tested by the test player from beginning to end, never played by hand.
- South Africa 252 million years ago, just before the burrower chapter. Five parts (`GorgonRules.D.step`): creep up to the herd, one bite, back away from the tusks and follow the blood; eat and keep two Moschorhinus away (snap, growl); cross the hot river bed from shade to shade, past a pool of rotten water; drink beside the Pareiasaurus while its head is down; find the other one of your kind in the dust storm, with trees falling. Ending: both lie under the bank, and a Thrinaxodon comes out of its burrow. Losing restarts only that part.
- Code: `World/GorgonLand, Beaks, Beak, Robber, Shield, GorgonAir, Topple`, `Game/GorgonRules, GorgonHud, GorgonCheck`, `Editor/GorgonBuilder.cs` (`WorldBuilder.GorgonMake` everything, `GorgonAgain` without trees and ground). You are `Player/Prowler.cs`.
- Plants: no flowering plants or grass then. Own leaves from `Tools/make_gondwana_leaves.py`: Glossopteris, horsetails. `Bed.shader` has `_Steep` for steep banks.
- `Animal.jawRest`: how far a jaw hangs open at rest (sabre teeth need room).
- Test: `-chapter gorgon`, `-part views|photo|hunt|keep|heat|water|storm|end|clumsy|whole`. `whole` must run alone. About four minutes.
- To watch when Dan plays: whether backing off after the bite is clear, whether the water part is too easy.
- Next: the Cambrian chapter (pictures are here). Later list: Jurassic glider, Megalodon seas, VR.

## Round 26 (version 0.26.0): polish of the six newest chapters (2027-01-01)
Dan: "after this update lets keep adding". While the next chapters wait for pictures: pacing, fairness and rough spots of T. rex, coal swamp, owl, Basilosaurus, mammoth and cave lion. Tested by the test player, never played by hand.
- Owl, second night: two meals instead of three, and a new part. One of the young falls out of the nest (`OwlYoung.M`), you find it by its call, it hops to the tree and climbs home while the Vulpavus climbs after it (`OwlRaider.after`). Losing it costs nothing: it flutters down and tries again, and after two slips nobody follows it. The Vulpavus needs 2 strikes instead of 3, twice.
- Basilosaurus: big fish tire when chased (`GiantFish.tired`). The test player needed 118 s for three fish before, 22 s now.
- Out of the trees: `Bark` now also in `Heavy` (all big animals of T. rex, mammoth and cave lion), in `Cub` and for the swamp hunters while they swim freely; elephants also feel branches at the height of the head (they stood in an acacia for 7.5 s of a run, now never).
- Test: `-chapter owl -part raid,fallen`, `-clip` in every chapter.
- Left: swamp hunters still touch fallen trunks at times (up to 1.8 s), the mammoth calf a pine for a moment.
- Cave lion, den: the test player got stuck behind the den when a cub lay in the innermost heap; it now walks round to the open side. The rocks were not changed.
- To watch when Dan plays: whether finding the young one by ear is clear, whether the climb gives enough time.
- Next: Dan's notes first. Later list: gorgonopsian, Cambrian, Jurassic glider, Megalodon seas, VR.

## Round 25 (version 0.25.0): the cave lion chapter (2027-01-01)
Dan: "after this update lets keep adding". Tested by the test player from beginning to end, never played by hand.
- The painted valley once more, as a lioness with two cubs and a sister. Five parts (`LionRules.D.step`): your sister drives the horses to you and you leap from hiding; four people with spears come for the meat (drive each away from behind while he looks at your sister; two come back once); snow has buried the den (call, listen, dig both cubs out, carry one to a new den); the ring of mammoths at dusk, the same as in the mammoth chapter (go in and roar when the old one looks at your sister); the trail of the young one in the storm, until its mother comes. Ending: the cubs in the morning, and the lions on the cave wall. Losing restarts only that part.
- Code: `World/Huntmate.cs` (the sister), `Bulwark.cs` (mammoths seen by lions), `Takers.cs` (the people), `Snowslide.cs`, `Game/LionRules/LionHud/LionCheck`; you are `Player/Prowler.cs` with another size (`stand`, `ahead`, `step`); `Horses.pale/shy/Drive`; `Editor/LionBuilder.cs` (`WorldBuilder.LionMake`: opens the Ice scene, saves `Lion.unity`). After a change to the Ice scene run `LionMake` again.
- Prides: not settled. The guide gives both views; the sister is our choice, and the last page says so.
- Test: `-chapter lion`, `-part views|photo|hunt|people|den|ring|trail|end|clumsy|whole`. `whole` must run alone.
- To watch when Dan plays: whether lying low as the signal for the sister is clear, whether green and red marks are understood, whether the old mother is too quick.
- Next: Dan's notes first. Later list: gorgonopsian, Cambrian, Jurassic glider, Megalodon seas, VR.

## Round 24 (version 0.24.0): the mammoth chapter (2027-01-01)
Dan: "after this update lets keep adding". Tested by the test player from beginning to end, never played by hand.
- The painted cave's valley from the mammoth's side. Six parts (`TuskRules.D.step`): clear the snow at two places and eat, pull the calf out of the river (4 pulls, each when it kicks), keep two cave lions from the calf at dusk, find the lost young one in a snowstorm by calling and go behind the rocks, drive five hunters away, through the stone arch. Ending: somebody without a spear watches, and draws you on the cave wall. Losing restarts only that part.
- Code: `Player/Matriarch.cs` (you), `Player/TuskHead.cs` (own head, tusks, trunk), `World/Herdmate.cs`, `Calf.cs`, `SnowLion.cs`, `Spearmen.cs`, `SnowPatch.cs`, `Trunk.cs`, `Game/TuskRules/TuskHud/TuskCheck`; `Editor/TuskBuilder.cs` (`WorldBuilder.MammothMake`: opens the Ice scene, swaps the living things, saves `Mammoth.unity`). After a change to the Ice scene run `MammothMake` again.
- Skinned meshes: never copy over an old asset (`Keepmesh`), delete it first, or the animal is invisible in the build.
- Test: `-chapter mammoth`, `-part views|photo|snow|ice|lions|storm|people|end|clumsy|whole`. `whole` must run alone.
- To watch when Dan plays: whether the pull in time with the kicks is clear, whether two lions are too much, whether the hunters are too easy.
- Next: Dan's notes first. Later list: gorgonopsian, cave lion, Cambrian, Jurassic glider, Megalodon seas, VR.

## Round 23 (version 0.23.0): the Basilosaurus chapter (2027-01-01)
Dan: "after this update lets keep adding". Tested by the test player from beginning to end (under 5 minutes), never played by hand.
- The whale chapter's sea from the giant's side. Seven parts (`GiantRules.D.step`): swim to the rocks, catch 3 big fish (Pycnodus), give milk, hunt the Dorudon family and carry the young one away, drive off a bigger Basilosaurus (3 bites in the side), fetch the calf out of the lagoon past the family, out to the deep. Ending in the Valley of the Whales. Losing restarts only that part.
- Code: `Scripts/Game/GiantPod` (the family: alert, flight, ramming), `GiantRival`, `GiantFish`, `GiantRules/GiantHud/GiantCheck`; you are `Player/Fluke.cs` with `heavy` > 0 (slow turns); `Editor/GiantBuilder.cs` (`WorldBuilder.GiantMake`: opens the Sea scene, swaps the animals, lays out the skeletons, saves `Giant.unity`). After a change to the Sea scene run `GiantMake` again. Fish skin: `Tools/make_deepfish.py`.
- Seen from below (more than 42 units under them) the family hardly notices you; noise counts most.
- Test: `-chapter giant`, `-part views|photo|start|fish|hunt|rival|lagoon|end|whole`. `end` must stay last; `whole` must run alone.
- To watch when Dan plays: whether the slow turning feels heavy or only sluggish, whether the fight is clear, whether the chapter is too short.
- Next: Dan's notes first. Later list: gorgonopsian, mammoth, cave lion, Cambrian, Jurassic glider, Megalodon seas, VR.

## Round 22 (version 0.22.0): the owl chapter (2026-12-31)
Dan: "after this update lets keep adding". Tested by the test player from beginning to end (under 3 minutes), never played by hand.
- You are Primoptynx, 55 million years ago. Three nights (`OwlRules.D.step`): fly to the glade, listen, feed the young 3 times; in the rain drive a Vulpavus from the nest tree; drive another owl away, lead a young one over three branches, show it a catch, watch its first one.
- Code: `Flier.cs` (you), `OwlBody` (every owl), `OwlPrey`, `OwlRaider`, `OwlRival`, `OwlYoung`, `OwlAir`, `OwlLand`, `OwlRules/OwlHud/OwlCheck` in `Scripts/Game`; `Editor/OwlBuilder.cs` (`WorldBuilder.OwlMake` whole, `OwlAgain` only the living), `OwlRig.cs`. Leaves near the eye thin out: global `_PsClear` in `Leaf.shader`, back to 0 in `Chapters.Open`.
- Noise: beating wings is heard 13 m away, gliding hardly, faster than 100 units a second the air rushes and is heard.
- Test: `-chapter owl`, `-part photo|views|feet|fly|hunt|raid|rival|young|end|whole`. `end` must stay last; `whole` must run alone.
- Frame rate was 60 on an idle graphics card; the last runs shared the card with another program (19 to 34), so measure again.
- To watch when Dan plays: steering with the stick, whether listening is clear, whether the chapter is too short.
- Next: Dan's notes first. Later list: Basilosaurus, mammoth, cave lion, Cambrian, end of the Permian, Jurassic glider, Megalodon seas, VR.

## Round 21 (version 0.21.0): animals out of the trees, who you are, and the animal guide (2026-12-31)
Dan: "The mother is clipped through the tree", "some sort of indication on the pause screen telling me the animal", and a reference about the animals that keeps what is known apart from what is guessed.
- `World/Bark.cs`: walking animals keep their whole body (head, chest, hips) out of trunks. `Game/ClipWatch.cs` (`-clip`) measures it in any chapter; `-nobark` shows the old behaviour. Stream: 28 walks, 2 through a tree before, 0 now.
- `Paint.Who`: every pause screen names the animal, its time and its chapter (texts from `Title.Pages`).
- `Game/Guide.cs`: the animal guide, opened with X on the chapter page and Y on any pause screen. Texts in `Resources/guide.json`, pictures made by `Tools/make_guide.py <animals.json>`; the source of every single line is in `Docs/guide-sources.md`. Change a text only together with its source.
- Thirteen statements in the closing pages corrected after the research.
- Found by the run through all chapters and fixed: horses, elephants, little horses (`Horse`, `Herd`) and the swamp hunters kept out of trees; `Scurrier` lifts you out if you ever sink into the ground (counted in `Dug`); the long hunt marks the animal, not the herd; `GUI.depth` must be set on every event, or the pause screen covers the guide.
- Test: `-title -guide` (a picture of every page), `-pausepic` in any chapter.

## Round 20 (version 0.20.0): the coal swamps, one of the first reptiles (2026-12-31)
Dan: "those sound good" (T. rex first, then the coal swamps) and four pictures. Tested by the test player from beginning to end, never played by hand.
- You are Hylonomus, 20 cm long. Six parts (`SwampRules.D.step`): eat 7 insects, cross the fallen trunks, flee up a tree from a taken stump, ride an Arthropleura over the lagoon, climb the hill, line the hollow with 3 dry leaves, lay the eggs and bite the hunter's nose 5 times. Caught once costs only the tail (grows back after 3 insects); losing restarts only that part. Ending at the cliff of Joggins.
- Code: `Player/Scurrier.cs`, `HyloSnout.cs`, `LooseTail.cs`; `World/SwampLand.cs`, `Newt.cs` (the hunter Dendrerpeton, only one at a time comes for you), `Griffin.cs`, `Manylegs.cs` (the giant), `Morsel.cs`, `SwampAir.cs`; `Game/SwampRules/SwampHud/SwampCheck`; `Editor/SwampBuilder.cs` (`WorldBuilder.SwampMake` whole, `SwampAgain` only the living), `SwampRig.cs`.
- Test: `-chapter swamp` (all parts), `-part photo|views|eat|logs|escape|ride|hill|clumsy|nest|end|whole`. `end` ends the story, so it must stay last.
- Guesses, said so in the summary: tail dropping (shown only for a reptile about 30 million years younger), eggs in a stump, the ride. Whether the animals lived in the stumps or fell in is still argued about.
- To watch when Dan plays: whether it is too short (the test player needs under 4 minutes), jumping the gaps with a controller, the ride with hunters from both sides.
- Next: Dan's notes from playing. Later list: owl, Basilosaurus, mammoth, cave lion, Cambrian, end of the Permian, Jurassic glider, Megalodon seas, VR.

## Round 19 (version 0.19.0): the T. rex chapter (2026-12-31)
Dan: "those sound good" to playing as other animals; T. rex first, then the coal swamps. Tested by the test player from beginning to end, never played by hand.
- One day, five parts (`RexRules.D.step`): bring down a duck-bill, eat, keep the kill from another T. rex, drive the old Triceratops from the water, drink under the new star. Losing restarts only that part.
- Code: `Player/Tyrant.cs`, `RexSnout.cs`; `World/Heavy.cs` (shared by all big animals), `Duckbill(s)`, `Youngster`, `Rival`, `Threehorn`, `RexLand`; `Game/RexRules/RexHud/RexCheck`; `Editor/RexBuilder.cs` (`WorldBuilder.RexMake` whole, `RexAgain` only the living), `RexRig.cs`. 1 unit = 30 cm here (`Paint.PerMetre`).
- Test: `-chapter rex` (all parts), `-part views|whole|hunt|rival|bull|end|clumsy`.
- To watch when Dan plays: step aside timing with a real controller, whether the hunt without the young one is too easy, whether the chapter is too short (the test player needs 4 minutes).
- Next: the coal swamps. Dan's four pictures arrived 2026-12-31 and are modelled (`SourceArt/Meshy/c_hylonomus, c_arthropleura, c_griffinfly, c_dendrerpeton`); the griffinfly was modelled without wings (`c_griffinfly_clean.png`), the wings are to be cut from `c_griffinfly.png` as see-through cards.

## Round 18 (version 0.18.0): the page for choosing a chapter (2026-12-31)
Dan: "The ui to select the chapters is cool but seems a little clunky and not very intuitive." He likes the look: the poster stays.
- `Game/Title.cs` new: one path of round pictures that splits (people above, sea below, the cat from the ape's valley), plain names, tick = finished, yellow dot = begun, a card that never moves, Continue (Y / Q) for the last game or the next chapter after a finished one. Right goes through all in `Line`, left leads back along the path, up and down change the row. Mouse: click chooses, a second click or the button plays.
- Music volume on this page is LB / RB or - / + (up and down choose now); its bar was hidden behind the poster until now.
- Test: `-title -saves` (sample progress) and `-title` (new player).

## Round 17 (version 0.17.0): polish, the rest of the chapters (2026-12-31)
- `Paint.GoalLine`: every chapter keeps its goal on the screen, on a soft dark shade.
- Real bug from 0.16.0: `Climber.AtEnd` could hold you for good on rough bark (the end was felt only every other frame, so its 0.6 s never ran out). Now the time counts as long as you push at the same place. `CanopyCheck` part `walks -n 500` and `Check` part `limbs` count walks that stand still: 0. `Climber.Tracing` says why the feet stopped.
- Ambulocetus: full grown at 18 (was 24), the crocodile gives way at 8, the bull at 14; `Lurker.Notice` ignored lying still at the edge of the bank (`EstuaryCheck` part `still`).
- Valley: the evening comes quickly at the sleeping tree. Early ape: `ApeCheck` part `climbs`, 47 of 48 climbs through whole trees arrive.
- Ice Age: a mammoth warns on screen on any day, not only during the hunt. In `IceCheck` the part `paint` ends the story, so it must stay last.
- Next: Dan's notes from playing, then VR.

## Round 16 (version 0.16.0): polish, Dan's first notes from playing (2026-12-31)
Dan: the forest is long and repetitive, no visible end of winter, falls from great heights, walks round to the underside at the end of a branch, "losing control" (thought it was the stomping); treetops: "I kept getting twisted around".
- Cause of the twisting and the loss of control: limbs are round, a little off line and you slid round the side, and view and steering turned with you. Measured with `Check` part `limbs` (forest: view tipped on 23 of 36 limbs, now 1) and `CanopyCheck` part `limbs` (24 of 60, now 2). The giants only shake view and pad; both made weaker.
- `Player/Climber.cs`: `FeelLimb` (direction of the limb from the bark under the feet), `Balance` (pulls to the top, over the shoulder only when you keep pushing, never underneath), `AtEnd` (stop at a limb's end, 0.6 s of pushing goes round), `Landing`/`Path` (the jump that lands on bark, nearest to the one asked for; the ring in the HUD; in the air it follows exactly that way). `Climber.Steady = false` switches it all off for comparing. The ape has its own ways and does not use this.
- Forest: 8 days instead of 12 (`SeasonDays` 2), 10 minutes per day instead of 14, `EnoughToday` (sleep early), `SleepsToSpring`, `Goal` and `Ahead` on the screen, old saves mapped by `Survival.Eight`.
- Fire nights of Homo erectus and the Ice Age hurry on while no cat is there. Early ape: 213 ways through forks, longest stop 0.7 s (`ApeCheck` part `forks`).
- Next: the known rough spots of the other chapters ("To watch when Dan plays" below), then VR.

## Round 15 (released 2026-12-26, version 0.15.0): the painted cave, modern humans in the ice age
Built and tested by the test player from beginning to end (`-chapter ice -new -part whole`, about 13 minutes, no deaths), never played by hand.
- Code: `Game/IceRules.cs` (story, steps 0 to 9), `Game/IceHud.cs`, `Game/Fang.cs` (now for both night cats, through `INight`), `World/IceLand.cs`, `IceAir.cs`, `IceHand.cs`, `Spears.cs`, `Marked.cs`, `Tusker.cs` (the mammoth), `Shaders/Pigment.shader` (drawings), tests `Game/IceCheck.cs`; built by `Editor/IceBuilder.cs` and `IceRig.cs` (`WorldBuilder.IceMake`, `IceAgain`).
- To watch when Dan plays: aiming the spear with a controller, whether the cold is too hard or too easy, the mammoth (the test player was hit twice), drawing with the stick, brightness of the snow by day.
- Test lesson: a part of a check that switches something off must switch it on again (ValleyCheck, "caught" left the group off, and the last walk then failed only in the full run).
- Next: feedback from Dan first. Later list: VR; reindeer, woolly rhinoceros, cave bear and a wild horse from Dan's pictures.
The last chapter of the path to people, and the end of the whole family tree.
- Place: the Ardeche in France, about 36,000 years ago, below the natural stone arch (Pont d'Arc) and the cave of Chauvet. Cold steppe with thin Scots pine, a river with ice, cliffs of pale limestone, snow.
- New to play: 1. COLD. A warmth bar; wind, snow and wet feet take it, fire, the camp and the lee of rocks give it back. Always announced. 2. You can MAKE fire now, anywhere there is wood: strike sparks into tinder, then blow (the pay-off for the Homo erectus chapter). 3. THE SPEAR: hold to aim, let go to throw, pick it up again. 4. THE CAVE: a torch, the dark, and painting.
- Story: morning in the snow, the fire is out, make a new one; learn to throw; hunt a horse with the group; a snowstorm on the way home (follow the cliff, light fires in the lee); a cave lion at the camp by night; the mammoth, together (it warns, charges, turns; dodge, throw at its side, the others throw too); then into the cave with a torch and charcoal: paint the animals. The pictures that appear are the animals of all earlier chapters, and the last one is your own hand.
- Fair: cold is slow and warns twice; the lion always growls before it leaps and fears fire and the group; the mammoth stamps before it charges; a spear is never lost for good; death costs a little time.
- Models: Ice Age human, mammoth, cave lion (Dan's pictures). Horses: the three-toed horse, paler, stands in for the wild horse. To ask Dan for later: reindeer, woolly rhinoceros, cave bear, a wild horse.
- Evidence: archeologie.culture.gouv.fr/chauvet/en/environment, /climate-and-flora and /fauna (steppe, thin pine forest, +15 in summer, -20 in winter; horses, reindeer, bison, mammoths, lions); a flint point in a mammoth rib from Krakow, 25,000 years old (livescience.com/64540-ice-age-hunters-spear-mammoth.html), so the mammoth hunt is later evidence used earlier; a lion killed with a spear 48,000 years ago by Neanderthals (nature.com/articles/s41598-023-42764-0); clothes sewn through holes made with an awl, 39,600 years ago, eyed needles in Europe only from about 26,000 (archaeology.org/issues/september-october-2024/artifacts/paleolithic-eyed-needles). No spear-thrower: too early.

## Round 14 (released 2026-12-26, version 0.14.0): Homo erectus, the keeper of the fire
Built and tested by the test player from beginning to end (`-chapter lake -new -part whole`, 10 to 12 minutes, no deaths), never played by hand.
- Code: `Game/LakeRules.cs` (story, steps 0 to 13), `Game/LakeHud.cs`, `Game/Fang.cs` (the night cat), `World/Blaze.cs` + `Shaders/Flame.shader` (fire), `World/LakeAir.cs`, `World/LakeHand.cs`, `World/LongRunner.cs` (the antelope you follow), tests `Game/LakeCheck.cs`; built by `Editor/LakeBuilder.cs` and `LakeRig.cs` (`WorldBuilder.LakeMake`, `LakeAgain`).
- Dan's pictures 11 to 14 are in: horse, antelope, Theropithecus, elephant. Horses, monkeys and elephants also live in the valley now, on both sides.
- To watch when Dan plays: the timing of the strikes when making the hand axe, whether the night with the cat is too easy, whether the run after the antelope is too long, slow moments in steps 4 to 10 (slowest 1% about 30 pictures a second at 1280x720).
- Gifts for the next chapter: fires and torches burn longer, weapons hit harder, longer running.
- Next: modern humans in the ice age (mammoth and cave lion pictures are here). Later list: VR.
- Place: a lake below a volcano in the Rift Valley, about 1 million years ago (after Olorgesailie, Kenya: thousands of hand axes, elephants, giant baboons). Tall, long legs, sweats, runs far.
- What is new to play: 1. FIRE. Found burning after lightning, carried home as a torch, fed with wood, kept alive through the night and the rain. It lights the dark, keeps the cats off and cooks. 2. STONE. Strike flakes off a stone at the right spot and the right moment, the hand axe is better the better you strike; it cuts meat and wood. 3. THE LONG RUN. Animals are faster but overheat. Follow tracks at a steady pace, keep them moving, do not let them rest in the shade, drink before you go.
- Story: morning at the lake with the group; make the hand axe; the storm and the burning tree; carry the fire home; first night, eyes round the fire; the long run; share the meat; the fire goes out in the rain and has to be fetched again; the walk out of the valley with the torch. Gift for modern humans.
- Fair: every danger is announced; fire always wins against the cats; if the fire dies there is always a way to get it back; death costs a little time, never the tools.
- Evidence: burnt bone and ash in Wonderwerk Cave, South Africa, about 1 million years old (Berna and others 2012). Older traces (Koobi Fora, 1.5 million) are disputed. Running prey down is an idea of Bramble and Lieberman (2004), seen in peoples of recent times, disputed for Homo erectus. The sewn leather clothes in the picture are a liberty: sewing is much younger. Say so on the last page.
- Models: homo_erectus (picture is here). Antelope: picture 12. Night hunter: Dinofelis is there.

## Round 13 (released 2026-12-26, version 0.13.0): the early ape
Built and tested by the test player from beginning to end (`-chapter ape -new -part story`), never played by hand.
- Code: `Player/Ape.cs` (hands on the triggers), `World/Limber.cs` (branches that bend and break), `World/Woods.cs`, `World/Cousins.cs` (the group), `Game/ApeRules.cs`, `Game/Hyain.cs`, `Game/BigEagle.cs`, tests `Game/ApeCheck.cs`; built by `Editor/ApeBuilder.cs` and `ApeRig.cs`.
- The gifts work in the Australopithecus chapter: fewer digs and a fourth stone, longer reach, faster climbing (`-apeGift 0..2` for tests).
- To watch when Dan plays: is holding, letting go and swinging easy with a controller; forks where a limb meets the trunk can still hold you up for a few seconds; the hunter is mostly seen through ferns; dry branches rarely break on the way through the ash.
- Next: Homo erectus, then modern humans. Later list: VR.
Dan's order (2026-12-26): the early ape comes after the valley. Pictures from Dan: Ekembo, Hyainailouros.
- Place: Rusinga Island, Kenya, about 18 million years ago: thick, many-storeyed forest with a dry season, at the foot of a volcano. Ekembo was about as heavy as a baboon, had no tail, and climbed on all fours along the branches with strong gripping hands.
- **What is new against the treetops chapter:** you are heavy. No leaps through the thin twigs: thin branches bend, creak and break. You climb with your hands: left trigger = left hand, right trigger = right hand. Hold on, reach, pull; hang under a branch; let a bending branch carry you across a gap.
- By day, in a group. Fruit ripens in another tree each day; the thicker your branch, the safer; the best fruit hangs on the thin ends.
- Dangers, always announced first: the great hunter Hyainailouros under the trees (on the ground you are slow), a big eagle above (go under the leaves), a branch that breaks (it creaks first; a second hand saves you). The child that cannot cross: make a bridge with your own body.
- The volcano smokes from the first day. Ending: ash falls, the group crosses the ground past the hunter's den to the next forest.
- Evidence: forest and closed canopy (nature.com/articles/ncomms4236); tooth pits of creodonts and beak marks of birds of prey on these apes, and one place with several of them, perhaps a den (Kirsten Jenkins, nationalgeographic.com/science/article/hungry-carnivores-helped-create-kenyas-primate-fossil-record). Not known: which hunter made the marks. To be said on the closing page; still to look up: diet, tail, size of Hyainailouros.

## Round 12 (released 2026-12-26, version 0.12.0): one valley, played from both sides
Dan (2026-12-26): play other animals of the same time, from their point of view, for example the sabre-toothed cat whose prey can be Australopithecus. Picked on a card: "Australopithecus and the cat". The early ape comes afterwards. Dan also asked how true the game is to what scientists know: stay close to the evidence where it does not hurt the fun, and say on the closing page what is debated.
- Place: Hadar, Ethiopia, about 3.2 million years ago: a river with a strip of tall trees, marsh with sedges at a lake, open woodland, grass as tall as you. Known from there: Australopithecus afarensis (Lucy), three-toed horses, antelopes, monkeys, elephants, hippos, cats.
- **Side 1, Australopithecus:** upright, eyes 1.2 m up, in a group with a child. Day: down from the sleeping tree, forage (figs, roots dug with a stick, sedge roots, eggs, termites), drink, back up before dark. The cat stalks in the grass. Answers, always announced first: stay in the group, stand still and look, call, throw stones together, climb. Ending: across the open plain to a new grove, the child carried.
- **Side 2, Dinofelis:** same valley, same days. Stalk low in the grass, mind the wind, rush, hold; cubs to feed. Dangers: hunger, a kick or a stone that lames you, the group that sees you and drives you off together. Main prey: horses and antelopes, as the chemistry of its teeth says; the group is the hard, risky prey, never the only way.
- Both sides end on the same evening, seen once from each.
- Debated, to be said in the game: whether Dinofelis hunted Australopithecus (bones lie together in South African caves; carbon in the teeth points to grass eaters); how much afarensis still slept in trees; throwing stones and digging sticks are guesses.
- Sources: pmc.ncbi.nlm.nih.gov/articles/PMC3696813 (diet at Hadar), maropeng.co.za/news/entry/dinofelis_hominid_hunter_or_misunderstood_feline, nhm.ac.uk/discover/australopithecus-afarensis-lucy-species.html.
- **Built and checked by the test player:** both sides part by part and from beginning to end (Australopithecus about 9 minutes, cat about 6), silent, no errors, about 60 pictures a second.
- **Music (Dan: a title song and a song for each era; eight songs from Dan):** `Core/Music.cs`, made equally loud and looped by `Tools/make_music.py` from `SourceArt/Music` (not in git). Soft in play, nearly gone when something hunts you, louder at big moments; own volume with up and down on the first page and the pause page. Any song may be missing.
- **For Dan to check:** is the music too loud or too soft (nobody else has heard the mix)? Is the cat's hunt too easy? Do the two sides feel different enough? Steam Deck not tried.
- Liberties: the digging stick, stones thrown together, the cat's cubs and how it feeds them, the enlarged little horse.
- Pictures there: australopithecus, dinofelis. Stand-in: the little horse, larger, as three-toed horse. To ask Dan for: an antelope, a big gelada monkey, an elephant.

## Round 8 (2026-12-25): the owl, the hunter and the horse from Dan's pictures
- The owl and Vulpavus replace the stand-ins in the treetops. New: Sifrhippus, five of them with a foal, on the forest floor (`World/Herd.cs`). They graze, look up when the hunter is about, flee from the fire and from you, and harm nobody. From high up leaves hide them; you hear them.
For Dan to check: size and look of the three, whether the horses should do more than live there.
Still waiting for pictures 4 to 6 (Lystrosaurus, Broomistega, Procolophon) for the burrower.

## Round 7 (2026-12-24): the single cell
- Chapter "Before the animals": the short opener, Dan's own idea; doing it now was picked by the coordinator. Everything in it is made by code, no pictures or Meshy credits.
- Almost two billion years ago: swallow bacteria; a red one that does not die stays and gives you the dash; split in two, and your sister is swallowed alone. A billion years later: split and hold on, 2, 4, 8, 16 cells; from eight on the hunter cannot swallow you. The view pulls back to show the ball.
- The hunter is announced first; get away by swimming, dashing, or holding still while it is far; caught, tear loose with four presses. Being swallowed costs nothing but the moment: another of you swims on.
- An automatic player that never misses needs about 3 minutes; a person perhaps 5.
- Liberties, named on the closing page: the hunter and the sister are made up; the time of the first animals is an estimate.
For Dan to check: is it short enough and not too easy, is the swimming pleasant, sounds (never listened to), Steam Deck (never tried).

## Round 6 (2026-12-24): the treetops
- Chapter "Through the treetops": Teilhardina (Dan's picture), Wyoming, 56 million years ago, in the great hot spell. Order picked by the coordinator, not by Dan. The forest chapter's end page leads on to it.
- Four nights from sleeping hole to sleeping hole: dry wood, palm swamp, dry wood on fire, river and green forest, where your own kind are. Look at a branch, a ring shows the landing, A leaps there; A in the air grabs a branch. Catch moths and beetles by hand (in mid-leap counts for more); eat enough to sleep through the day; one of five skills after each night.
- Dangers, each announced first: an owl (calls; hide in leaves, hold still, or leap at the last moment), a climbing hunter (cannot cross wide gaps), the fire, the heat of the day. A lost young one on the second night can be carried home.
- Liberties: the owl Primoptynx is about a million years too young; leaping distance, voices and the lost young one are made up.
- An automatic player that never loses its way needs 6 to 8 minutes; a person needs longer.
For Dan to check: does leaping feel good, is the ring clear, is it too dark, is it long enough, are the owl and the hunter fair, sounds (never listened to), Steam Deck (never tried).
Not yet asked: whether the two repositories should be renamed to Primal Legacy.

## Round 5 (2026-12-24): the burrower
- Chapter "After the great dying": Thrinaxodon in the Karoo, 251 million years ago, hunted by two Proterosuchus (Dan's two pictures). The land can really be dug: hold X, any direction, tunnels stay and are saved.
- Goal: put on 18 fat and own a burrow 1.2 m deep, then sleep through the drought. A flood ends it: dig up, reach high ground, another of its kind, green land, one gift (fur, nose, warm blood).
- Dangers, each announced first: noon heat, thirst while the waterholes shrink (wells in the dry riverbed work), a dust storm on day 3, the hunter (bite the snout, or be deeper than it can reach).
- Dying keeps the fat and the burrow. Order on the first page: Tiktaalik, Thrinaxodon, Cimolodon.
- Liberty taken: fur on Thrinaxodon is a good guess; the hunter pushing its snout into burrows is made up.
For Dan to check: is digging fun, can the way be found in the dark, is the hunter fair, is the noon rest dull, is the flood tense or annoying, sounds (never listened to), Steam Deck (never tried).
Waiting for Dan's pictures (prompts 4 to 6 in `Docs/MODELS-NEEDED.md`): Lystrosaurus herd, Broomistega as a guest in the burrow, Procolophon as prey.

## Round 4 (2026-12-24): fish to land, the new name, the new launcher
- New name and two posters from Dan. Launcher as in 7: The Observer; Steam pictures; the poster is the first page of the game.
- Chapter "Out of the water": Tiktaalik in a drying river. Hunt small fish by drifting in slowly, come up for air, haul out on to the mud, eat worms and millipedes there, rest in hollow logs. Hyneria feels movement: warned first, safe in the shallows, on land, in a log or lying still. The water falls every day; cross the dry run to the small pool, then over land by three wet hollows to the lake; full grown at 24 meals, lay eggs, choose one gift (stronger legs, breath, grip) that later chapters keep.
- An automatic player finishes it in about 9 minutes of play; a person will need longer.
- Liberty taken: Tiktaalik lived about 375 million years ago in Arctic Canada, Hyneria about 360 million years ago in Pennsylvania.
For Dan to check: is hunting fun or fiddly, is Hyneria fair, is the walk clear, is it long enough, the sounds (never listened to), Steam Deck (never tried).

## Round 9 (2026-12-25): the family tree splits, path back to the sea, chapter 1
Dan asked for stages of human evolution and for animals that went back to the sea and became whales, and said yes to one tree that splits: the path to people (Teilhardina, early ape, Australopithecus, Homo erectus, modern humans) and the path back to the sea (Indohyus, Ambulocetus, Dorudon hunted by Basilosaurus). Whale path first.
- Indohyus: day 1 follow your mother (fruit, the eagle, plants on the bottom, home); then alone. Eat 28 meals, go down the stream from hollow trunk to hollow trunk, cross the wide water; a year later you lead your own calf under water. Eagle: water or ferns. Ambulocetus: away from the bank, still on the bottom, or in a trunk. Dying keeps what you have grown.
- All twelve pictures came on 2026-12-25 and are in `SourceArt/Images`. Indohyus and Ambulocetus are made and in the chapter; the eagle is still the toothed bird. Dorudon (take off the small extra fin under the tail, behind its two hind legs) and Basilosaurus (its two hind legs must be a left and right pair) are for chapter 3 of this path; ekembo, hyainailouros, australopithecus, dinofelis, homo_erectus, ice_age_human, mammoth and cave_lion wait for the path to people.
- Liberties: that the two met, the eagle, the mother's lessons. Fleeing into water is the discoverers' idea, after today's water chevrotain.
For Dan to check: is walking on the bottom fun, is the whale fair, are the first day's lessons clear, length, sounds (never listened to).
Next: Ambulocetus, then Dorudon; the path to people later.

## Round 10 (2026-12-25): path back to the sea, chapter 2, Ambulocetus (0.10.0, released)
- You are the hunter now. Lie in the water with only your eyes out, wait until heads go down to drink, lunge, pull against the side the prey tears to, eat. Prey: two groups of Indohyus, little horses at dusk and dawn, a night hunter, fish. An eye on the screen shows how far they have noticed you.
- Blood in the water brings a crocodile: it takes the kill, not your life. Every attack is announced; answers: bite first, show your teeth once grown (crocodile from 10, bull from 18), lie still, up the bank, let go of the kill. An old bull holds the lagoon and the mouth.
- First morning with the mother (no way to lose), 24 to be full grown, three waters, then another of your kind; a year later the calf's first breath and out through the gap to the open sea.
- Liberties: mother's lessons, the bull's water, birth under water, the crocodile (an older reptile's model).
For Dan to check: is lying in wait fun or slow, is holding on clear with the stick, crocodile and bull fair, length, sounds (never listened to), Steam Deck (never tried).

## Round 11 (2026-12-25): path back to the sea, chapter 3, Dorudon (0.11.0, released 2026-12-26), the end of this path
- You are a true whale in the warm sea of Egypt, 37 million years ago: lagoon with sea grass, a sand ridge with one channel, an outer bank with rocks, and the edge where the bottom falls away. You swim where you look, all ways; fast and straight up: leap.
- Food: swim round a shoal, close by and from below: it draws into a ball (ring on the screen); through the middle, snap: many in one go. The family helps.
- Basilosaurus hunts you outside the lagoon: groans from afar, is announced, takes a run-up of ten metres or more, rushes. Answers: aside at the last moment, into the shallows, behind a rock and quiet, and from 16 on call the family, who drive him off.
- First morning with the mother (no way to lose). Growing up (30) stops at 5, 13, 18 and 24 until something has been lived through: the lost little one, three leaps with the family, the hunter after the little one (ram him, then call), the dive into the dark.
- Then another of your kind; a year later your calf out past the hunter (ram him three times), and its first leap. Closing page names what is known and what is read from whales of today.
- Liberties: herding fish, the family's defence, leaping, the lost little one. The fish are a plain silver fish made in code.
For Dan to check: is steering by looking pleasant with the controller, is the hunter fair, are the four happenings fun, length, sounds (never listened to), Steam Deck (never tried).
Next: the path to people: an early ape (Ekembo) with Hyainailouros. Pictures are there.

## Round 1: first playable (built 2026-12-24, not yet played by the owner)
- done: hollow with nest, family and a store you can see; home limb; laurel, ginkgo and plane trees to climb; forest floor; fallen log to hide in; far forest; mist, light shafts, day, dusk, night, rain.
- done: walk and climb any bark, run, jump, freeze; gather into the cheeks, store, eat, sleep, hunger, wounds, new life; saves by itself.
- done: Acheroraptor hunts on the ground, tree snake on the laurel limb, T. rex and Triceratops walk past.
- done: 44 sounds; controller and keyboard.
- done: automatic playthrough with pictures (`Tools/check.sh`).
- not done: Steam Deck never tried (a lighter picture switches on by itself there); music.

## For Dan to check
1. How walking, climbing and jumping feel with the controller.
2. Whether hunger and the hunter are too easy or too hard.
3. How it looks and how smooth it is.
4. Sounds: only checked by measurement, nobody has listened to them yet.

## Next ideas (not agreed)
Launcher and updates; the three animals in `Docs/MODELS-NEEDED.md`; more places to discover; seasons.

## Round 2 (2026-12-24): three new animals, finding your way
Dan's pictures made into 3D and rigged: Didelphodon (`Thief.cs`: once a day climbs the home tree and eats the store; bite its nose), Avisaurus (`Bird.cs`: swoops on open limbs; hold still, or hide), Edmontosaurus herd (`Giant.cs`, grazes). Dan after playing: "its cool but there needs to be some sort of indicator of where my home is ... some sort of sense of where collectibles are": home marker with distance and a sense of smell (`Hud.Senses`, right bumper sniffs further).
For Dan to check: are the marker and the smell clear, is the bird fair, does the rival come too often, the new sounds.

## Round 3 (2026-12-24): fairer rules, and the whole Cimolodon chapter
Dan's play feedback: eat without picking up or choose what to eat; dying cost too much food; the raid was unrecognisable and could not be fought. Fixed: Y eats off the branch, D-pad chooses, what will not keep goes first; dying keeps the store and the forest regrows; the rival is named, announced about 45 seconds ahead, takes three at most, not on day 1, can be bitten at any time.
Dan chose "A": finish this chapter so that later chapters can reuse it ("keep going without me around").
- Four seasons of three days (`Survival.SeasonDays`, `Night`, `Share` in `Chapter.cs`; looks in `Seasons.cs` and the shaders).
- Young: three at a time, feed 8 points (fruit and insects count 2), at most 4 a day; grown by morning, then you play one of them and pick one trait of three. Ten traits, kept in the save as bits for later chapters.
- Day 12: the asteroid (`Impact.cs`). Burrow under the log from day 10; 1 survivor + 1 per 4 buried. Then the year after, an end card, and a new line that keeps the traits.
For Dan to check: is winter too hard or too easy, is three and a half minutes on the last day right, are the traits worth it, sounds (never listened to).

## Later chapters (agreed as an idea, not started)
Single cell. Dan's pictures are in `SourceArt/Images/c_*.png`. Watch out: in the Tiktaalik picture the far hind fin shows above the back; it must not become a back fin in 3D.
