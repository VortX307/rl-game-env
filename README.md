# RL Game

**A Unity-based vehicle simulation environment for Reinforcement Learning.**

RL Game is an experimental vehicle simulation environment built in Unity, designed to connect with external Python applications through WebSockets. It provides a configurable, multi-vehicle simulation where cars can be controlled by Python agents and receive real-time observations from the simulation.

The project aims to provide a foundation for developing, training, and evaluating Reinforcement Learning agents in a simulated driving environment.

> **Development Status: Alpha**
>
> RL Game is under active development. Features, APIs, and communication protocols may change between releases.

---

## Features

- **Multi-Vehicle Simulation:** Spawn and control multiple vehicles within the same simulation environment.
- **Python Integration:** Communicate with external Python programs using WebSockets.
- **Configurable Physics Rate:** Supports manually controlled physics simulation, currently configured for 120 Hz.
- **Raycast-Based Road Sensing:** Directional sensors estimate distances to road boundaries.
- **Road Detection:** Determine whether individual wheel positions are on the road.
- **Track Progress:** Estimate vehicle progress along a track using an ordered centreline waypoint system.
- **Lap Detection:** Detect completed laps using directional checkpoint crossings.
- **Vehicle Telemetry:** Return vehicle speed, heading error, track distance, and other observations to Python.
- **Configurable Sensors:** Specify the number of raycasts and their maximum detection distance during initialization.

## Technology Stack

| Component | Technology |
|---|---|
| Simulation Engine | Unity |
| Programming Language | C# |
| External Controller | Python |
| Communication | WebSockets |
| Python WebSocket Library | `websockets` |
| Vehicle Physics | Unity Rigidbody and WheelColliders |

---

## Project Architecture

RL Game is divided into two primary components.

### Unity Simulation

Unity is responsible for:
- Vehicle physics and simulation.
- Vehicle spawning and management.
- Applying control inputs.
- Road-boundary sensing.
- Track progress and lap detection.
- Generating observations.
- Hosting the WebSocket server.

### Python Controller

Python is responsible for:
- Connecting to the Unity simulation.
- Initializing the simulation environment.
- Sending vehicle control actions.
- Receiving observations.
- Processing simulation data.
- Implementing Reinforcement Learning algorithms and reward functions.

### Communication Flow

The simulation follows a step-synchronized communication model:

1. Python connects to the Unity WebSocket server.
2. Python sends an initialization message.
3. Unity spawns the requested number of vehicles and initializes their sensors.
4. Python sends an action batch containing control inputs for each vehicle.
5. Unity applies the actions and advances physics by one simulation step.
6. Unity collects observations and sends them back to Python.
7. Python processes the observations and sends the next action batch.

Each valid action batch advances the simulation by one physics step.

---

## Getting Started

### Requirements

**Unity**
- Unity Editor compatible with the project version.
- Windows Build Support for Windows standalone builds.

**Python**
- Python installed and accessible from the terminal.
- The `websockets` package.

### 1. Clone the Repository

```bash
git clone <repository-url>
cd RL-Game
```

Alternatively, download the repository as a ZIP and extract it.

### 2. Open the Unity Project

1. Open Unity Hub.
2. Select **Add Project**.
3. Select the cloned RL Game folder.
4. Open the project using the appropriate Unity Editor version.
5. Open the main simulation scene.

Allow Unity to import the project assets and compile the scripts.

### 3. Install Python Dependencies

Install the required WebSocket library:

```bash
pip install websockets
```

### 4. Run the Simulation

Start the Unity simulation or launch the standalone Windows build.

The WebSocket server starts at:

```text
ws://127.0.0.1:2027
```

Once the server is running, start the Python controller.

---

## Python Communication Protocol

Communication between Python and Unity uses JSON messages over WebSockets.

### Initialization

Python sends an initialization message to configure the environment.

```json
{
    "type": "initialization",
    "car_count": 2,
    "track_number": 0,
    "raycast_count": 8,
    "raycast_length": 10.0
}
```

| Parameter | Description |
|---|---|
| `car_count` | Number of vehicles to spawn. |
| `track_number` | Track selection identifier. |
| `raycast_count` | Number of directional sensors per vehicle. |
| `raycast_length` | Maximum sensor range in metres. |

