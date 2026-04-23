using System;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using UnityEngine;

[Serializable]
public class EmotionPacket
{
    public string dominantEmotion;
    public float fearScore;

    public float angry;
    public float disgust;
    public float fear;
    public float happy;
    public float neutral;
    public float sad;
    public float surprise;

    public double timestamp;
}

public class EmotionReceiver : MonoBehaviour
{
    public int listenPort = 5053;
    public bool startListening = true;

    private UdpClient udpClient;
    private Thread receiveThread;
    private bool isRunning;

    private readonly object packetLock = new object();
    private EmotionPacket latestPacket;
    private bool hasPacket = false;

    public bool HasPacket
    {
        get
        {
            lock (packetLock)
            {
                return hasPacket;
            }
        }
    }

    public EmotionPacket GetLatestPacket()
    {
        lock (packetLock)
        {
            return latestPacket;
        }
    }

    private void Start()
    {
        bool allowCamera = GameSettings.Instance != null && GameSettings.Instance.allowCameraEmotionTracking;

        if (!allowCamera)
        {
            Debug.Log("[EmotionReceiver] Camera tracking disabled. Receiver not started.");
            return;
        }

        if (startListening)
            StartReceiver();
    }

    public void StartReceiver()
    {
        try
        {
            udpClient = new UdpClient(listenPort);
            isRunning = true;

            receiveThread = new Thread(ReceiveLoop);
            receiveThread.IsBackground = true;
            receiveThread.Start();

            Debug.Log("[EmotionReceiver] Listening on UDP port " + listenPort);
        }
        catch (Exception e)
        {
            Debug.LogError("[EmotionReceiver] Failed to start: " + e.Message);
        }
    }

    private void ReceiveLoop()
    {
        IPEndPoint remoteEndPoint = new IPEndPoint(IPAddress.Any, listenPort);

        while (isRunning)
        {
            try
            {
                byte[] data = udpClient.Receive(ref remoteEndPoint);
                string json = Encoding.UTF8.GetString(data);

                EmotionPacket packet = JsonUtility.FromJson<EmotionPacket>(json);

                lock (packetLock)
                {
                    latestPacket = packet;
                    hasPacket = true;
                }
            }
            catch (SocketException)
            {
                if (isRunning)
                    Debug.LogWarning("[EmotionReceiver] Socket closed unexpectedly.");
            }
            catch (Exception e)
            {
                if (isRunning)
                    Debug.LogWarning("[EmotionReceiver] Receive error: " + e.Message);
            }
        }
    }

    private void OnApplicationQuit()
    {
        Shutdown();
    }

    private void OnDestroy()
    {
        Shutdown();
    }

    private void Shutdown()
    {
        isRunning = false;

        try
        {
            udpClient?.Close();
            udpClient = null;
        }
        catch { }

        try
        {
            if (receiveThread != null && receiveThread.IsAlive)
                receiveThread.Join(200);
        }
        catch { }
    }
}