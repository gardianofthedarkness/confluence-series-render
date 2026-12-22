# Confluence Series Render · C8.8

Unity renderer source snapshot from private revision `3299aa8f9b1004d290b51464934ed177e3c43251`. The public history starts here. This is an experimental integration reference. It requires the host Unity project, its MeridianLive partial class, additional project shader includes and scene inputs. This repository does not contain the game, assets, baked fields or captures.

## Lighting split

- Bake/city.py reconstructs opaque and transmissive scene inputs from indexed GLBs. Bake/solve.py samples Mitsuba paths into six directional lobes per cell. The sky field excludes the solar disk. The fixture field comes from the earlier night bake.
- Bake/pack.py checks that scene hashes and dimensions agree, packs RGB9E5 volumes and regenerates Transport81.cs from loader.cs.txt. The original relative input paths describe the private test layout. To adapt, supply your own Index.json and Finished directory, placements.csv, shots.csv and matching night inputs. Change the selectors and placement checks in city.py and Complex85.cs together. Dependencies include Mitsuba 3, Dr.Jit, NumPy, SciPy, Pillow and OpenCV.
- Copy generated volume files to StreamingAssets/Confluence84. Mount the matching complex on stream-in and tick Complex85 on the main thread. The loader verifies bytes before upload.
- Runtime/Sun88.cs controls direct sunlight. In the host, call `Sun88.SetClock(6f, 1f)` once, then `Sun88.Drive(ref light, mtNight)` before setting the key direction and lens axis each frame. Time is solar hours, east is +X and north is +Z. Pass zero speed to freeze the clock. Call Stop to return ownership to the host.
- Shaders/WorkshopLight.cginc and AirLink.shader handle surface lighting and atmospheric effects. Supply the host material includes listed in WorkshopLight.cginc and UnityCG.cginc through Unity.

## Scope

The test scene uses fixed placement checks to prevent stale fields from attaching to moved geometry. Dynamic direct sunlight requires valid apertures and shadow casters. Solar bounce and spectral window transmission remain open. The two shop probes showed no clear direct paths at six sampled solar positions through their combined shell and tenant geometry. The entrance showed a moving patch. These observations apply only to the original test scene.

Run `python -B check.py` for a dependency-free numerical sanity check against captured solar vectors and the packing convention. It does not compile Unity or reproduce the private bake.
