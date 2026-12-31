# Orchard of the Last Season

A top-down defence game made in Unity 6 with C#. You are a farmer with six fruit trees and a scythe. Every night, enemies come out of the dark to eat your trees. Guard them for 13 nights, while a dog called Pip and a hedgehog called Thistle help you with their own AI.

The game is small on purpose. Its real subject is the AI: every character thinks in a different way, and you can watch each one decide while you play.

**[Play it in your browser](https://stageor.github.io/orchard-of-the-last-season/)** (needs a keyboard) | **[How to play](#how-to-play)** | **[The AI](#the-ai)** | **[Open it in Unity](#open-it-in-unity)**

<a href="https://stageor.github.io/orchard-of-the-last-season/"><img src="docs/images/picture.png" width="760" alt="Night 1 of the game. The farmer and the dog stand in the middle of the orchard. The hedgehog fights a Shambler at the bottom, and another Shambler reaches a tree on the right"></a>

*A real moment from night 1. At the bottom, Thistle fights a Shambler. On the right, another one has just reached a tree. Pip is still with the farmer, because no tree needs repair yet. The two pale trees have already fallen. The list on the left shows what each character is doing.*

| | |
|---|---|
| **The game** | [In short](#in-short) · [The story of one night](#the-story-of-one-night) · [How to play](#how-to-play) |
| **The AI** | [The AI](#the-ai) · [What got better with testing](#what-got-better-with-testing) · [Why it is built this way](#why-it-is-built-this-way) |
| **Thinking behind it** | [What I learned](#what-i-learned) · [Limits](#limits) · [What comes next](#what-comes-next) |
| **Try it and look inside** | [Open it in Unity](#open-it-in-unity) · [Under the hood](#under-the-hood) |

## In short

| | |
|---|---|
| **Goal** | Keep at least one of six trees alive for 13 nights, through autumn into deep winter |
| **Length** | One minute for each night, about 14 minutes for a full game |
| **AI techniques** | Behaviour tree, finite state machine, A* pathfinding, perception, flocking, procedural generation |
| **Best result from testing** | Enemies are stuck on terrain for 0.44% of their walking time, down from 10.2% |
| **Made with** | Unity 6 and C#. It plays in the browser, with nothing to install |

## The story of one night

It is dark and it has rained, so there are new puddles of mud. The first **Shamblers** walk in from the edge of the map. They are slow, and they want only one thing: the tree that is easiest to reach.

You run to meet them and swing the scythe. Behind you, **Pip** sees that another tree has lost some bark. He runs there and repairs it, and he does not stop until the job is done. **Thistle** walks from tree to tree, and when an enemy comes too close to one of them, she fights it. If she gets hurt, she runs to you, because next to you she heals faster.

Then a **Stalker** sees you. It stops thinking about trees and follows you, and it runs to the place where you are going, not where you are. You can hide behind a hill. It will search where it last saw you, and after a few seconds it gives up and goes back to the trees.

Above all this, yellow birds look for fallen fruit. A flock of black birds comes to steal it, and to hunt them.

## How to play

| Key | What it does |
|---|---|
| W A S D or arrow keys | Move the farmer |
| Space | Swing the scythe, or pluck a fruit when you stand near a tree |
| F | Catch a falling fruit |

- Each night lasts one minute. The first night brings 5 Shamblers and 1 Stalker, and every night adds one more of each.
- A flock of 4 black birds comes every night too.
- Trees that are still standing are healthy again on the next evening. A fallen tree stays down.
- You start with 5 yellow birds. A bird that is caught does not come back, so protect them.
- Yellow birds save fallen fruit by eating it. Black birds steal it.
- Every 200 fruit that the yellow birds save brings a fallen tree back to life.
- Mud slows the ground enemies. Hills and bushes block them, but not you.

<details>
<summary><b>How the nights get harder</b></summary>

| Night | Season | Shamblers | Stalkers | Black birds |
|---|---|---|---|---|
| 1 | Early Autumn | 5 | 1 | 4 |
| 4 | Mid Autumn | 8 | 4 | 4 |
| 7 | Late Autumn | 11 | 7 | 4 |
| 10 | First Frost | 14 | 10 | 4 |
| 12 | Deep Winter | 16 | 12 | 4 |
| 13 | Deep Winter | 17 | 13 | 4 |

The enemies do not come all at once. They are spread over the first 50 seconds of the night, so there is always a new enemy at the edge of the map.

</details>

**Three tips**

1. You cannot be hurt. If a Stalker is eating a tree, walk into its view. It follows you and leaves the tree alone.
2. Pluck fruit when the sky is quiet. Fruit on the ground feeds the yellow birds, but it also feeds the black ones.
3. Leave small damage to Pip and use your time for the enemies. He repairs, but he cannot fight. One Shambler bites twice as fast as Pip repairs, so he cannot save a tree while an enemy is still eating it.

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

### Pip: a behaviour tree

A behaviour tree is a list of things to try, in order of importance. Pip asks the same questions again and again: is there a damaged tree? Then go there. Am I there? Then repair it. Is every tree fine? Then stay close to the farmer.

```mermaid
flowchart TD
    A[Pip decides] --> B{Is a tree damaged?}
    B -->|yes| C[Go to the weakest tree]
    C --> D[Repair it until it is full]
    B -->|no| E[Follow the farmer]
```

The difficult part was to stop him from changing his mind. When two trees are both under attack, the weakest one changes all the time, and an early Pip ran from one to the other and back. Now he finishes what he started. He leaves only if another tree is clearly weaker, by 15% or more. If two trees are equally weak, he takes the one that was attacked first.

### Thistle: a finite state machine

Thistle is always in one of three states, and clear rules say when she may change.

```mermaid
stateDiagram-v2
    [*] --> Wander
    Wander --> Feed: enemy is close
    Feed --> Wander: enemy is dead or far away
    Wander --> Flee: 2 health or less
    Feed --> Flee: 2 health or less
    Flee --> Wander: healed next to the farmer
```

She starts a fight when an enemy is 6 cells away, but she lets it go only at 7.5 cells. This gap matters. With one number for both, she would switch on and off many times each second when an enemy stands exactly on the line. An enemy that is already eating a tree counts as closer than it is, so she defends the orchard first.

### Shambler: A* pathfinding

The map is a grid of 24 by 16 cells. A* finds the cheapest way through it. A step through mud costs three times as much as a step on grass, so a Shambler walks around a puddle if the way around is short, and through it if it is not.

Two details make it look natural:

- **It searches for all trees at the same time.** The nearest tree in a straight line may be behind a hill. The Shambler picks the one that is nearest to *walk* to.
- **The path is pulled straight.** A path on a grid has many small corners. The game removes the ones that are not needed, so enemies walk in smooth lines and do not move like chess pieces.

### Stalker: perception

A Stalker does not know where you are. It has to see you: you must be within 5 cells, inside its view of 140 degrees, and no hill may stand in between. If you come very close, it notices you from any side.

Once it follows you, it aims a little ahead of you. When it loses you, it remembers the last place for 3 seconds and searches there.

### The birds: flocking

No bird is the leader. Each one follows three simple rules: do not bump into others, fly in the same direction as the birds near you, and stay with the group. The flock comes out of these rules by itself. Yellow birds also turn away from black ones, and black birds fly to where a yellow bird is *going to be*.

### The map: procedural generation with a check

Hills, bushes and trees are placed at random at the start of every game, and the mud is new every night. A random map can be unfair, so each one must pass three questions before you see it:

1. Can every tree be reached on foot?
2. Does every side of the map have at least 3 open cells, so enemies can come from all sides?
3. Does every tree have at least 4 free cells around it, so it is not walled in?

If one answer is no, the map is thrown away and a new one is made.

## What got better with testing

It is easy to change an AI and feel that it is smarter now. So I measured it. The same scripted player played 12 games before and after each round of changes.

| Measure | Before | After |
|---|---|---|
| Walking time that enemies spend stuck on terrain | 10.2% | 0.44% |
| Times Pip changes his mind in one game | 119 | 67 |
| Time a Shambler needs to reach a tree | 4.4 s | 3.2 s |

- **Enemies get stuck less.** Three changes work together here: no diagonal steps past a corner, straight paths, and a new search as soon as an enemy has not moved for half a second.
- **Pip changes his mind less** because he now finishes a repair before he looks for the next one.
- **Shamblers arrive faster** because they choose the tree that is nearest to walk to.

The enemies got better too, not only the helpers. This is wanted: a good opponent makes the game more interesting.

## Why it is built this way

| Choice | Reason |
|---|---|
| A behaviour tree for Pip | He has a list of jobs, and some are more important than others. A tree of questions says exactly that |
| A state machine for Thistle | She has three clear moods, and only a few reasons to change. This is easy to draw and easy to check |
| A* for the ground enemies | The map is new in every game, so no path can be prepared before |
| Perception for the Stalker | An enemy that always knows where you are feels unfair. This one can be tricked |
| Simple rules for the birds | Nobody has to plan the flight of a flock. It comes out of what each bird does |
| Every map is checked | One bad map can ruin a whole game, and the player would not know why |

## What I learned

- **A character looks smart when it does not change its mind all the time.** Pip, Thistle and the Stalker all have a small gap between "start" and "stop" for this reason.
- **A simple technique in the right place is enough.** Three states are plenty for Thistle. A larger system would be harder to understand, and nobody would see a difference.
- **Show the thinking.** The sidebar shows what each character is doing. Without it, a player would only see animals running around.
- **Random needs rules.** A map can look fine and still have a tree that nobody can reach. The three questions find this before the player does.

## Limits

- It needs a keyboard, so it does not work on a phone.
- There is one level of difficulty, and no sound.
- The numbers above come from a scripted player. People play in other ways, so the result for them can be different.

## What comes next

- Sound, so that you hear when a tree is attacked while you look somewhere else.
- An easier and a harder level.
- Buttons on the screen, so that it can be played on a phone.

## Open it in Unity

1. Clone this repository.
2. In Unity Hub, choose **Add**, then **Add project from disk**, and pick this folder.
3. Open it with Unity 6000.3.25f1.
4. Press **Play**. The game builds itself, so no scene setup is needed.

To make the browser version again, choose **Orchard > Build For Web** in the Unity menu. It writes the `docs` folder, which GitHub Pages shows as a web page. Unity also writes its own `docs/index.html`, so bring back the one from this repository after a build.

## Under the hood

This part is for people who want to read the code. Each point names the file.

<details>
<summary><b>The numbers of the game</b></summary>

They are in `Core.cs`, `Enemies.cs`, `PipBehaviourTree.cs` and `ThistleFSM.cs`. The map has 24 by 16 cells, and speed is counted in cells per second.

| Who | Speed | What else |
|---|---|---|
| Farmer | 3.8 | Two swings of the scythe stop a Shambler or a Stalker |
| Pip | 4.0 | Repairs 5 health of a tree each second |
| Thistle | 4.0, and 2.8 when she wanders | Has 5 health and runs away at 2 |
| Shambler | 2.0, and less than half in mud | Bites 10 health from a tree each second |
| Stalker | 2.5, a bit more when it follows you, half in mud | Bites 9 health from a tree each second |
| Yellow birds | 3.0 | Start to turn away when a black bird is 2.5 cells near |
| Black birds | 2.7 | Rest for 10 seconds after they catch a yellow bird |

A tree has 70 health. So one Shambler needs 7 seconds to bring it down, and the farmer needs about 6 seconds to cross the whole map. There is not much time to wait.

</details>

<details>
<summary><b>What happens in every moment of the game</b></summary>

`OrchardGame.cs` does the same small list again and again, up to 60 times each second:

1. If it is time for a new enemy, put it at the edge of the map. It must be a place from where the orchard can be reached.
2. Move the farmer.
3. Let Pip decide and move, then Thistle, then every enemy and bird.
4. Take away the enemies that are dead.
5. Let the plucked fruit fall. When it lands, the birds may take it.
6. Check if the last tree has fallen, or if the night is over.

One step is never longer than a thirtieth of a second. On a slow computer the game gets slower, but nobody jumps through a hill.

</details>

<details>
<summary><b>How enemies share a tree and birds share the fruit</b></summary>

If all of them run to the same point, they stand inside each other and it looks wrong. Two small rules stop this.

- **Enemies stand around a tree.** Each one stays on the side it came from, and enemies that are too close push each other away.
- **Birds do not all fly to one fruit.** A bird takes the nearest fruit that no closer bird of its own kind is already flying to. Only if all fruit is taken, it goes to the nearest one anyway.

Both rules are short, and they are in `AStar.cs` and `Enemies.cs`.

</details>

<details>
<summary><b>How the path search saves work</b></summary>

- **It looks in a good order.** The search always continues from the place that looks cheapest. A small sorted structure, called a heap, gives this place without reading the whole list.
- **It does not run all the time.** A Shambler plans a new path every 0.6 seconds. It plans earlier when a tree falls or comes back, or when it is stuck.
- **They do not all plan at once.** Each enemy starts its clock at a different moment, so the work is spread out.

The code is in `AStar.cs`.

</details>

<details>
<summary><b>What each file does</b></summary>

| File | What it does |
|---|---|
| `OrchardGame.cs` | Runs the game: nights, waves, fruit, winning and losing |
| `PipBehaviourTree.cs` | Pip, with a small behaviour tree system of its own |
| `ThistleFSM.cs` | Thistle and her three states |
| `AStar.cs` | Pathfinding, the sight of the Stalkers, and movement |
| `Enemies.cs` | Shamblers, Stalkers and both kinds of birds |
| `MapGenerator.cs` | Makes the map and checks it |
| `TreeAndFarmer.cs` | Trees with health and fruit, and the farmer |
| `Core.cs` | All important numbers of the game in one place |
| `GameRenderer.cs` | Draws the board |
| `OrchardUI.cs` | Sidebar, messages, start and end screens |

</details>

<details>
<summary><b>Words used here</b></summary>

| Word | Meaning |
|---|---|
| Behaviour tree | A list of jobs in order of importance, checked from top to bottom |
| Finite state machine | A character is always in one of a few states, and rules say when it changes |
| A* | A search for the cheapest way through a map. You say "A star" |
| Perception | What a character can see and remember, and not what the game knows |
| Flocking | Many birds follow the same simple rules, and a group comes out of it |
| Procedural generation | The computer makes the map by rules and chance, and nobody draws it |
| Cell | One square of the map |
| Scatterling | The name of the yellow birds in the sidebar |

</details>
