using UnityEngine;
using UnityEngine.SceneManagement;
using System;
using TMPro;

public class MenuManager : MonoBehaviour
{
    [SerializeField] private TMP_InputField inputField;

    public string textoDigitado;
    private UDPClient client => GetComponent<UDPClient>();

    private void Start()
    {
        inputField.onEndEdit.AddListener(ReceberTexto);
    }

    public void ReceberTexto(string texto)
    {
        textoDigitado = texto;
        client.ipServidor = textoDigitado;
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    public void PlayButton(string cena)
    {
        LoadScene(cena);
    }

    public void ExitButton()
    {
        Application.Quit();
    }

    void LoadScene(string cena)
    {
        SceneManager.LoadScene(cena);
    }
}
