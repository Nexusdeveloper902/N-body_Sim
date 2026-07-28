# N-Body Simulation

A real-time N-body gravitational simulation built with Unity and C#. Simulates the gravitational interactions between multiple celestial bodies using Newtonian mechanics, with interactive controls and orbital trajectory prediction.

> **Note:** This is an early prototype built primarily as a learning exercise in N-body simulation. It is not feature-complete or production-ready.

## Overview

This project is an interactive physics sandbox that models gravitational forces between massive bodies in 3D space. Each body exerts a gravitational pull on every other body according to Newton's law of universal gravitation, creating emergent orbital patterns, slingshot effects, and complex multi-body dynamics.

The simulation is built on Unity's game engine, leveraging its rendering and physics infrastructure while implementing custom N-body calculations in C#.

## Features

- **N-Body Gravity System** -- Pairwise gravitational force calculations between all bodies
- **Interactive Spawning** -- Place bodies with customizable mass, position, and velocity
- **Orbit Prediction** -- Numerical integration for future orbital trajectory prediction
- **Orbit Visualization** -- Real-time line rendering of predicted paths
- **Camera Controls** -- Orbit, pan, zoom, and focus on bodies
- **Time Controls** -- Pause, slow, normal, and fast simulation speed
- **Body Selection** -- Click to inspect body properties
- **Runtime UI** -- In-game parameter controls

## Architecture

| Script | Purpose |
|--------|---------|
| `Planet.cs` | Body with mass, velocity, position, and gravitational properties |
| `PlanetGravitySystem.cs` | Pairwise N-body gravity calculations |
| `PlanetSpawner.cs` | Body creation and initialization |
| `SimulationManager.cs` | Global simulation state management |
| `SimulationTimeController.cs` | Time scale controls |
| `OrbitPredictor.cs` | Numerical integration for orbit prediction |
| `OrbitVisualizer.cs` | Line rendering of orbital trajectories |
| `OrbitVisualizationManager.cs` | Lifecycle management of orbit visualizations |
| `CameraController.cs` | Orbiting camera system |
| `SelectionManager.cs` | Body selection via raycasting |
| `RuntimeUIBuilder.cs` | Dynamic runtime UI construction |
| `UIAutoHookup.cs` | Automatic UI-to-simulation wiring |

## Getting Started

### Prerequisites

- Unity 2022.3 LTS or later
- Git LFS (for asset files)

### Setup

```bash
git clone https://github.com/Nexusdeveloper902/N-body_Sim.git
```

Open the project in Unity Hub and open the `N-body simulation` scene under `Assets/Scenes/`.

## Usage

1. Press Play to start the simulation
2. Use the UI panel to spawn bodies with custom properties
3. Click bodies to inspect their mass, velocity, and position
4. Toggle orbit prediction to visualize future trajectories
5. Adjust time scale to speed up or slow down time
6. Use mouse to orbit, pan, and zoom the camera

## Physics Model

The simulation uses Newton's law of universal gravitation:

```
F = G * (m1 * m2) / r^2
```

Each frame computes gravitational forces between all body pairs, producing:

- Stable elliptical orbits around dominant masses
- Gravitational slingshot maneuvers
- Chaotic three-body and multi-body interactions

## License

MIT License. See [LICENSE](LICENSE) for details.
