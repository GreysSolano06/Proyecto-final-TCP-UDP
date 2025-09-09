using System;
using System.Net.Sockets;
using System.Net;
using UnityEngine;

public class UDPProtocol : MonoBehaviour, IProtocolUDP
{
    private UdpClient udp;                 // Cliente UDP (maneja envío/recepción de datagramas)
    private IPEndPoint remoteEndPoint;     // Dirección remota (servidor o cliente conectado)

    public bool isServerRunning = false;   // Indica si el servidor está activo
    public bool isServer = false;          // True = servidor, False = cliente
    public bool isConnected = false;       // Estado de conexión (tras handshake)

    // Implementación explícita de la propiedad de la interfaz
    bool IProtocolUDP.isServer { get => isServer; set => isServer = value; }
    
    // Eventos para notificar conexión o recepción de datos
    public event Action OnConnected;
    public event Action<string> OnDataReceived;

    // Inicializa servidor o cliente UDP
    public void StartUDP(string ipAddress, int port)
    {
        if (isServer)
        {
            // El servidor escucha en el puerto indicado
            udp = new UdpClient(port);
            remoteEndPoint = new IPEndPoint(IPAddress.Any, port);
        }
        else
        {
            // El cliente se conecta a la IP y puerto del servidor
            udp = new UdpClient();
            remoteEndPoint = new IPEndPoint(IPAddress.Parse(ipAddress), port);
        }

        // Empieza a escuchar datos entrantes de forma asíncrona
        udp.BeginReceive(ReceiveData, null); 
        isServerRunning = true;

        // Si es cliente, envía un "HELLO" como handshake inicial
        if (!isServer) SendData("HELLO");
    }

    // Callback que maneja la recepción de datos
    public void ReceiveData(IAsyncResult result)
    {
        // Finaliza la recepción y obtiene los datos
        byte[] receivedBytes = udp.EndReceive(result, ref remoteEndPoint);
        string receivedMessage = System.Text.Encoding.UTF8.GetString(receivedBytes);

        if (isServer)
        {
            // Handshake: si el cliente envía "HELLO" y no está conectado aún
            if (receivedMessage == "HELLO" && !isConnected)
            {
                isConnected = true;
                SendData("WELCOME"); // Respuesta del servidor
                Debug.Log("Client connected!");
                OnConnected?.Invoke();
            }
            else
            {
                // Mensaje normal
                OnDataReceived?.Invoke(receivedMessage);
            }
        }
        else
        {
            // Handshake: si el cliente recibe "WELCOME"
            if (receivedMessage == "WELCOME" && !isConnected)
            {
                isConnected = true;
                Debug.Log("Connected to the server!");
                OnConnected?.Invoke();
            }
            else
            {
                // Mensaje normal
                OnDataReceived?.Invoke(receivedMessage);
            }
        }

        Debug.Log("Received from client: " + receivedMessage);

        // Vuelve a escuchar más mensajes (ciclo continuo)
        udp.BeginReceive(ReceiveData, null);
    }

    // Envía un mensaje al otro extremo
    public void SendData(string message)
    {
        byte[] sendBytes = System.Text.Encoding.UTF8.GetBytes(message);
        udp.Send(sendBytes, sendBytes.Length, remoteEndPoint);
        Debug.Log("Sent to client: " + message);
    }
}
