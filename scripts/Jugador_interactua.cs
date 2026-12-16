using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

public class Jugador_interactua : MonoBehaviour
{
    [Header("Configuración de Interacción")]
    [SerializeField] private float interactionDistance = 10f;
    [SerializeField] private Camera playerCamera;
    [SerializeField] private UIDocument interfaz;

    private VisualElement promptRoot;
    private Label promptLabel;
    private IInteractuar objetivoActual;
    private ITextoInteraccion textoObjetivoActual;
    private GameObject colliderObjetivoActual;
    private bool promptVisible;

    void Start()
    {
        if (playerCamera == null)
        {
            GameObject camObj = GameObject.Find("Camara_jugador");
            if (camObj != null)
            {
                playerCamera = camObj.GetComponent<Camera>();
            }
            
            if (playerCamera == null)
            {
                playerCamera = Camera.main;
            }
        }

        if (playerCamera == null)
            Debug.LogWarning("[Interacción] No se encontró la cámara del jugador.", this);

        if (interfaz == null)
            interfaz = FindAnyObjectByType<UIDocument>();

        if (interfaz == null)
        {
            Debug.LogWarning("[Interacción] No se encontró un UIDocument para mostrar el comando.", this);
            return;
        }

        promptRoot = interfaz.rootVisualElement.Q<VisualElement>("PromptInteraccion");
        promptLabel = interfaz.rootVisualElement.Q<Label>("TextoInteraccion");

        if (promptRoot == null || promptLabel == null)
        {
            Debug.LogWarning("[Interacción] El UIDocument necesita PromptInteraccion y TextoInteraccion.", this);
            return;
        }

        promptRoot.style.display = DisplayStyle.None;
    }

    void Update()
    {
        ActualizarObjetivoInteractuable();

        if (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
        {
            EjecutarInteraccion();
        }
    }

    void ActualizarObjetivoInteractuable()
    {
        IInteractuar nuevoObjetivo = null;
        ITextoInteraccion nuevoTexto = null;
        Component nuevoComponente = null;
        GameObject nuevoCollider = null;

        if (playerCamera != null)
        {
            Ray ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);

            if (Physics.Raycast(ray, out RaycastHit hit, interactionDistance) &&
                hit.collider.transform.root != transform.root &&
                !hit.collider.name.Contains("Voodoo"))
            {
                nuevoObjetivo = BuscarInteractuable(hit.collider);
                nuevoTexto = BuscarTextoInteraccion(hit.collider);
                nuevoComponente = nuevoObjetivo as Component;

                if (nuevoComponente == null)
                    nuevoComponente = nuevoTexto as Component;

                if (nuevoComponente != null && !EstaDentroDelRango(nuevoComponente))
                {
                    nuevoObjetivo = null;
                    nuevoTexto = null;
                    nuevoComponente = null;
                }

                if (nuevoComponente != null)
                    nuevoCollider = hit.collider.gameObject;
            }
        }

        objetivoActual = nuevoObjetivo;
        textoObjetivoActual = nuevoTexto;
        colliderObjetivoActual = nuevoCollider;
        ActualizarPrompt();
    }

    IInteractuar BuscarInteractuable(Collider collider)
    {
        IInteractuar interactuable = collider.GetComponent<IInteractuar>();
        if (interactuable == null)
            interactuable = collider.GetComponentInParent<IInteractuar>();
        if (interactuable == null)
            interactuable = collider.GetComponentInChildren<IInteractuar>();

        return interactuable;
    }

    ITextoInteraccion BuscarTextoInteraccion(Collider collider)
    {
        ITextoInteraccion texto = collider.GetComponent<ITextoInteraccion>();
        if (texto == null)
            texto = collider.GetComponentInParent<ITextoInteraccion>();
        if (texto == null)
            texto = collider.GetComponentInChildren<ITextoInteraccion>();

        return texto;
    }

    bool EstaDentroDelRango(Component componente)
    {
        if (componente == null)
            return false;

        float rango = interactionDistance;
        IRangoInteraccion rangoInteractuable = componente as IRangoInteraccion;
        if (rangoInteractuable != null)
            rango = Mathf.Min(rango, Mathf.Max(0f, rangoInteractuable.DistanciaMaximaInteraccion));

        return Vector3.Distance(transform.position, componente.transform.position) <= rango;
    }

    void ActualizarPrompt()
    {
        if (promptRoot == null)
            return;

        bool mostrar = objetivoActual != null || textoObjetivoActual != null;
        if (promptVisible != mostrar)
        {
            promptRoot.style.display = mostrar ? DisplayStyle.Flex : DisplayStyle.None;
            promptVisible = mostrar;
        }

        if (!mostrar || promptLabel == null)
            return;

        ITextoInteraccion texto = textoObjetivoActual ?? objetivoActual as ITextoInteraccion;
        string mensaje = texto != null && !string.IsNullOrEmpty(texto.TextoInteraccion)
            ? texto.TextoInteraccion
            : "E - Interactuar";

        if (promptLabel.text != mensaje)
            promptLabel.text = mensaje;
    }

    void EjecutarInteraccion()
    {
        if (playerCamera == null)
            return;

        Ray ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);
        Debug.DrawRay(ray.origin, ray.direction * interactionDistance, Color.red, 1f);

        if (objetivoActual != null)
        {
            Debug.Log("El rayo chocó contra: " + colliderObjetivoActual.name, colliderObjetivoActual);
            objetivoActual.Interactuar();
            return;
        }

        if (textoObjetivoActual != null)
            return;

        Debug.Log("El rayo no encontró un objeto interactuable dentro del rango.");
    }

    void OnDisable()
    {
        if (promptRoot != null)
            promptRoot.style.display = DisplayStyle.None;

        objetivoActual = null;
        textoObjetivoActual = null;
        colliderObjetivoActual = null;
        promptVisible = false;
    }
}