### Action Batch

Python sends an action batch containing the inputs for all spawned vehicles.

```json
{
    "type": "action",
    "actions": [
        {
            "car_id": 0,
            "steering": 0.5,
            "throttle": 1.0,
            "brake": 0.0
        },
        {
            "car_id": 1,
            "steering": -0.2,
            "throttle": 0.8,
            "brake": 0.0
        }
    ]
}
```

Control input ranges:

| Input | Range |
|---|---|
| Steering | -1.0 to 1.0 |
| Throttle | 0.0 to 1.0 |
| Brake | 0.0 to 1.0 |

Each vehicle must have a unique `car_id`, starting from zero.

### Observation Batch

After each physics step, Unity returns an observation message.

```json
{
    "type": "observation",
    "step": 1,
    "raycast_length": 10.0,
    "cars": [
        {
            "car_id": 0,
            "is_on_road": true,
            "raycast_readings": [
                0.85, 0.92, 1.0, 0.75,
                0.62, 0.70, 0.88, 0.95
            ],
            "finished_lap": false,
            "lap_count": 0,
            "speed": 65.4,
            "spline_distance": 125.6,
            "track_progress": 0.32,
            "heading_error": -4.5,
            "track_metrics_valid": true
        }
    ]
}
```

### Observation Parameters

| Parameter | Description |
|---|---|
| `car_id` | Vehicle identifier. |
| `is_on_road` | Whether all four wheel probes detect the road. |
| `raycast_readings` | Normalized directional road-boundary distances. |
| `finished_lap` | True for the simulation step in which a lap is completed. |
| `lap_count` | Total completed laps. |
| `speed` | Vehicle speed in km/h. |
| `spline_distance` | Distance along the track centreline, in metres. |
| `track_progress` | Estimated track completion, from 0.0 to 1.0. |
| `heading_error` | Signed angular difference between vehicle heading and track direction, in degrees. |
| `track_metrics_valid` | Indicates whether valid track measurements were obtained. |

**Raycast readings:** Values are normalized between 0.0 and 1.0. A value of 1.0 indicates that no road edge was detected within the configured maximum range.

**Track progress:** Represents the estimated percentage of the current lap completed, expressed as a value between 0.0 and 1.0.

**Spline distance:** Currently calculated using the ordered track centreline waypoints. It is a polyline approximation rather than a direct measurement from the EasyRoads spline.

---

## Simulation Configuration

The current simulation uses a manually controlled physics loop.

| Parameter | Current Configuration |
|---|---|
| Physics Frequency | 120 Hz |
| Physics Timestep | 1/120 seconds |
| Communication Protocol | WebSocket |
| Default Port | 2027 |
| Default Server Address | 127.0.0.1 |
| Simulation Control | Python action batches |

Python waits for an observation after each action batch, allowing the simulation to advance in synchronized steps rather than relying on rendering frame rates.

---

## Development Roadmap

The following are potential development directions for RL Game:

- [ ] Improve road-boundary sensing accuracy and performance.
- [ ] Expand track selection and environment configuration.
- [ ] Improve lap detection and track progress estimation.
- [ ] Add additional vehicle observations and telemetry.
- [ ] Implement more robust simulation reset functionality.
- [ ] Integrate Reinforcement Learning training workflows.
- [ ] Add support for saving and loading simulation configurations.
- [ ] Improve multi-agent simulation and scalability.
- [ ] Add tools for visualizing observations and training performance.

---

## Releases

Development builds and packaged releases are published through GitHub Releases.

### Current Release

**v0.1.0-alpha.1**

The initial Alpha release establishes the Unity simulation, Python communication architecture, and foundational vehicle sensing and telemetry systems.

See the [Releases](../../releases) page for available downloads and release notes.

---

## Contributing

RL Game is an experimental project under active development.

Contributions, bug reports, and suggestions are welcome. Please report issues through the repository's GitHub Issues section.

---

## Credits and Attributions

Read [ATTRIBUTIONS.md](ATTRIBUTIONS.md) for credits related to sound, 3D models, and other third-party assets used in this project.

---

## License

Check the repository's license information before redistributing or modifying this project. Third-party assets may have separate licensing and attribution requirements.