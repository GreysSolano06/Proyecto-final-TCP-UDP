using System;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Collections.Concurrent;
using UnityEngine;

public class UDPServer : MonoBehaviour
{
    private UdpClient udpServer;              // Socket UDP del servidor
    private IPEndPoint remoteEndPoint;        // Dirección del cliente remoto

    public bool isServerRunning = false;

    public event Action<string> OnMessageReceived; // Evento para notificar mensajes al UI
    private readonly ConcurrentQueue<Action> mainThread = new ConcurrentQueue<Action>();

    void Update()
    {
        // Ejecuta en el hilo principal las acciones encoladas desde callbacks
        while (mainThread.TryDequeue(out var a)) a?.Invoke();
    }

    public void StartUDPServer(int port)
    {
        // Inicia el servidor UDP en el puerto indicado
        udpServer = new UdpClient(port);
        remoteEndPoint = new IPEndPoint(IPAddress.Any, port);

        Debug.Log("Server started. Waiting for messages...");
        udpServer.BeginReceive(ReceiveData, null); // Comienza a escuchar mensajes entrantes
        isServerRunning = true;

        // Notifica en el UI que el servidor está listo
        mainThread.Enqueue(() => OnMessageReceived?.Invoke("Servidor UDP listo en puerto " + port));
    }

    private void ReceiveData(IAsyncResult result)
    {
        // Obtiene los datos recibidos y quién los envió
        byte[] receivedBytes = udpServer.EndReceive(result, ref remoteEndPoint);
        string receivedMessage = Encoding.UTF8.GetString(receivedBytes);

        Debug.Log("Received from client: " + receivedMessage);

        // Encola el mensaje recibido para mostrarlo en UI
        mainThread.Enqueue(() => OnMessageReceived?.Invoke("Cliente: " + receivedMessage));

        // Vuelve a escuchar más mensajes (ciclo continuo)
        udpServer.BeginReceive(ReceiveData, null);
    }

    public void SendData(string message)
    {
        // Convierte el mensaje a bytes y lo envía al cliente remoto
        byte[] sendBytes = Encoding.UTF8.GetBytes(message);
        udpServer.Send(sendBytes, sendBytes.Length, remoteEndPoint);

        Debug.Log("Sent to client: " + message);

        // Encola el mensaje local para mostrarlo en UI
        mainThread.Enqueue(() => OnMessageReceived?.Invoke("Yo: " + message));
    }
}
