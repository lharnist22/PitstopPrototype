# PitstopPrototype  
This is the GitHub Repo for Team 30's *Car Wheel Repair Prototype*.

## Concept  
**PitstopPrototype** is an interactive 3D sequence where a player repairs and replaces a car’s wheel. Built around the verb **“Repair,”** this project tries to put the verb at the forefront of the game, the whole goal really is repairing and replacing the car's wheel.

## Gameplay Overview  
The sequence unfolds across multiple scenes, each representing a stage in the repair process:
1. **Intro Scene** – Introduces the car, front right wheel is broken.  
2. **Remove Screws** – Loosen the lug nuts in the correct star pattern.  
3. **Remove Wheel** – Click to remove the wheel as it spins off dynamically.  
4. **Replace Screws** – Insert and tighten new lug nuts one by one.  
5. **Outro Scene** – The repair is complete — time to hit the track again.

## Technical Design  
The prototype is built in **Unity (2022+)** and focuses on:
- **Sequential Interaction:** The player must perform tasks in a logical order, mirroring similarities to removing a wheel of a regular car.  
- **Feedback & Immersion:** Screws glow red when ready to interact, wheel removal uses physical and animated effects, and every action is paired with sound.  
- **Scene Transitions:** Each repair phase transitions automatically or by pressing **Space**, ensuring the process flows naturally from start to finish.  

## Core Mechanics
### Lug Nut Loosening  
Players click on glowing nuts in a star-pattern order. Each successful click plays an audio cue and triggers a spin-and-fly animation as the nut detaches.

### Wheel Removal  
Once all nuts are loosened, the wheel glows green, signaling it’s ready to be removed. Clicking it launches the wheel off-screen with funny spin physics, followed by a replacement wheel sliding into place.

### Wheel Replacement  
After the new wheel arrives, the player goes through the process of tightening the nuts in sequence while each screw smoothly drops and “tightens” into its socket.

## Sounds and Feedback  
Every step includes visual and auditory cues:
- **Glowing materials** highlight interactive elements.  
- **Sound effects** play on each screw interaction.  
- **Camera focus & UI prompts** guide the player to the next task.  

## Controls  
| Action | Key / Input |
|--------|--------------|
| Click on nut/wheel | Interact |
| Spacebar | Proceed to next scene |

## Team  
Team 30 – *PitstopPrototype Developers*  
- **Luc Harnist** – Programming, Scene Design, Game Flow  
