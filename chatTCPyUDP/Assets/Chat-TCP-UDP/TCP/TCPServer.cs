using UnityEngine;
using System;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Collections.Concurrent;
using System.Text;

public class TCPServer : MonoBehaviour
{
    private TcpListener listener;   
    private TcpClient client;       
    private NetworkStream stream;   
    private Thread receiveThread;   

    private readonly ConcurrentQueue<Action> mainThreadActions = new ConcurrentQueue<Action>();

    public bool isRunning;

    public event Action<string> OnTextReceived;    // Llega texto
    public event Action<Texture2D> OnImageReceived; // Llega imagen

    private enum MsgType : byte { Text = 0, Image = 1 } // Tipos de mensajes

    private const int MaxFrameSize = 32 * 1024 * 1024; // Límite (32 MB)

    void Update()
    {
        // Procesar acciones encoladas desde el hilo de recepción al hilo principal
        while (mainThreadActions.TryDequeue(out var a))
        {
            try { a?.Invoke(); }
            catch (Exception e) { Debug.LogWarning("[SERVER] MainThread action err: " + e.Message); }
        }
    }

    public void StartServer(int port) // Inicia servidor en un puerto
    {
        listener = new TcpListener(IPAddress.Any, port);
        listener.Start();
        listener.BeginAcceptTcpClient(OnClientConnected, null); // Espera conexión
        isRunning = true;
        Debug.Log("[SERVER] Listening on port " + port);
    }

    private void OnClientConnected(IAsyncResult ar) // Cliente se conecta
    {
        try
        {
            client = listener.EndAcceptTcpClient(ar);
            client.NoDelay = true;
            stream = client.GetStream();
            stream.ReadTimeout = 30000;
            stream.WriteTimeout = 30000;

            Debug.Log("[SERVER] Client connected");

            // Crear hilo para recibir mensajes
            receiveThread = new Thread(ReceiveLoop) { IsBackground = true };
            receiveThread.Start();
        }
        catch (Exception e)
        {
            Debug.LogWarning("[SERVER] Accept error: " + e.Message);
        }
    }

    private static bool ReadExact(NetworkStream s, byte[] buffer, int offset, int count)
    {
        // Leer exactamente "count" bytes, si no → error/conexión cerrada
        int readTotal = 0;
        while (readTotal < count)
        {
            int r = s.Read(buffer, offset + readTotal, count - readTotal);
            if (r <= 0) return false;
            readTotal += r;
        }
        return true;
    }

    private void ReceiveLoop() // Escuchar mensajes del cliente
    {
        try
        {
            while (client != null && client.Connected)
            {
                int type = stream.ReadByte(); // Tipo de mensaje
                if (type < 0) break;

                // Leer longitud del mensaje
                byte[] lenBytes = new byte[4];
                if (!ReadExact(stream, lenBytes, 0, 4)) break;
                int length = BitConverter.ToInt32(lenBytes, 0);

                if (length < 0 || length > MaxFrameSize)
                {
                    Debug.LogWarning("[SERVER] Invalid frame length: " + length);
                    break;
                }

                // Leer contenido (texto o imagen)
                byte[] payload = new byte[length];
                if (!ReadExact(stream, payload, 0, length)) break;

                if ((MsgType)type == MsgType.Text)
                {
                    // Texto recibido
                    string msg = Encoding.UTF8.GetString(payload);
                    mainThreadActions.Enqueue(() => OnTextReceived?.Invoke(msg));
                }
                else
                {
                    // Imagen recibida
                    byte[] img = payload;
                    mainThreadActions.Enqueue(() =>
                    {
                        try
                        {
                            var tex = new Texture2D(2, 2);
                            tex.LoadImage(img);
                            OnImageReceived?.Invoke(tex);
                        }
                        catch (Exception e) { Debug.LogWarning("[SERVER] LoadImage error: " + e.Message); }
                    });
                }
            }
        }
        catch (Exception e)
        {
            Debug.LogWarning("[SERVER] Receive error: " + e.Message);
        }
        finally
        {
            // Cerrar conexión
            try { stream?.Close(); } catch { }
            try { client?.Close(); } catch { }
            Debug.Log("[SERVER] Client disconnected.");
        }
    }

    public void SendText(string msg) // Enviar texto
    {
        if (stream == null) return;
        try
        {
            byte[] data = Encoding.UTF8.GetBytes(msg);
            SendFrame(MsgType.Text, data);
        }
        catch (Exception e) { Debug.LogWarning("[SERVER] SendText error: " + e.Message); }
    }

    public void SendImage(Texture2D tex) // Enviar imagen
    {
        if (stream == null) return;
        try
        {
            byte[] data = tex.EncodeToPNG();
            if (data.Length > MaxFrameSize)
            {
                Debug.LogWarning($"[SERVER] Image too large ({data.Length} bytes).");
                return;
            }
            SendFrame(MsgType.Image, data);
        }
        catch (Exception e) { Debug.LogWarning("[SERVER] SendImage error: " + e.Message); }
    }

    private void SendFrame(MsgType type, byte[] data) // Empaquetar y enviar frame
    {
        byte[] lenBytes = BitConverter.GetBytes(data.Length);
        byte[] header = new byte[1 + 4];
        header[0] = (byte)type; // Tipo de mensaje
        Array.Copy(lenBytes, 0, header, 1, 4); // Longitud

        stream.Write(header, 0, header.Length);
        stream.Write(data, 0, data.Length);
        stream.Flush();
    }
}
