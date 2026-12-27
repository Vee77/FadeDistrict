# How the hair works

## The idea
There are no haircut models. There is one map of the scalp that stores **how long the hair is at every point**, about half a millimetre per cell. Clippers lower numbers in that map. The hair you see is redrawn from it every frame, so any shape you can cut is a shape the game can show, including bad ones.

## Scalp map
- The head is unwrapped by looking down from the crown (azimuthal projection). The whole hair area is one piece, so **there is no texture seam to cut across**.
- Each cell stores length (metres), density (0 outside the hairline) and its 3D position and normal on the head.
- Size: 1024 x 1024.

## Cutting
- A stroke is a chain of stamps about 1.5 mm apart along the path of the finger on the head.
- Each stamp is a blade-shaped rounded rectangle, tested **in 3D** (not in texture space), so it does not stretch near the neck or ears.
- `new length = min(old length, guard length at that point)`. Hair never grows back.
- The edge of the blade cuts slightly longer than the middle, like the rounded edge of a real guard.
- **Scoop** (flick out): the blade tips away as the stroke travels up, leaving progressively longer hair. This is how you blend, and you control it.

## Guard and lever lengths
| Guard | Closed (mm) | Open (mm) |
| --- | --- | --- |
| none | 0.5 | 2.0 |
| 0.5 | 1.5 | 3.0 |
| 1 | 3.0 | 4.5 |
| 1.5 | 4.5 | 6.0 |
| 2 | 6.0 | 7.5 |
| 3 | 10.0 | 11.5 |
| 4 | 13.0 | 14.5 |
| 5 | 16.0 | 17.5 |
| 6 | 19.0 | 20.5 |
| 7 | 22.0 | 23.5 |
| 8 | 25.0 | 26.5 |

These are close to common clipper figures, chosen for game feel rather than copied from one maker.

## Drawing it
1. **Scalp shader:** skin shaded by the length map, from bare skin, to shadow and follicle dots at stubble length, to full hair colour under longer hair. This carries most of the look of a fade.
2. **Strands:** tens of thousands of real curved strands drawn by the GPU. Each reads its own length from the map, so a cut costs one small data upload and no mesh rebuild. Short hair sticks out, longer hair lies down along the growth direction.

## Alternatives considered
| Method | Why not (for short hair) |
| --- | --- |
| Swapping hairstyle models | No freedom. Ruled out by the brief. |
| Hair cards only | Cards cannot be shortened locally without visible edges. Kept for long styles. |
| Shell (fur) layers | Cheap, but looks like felt at the edges of the head, which is exactly where fades live. |
| Voxels / mesh cutting | Blocky at this scale. |
| Per-strand length as the data | Ties the haircut to the strand count; harder to score and save. |

## Known limits
- Long hair (over about 4 cm), curls and afro textures need clumped strands or cards. Not solved yet.
- Strands do not collide with each other; at guard lengths this is not visible.
- Performance on an iPhone is unmeasured until an iOS build exists.
