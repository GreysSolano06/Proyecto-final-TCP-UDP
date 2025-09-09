using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class TCPServerUI : MonoBehaviour
{
    public int serverPort = 5555; //Puerto
    [SerializeField] private TCPServer _server;
    [SerializeField] private TMP_InputField messageInput;

    [Header("Chat UI")]
    [SerializeField] private Transform messageContainer;
    [SerializeField] private GameObject textBubblePrefab;
    [SerializeField] private GameObject imageBubblePrefab;

    [Header("Imagen a enviar")]
    public Texture2D imageToSend;

    void Start()
    {
        _server.OnTextReceived += (msg) => AddMessage(msg, false); //Texto remoto
        _server.OnImageReceived += (tex) => AddImage(tex, false); //Imagen remoto
    }

    public void StartServer() // Iniciar servidor
    {
        _server.StartServer(serverPort);
    }

    public void SendServerMessage() // Envio del mensaje
    {
        if (!_server.isRunning) return; //Servidor no corriendo, no hacer nada
        if (string.IsNullOrEmpty(messageInput.text)) return; // No texto, no hacer nada

        string message = messageInput.text;
        _server.SendText(message);
        AddMessage(message, true);
        messageInput.text = ""; // Limpiar el campo de texto
    }

    public void SendServerImage() // Envio de imagen
    {
        if (!_server.isRunning) return;
        if (imageToSend == null) return;

        _server.SendImage(imageToSend);
        AddImage(imageToSend, true);
    }

    private void AddMessage(string text, bool isLocal) //Crear y mostrar texto
    {
        var bubble = Instantiate(textBubblePrefab, messageContainer); // Instanciar una copia del prefab
        bubble.GetComponentInChildren<TMP_Text>().text = text; // Cambiamos el texto de la burbuja
        bubble.GetComponent<Image>().color = isLocal ? Color.cyan : Color.gray; //Cambiar el color
    }

    private void AddImage(Texture2D tex, bool isLocal) //Crear y mostrar imagen
    {
        var bubble = Instantiate(imageBubblePrefab, messageContainer);
        var raw = bubble.GetComponentInChildren<RawImage>(); // Buscar el RawImage
        raw.texture = tex;
        bubble.GetComponent<Image>().color = isLocal ? Color.cyan : Color.gray; //Asignar la textura recibida
    }
}
