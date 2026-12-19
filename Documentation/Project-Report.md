# Switchback Circuit
## Final semester project | Game Programming Using Unity

**Team members:** Shumail Abdul Rehman, Muhammad Ali, Sudais Maqsood

### Introduction

Switchback Circuit is a 3D arcade racing game built in Unity and C#. One player races five AI rivals over three full circuits. The objective is to earn the most championship points over eight laps. Practice lets the player learn any track separately. Nitro cells, repair kits, boost pads and oil slicks lie on the road, crashes damage the car, and a ghost car replays the player's best lap.

### Objective and controls

Redline Canyon is a two-lap opening round. Dockside Rush and Northpass Ridge are three-lap rounds with progressively longer and more technical layouts. A racer earns 10, 7, 5, 3, 2, or 1 point based on finishing place. A DNF earns zero. The final race order breaks a series points tie. The menu offers Easy, Normal and Hard, which change rival speed and crash damage.

| Keyboard | Action |
| --- | --- |
| W or Up | Accelerate |
| S or Down | Brake, then reverse |
| A/D or Left/Right | Steer |
| Space while turning | Drift |
| Shift | Use charged nitro |
| R | Recover to the last checkpoint with a three-second time penalty |
| C | Change camera: chase, wide or bonnet |
| Esc | Pause or resume |

A gamepad can steer with the left stick, accelerate and brake with the triggers, drift with the lower face button, and boost with the right bumper.

### Screenshots

![Switchback Circuit title screen](Screenshots/01-Title.png)

![Redline Canyon: rivals racing towards two nitro cells](Screenshots/02-Redline.png)

![Dockside Rush: boosting towards a repair kit in the rain](Screenshots/03-Dockside.png)

![Northpass Ridge: a boost pad ahead in the snow](Screenshots/04-Northpass.png)

![Results after a practice race, taken during a self-driving test run](Screenshots/05-Results.png)

### C# implementation

| Script | Responsibility |
| --- | --- |
| CarMotor | Fixed-step acceleration, braking, yaw, grip, boost, car condition, item effects, particles and vehicle animation. |
| CarContact | Passes collisions and item triggers from the physics body to the car. |
| PlayerDriver | Named actions for keyboard and controller input. |
| RivalDriver | Picks a plan (racing, overtaking, defending, collecting or avoiding) from each rival's own driving style, then steers, brakes for corners and uses nitro. |
| TrackItem and TrackItemZone | Nitro, repair, boost pad and oil behaviour, their triggers, Animator and respawn timer. |
| CircuitData | Uniformly sampled closed path, pose sampling, nearest-track projection and checkpoint locations. |
| RaceProgress | Ordered forward gate crossing, lap validation, race order distance and finish timing. |
| RaceDirector | Six-car lineup, countdown, racing state, pause, draft checks, recovery, finish and DNF. |
| Championship | Round selection, practice, awarding points, rolling back completed scores when retrying a race, and standings. |
| GhostLap and LapRecords | Record each lap, save the best one to a JSON file and replay it as a transparent car. |
| RaceSettings | Saved difficulty, rival speed and damage scale. |
| WeatherFollow | Keeps the dust, rain or snow in front of the camera. |
| DriverInput | One set of steering, throttle, brake, drift and boost values, used by the player and the rivals. |
| ChaseCamera, Minimap and RaceScreen | Camera following, visual route and rival positions, and race/navigation UI. |

### Gameplay, physics and animation

All six cars use a dynamic Rigidbody2D with a box collider in the driving plane. The visible cars and barriers are rendered in 3D. Planar barrier colliders resolve collisions along the road. The player can collide with rivals and barriers, with impact sound feedback. The rigidbodies stay on the flat arcade driving plane. The model can bank independently from its collider, and the wheel hubs visibly roll and steer. Drifting leaves tyre marks, requires forward motion and a steering angle, and recharges nitro. Getting close behind a moving rival generates a slipstream and also recharges nitro.

Crash damage uses only the speed going straight into the surface, so scraping a wall hurts less than a head-on hit. A damaged car has a lower top speed and starts to smoke. Repair kits restore 45% condition. Oil removes most of the sideways grip for about one second, and a boost pad pushes the car past its normal top speed. Nitro cells and repair kits play a collected clip through the Animator and come back after seven seconds. The road has full grip in the canyon, 80% in the rain at the docks and 86% in the mountain snow.

Every rival checks its situation about three times a second, in order of urgency: avoid oil, overtake a car ahead, block the player behind, collect a useful item, or follow the racing line. Each driver has different values for aggression, caution and nitro use, so they do not all drive the same way.

Checkpoints store positions and directions sampled from the circuit. A racer must cross the current checkpoint forward and within the road corridor. RaceProgress accepts checkpoints in order and starts a new lap only after a valid return across the line. Pressing R recovers the car shortly after its last validated gate. It preserves lap progress and adds three seconds to the race clock.

### How our game meets the requirements

The tables follow the order of the course guidelines. "Met" means the feature is in the game and working. Anything still open is marked clearly.

#### Minimum technical requirements

