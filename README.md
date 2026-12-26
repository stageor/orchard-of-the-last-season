# Orchard of the Last Season

A top-down defence game made in Unity 6 with C#. You are a farmer with six fruit trees and a scythe. Guard the trees for 13 nights, while a dog called Pip and a hedgehog called Thistle help you with their own AI.

**[Play it in your browser](https://stageor.github.io/orchard-of-the-last-season/)** (needs a keyboard)

## How to play

| Key | What it does |
|---|---|
| W A S D or arrow keys | Move the farmer |
| Space | Swing the scythe, or pluck a fruit when you stand near a tree |
| F | Catch a falling fruit |

- Each night lasts one minute, and every night brings more enemies.
- Yellow birds save fallen fruit by eating it. Black birds steal it and hunt the yellow birds.
- Every 200 fruit that the yellow birds save brings a fallen tree back to life.
- Mud slows the ground enemies. Hills and bushes block them, but not you.

## The AI

Every character runs on a different technique. The sidebar shows what each one is doing right now.

| Who | Technique | What it does | File |
|---|---|---|---|
| Pip, the dog | Behaviour tree | Repairs the weakest tree and finishes one job before starting the next | `PipBehaviourTree.cs` |
| Thistle, the hedgehog | Finite state machine | Wanders, fights, and runs to the farmer when hurt | `ThistleFSM.cs` |
| Shambler | A* pathfinding | Finds the tree that is cheapest to walk to, around hills, bushes and mud | `AStar.cs`, `Enemies.cs` |
| Stalker | Perception | Has a 140 degree view, loses you behind hills, then searches where it last saw you | `AStar.cs`, `Enemies.cs` |
| Yellow and black birds | Flocking | Fly as flocks. Black birds hunt and yellow birds escape | `Enemies.cs` |
| The map | Procedural generation | Makes a new orchard every game and rejects any map where a tree cannot be reached | `MapGenerator.cs` |

All of these files are in `Assets/Orchard/Scripts`.

## What got better with testing

The same scripted player played 12 games before and after each round of changes.

| Measure | Before | After |
|---|---|---|
| Walking time that enemies spend stuck on terrain | 10.2% | 0.44% |
| Times Pip changes his mind in one game | 119 | 67 |
| Time a Shambler needs to reach a tree | 4.4 s | 3.2 s |

## Open it in Unity

1. In Unity Hub, choose **Add**, then **Add project from disk**, and pick this folder.
2. Open it with Unity 6000.3.25f1.
3. Press **Play**. The game builds itself, so no scene setup is needed.

To make the browser version again, choose **Orchard > Build For Web** in the Unity menu. It writes the `docs` folder, which GitHub Pages shows as a web page. Unity also writes its own `docs/index.html`, so bring back the one from this repository after a build.
