# Switchback Circuit demo and viva

**Introduction.** Switchback Circuit is a 3D arcade racer built in Unity and C#. It has three distinct circuits, six cars per grid, a championship points table, and a practice mode. Rivals adjust their steering and speed based on the shape of the track. The player can draft or drift to earn nitro, then boost past a rival.

| Area | What to show |
| --- | --- |
| Driving and physics | Accelerate, brake, turn and drift. Explain grip, forward and sideways velocity, Rigidbody collisions and timed recovery. |
| AI, tracks and checkpoint logic | Show the map of each circuit and one rival navigating a turn. Explain look-ahead targeting, curvature-based speed planning, and the ordered checkpoint system. |
| UI, audio and verification | Show the countdown, live order, tachometer, minimap, nitro meter and results. Explain series points and how the campaign and builds were tested. |

Team: Shumail Abdul Rehman, Muhammad Ali, Sudais Maqsood. Explain each person's actual contribution.

## Questions to practice

- **How does a rival know where to go?** It projects onto a centreline and targets a point farther ahead. The target moves farther away at speed. Drivers reduce target speed when the path turns sharply and adjust lateral position to pass cars ahead.
- **How do you stop shortcut laps?** Each racer must cross the next expected checkpoint plane in the correct direction and within the road's lateral bounds before the course grants credit. Crossing the finish without the intervening checkpoints cannot count.
- **What makes drifting work?** The simulation separates velocity along the car from sideways velocity. The handbrake reduces sideways grip and increases yaw while turning, so the line opens up. Sliding at speed charges nitro.
- **Why use a Rigidbody?** It allows barriers and other cars to respond through physical car-to-car and barrier contacts along the driving plane. The script supplies arcade driving forces in fixed steps while Unity resolves the contacts.
- **What happens after a crash or missed gate?** The player can press R to return to the last legal checkpoint. The race clock adds three seconds and checkpoint credit remains unchanged.
- **How do rivals decide what to do?** About three times a second each rival checks five situations in order: avoid oil, overtake, defend, collect an item, or just race. The first one that fits becomes its plan. Aggression, caution and nitro values give each driver a style.
- **How does the ghost car work?** The game saves the car's position and angle ten times a second during a lap. If the lap is a clean record, it is written to a JSON file. The next laps play it back by finding the two nearest samples and blending between them.
- **How is crash damage worked out?** We take only the part of the collision speed that points into the surface, using a dot product with the contact normal. Less condition means a lower top speed.
- **How do the track items work?** Each item has a 2D trigger on the physics plane. When a car enters it, CarContact calls the item, the car applies the effect, and the Animator plays the collected clip.
- **Where is the Animator used?** Items have Ready and Taken states controlled by a Collected bool. Boost pads loop an arrow clip.
- **What is the win condition?** The series winner has the most points across three rounds. Tied points are resolved by the final race order. The player can finish the campaign below first and see their series position.
