    using UnityEngine;

public class Microondas_responde : MonoBehaviour, IInteractuar, ITextoInteraccion, IRangoInteraccion
{
    [Header("Referencias")]
    public Estante_responde estante;

    [Header("Configuración")]
    public float tiempoCoccion = 10f;
    public float distanciaMaxima = 3.0f;

    [Header("Recipiente de pan (Cont_Pan)")]
    public int capacidadPan = 4;
    public GameObject[] panesCocinadosVisuales;   // un modelo por pan que cabe

    [Header("Dentro del microondas (opcional)")]
    public GameObject panEnMicroondas;
       public GameObject chispas;                    // efecto de chispas mientras se calienta

    private enum Estado { Libre, Calentando, Listo }

    private Estado estado = Estado.Libre;
    private float temporizador = 0f;
    private int panesEnRecipiente = 0;
    private Transform playerTransform;
    private Vector3[] posicionesLocalesPanes;

    public int PanesEnRecipiente => panesEnRecipiente;
    public float DistanciaMaximaInteraccion => distanciaMaxima;
    public string TextoInteraccion => estado == Estado.Libre
        ? "E - Calentar pan"
        : "Microondas ocupado";

    void Start()
    {
        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");

        if (playerObj != null)
            playerTransform = playerObj.transform;

        GuardarPosicionesPanes();
        panesEnRecipiente = 0;
        ActualizarVisualRecipiente();
        MostrarPan(false);
        MostrarLed(false);
    }

    void Update()
    {
        switch (estado)
        {
            case Estado.Calentando:
                temporizador += Time.deltaTime;

                if (temporizador >= tiempoCoccion)
                {
                    estado = Estado.Listo;
                    MostrarLed(false);
                    Debug.Log("[Microondas] Pan caliente.");

                    if (panesEnRecipiente >= capacidadPan)
                        Debug.Log("[Microondas] Cont_Pan está lleno: el pan espera.");
                }
                break;

            case Estado.Listo:
                // El pan no se quema: espera en el microondas hasta que haya espacio
                if (panesEnRecipiente < capacidadPan)
                {
                    panesEnRecipiente++;
                    ActualizarVisualRecipiente();
                    Liberar();
                    Debug.Log("[Microondas] Pan enviado al recipiente (" +
                              panesEnRecipiente + "/" + capacidadPan + ").");
                }
                break;
        }
    }

    // E con el rayo
    public void Interactuar()
    {
        if (!JugadorCerca())
        {
            Avisar("Estás muy lejos del microondas.");
            return;
        }

        if (estado != Estado.Libre)
        {
            Avisar("El microondas está ocupado.");
            return;
        }

        // Toma un pan del estante; si no quedan, no calienta nada
        if (estante != null && !estante.TomarPan())
        {
            Avisar("No hay pan disponible para calentar.");
            return;
        }

        estado = Estado.Calentando;
        temporizador = 0f;
        MostrarPan(true);
        MostrarLed(true);
        Debug.Log("[Microondas] Pan puesto a calentar.");
    }

    void Avisar(string mensaje)
    {
        Debug.LogWarning("[Microondas] " + mensaje);
        Clientes_responde.MostrarAvisoGlobal(mensaje);
    }

    // Para la estación de armado: saca un pan del recipiente
    public bool TomarPanCocinado()
    {
        if (panesEnRecipiente <= 0)
            return false;

        panesEnRecipiente--;
        ActualizarVisualRecipiente();
        return true;
    }

    public void RestaurarVisualesContenedor()
    {
        if (panesCocinadosVisuales == null)
            return;

        for (int i = 0; i < panesCocinadosVisuales.Length; i++)
        {
            GameObject pan = panesCocinadosVisuales[i];
            if (pan == null)
                continue;

            if (posicionesLocalesPanes != null && i < posicionesLocalesPanes.Length)
                pan.transform.localPosition = posicionesLocalesPanes[i];
        }

        ActualizarVisualRecipiente();
    }

    void Liberar()
    {
        estado = Estado.Libre;
        temporizador = 0f;
        MostrarPan(false);
        MostrarLed(false);
    }

    bool JugadorCerca()
    {
        if (playerTransform == null)
            return false;

        Vector3 diferencia = transform.position - playerTransform.position;
        return diferencia.sqrMagnitude <= distanciaMaxima * distanciaMaxima;
    }

    void MostrarPan(bool visible)
    {
        if (panEnMicroondas != null)
            panEnMicroondas.SetActive(visible);
    }

        void MostrarLed(bool encendido)
    {
        if (chispas != null)
            chispas.SetActive(encendido);
    }

    void ActualizarVisualRecipiente()
    {
        if (panesCocinadosVisuales == null)
            return;

        for (int i = 0; i < panesCocinadosVisuales.Length; i++)
        {
            if (panesCocinadosVisuales[i] != null)
                panesCocinadosVisuales[i].SetActive(i < panesEnRecipiente);
        }
    }

    void GuardarPosicionesPanes()
    {
        if (panesCocinadosVisuales == null)
            return;

        posicionesLocalesPanes = new Vector3[panesCocinadosVisuales.Length];

        for (int i = 0; i < panesCocinadosVisuales.Length; i++)
        {
            if (panesCocinadosVisuales[i] != null)
                posicionesLocalesPanes[i] = panesCocinadosVisuales[i].transform.localPosition;
        }
    }
}