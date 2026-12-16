using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections;

public class Lavadero_responde : MonoBehaviour, ITextoInteraccion, IRangoInteraccion
{
    [Header("Configuracion General")]
    public float distanciaMaxima = 3.0f;
    public float tiempoLavado = 2.0f;
    public float tiempoLlenadoTina = 2.0f;
    public float DistanciaMaximaInteraccion => distanciaMaxima;
    public string TextoInteraccion => "R: Agua sartenes | T: Agua platos | E: Lavar";

    [Tooltip("Si hay sartenes y platos listos para lavar, cuál se lava primero con E")]
    public bool lavarPlatosPrimero = false;

    [Header("Tina de Sartenes")]
    public bool tinaSartenesConAgua = false;
    public bool tinaSartenesLlena = false;

    private bool estaLlenandoSarten = false;
    private bool estaLavandoSarten = false;

    public GameObject[] cubosAguaSartenes = new GameObject[10];
    public GameObject particulasLlaveSartenes;

    [Header("Tina de Platos")]
    public bool tinaPlatosConAgua = false;
    public bool tinaPlatosLlena = false;

    private bool estaLlenandoPlatos = false;
    private bool estaLavandoPlato = false;

    public GameObject[] cubosAguaPlatos = new GameObject[10];
    public GameObject particulasLlavePlatos;

    [Header("Referencia a la Estufa")]
    public Estufa_responde estufaScript;

    [Header("Referencia a los Platos")]
    public Platos_responde platosScript;

    private Transform playerTransform;

    void Start()
    {
        GameObject playerObj =
            GameObject.FindGameObjectWithTag("Player");

        if (playerObj != null)
            playerTransform = playerObj.transform;

        ApagarCubosSartenes();
        ApagarCubosPlatos();

        if (particulasLlaveSartenes != null)
            particulasLlaveSartenes.SetActive(false);

        if (particulasLlavePlatos != null)
            particulasLlavePlatos.SetActive(false);
    }

    void OnDisable()
    {
        estaLlenandoSarten = false;
        estaLavandoSarten = false;
        estaLlenandoPlatos = false;
        estaLavandoPlato = false;
    }

    void Update()
    {
        if (Keyboard.current == null || playerTransform == null)
            return;

        float distancia = Vector3.Distance(
            transform.position,
            playerTransform.position
        );

        if (distancia > distanciaMaxima)
        {
            if (tinaSartenesConAgua || tinaSartenesLlena)
                CerrarYVaciarSartenes();

            if (tinaPlatosConAgua || tinaPlatosLlena)
                CerrarYVaciarPlatos();

            return;
        }

        // R llena la tina de sartenes, T la de platos
        if (Keyboard.current.rKey.wasPressedThisFrame)
            ToggleAguaSartenes();

        if (Keyboard.current.tKey.wasPressedThisFrame)
            ToggleAguaPlatos();

        // E lava lo que esté listo
        if (Keyboard.current.eKey.wasPressedThisFrame)
            IntentarLavar();
    }

    // ==================================================
    // TINA DE SARTENES
    // ==================================================

    void ToggleAguaSartenes()
    {
        if (estaLavandoSarten)
        {
            Avisar("Ya se está lavando un sartén.");
            return;
        }

        if (tinaSartenesLlena && !tinaSartenesConAgua)
        {
            Avisar("La tina de sartenes ya está llena.");
            return;
        }

        tinaSartenesConAgua = !tinaSartenesConAgua;

        if (tinaSartenesConAgua)
        {
            if (particulasLlaveSartenes != null)
            {
                particulasLlaveSartenes.SetActive(true);

                ParticleSystem ps =
                    particulasLlaveSartenes.GetComponent<ParticleSystem>();

                if (ps != null)
                    ps.Play();
            }

            if (!estaLlenandoSarten && !tinaSartenesLlena)
                StartCoroutine(RutinaLlenarTinaSartenes());
        }
        else
        {
            CerrarYVaciarSartenes();
        }
    }

