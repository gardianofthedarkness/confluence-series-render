# Confluence Series Render · C8.11G

Lighting source snapshot from private revision `0bff05cd4e74a5d97e6bba22e8ff8a528dd696b2`. The public history starts here. This is an experimental integration reference. It requires the host Unity project, its MeridianLive partial class, additional project shader includes and scene inputs. This repository does not contain the game, assets, baked fields or captures.

## Lighting split

- Bake/city.py reconstructs opaque and transmissive scene inputs from indexed GLBs. Bake/solve.py samples Mitsuba paths into six directional lobes per cell. The sky field excludes the solar disk. The fixture field comes from the earlier night bake.
- Bake/pack.py checks that scene hashes and dimensions agree, packs RGB9E5 volumes and regenerates Transport81.cs from loader.cs.txt. The original relative input paths describe the private test layout. To adapt, supply your own Index.json and Finished directory, placements.csv, shots.csv and matching night inputs. Change the selectors and placement checks in city.py and Complex85.cs together. Dependencies include Mitsuba 3, Dr.Jit, NumPy, SciPy, Pillow and OpenCV.
- Copy generated volume files to StreamingAssets/Confluence84. Mount the matching complex on stream-in and tick Complex85 on the main thread. The loader verifies bytes before upload.
- Runtime/Sun88.cs controls direct sunlight. In the host, call `Sun88.SetClock(6f, 1f)` once, then `Sun88.Drive(ref light, mtNight)` before setting the key direction and lens axis each frame. Time is solar hours, east is +X and north is +Z. Pass zero speed to freeze the clock. Call Stop to return ownership to the host.
- Shaders/WorkshopLight.cginc and AirLink.shader handle surface lighting and atmospheric effects. Supply the host material includes listed in WorkshopLight.cginc and UnityCG.cginc through Unity.

## Scope

The test scene uses fixed placement checks to prevent stale fields from attaching to moved geometry. Dynamic direct sunlight requires valid apertures and shadow casters. Spectral transmission remains open. The following observations are from C8.8. The two shop probes showed no clear direct paths at six sampled solar positions through their combined shell and tenant geometry. The entrance showed a moving patch. These observations apply only to the original test scene.

Run `python -B check.py` for a dependency-free numerical sanity check against captured solar vectors and the packing convention. It does not compile Unity or reproduce the private bake.

## C8.10C projected daylight

This source snapshot includes the intermediate C8.9 indirect field. For the fixed test complex, supply Bake/placements.csv and Bake/probe.json with a sources object mapping each participating entry to its geometry digest. Provide matching city.py inputs. Run grid.py, sky.py and depth.py in that order with a clean Bake cache. The public scripts use a common input directory and write depth directly as little-endian half floats. Copy solar.rgb9 as solar89.rgb9 alongside daylight.bin and daydepth.bin (rename depth.bin) in StreamingAssets/Confluence84.

Call Bounce89.Load() after mounting the complex, then set Shader.SetGlobalFloat("_Mix810", 1f) to enable the effect. Zero selects C8.9 shading with both texture sets resident. Sun88 drives and releases the fields. Adapt the hard-coded room bounds, texture dimensions and digest for new data. The example assumes the test geometry, tagged openings and a fixed solar day. The two extra textures require 5,008,020 bytes for three regions, excluding allocation overhead.

Occlusion is interpolated between twenty solar samples. Finite region edges can show at noon and intermediate angles can produce double shadows. Direct light is additive and highlight compression is artistic. No citywide rollout or mobile validation is implied.

## C8.11G experimental residency and upload helpers

The two runtime files come from private revision `badf4b2634d6f9f3956c2dd22dd85ef940cbca6e`. The lighting code remains at C8.10C. This candidate was tested in an isolated Unity Vulkan player. The desktop release is unchanged.

### Host integration

- In the mesh loader, call `Stream811.Pack` after calculating tangents and bounds, before UploadMeshData. Require Stream811.fit, a nonempty single triangle submesh with valid indices, matching normal, tangent and UV counts, and secondary UVs either absent or finite within half precision range. Use the original path for CPU-readable collision geometry and unsupported formats. Pack replaces the vertex layout.
- Pass fresh, validated 32-bit index bytes to `Stream811.Indices` before setting submeshes. It can compact the input in place. For terrain choose UInt16 only when enabled and below 65536 vertices. Retain UInt32 otherwise.
- For eligible readable color textures call `Stream811.ColorUpload` once after decoding. It discards the CPU copy. Keep normal, mask and plant coverage data on their own upload paths. Preserve source mips or generate them before this step.
- In the host City partial class keep venue shells resident. When Stream811.enabled, register optional parts via Plan811 using world position and rotation, then call StreamChildren811 with the active camera position each update. Use the normal eager load path when disabled. For fitted building proxies the trial limited warm loading to 190 m and used a 235 m retention band.
- VenueStream811 depends on the host stock08 asset registry, asynchronous demand queue, mtFlight state and project collision layers. The registry supplied `public bool Large811(Entry e) => SizeDP(e) > 64 * 1024 * 1024;`. Adapt the VG and TE exclusions and layer 25 to your collision policy. The private registry, map and loader call sites are excluded.
- Set C811_OFF=1 before startup to disable guarded paths. For a clean baseline use the previous player.

### Scope of measurements

Six matched 1280 × 720 forced camera views averaged 73.64 ms at baseline and 36.56 ms with G. Run peak private memory changed from 7797 to 6431 MiB under differing run orders. Seven control image pairs had mean absolute RGB errors of 0.23 to 0.63 on a 255 scale. A separate 100-placement sample averaged 42.51 ms. Its flight test loaded all 35 tracked children before arrival and released them on return. The 95th percentile loop interval increased from 89.31 ms in F to 90.36 ms in G. Capture readback affects these results. Gameplay frame pacing, collisions and full-map stability still require validation.
