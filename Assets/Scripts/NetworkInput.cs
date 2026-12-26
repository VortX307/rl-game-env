
using System;
using System.Collections.Concurrent;
using System.Net;
using UnityEngine;
using WebSocketSharp;
using WebSocketSharp.Server;
using System.Collections.Generic;


public class NetworkInput : MonoBehaviour
{
    private List<CarController> cars = new List<CarController>();
    private List<RoadRaycastSensor> roadSensors = new List<RoadRaycastSensor>();
    private List<LapTracker> lapTrackers = new List<LapTracker>();

    [SerializeField] private int port = 2027;
    private WebSocketServer server;

    [SerializeField] private GameObject carPrefab;
    [SerializeField] private Transform spawnPoint;

    [Header("Track References")]
    [SerializeField] private TrackPath trackPath;
    [SerializeField] private Transform startLine;
    [SerializeField] private Transform bufferGate;

    private bool initialized = false;

    private int carCount;
    private int trackNumber;
    private int raycastCount;
    private float raycastLength;

    private float[][] latestRoadReadings;
    private int[] lastPathSegments;
    private int simulationStep;

    [Serializable]
    public class CarActionData
    {
        public int car_id;
        public float steering;
        public float throttle;
        public float brake;
    }

    [Serializable]
    public class ActionBatchData
    {
        public string type;
        public CarActionData[] actions;
    }

    [Serializable]
    public class InitializationData
    {
        public string type;
        public int car_count;
        public int track_number;
        public int raycast_count;
        public float raycast_length;
    }

    [Serializable]
    public class MessageEnvelope
    {
        public string type;
    }

    [Serializable]
    public class CarObservationData
    {
        public int car_id;
        public bool is_on_road;
        public float[] raycast_readings;
        public bool finished_lap;
        public int lap_count;
        public float speed;
        public float spline_distance;
        public float track_progress;
        public float heading_error;
        public bool track_metrics_valid;
    }

    [Serializable]
    public class ObservationBatchData
    {
        public string type;
        public int step;
        public float raycast_length;
        public CarObservationData[] cars;
    }

    private readonly ConcurrentQueue<InitializationData> initializationQueue = new ConcurrentQueue<InitializationData>();

    private readonly ConcurrentQueue<ActionBatchData> actionBatchQueue = new ConcurrentQueue<ActionBatchData>();

    private readonly ConcurrentQueue<string> errorQueue = new ConcurrentQueue<string>();

    private void OnMessageReceived(string message)
    {
        try
        {
            MessageEnvelope envelope =
                JsonUtility.FromJson<MessageEnvelope>(message);

            if (envelope == null)
                return;

            if (envelope.type == "initialization")
            {
                InitializationData init =
                    JsonUtility.FromJson<InitializationData>(message);

                initializationQueue.Enqueue(init);
            }
            else if (envelope.type == "action")
            {
                ActionBatchData batch =
                    JsonUtility.FromJson<ActionBatchData>(message);

                if (batch != null && batch.actions != null)
                {
                    actionBatchQueue.Enqueue(batch);
                }
            }
        }
        catch (Exception e)
        {
            errorQueue.Enqueue(e.Message);
        }
    }

    private void InitializeEnvironment(InitializationData data)
    {
        if (initialized)
            return;

        if (data == null || data.car_count <= 0)
            return;

        if (data.track_number != 0)
            return;

        if (data.raycast_count <= 0 || data.raycast_length <= 0f)
            return;

        if (carPrefab == null || spawnPoint == null)
            return;

        if (trackPath == null || !trackPath.IsReady)
        {
            Debug.LogError("NetworkInput: TrackPath is missing or invalid.");
            return;
        }

        if (startLine == null || bufferGate == null)
        {
            Debug.LogError("NetworkInput: StartLine or BufferGate is missing.");
            return;
        }

        carCount = data.car_count;
        trackNumber = data.track_number;
        raycastCount = data.raycast_count;
        raycastLength = data.raycast_length;

        cars.Clear();
        roadSensors.Clear();
        lapTrackers.Clear();

        for (int i = 0; i < carCount; i++)
        {
            GameObject spawnedCar = Instantiate(
                carPrefab,
                spawnPoint.position,
                spawnPoint.rotation
            );

            CarController carController =
                spawnedCar.GetComponent<CarController>();

            RoadRaycastSensor sensor =
                spawnedCar.GetComponent<RoadRaycastSensor>();

            LapTracker lapTracker =
                spawnedCar.GetComponent<LapTracker>();

            if (carController == null ||
                sensor == null ||
                lapTracker == null)
            {
                Debug.LogError($"Car {i} is missing a required component.");

                foreach (GameObject spawned in GetSpawnedCars())
                {
                    Destroy(spawned);
                }

                Destroy(spawnedCar);

                cars.Clear();
                roadSensors.Clear();
                lapTrackers.Clear();

                return;
            }

            sensor.Initialize(raycastCount, raycastLength);
            lapTracker.Initialize(startLine, bufferGate);

            cars.Add(carController);
            roadSensors.Add(sensor);
            lapTrackers.Add(lapTracker);
        }

        latestRoadReadings = new float[carCount][];
        lastPathSegments = new int[carCount];

        for (int i = 0; i < carCount; i++)
        {
            lastPathSegments[i] = -1;
        }

        simulationStep = 0;
        initialized = true;

        Debug.Log($"Environment initialized with {carCount} cars.");
    }

