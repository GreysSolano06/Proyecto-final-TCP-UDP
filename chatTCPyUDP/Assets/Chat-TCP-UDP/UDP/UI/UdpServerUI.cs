using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class UdpServerUI : MonoBehaviour
{
    public int serverPort = 5555; // Puerto en el que escuchará el servidor UDP

    [SerializeField] private UDPServer _server;           // Script que maneja la lógica del servidor UDP
    [SerializeField] private TMP_InputField messageInput; // Campo de entrada para escribir mensajes

    [SerializeField] private TMP_Text chatOutput; // Texto que muestra el historial del chat
    [SerializeField] private ScrollRect scroll;   // Scroll para mantener el chat al final

    void OnEnable()
    {
        // Suscribirse al evento de recepción de mensajes cuando el objeto se activa
        if (_server != null) _server.OnMessageReceived += Append;
    }
    void OnDisable()
    {
        // Cancelar suscripción cuando el objeto se desactiva
        if (_server != null) _server.OnMessageReceived -= Append;
    }

    private void Append(string line) // Agregar mensaje al chat
    {
        if (chatOutput == null) return;

        // Añade el texto recibido al historial (con salto de línea si ya hay texto previo)
        chatOutput.text += (chatOutput.text.Length > 0 ? "\n" : "") + line;

        // Ajusta el scroll para que siempre muestre el último mensaje
        if (scroll != null)
        {
            Canvas.ForceUpdateCanvases();
            scroll.verticalNormalizedPosition = 0;
        }
    }

    public void SendServerMessage() // Enviar mensaje a los clientes
    {
        if (!_server.isServerRunning) { Debug.Log("The server is not running"); return; }
        if (string.IsNullOrEmpty(messageInput.text)) { Debug.Log("The chat entry is empty"); return; }

        // Envía el texto escrito a través del servidor
        _server.SendData(messageInput.text);

        // Limpia el campo de entrada
        messageInput.text = "";
    }

    public void StartServer() // Iniciar servidor UDP
    {
        _server.StartUDPServer(serverPort);
        Append($"Servidor escuchando en 0.0.0.0:{serverPort}");
    }
}
