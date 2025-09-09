using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class TCPClientUI : MonoBehaviour
{
    public int serverPort = 5555; //Puerto
    public string serverAddress = "127.0.0.1"; //Servidor
    [SerializeField] private TCPClient _client;
    [SerializeField] private TMP_InputField messageInput;

    [Header("Chat UI")]
    [SerializeField] private Transform messageContainer;
    [SerializeField] private GameObject textBubblePrefab;
    [SerializeField] private GameObject imageBubblePrefab;

    [Header("Imagen a enviar")]
    public Texture2D imageToSend;

    void Start()
    {
        _client.OnTextReceived += (msg) => AddMessage(msg, false); //Texto remoto
        _client.OnImageReceived += (tex) => AddImage(tex, false); //Imagen Remota
    }

    public void ConnectClient() //Conectar cliente
    {
        _client.ConnectToServer(serverAddress, serverPort);
    }

    public void SendClientMessage() // Envio de mensaje
    {
        if (!_client.isConnected) return; //Cliente no conectado, no hacer nada
        if (string.IsNullOrEmpty(messageInput.text)) return; // No texto, no hacer nada 
        string message = messageInput.text;
        _client.SendText(message);
        AddMessage(message, true);
        messageInput.text = ""; // Limpiar el campo de texto
    }

    public void SendClientImage() // Envio de imagen
    {
        if (!_client.isConnected) return;
        if (imageToSend == null) return;

        _client.SendImage(imageToSend);
        AddImage(imageToSend, true);
    }

    private void AddMessage(string text, bool isLocal) //Crear y mostrar texto
    {
        var bubble = Instantiate(textBubblePrefab, messageContainer); // Instanciar una copia del prefab
        bubble.GetComponentInChildren<TMP_Text>().text = text; // Cambiamos el texto de la burbuja
        bubble.GetComponent<Image>().color = isLocal ? Color.green : Color.gray; //Cambiar el color
    }

    private void AddImage(Texture2D tex, bool isLocal) //Crear y mostrar imagen
    {
        var bubble = Instantiate(imageBubblePrefab, messageContainer);
        var raw = bubble.GetComponentInChildren<RawImage>(); // Buscar el RawImage
        raw.texture = tex; //Asignar la textura recibida
        bubble.GetComponent<Image>().color = isLocal ? Color.green : Color.gray; //Cambiar el color
    }
}
