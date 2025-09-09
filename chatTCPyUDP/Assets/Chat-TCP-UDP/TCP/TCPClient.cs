using UnityEngine;
using System;
using System.Net.Sockets;
using System.Threading;
using System.Collections.Concurrent;
using System.Text;

public class TCPClient : MonoBehaviour
{
    private TcpClient client;
    private NetworkStream stream;
    private Thread receiveThread;

    private readonly ConcurrentQueue<Action> mainThreadActions = new ConcurrentQueue<Action>();

    public bool isConnected;

    public event Action<string> OnTextReceived;   // Evento para recibir mensajes de texto
    public event Action<Texture2D> OnImageReceived; // Evento para recibir imágenes

    private enum MsgType : byte { Text = 0, Image = 1 } // Tipos de mensajes

    private const int MaxFrameSize = 32 * 1024 * 1024; // Tamaño máximo permitido (32MB)

    void Update()
    {
        // Procesar acciones encoladas desde el hilo de recepción al hilo principal (Unity no permite modificar UI desde otros hilos)
        while (mainThreadActions.TryDequeue(out var a))
        {
            try { a?.Invoke(); }
            catch (Exception e) { Debug.LogWarning("[CLIENT] MainThread action err: " + e.Message); }
        }
    }

    public void ConnectToServer(string ip, int port) // Conectar al servidor
    {
        client = new TcpClient();
        client.NoDelay = true; // Evita retrasos en envío TCP
        client.Connect(ip, port);

        stream = client.GetStream();
        stream.ReadTimeout = 30000;
        stream.WriteTimeout = 30000;

        isConnected = true;

        // Crear hilo para escuchar mensajes del servidor
        receiveThread = new Thread(ReceiveLoop) { IsBackground = true };
        receiveThread.Start();

        Debug.Log("[CLIENT] Connected to " + ip + ":" + port);
    }

    private static bool ReadExact(NetworkStream s, byte[] buffer, int offset, int count)
    {
        // Leer exactamente "count" bytes, si no se logra → conexión cerrada
        int readTotal = 0;
        while (readTotal < count)
        {
            int r = s.Read(buffer, offset + readTotal, count - readTotal);
            if (r <= 0) return false;
            readTotal += r;
        }
        return true;
    }

    private void ReceiveLoop() // Hilo secundario: recibir datos
    {
        try
        {
            while (client != null && client.Connected)
            {
                int type = stream.ReadByte(); // Leer tipo de mensaje
                if (type < 0) break;

                // Leer longitud del mensaje
                byte[] lenBytes = new byte[4];
                if (!ReadExact(stream, lenBytes, 0, 4)) break;
                int length = BitConverter.ToInt32(lenBytes, 0);

                if (length < 0 || length > MaxFrameSize)
                {
                    Debug.LogWarning("[CLIENT] Invalid frame length: " + length);
                    break;
                }

                // Leer payload (texto o imagen)
                byte[] payload = new byte[length];
                if (!ReadExact(stream, payload, 0, length)) break;

                if ((MsgType)type == MsgType.Text)
                {
                    // Decodificar texto
                    string msg = Encoding.UTF8.GetString(payload);
                    mainThreadActions.Enqueue(() => OnTextReceived?.Invoke(msg));
                }
                else
                {
                    // Decodificar imagen
                    byte[] img = payload;
                    mainThreadActions.Enqueue(() =>
                    {
                        try
                        {
                            var tex = new Texture2D(2, 2);
                            tex.LoadImage(img); // Cargar bytes en textura
                            OnImageReceived?.Invoke(tex);
                        }
                        catch (Exception e) { Debug.LogWarning("[CLIENT] LoadImage error: " + e.Message); }
                    });
                }
            }
        }
        catch (Exception e)
        {
            Debug.LogWarning("[CLIENT] Receive error: " + e.Message);
        }
        finally
        {
            isConnected = false;
            try { stream?.Close(); } catch { }
            try { client?.Close(); } catch { }
            Debug.Log("[CLIENT] Disconnected.");
        }
    }

    public void SendText(string msg) // Enviar mensaje de texto
    {
        if (stream == null) return;
        try
        {
            byte[] data = Encoding.UTF8.GetBytes(msg);
            SendFrame(MsgType.Text, data);
        }
        catch (Exception e) { Debug.LogWarning("[CLIENT] SendText error: " + e.Message); }
    }

    public void SendImage(Texture2D tex) // Enviar imagen como PNG
    {
        if (stream == null) return;
        try
        {
            byte[] data = tex.EncodeToPNG();
            if (data.Length > MaxFrameSize)
            {
                Debug.LogWarning($"[CLIENT] Image too large ({data.Length} bytes).");
                return;
            }
            SendFrame(MsgType.Image, data);
        }
        catch (Exception e) { Debug.LogWarning("[CLIENT] SendImage error: " + e.Message); }
    }

    private void SendFrame(MsgType type, byte[] data) // Enviar frame con encabezado
    {
        byte[] lenBytes = BitConverter.GetBytes(data.Length);
        byte[] header = new byte[1 + 4];
        header[0] = (byte)type; // Tipo de mensaje (Texto o Imagen)
        Array.Copy(lenBytes, 0, header, 1, 4); // Copiar longitud

        stream.Write(header, 0, header.Length);
        stream.Write(data, 0, data.Length);
        stream.Flush();
    }

    private void OnDestroy() // Cerrar conexión al destruir objeto
    {
        try { stream?.Close(); } catch { }
        try { client?.Close(); } catch { }
        isConnected = false;
    }
}