    IEnumerator RutinaLlenarTinaSartenes()
    {
        estaLlenandoSarten = true;
        tinaSartenesLlena = false;

        float tiempoTranscurrido = 0f;

        int totalCubos = cubosAguaSartenes != null
            ? cubosAguaSartenes.Length
            : 0;

        while (tiempoTranscurrido < tiempoLlenadoTina &&
               tinaSartenesConAgua)
        {
            tiempoTranscurrido += Time.deltaTime;

            float progreso = tiempoLlenadoTina > 0f
                ? Mathf.Clamp01(tiempoTranscurrido / tiempoLlenadoTina)
                : 1f;

            int cuboActual = totalCubos > 0
                ? Mathf.Min(
                    Mathf.FloorToInt(progreso * totalCubos),
                    totalCubos - 1
                )
                : -1;

            for (int i = 0; i < totalCubos; i++)
            {
                if (cubosAguaSartenes[i] != null)
                    cubosAguaSartenes[i].SetActive(i <= cuboActual);
            }

            yield return null;
        }

        if (tinaSartenesConAgua)
        {
            for (int i = 0; i < totalCubos; i++)
            {
                if (cubosAguaSartenes[i] != null)
                    cubosAguaSartenes[i].SetActive(true);
            }

            tinaSartenesLlena = true;
            tinaSartenesConAgua = false;

            if (particulasLlaveSartenes != null)
                particulasLlaveSartenes.SetActive(false);

            Debug.Log("La tina de sartenes esta llena.");
        }

        estaLlenandoSarten = false;
    }

    void CerrarYVaciarSartenes()
    {
        tinaSartenesConAgua = false;
        tinaSartenesLlena = false;
        estaLlenandoSarten = false;

        if (particulasLlaveSartenes != null)
            particulasLlaveSartenes.SetActive(false);

        ApagarCubosSartenes();
    }

    void ApagarCubosSartenes()
    {
        if (cubosAguaSartenes == null)
            return;

        foreach (GameObject cubo in cubosAguaSartenes)
        {
            if (cubo != null)
                cubo.SetActive(false);
        }
    }

    // ==================================================
    // TINA DE PLATOS (misma mecánica que la de sartenes)
    // ==================================================

    void ToggleAguaPlatos()
    {
        if (estaLavandoPlato)
        {
            Avisar("Ya se está lavando un plato.");
            return;
        }

        if (tinaPlatosLlena && !tinaPlatosConAgua)
        {
            Avisar("La tina de platos ya está llena.");
            return;
        }

        tinaPlatosConAgua = !tinaPlatosConAgua;

        if (tinaPlatosConAgua)
        {
            if (particulasLlavePlatos != null)
            {
                particulasLlavePlatos.SetActive(true);

                ParticleSystem ps =
                    particulasLlavePlatos.GetComponent<ParticleSystem>();

                if (ps != null)
                    ps.Play();
            }

            if (!estaLlenandoPlatos && !tinaPlatosLlena)
                StartCoroutine(RutinaLlenarTinaPlatos());
        }
        else
        {
            CerrarYVaciarPlatos();
        }
    }

    IEnumerator RutinaLlenarTinaPlatos()
    {
        estaLlenandoPlatos = true;
        tinaPlatosLlena = false;

        float tiempoTranscurrido = 0f;

        int totalCubos = cubosAguaPlatos != null
            ? cubosAguaPlatos.Length
            : 0;

        while (tiempoTranscurrido < tiempoLlenadoTina &&
               tinaPlatosConAgua)
        {
            tiempoTranscurrido += Time.deltaTime;

            float progreso = tiempoLlenadoTina > 0f
                ? Mathf.Clamp01(tiempoTranscurrido / tiempoLlenadoTina)
                : 1f;

            int cuboActual = totalCubos > 0
                ? Mathf.Min(
                    Mathf.FloorToInt(progreso * totalCubos),
                    totalCubos - 1
                )
                : -1;

            for (int i = 0; i < totalCubos; i++)
            {
                if (cubosAguaPlatos[i] != null)
                    cubosAguaPlatos[i].SetActive(i <= cuboActual);
            }

            yield return null;
        }

        if (tinaPlatosConAgua)
        {
            for (int i = 0; i < totalCubos; i++)
            {
                if (cubosAguaPlatos[i] != null)
                    cubosAguaPlatos[i].SetActive(true);
            }

            tinaPlatosLlena = true;
            tinaPlatosConAgua = false;

            if (particulasLlavePlatos != null)
                particulasLlavePlatos.SetActive(false);

            Debug.Log("La tina de platos esta llena.");
        }

        estaLlenandoPlatos = false;
    }

