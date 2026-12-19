# Windward · PW.0A.1

[Play and controls](../games/Spatial.PlayableWorld/README.md) · [14-second action reel](evidence/pw.0a.1/actions.mp4) · [Rendering panel](evidence/pw.0a.1/desk.png) · [Evidence](evidence/pw.0a.1)

PW.0A accepted. Gameplay changes start from d715337 and retain the 1920 × 1080 project setting. Build and evidence 3c35dfa. This checkpoint covers presentation and controls. Construction and spatial lighting research remain separate.

## Movement

[Motor](../games/Spatial.PlayableWorld/Motor.cs) keeps the collision capsule at 90 Hz. A separate visual root interpolates position and shortest-arc yaw between successive states at the engine's render fraction. [Orbit](../games/Spatial.PlayableWorld/Orbit.cs) follows and sweeps from that same position. Mouse look remains immediate. The visual timeline can lag the latest physics state by up to one tick (11.1 ms). Placement resets both endpoints. Animation advances once per rendered frame. F3 can disable interpolation for comparison.

We measured the RMS distance between consecutive projections of the root on a 1920 × 1080 logical canvas. A stable point relative to a following camera should move very little on a straight, level run. This test excludes acceleration, freezes speed framing and keeps the orbit fixed. The metric also responds to intentional turns, lift and camera compression in play. It excludes animation inside the skeleton.

| FPS cap | Straight fixed → interpolated, px/frame | Diagonal fixed → interpolated, px/frame |
|---|---:|---:|
| [60](evidence/pw.0a.1/motion60.log) | 0.8304 → 0.0138 | 3.4077 → 0.0096 |
| [90](evidence/pw.0a.1/motion90.log) | 0.0094 → 0.0097 | 0.0065 → 0.0067 |
| [120](evidence/pw.0a.1/motion120.log) | 0.8445 → 0.0075 | 3.4303 → 0.0052 |
| [144](evidence/pw.0a.1/motion144.log) | 0.9039 → 0.0063 | 3.9259 → 0.0044 |
| [Uncapped](evidence/pw.0a.1/motion0.log) | 0.4566 → 0.0009 | 2.2814 → 0.0017 |

One standalone run per cap at 1280 × 720, VSync off. Compare within rows since the frame interval changes. Sections 0/1 travel forward, 2/3 diagonally and 4/5 repeat the diagonal without lateral prediction. Odd sections interpolate. All maintained 3.5 m/s. Near 90 FPS the timelines already agree. At 144 FPS the two diagonal median intervals were 6.943 and 6.945 ms despite very different motion. Disabling prediction made little difference on the clear path. The [workshop route](evidence/pw.0a.1/shots.log) still compressed to 1.28 m and recovered. Sharp corners can still shorten the arm abruptly.

A second 144 FPS check at 1920 × 1080 gave 3.9259 → 0.0056 [standalone](evidence/pw.0a.1/standalone144.log) and 3.9259 → 0.0044 [embedded](evidence/pw.0a.1/embedded144.log). The latter was an isolated project and editor copy, launched from the editor with PW_TEST=motion, a 144 FPS limit, VSync off and Engine.IsEmbeddedInEditor verified. The editor process logged a native list erase condition. The game log contained no exception and completed all sections. Treat this as a diagnostic. It does not measure editor compositing, monitor output or input latency.

## Cadence and punches

F3 separates five playback multipliers from velocity. Normal input now plays the supplied run at 0.925× instead of 0.825×. Slow walk moved from 0.875× to 0.923×. The walk/run transition preserves cycle phase, smooths rate changes and uses different thresholds in each direction. A bounded thigh rotation trims stride and briefly holds a low ankle along the forward axis. No extra physics or terrain IK is involved.

