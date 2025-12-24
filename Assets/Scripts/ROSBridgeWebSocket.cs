using UnityEngine;
using System;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

/// <summary>
///      ROSBridge  WebSocket
///       ROS2
/// </summary>
public class ROSBridgeWebSocket : MonoBehaviour
{
    [Header(" ")]
    [SerializeField] private string rosbridgeUrl = "ws://localhost:9090";
    [SerializeField] private bool autoConnect = true;

    private ClientWebSocket webSocket;
    private CancellationTokenSource cancellationToken;
    private bool isConnected = false;

    public event Action<string, JObject> OnMessageReceived;

    private async void Start()
    {
        Application.runInBackground = true;

        if (autoConnect)
        {
            await Connect();
        }
    }

    /// <summary>
    ///   ROSBridge 
    /// </summary>
    public async Task Connect()
    {
        try
        {
            webSocket = new ClientWebSocket();
            cancellationToken = new CancellationTokenSource();

            Debug.Log($"  ROSBridge: {rosbridgeUrl}");
            await webSocket.ConnectAsync(new Uri(rosbridgeUrl), cancellationToken.Token);

            isConnected = true;
            Debug.Log("   ROSBridge!");

            _ = ReceiveMessages();
        }
        catch (Exception e)
        {
            Debug.LogError($"   ROSBridge: {e.Message}");
            isConnected = false;
        }
    }

    /// <summary>
    ///     ROS
    /// </summary>
    public async Task Publish<T>(string topic, string messageType, T message)
    {
        if (!isConnected)
        {
            Debug.LogWarning("   ROSBridge");
            return;
        }

        var publishMsg = new
        {
            op = "publish",
            topic = topic,
            type = messageType,
            msg = message
        };

        await SendMessage(publishMsg);
    }

    /// <summary>
    ///    ROS
    /// </summary>
    public async Task Subscribe(string topic, string messageType = null)
    {
        if (!isConnected)
        {
            Debug.LogWarning("   ROSBridge");
            return;
        }

        var subscribeMsg = new
        {
            op = "subscribe",
            topic = topic,
            type = messageType
        };

        await SendMessage(subscribeMsg);
        Debug.Log($"  : {topic}");
    }

    /// <summary>
    ///   
    /// </summary>
    public async Task Unsubscribe(string topic)
    {
        if (!isConnected)
            return;

        var unsubscribeMsg = new
        {
            op = "unsubscribe",
            topic = topic
        };

        await SendMessage(unsubscribeMsg);
    }

    /// <summary>
    ///   (advertise)
    /// </summary>
    public async Task Advertise(string topic, string messageType)
    {
        if (!isConnected)
        {
            Debug.LogWarning("   ROSBridge");
            return;
        }

        var advertiseMsg = new
        {
            op = "advertise",
            topic = topic,
            type = messageType
        };

        await SendMessage(advertiseMsg);
        Debug.Log($" : {topic} ({messageType})");
    }

    /// <summary>
    ///    WebSocket
    /// </summary>
    private async Task SendMessage(object message)
    {
        try
        {
            string json = JsonConvert.SerializeObject(message);
            byte[] buffer = Encoding.UTF8.GetBytes(json);

            await webSocket.SendAsync(
                new ArraySegment<byte>(buffer),
                WebSocketMessageType.Text,
                true,
                cancellationToken.Token
            );
        }
        catch (Exception e)
        {
            Debug.LogError($"  : {e.Message}");
        }
    }

    /// <summary>
    ///    ROSBridge
    /// </summary>
    private async Task ReceiveMessages()
    {
        byte[] buffer = new byte[1024 * 1024]; // 1 MB

        while (isConnected && webSocket.State == WebSocketState.Open)
        {
            try
            {
                var messageBuilder = new StringBuilder();
                WebSocketReceiveResult result;

                do
                {
                    result = await webSocket.ReceiveAsync(
                        new ArraySegment<byte>(buffer),
                        cancellationToken.Token
                    );

                    if (result.MessageType == WebSocketMessageType.Text)
                    {
                        string chunk = Encoding.UTF8.GetString(buffer, 0, result.Count);
                        messageBuilder.Append(chunk);
                    }
                    else if (result.MessageType == WebSocketMessageType.Close)
                    {
                        Debug.Log("ROSBridge  '");
                        isConnected = false;
                        return;
                    }

                } while (!result.EndOfMessage); //    

                if (messageBuilder.Length > 0)
                {
                    string message = messageBuilder.ToString();
                    ProcessMessage(message);
                }
            }
            catch (Exception e)
            {
                Debug.LogError($"  : {e.Message}");
                isConnected = false;
            }
        }
    }

    /// <summary>
    ///   
    /// </summary>
    private void ProcessMessage(string message)
    {
        try
        {
            JObject json = JObject.Parse(message);
            string op = json["op"]?.ToString();

            if (op == "publish")
            {
                string topic = json["topic"]?.ToString();
                JObject msg = json["msg"] as JObject;

                Debug.Log($" ROSBridge : topic={topic}");

                if (OnMessageReceived != null)
                {
                    int subscriberCount = OnMessageReceived.GetInvocationList().Length;
                    Debug.Log($"    {subscriberCount}   {topic}");
                    OnMessageReceived.Invoke(topic, msg);
                    Debug.Log($"   Event   {topic}");
                }
                else
                {
                    Debug.LogWarning($"      OnMessageReceived!");
                }
            }
        }
        catch (Exception e)
        {
            Debug.LogError($"  : {e.Message}");
        }
    }

    /// <summary>
    ///   
    /// </summary>
    public bool IsConnected()
    {
        return isConnected && webSocket != null && webSocket.State == WebSocketState.Open;
    }

    private async void OnDestroy()
    {
        if (webSocket != null && webSocket.State == WebSocketState.Open)
        {
            cancellationToken?.Cancel();
            await webSocket.CloseAsync(WebSocketCloseStatus.NormalClosure, "Closing", CancellationToken.None);
        }
        webSocket?.Dispose();
    }

    private void OnApplicationQuit()
    {
        cancellationToken?.Cancel();
    }
}