    void CerrarYVaciarPlatos()
    {
        tinaPlatosConAgua = false;
        tinaPlatosLlena = false;
        estaLlenandoPlatos = false;

        if (particulasLlavePlatos != null)
            particulasLlavePlatos.SetActive(false);

        ApagarCubosPlatos();
    }

    void ApagarCubosPlatos()
    {
        if (cubosAguaPlatos == null)
            return;

        foreach (GameObject cubo in cubosAguaPlatos)
        {
            if (cubo != null)
                cubo.SetActive(false);
        }
    }

    // ==================================================
    // LAVADO (tecla E)
    // ==================================================

    void IntentarLavar()
    {
        if (estaLavandoSarten || estaLavandoPlato)
        {
            Avisar("Ya hay un lavado en curso.");
            return;
        }

        bool puedeSarten = PuedeLavarSarten();
        bool puedePlato = PuedeLavarPlato();

        if (!puedeSarten && !puedePlato)
        {
            ExplicarPorQueNo();
            return;
        }

        // Si se puede lavar uno solo, ese; si ambos, manda la prioridad elegida
        bool lavarPlato = puedePlato && (!puedeSarten || lavarPlatosPrimero);

        if (lavarPlato)
            StartCoroutine(RutinaLavarPlato());
        else
            StartCoroutine(RutinaLavarSarten());
    }

    bool PuedeLavarSarten()
    {
        return tinaSartenesLlena &&
               estufaScript != null &&
               estufaScript.HaySartenesSucios() &&
               estufaScript.HayEspacioSecado();
    }

    bool PuedeLavarPlato()
    {
        return tinaPlatosLlena &&
               platosScript != null &&
               platosScript.HayPlatosSucios;
    }

    void ExplicarPorQueNo()
    {
        if (estufaScript == null)
        {
            Debug.LogError("Asigna el objeto de la estufa en Estufa Script.");
            Clientes_responde.MostrarAvisoGlobal("No se encontró la estufa para lavar sartenes.");
        }

        if (platosScript == null)
        {
            Debug.LogError("Asigna el objeto de los platos en Platos Script.");
            Clientes_responde.MostrarAvisoGlobal("No se encontró el sistema de platos para lavarlos.");
        }

        if (!tinaSartenesLlena && !tinaPlatosLlena)
        {
            Avisar("Primero llena una tina: R para sartenes o T para platos.");
            return;
        }

        if (tinaSartenesLlena && estufaScript != null)
        {
            if (!estufaScript.HaySartenesSucios())
                Avisar("No hay sartenes sucios para lavar.");
            else if (!estufaScript.HayEspacioSecado())
                Avisar("No hay espacio disponible en el área de secado.");
        }

        if (tinaPlatosLlena && platosScript != null &&
            !platosScript.HayPlatosSucios)
        {
            Avisar("No hay platos sucios para lavar.");
        }
    }

    void Avisar(string mensaje)
    {
        Debug.LogWarning("[Lavadero] " + mensaje);
        Clientes_responde.MostrarAvisoGlobal(mensaje);
    }

    IEnumerator RutinaLavarSarten()
    {
        estaLavandoSarten = true;

        Debug.Log("Lavando un sarten...");

        yield return new WaitForSeconds(tiempoLavado);

        if (!tinaSartenesLlena)
        {
            Avisar("Lavado cancelado: la tina de sartenes ya no tiene agua.");
            estaLavandoSarten = false;
            yield break;
        }

        bool lavadoCorrecto = estufaScript.ReciclarSartenLavado();

        if (lavadoCorrecto)
        {
            CerrarYVaciarSartenes();

            Debug.Log(
                "Sarten lavado y disponible en el area de secado."
            );
        }

        estaLavandoSarten = false;
    }

    IEnumerator RutinaLavarPlato()
    {
        estaLavandoPlato = true;

        Debug.Log("Lavando un plato...");

        yield return new WaitForSeconds(tiempoLavado);

        if (!tinaPlatosLlena)
        {
            Avisar("Lavado cancelado: la tina de platos ya no tiene agua.");
            estaLavandoPlato = false;
            yield break;
        }

        bool lavadoCorrecto = platosScript.LavarPlato();

        if (lavadoCorrecto)
        {
            CerrarYVaciarPlatos();

            Debug.Log("Plato lavado y disponible para armar.");
        }

        estaLavandoPlato = false;
    }
}