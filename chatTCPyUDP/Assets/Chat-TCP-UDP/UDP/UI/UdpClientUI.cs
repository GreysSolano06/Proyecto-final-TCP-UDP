using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class UdpClientUI : MonoBehaviour
{
    public int serverPort = 5555;           // Puerto
    public string serverAddress = "127.0.0.1"; // Dirección 

    [SerializeField] private UDPClient _client;         
    [SerializeField] private TMP_InputField messageInput; 
    [SerializeField] private TMP_Text chatOutput; // Historial del chat
    [SerializeField] private ScrollRect scroll;   // Mantener el chat abajo

    void OnEnable()
    {
        // Suscribirse al evento de recepción de mensajes cuando el objeto se activa
        if (_client != null) _client.OnMessageReceived += Append;
    }
    void OnDisable()
    {
        // Cancelar suscripción cuando el objeto se desactiva
        if (_client != null) _client.OnMessageReceived -= Append;
    }

    private void Append(string line) // Agregar línea de texto al chat
    {
        if (chatOutput == null) return;

        // Añade el mensaje recibido al historial (con salto de línea si ya hay texto)
        chatOutput.text += (chatOutput.text.Length > 0 ? "\n" : "") + line;

        // Ajusta el scroll para que siempre quede en la parte inferior (último mensaje)
        if (scroll != null)
        {
            Canvas.ForceUpdateCanvases();
            scroll.verticalNormalizedPosition = 0; 
        }
    }

    public void SendClientMessage() // Enviar mensaje al servidor
    {
        if (!_client.isServerConnected) { Debug.Log("The client is not connected"); return; }
        if (string.IsNullOrEmpty(messageInput.text)) { Debug.Log("The chat entry is empty"); return; }

        // Enviar el texto escrito al servidor
        _client.SendData(messageInput.text);

        // Limpiar el campo de entrada
        messageInput.text = "";
    }

    public void ConnectClient() // Conectar cliente al servidor UDP
    {
        _client.StartUDPClient(serverAddress, serverPort);
        Append($"Conectando a {serverAddress}:{serverPort} �");
    }
}
