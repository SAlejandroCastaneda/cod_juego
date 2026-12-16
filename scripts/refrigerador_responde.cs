using UnityEngine;

public class refrigedor_responde : MonoBehaviour, IInteractuar, ITextoInteraccion, IRangoInteraccion
{
    [Header("Carnes visibles en el refrigerador")]
    public GameObject[] carnesVisuales;
    [Header("Configuración del Refrigerador")]
    public int carnesDisponibles = 3;
    public bool puertaAbierta = false;
    public float distanciaMaxima = 3.0f;
    public float DistanciaMaximaInteraccion => distanciaMaxima;
    public string TextoInteraccion => puertaAbierta
        ? "E - Sacar carne"
        : "E - Abrir refrigerador";

    [Header("Referencias del Pivote")]
    public Transform objetoPivote;
    public float anguloCerradoY = 0f;
    public float anguloAbiertoY = -90f;

    [Header("Referencias")]
    public Estufa_responde estufaScript;

    private Transform playerTransform;

    // Busca al jugador al iniciar la escena para poder calcular la distancia.
    void Start()
    {
        ActualizarVisualCarnes();
        // Busca al jugador por tag o por nombre si no tiene tag
        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null)
        {
            playerTransform = playerObj.transform;
        }
        else
        {
            Debug.LogWarning("No se encontró ningún objeto con el Tag 'Player'. Búscalo manualmente en la escena.");
        }
    }

    // Comprueba continuamente la distancia del jugador y cierra la puerta si se aleja.
    void Update()
    {
        if (playerTransform == null) return;

        float distancia = Vector3.Distance(transform.position, playerTransform.position);

        // Si la puerta está abierta y te alejas, se cierra sola
        if (puertaAbierta && distancia > distanciaMaxima)
        {
            CerrarPuerta();
        }
    }

    // Gestiona la interacción: abre una puerta cerrada o intenta sacar carne si está abierta.
    public void Interactuar()
    {
        Debug.Log("Intentando interactuar con el refrigerador...");

        // Si no se asignó el pivote, avisamos en consola
        if (objetoPivote == null)
        {
            Debug.LogError("¡Falta asignar el 'Objeto Pivote' en el Inspector del refrigerador!");
            return;
        }

        // 1. Si está cerrada, abrimos
        if (!puertaAbierta)
        {
            AbrirPuerta();
        }
        else
        {
            // 2. Si está abierta, sacamos carne
            IntentarSacarCarne();
        }
    }

    // Abre la puerta girando su pivote al ángulo configurado.
    void AbrirPuerta()
    {
        puertaAbierta = true;

        Vector3 rotacionActual = objetoPivote.localEulerAngles;
        rotacionActual.y = anguloAbiertoY;
        objetoPivote.localEulerAngles = rotacionActual;

        Debug.Log("¡Puerta abierta con éxito! Carnes disponibles: " + carnesDisponibles);
    }

    // Cierra la puerta, restablece su ángulo y actualiza su estado.
    void CerrarPuerta()
    {
        puertaAbierta = false;

        if (objetoPivote != null)
        {
            Vector3 rotacionActual = objetoPivote.localEulerAngles;
            rotacionActual.y = anguloCerradoY;
            objetoPivote.localEulerAngles = rotacionActual;
        }

        Debug.Log("Puerta cerrada automáticamente por distancia.");
    }

    // Verifica si hay carne y si la estufa puede recibirla, y realiza la transferencia.
    void IntentarSacarCarne()
    {
        if (carnesDisponibles <= 0)
        {
            Avisar("El refrigerador está vacío.");
            return;
        }

        if (estufaScript == null)
        {
            Debug.LogWarning("Falta asignar el script 'Estufa_responde' en el refrigerador.");
            Clientes_responde.MostrarAvisoGlobal("No se pudo enviar la carne: falta conectar la estufa.");
            return;
        }

        if (!estufaScript.PonerCarneCruda())
        {
            Debug.Log("No se puede sacar carne: necesitas un quemador encendido, con sartén y sin carne.");
            return;
        }

        carnesDisponibles--;
        ActualizarVisualCarnes();
        Debug.Log("Carne enviada a la estufa. Quedan: " + carnesDisponibles);
    }

    void Avisar(string mensaje)
    {
        Debug.LogWarning("[Refrigerador] " + mensaje);
        Clientes_responde.MostrarAvisoGlobal(mensaje);
    }

    void ActualizarVisualCarnes()
    {
        if (carnesVisuales == null)
            return;

        for (int i = 0; i < carnesVisuales.Length; i++)
        {
            if (carnesVisuales[i] != null)
                carnesVisuales[i].SetActive(i < carnesDisponibles);
        }
    }
}