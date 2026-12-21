using System;
using System.Collections.Concurrent;
using System.Net;
using UnityEngine;
using WebSocketSharp;
using WebSocketSharp.Server;


public class NetworkInput : MonoBehaviour
{

    [SerializeField] private int port = 2027;
    [SerializeField] CarController car;
    private WebSocketServer server;

    public class ActionData
    {
        public string type;
        public float steering;
        public float throttle;
        public float brake;
    }
    
    private readonly ConcurrentQueue<ActionData> inputQueue = new ConcurrentQueue<ActionData>();

    private void OnMessageReceived(string message)
    {
        try
        {
            ActionData data = JsonUtility.FromJson<ActionData>(message);

            if (data == null || data.type != "action")
                return;

            inputQueue.Enqueue(data);
        }
        catch (Exception e)
        {
            Debug.LogWarning("Invalid message: " + e.Message);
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
        StartServer();
    }

    void Update()
    {
        ActionData latest = null;

        while (inputQueue.TryDequeue(out ActionData next))
        {
            latest = next;
        }

        if (latest != null && car != null)
        {
            car.GetInputs(
                latest.steering,
                latest.throttle,
                latest.brake
            );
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

        if (car != null)
        {
            car.GetInputs(0f, 0f, 0f);
        }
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