| No. | Requirement | Minimum | In our game | Status |
| --- | --- | --- | --- | --- |
| 1 | Game type | 2D or 3D game | Working 3D racing game | Met |
| 2 | Scenes | 3 | Five: MainMenu, three race tracks and Results | Met |
| 3 | Player | 1 | One player car | Met |
| 4 | Interactive objects | 5 | Five rival cars and 12 track items per race: nitro cells, repair kits, boost pads and oil slicks | Met |
| 5 | C# scripts | 5 | 18 game scripts | Met |
| 6 | Prefabs | 3 | Eight: car, flag, checkpoint board, bollard, nitro cell, repair kit, boost pad and oil slick | Met |
| 7 | Input actions | 2 | Eight: steer, throttle, brake, drift, nitro, recover, camera and pause | Met |
| 8 | Collision interactions | 2 | Car to car, car to barrier with damage, and triggers on every track item | Met |
| 9 | Physics | Rigidbody and Colliders | Dynamic Rigidbody2D cars with box colliders on the flat driving plane, shown in 3D | Met |
| 10 | Animations | 2 | Animator clips for spinning items, collected items and boost pad arrows. Wheels, steering and body roll are animated in code | Met |
| 11 | UI elements | 4 | Position, lap, time, speed, nitro, car condition, minimap, live order, menus and results | Met |
| 12 | Gameplay mechanics | 5 | Driving, drifting, nitro, slipstream, damage and repair, track items, recovery, ghost lap and championship points | Met |
| 13 | Progress tracking | Score, timer, health or similar | Race time, laps, position, car condition, points and saved best laps | Met |
| 14 | Sound effects | 2 | 11 sounds and a music track | Met |
| 15 | Windows build | Working and playable | Windows x64 build made and zipped | Built, Windows play test pending |

#### Minimum gameplay requirements

| Requirement | In our game | Status |
| --- | --- | --- |
| Player control | Keyboard or gamepad driving | Met |
| Object interaction | Collect nitro and repair kits, use boost pads, avoid oil | Met |
| Collision detection | Cars and barriers collide, and hard hits damage the car | Met |
| Progress tracking | Laps, position, time and car condition are always on screen | Met |
| Challenges and objectives | Beat five AI rivals over three tracks, with three difficulty levels and weather that changes the grip | Met |
| Winning condition | Finish the championship with the most points | Met |
| Failure condition | Running out of time gives a DNF and zero points, or finishing the series below first | Met |
| Restart | Restart from pause, retry a race or start a new championship | Met |

#### Submission items

| Item | Current position | Status |
| --- | --- | --- |
| Unity project | Scenes, scripts, prefabs, art, audio and animation in separate folders | Ready |
| CCPC mapping | Three characteristics mapped below, three required | Met |
| Project report | This report | Ready |
| Windows build test | Full playthrough of the new build on a Windows PC | Pending |
| GitHub repository | Public repository with the latest code, README and Unity .gitignore | Ready |
| LinkedIn post | Draft written. Post must be published and its link shared | Pending |

### Complex Computing Problem Characteristics

| CCPC | Problem or challenge | Implemented solution | Evidence |
| --- | --- | --- | --- |
| CCPC2 — Depth of Analysis Required | One AI driver needs to follow differently shaped tracks, slow for sharper turns and pass slower cars without a hand-scripted route for each opponent. | A sampled closed path supplies a speed-dependent lookahead. Heading differences set corner speed. Five plans are checked in order of urgency, and personality values make each rival act differently. | CircuitData, RivalDriver, and the test that sees rivals overtake, collect items and avoid oil on all three tracks. |
| CCPC3 — Depth of Knowledge Required | Arcade grip, boost, dynamic car collisions and checkpoint geometry must work together without awarding shortcut laps. | Separate longitudinal and lateral velocity in fixed-step planar physics. Detect directed checkpoint crossings numerically, require lateral bounds, and preserve validated state during recovery. | CarMotor, RaceProgress, authored barriers, and the crossing tests. |
| CCPC8 — Interdependence | Race timing, AI, rank, results and championship points must stay consistent when a driver completes a race, times out, or retries. | Keep each driver's lap state separate from the race director and series state. Award points once and reverse the award on a completed round retry. | RaceDirector, Championship, Results and the campaign test log. |

### Testing and submission

The automated test drives all eight laps through the real scenes. All 40 championship checks and four timeout and retry checks passed. They cover driving, damage, every track item, the Animator, rival behaviour, the ghost lap, scoring and restart. Version 1.0 was driven by hand on Linux on all three tracks and opened under Wine. The updated build still needs a full playthrough on a Windows PC. See the [test record](Testing.md) for platform and input coverage. The source repository contains the scripts, scenes, prefabs, original assets and development history. The packaged Windows game runs independently of the Unity editor. [Source repository](https://github.com/Shumail-AbdulRehman/Game-Programming-Final-Project) and [itch.io page](https://shumail-abdulrehman.itch.io/racing-game)

### Credits

The circuits, sports car models, roadside scenery, synthesized effects and interface were made for Switchback Circuit. OpenAI image generation was used for the title illustration. We used Claude, an AI assistant, for help with the code, sounds, testing and documents. Barlow Condensed and IBM Plex Mono are distributed under their included SIL Open Font License notices. [Barlow](https://github.com/jpt/barlow) · [IBM Plex](https://github.com/IBM/plex)
