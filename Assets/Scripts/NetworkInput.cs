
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

    [SerializeField] private int port = 2027;
    private WebSocketServer server;

    [SerializeField] private GameObject carPrefab;
    [SerializeField] private Transform spawnPoint;

    private bool initialized = false;

    private int carCount;
    private int trackNumber;
    private int raycastCount;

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
    }

    [Serializable]
    public class MessageEnvelope
    {
        public string type;
    }

    private readonly ConcurrentQueue<InitializationData> initializationQueue =
        new ConcurrentQueue<InitializationData>();

    private readonly ConcurrentQueue<ActionBatchData> actionBatchQueue =
        new ConcurrentQueue<ActionBatchData>();

    private readonly ConcurrentQueue<string> errorQueue =
        new ConcurrentQueue<string>();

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

        if (data.raycast_count <= 0)
            return;

        if (carPrefab == null || spawnPoint == null)
            return;

        carCount = data.car_count;
        trackNumber = data.track_number;
        raycastCount = data.raycast_count;

        cars.Clear();

        for (int i = 0; i < carCount; i++)
        {
            GameObject spawnedCar = Instantiate(
                carPrefab,
                spawnPoint.position,
                spawnPoint.rotation
            );

            CarController networkCarController =
                spawnedCar.GetComponent<CarController>();

            if (networkCarController == null)
            {
                Debug.LogError($"Car {i} no controller");

                foreach (CarController spawned in cars)
                {
                    Destroy(spawned.gameObject);
                }

                Destroy(spawnedCar);
                cars.Clear();
                return;
            }

            cars.Add(networkCarController);
        }

        initialized = true;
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