    private List<GameObject> GetSpawnedCars()
    {
        List<GameObject> spawnedCars = new List<GameObject>();

        foreach (CarController car in cars)
        {
            if (car != null)
                spawnedCars.Add(car.gameObject);
        }

        return spawnedCars;
    }

    private bool ApplyActionBatch(ActionBatchData batch)
    {
        if (batch == null || batch.actions == null)
            return false;

        if (batch.actions.Length != cars.Count)
            return false;

        bool[] received = new bool[cars.Count];

        foreach (CarActionData action in batch.actions)
        {
            if (action == null)
                return false;

            int id = action.car_id;

            if (id < 0 || id >= cars.Count)
            {
                Debug.LogWarning($"Invalid car ID: {id}");
                return false;
            }

            if (received[id])
                return false;

            received[id] = true;
        }

        foreach (CarActionData action in batch.actions)
        {
            cars[action.car_id].GetInputs(
                action.steering,
                action.throttle,
                action.brake
            );
        }

        return true;
    }

    private void SendObservations()
    {
        ObservationBatchData observation = new ObservationBatchData();

        observation.type = "observation";
        observation.step = simulationStep;
        observation.raycast_length = raycastLength;
        observation.cars = new CarObservationData[carCount];

        for (int i = 0; i < cars.Count; i++)
        {
            latestRoadReadings[i] = roadSensors[i].GetReadings();

            bool finishedLap = lapTrackers[i].UpdateLap();

            float splineDistance;
            float trackProgress;
            float headingError;

            bool metricsValid = trackPath.TryGetMetrics(
                cars[i].transform.position,
                cars[i].transform.forward,
                ref lastPathSegments[i],
                out splineDistance,
                out trackProgress,
                out headingError
            );

            observation.cars[i] = new CarObservationData
            {
                car_id = i,
                is_on_road = roadSensors[i].IsOnRoad,
                raycast_readings = latestRoadReadings[i],
                finished_lap = finishedLap,
                lap_count = lapTrackers[i].LapCount,
                speed = cars[i].Speed,
                spline_distance = splineDistance,
                track_progress = trackProgress,
                heading_error = headingError,
                track_metrics_valid = metricsValid
            };
        }

        string json = JsonUtility.ToJson(observation);

        try
        {
            if (server != null)
            {
                server.WebSocketServices["/"].Sessions.Broadcast(json);
            }
        }
        catch (Exception e)
        {
            Debug.LogWarning("Failed to send observations: " + e.Message);
        }
    }

    private void StartServer()
    {
        try
        {
            server = new WebSocketServer(IPAddress.Loopback, port);

            ControlWebSocketBehavior.MessageReceived += OnMessageReceived;

            server.AddWebSocketService<ControlWebSocketBehavior>("/");
            server.Start();

            Debug.Log($"Server started at ws://127.0.0.1:{port}");
        }
        catch (Exception e)
        {
            Debug.LogError("Server startup failed: " + e);
        }
    }

    void Start()
    {
        Time.fixedDeltaTime = 1f / 120f;
        Physics.simulationMode = SimulationMode.Script;

        StartServer();
    }

    void Update()
    {
        while (errorQueue.TryDequeue(out string error))
        {
            Debug.LogWarning("Invalid message: " + error);
        }

        while (initializationQueue.TryDequeue(out InitializationData init))
        {
            InitializeEnvironment(init);
        }

        if (!initialized)
            return;

        if (actionBatchQueue.TryDequeue(out ActionBatchData batch))
        {
            if (ApplyActionBatch(batch))
            {
                foreach (CarController currentCar in cars)
                {
                    currentCar.RunPhysicsStep();
                }

                Physics.Simulate(Time.fixedDeltaTime);

                simulationStep++;
                SendObservations();
            }
        }
    }

    private void OnDestroy()
    {
        ControlWebSocketBehavior.MessageReceived -= OnMessageReceived;

        if (server != null)
        {
            server.Stop();
            server = null;
        }

        foreach (CarController currentCar in cars)
        {
            if (currentCar != null)
            {
                currentCar.GetInputs(0f, 0f, 0f);
            }
        }

        Physics.simulationMode = SimulationMode.FixedUpdate;
    }
}


public class ControlWebSocketBehavior : WebSocketBehavior
{
    public static event Action<string> MessageReceived;

    protected override void OnMessage(MessageEventArgs e)
    {
        if (e.IsText)
        {
            MessageReceived?.Invoke(e.Data);
        }
    }

    protected override void OnOpen()
    {
        Debug.Log("client connected.");
    }

    protected override void OnClose(CloseEventArgs e)
    {
        MessageReceived?.Invoke(
            "{\"type\":\"disconnect\"}"
        );
    }
}