In the [paired action replay](evidence/pw.0a.1/actions.log) the mean absolute forward motion of the left ankle between consecutive frames below 13 cm was 0.75 mm for normal travel versus 2.48 mm with a 1× multiplier and no correction. Walking gave 0.32 versus 0.79 mm. The first faster pass before contact holding gave 3.36 and 1.14 mm respectively. This proxy uses different contact counts and fixed 90 FPS. It cannot establish perfect sole contact. Sprint and crouch still showed 8.61 and 10.85 mm per qualifying frame. Check those, turns and stairs in play.

The supplied assets contain no punch clip. [ActionLayer](../games/Spatial.PlayableWorld/ActionLayer.cs) restores the previous base rotations, samples locomotion, then layers torso twist, head compensation, shoulder reach, elbow extension, wrist alignment and curled fingers. The first strike peaks around 0.2 s. A click during the motion queues one alternate strike, with handoff at 0.36 s or later. A single strike returns to locomotion at 0.49 s. No damage, collision response or root displacement.

[Idle](evidence/pw.0a.1/idle-85.png) · [Normal](evidence/pw.0a.1/normal-85.png) · [Crouch](evidence/pw.0a.1/crouch-117.png) · [Jump sequence](evidence/pw.0a.1/jump-117.png). The two-click trials matched the no-punch capsule and left ankle to 0.1 mm and camera transforms within Godot's approximate equality for every compared frame. The jump trial includes an airborne strike and recovery through landing. Each shot in the reel starts from a reset.

## Lighting at a locked camera

| Original | Stylized depth |
|---|---|
| ![Original lighting](evidence/pw.0a.1/original.png) | ![Selected lighting](evidence/pw.0a.1/depth.png) |

The default uses ACES, 0.70 ambient energy, 1.82 sunlight, closer contact shading with 0.21 direct influence, and fog beginning at 13 m. A soft angular sun showed visible grain on the fence. The default uses high shadow filtering with zero angular spread. Material batches distinguish grass, rock, timber, painted trim, metal, glazing and moving glints on the water. Panes use translucent tinted surfaces on the existing wall geometry. Original restores the earlier lighting and material values on the current batched meshes. The project enum value 2 was verified as 4× MSAA.

| [Locked view](evidence/pw.0a.1/looks.log) | Median interval ms | p95 ms |
|---|---:|---:|
| [Original](evidence/pw.0a.1/original.png) | 0.569 | 1.386 |
| [Vibrant](evidence/pw.0a.1/vibrant.png) | 0.653 | 1.476 |
| [Soft natural](evidence/pw.0a.1/natural.png) | 0.835 | 1.655 |
| [Stylized depth](evidence/pw.0a.1/depth.png) | 0.652 | 1.472 |
| [Depth with SSIL](evidence/pw.0a.1/indirect.png) | 0.762 | 1.587 |
| [Depth with SDFGI](evidence/pw.0a.1/sdfgi.png) | 1.164 | 1.842 |

[Filmic](evidence/pw.0a.1/filmic.png), [AgX](evidence/pw.0a.1/agx.png) and [Linear](evidence/pw.0a.1/linear.png) share the depth lighting. Also inspect the [interior](evidence/pw.0a.1/inside.png) and [cellar](evidence/pw.0a.1/cellar.png). SSIL and SDFGI remain optional. Baked lighting was deferred because geometry edits are planned. This uses Godot lighting only.

Godot 4.7.2 .NET Debug, Windows, Forward+ Vulkan on RTX 4070 Ti SUPER. One uncapped run, 1280 × 720. Each case discards 120 frames and measures 180 process intervals before readback. These short measurements include engine overhead and exclude moving gameplay. Do not infer GPU time or stable relative performance from them.

[Verify.ps1](../games/Spatial.PlayableWorld/Verify.ps1) with `-Polish -CaptureActions` passed the [controls and settings](evidence/pw.0a.1/checks.log), traversal, action pairs, nine visual comparisons and five caps. Debug, ExportDebug and ExportRelease builds passed. No packaged export. The optional capture writes 420 JPEG frames to the output clip folder. The reel uses 30 FPS H.264 with no audio.
