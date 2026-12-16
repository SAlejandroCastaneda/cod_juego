using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class EstacionArmado_responde : MonoBehaviour, IInteractuar, ITextoInteraccion
{
    [Header("Referencias")]
    public TablaResponder tabla;            // solo para leer la lechuga (tina) y el jitomate (colador) ya cortados
    public Estufa_responde estufa;          // carne cocinada
    public Microondas_responde microondas;  // pan
    public Platos_responde platos;  
    public Clientes_responde clientes;      // pedidos pendientes
    public ManosJugador manos;              // modelos de hamburguesa en la mano del jugador

    [Header("Minijuego")]
    [Tooltip("Scripts que se pausan mientras armas (cámara, movimiento de Budu y Jugador_interactua)")]
    public MonoBehaviour[] scriptsAPausar;

    [Header("Pila de la hamburguesa (objetos desactivados en la escena)")]
    public Transform puntoBase;             // centro de la mesa de armado, sobre su superficie
    public GameObject panAbajoVisual;
    public GameObject panArribaVisual;
    public GameObject[] carnesVisuales;
    public GameObject[] lechugasVisuales;
    public GameObject[] jitomatesVisuales;

    [Header("Plato donde queda la hamburguesa terminada (desactivado)")]
    public GameObject platoEnMesa;

    public enum TipoHamburguesa { Sencilla, Normal, Doble }

    public struct Hamburguesa
    {
        public TipoHamburguesa tipo;
        public int carnes;
        public int lechugas;
        public int jitomates;
    }

    private bool activa = false;
    private bool tienePanAbajo = false;
    private int carnesApiladas = 0;
    private int lechugasApiladas = 0;
    private int jitomatesApiladas = 0;
    private float alturaActual = 0f;
    private List<GameObject> capasEnPila = new List<GameObject>();

    private bool hamburguesaLista = false;
    private Hamburguesa hamburguesa;
    public bool HayHamburguesaLista => hamburguesaLista;
    public string TextoInteraccion => hamburguesaLista
        ? "E - Entregar hamburguesa"
        : "E - Armar hamburguesa";

    static void Log(string mensaje)
    {
        Debug.Log("[Armado] " + mensaje);
    }

    void Aviso(string mensaje)
    {
        Debug.LogWarning("[Armado] " + mensaje);
        Clientes_responde.MostrarAvisoGlobal(mensaje);
    }

    void Start()
    {
        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");

        if (manos == null && playerObj != null)
            manos = playerObj.GetComponentInChildren<ManosJugador>();

        OcultarTodo();
    }

    void OnDisable()
    {
        // Si se desactiva en pleno minijuego, Budu no se queda congelado
        if (activa)
        {
            activa = false;
            Clientes_responde.MostrarGuiaArmadoGlobal(false);
            CambiarScripts(true);
        }
    }

    // ==================================================
    // ENTRAR AL MINIJUEGO (tecla E con el rayo)
    // ==================================================

    public void Interactuar()
    {
        // Dentro del minijuego se usan las flechas, no E
        if (activa)
            return;

        // Al retirar la hamburguesa, se entrega el pedido y el cliente se despide.
        if (hamburguesaLista)
        {
            if (clientes == null)
            {
                Aviso("No se puede entregar la hamburguesa: falta asignar Clientes.");
                return;
            }

            TipoHamburguesa tipo = hamburguesa.tipo;
            if (!clientes.HayPedido(tipo))
            {
                Aviso("Nadie está esperando una hamburguesa " + tipo + " ahora.");
                return;
            }

            if (!clientes.Entregar(tipo))
            {
                Aviso("No se pudo entregar la hamburguesa " + tipo + ".");
                return;
            }

            if (!TomarHamburguesa(out Hamburguesa entregada))
            {
                Aviso("El pedido se entregó, pero no se pudo retirar la hamburguesa de la estación.");
                return;
            }

            Log("Hamburguesa " + entregada.tipo + " entregada directamente; el cliente se retira.");
            return;
        }

        Empezar();
    }

    void Empezar()
    {
        if (tabla == null || estufa == null || microondas == null)
        {
            Aviso("Faltan referencias en el Inspector (Tabla, Estufa o Microondas).");
            return;
        }

        if (puntoBase == null)
        {
            Aviso("Falta asignar el Punto Base.");
            return;
        }
                if (clientes != null && !clientes.HayPedidos)
        {
            Aviso("No hay pedidos pendientes.");
            return;
        }

        // Hace falta un plato limpio para armar
        if (platos != null && !platos.TomarPlatoLimpio())
        {
            Aviso("No hay platos limpios. Lava alguno en el lavabo.");
            return;
        }

        OcultarTodo();
        if (platoEnMesa != null) platoEnMesa.SetActive(true);   // el plato aparece al empezar a armar
        activa = true;
        Clientes_responde.MostrarGuiaArmadoGlobal(true);
        CambiarScripts(false);
        Log("Armando: Arriba = pan, Abajo = carne, Izquierda = lechuga, " +
            "Derecha = jitomate, Esc = cancelar.");
    }

    // ==================================================
    // MINIJUEGO (flechas)
    // ==================================================

    void Update()
    {
        if (!activa || Keyboard.current == null)
            return;

        Keyboard k = Keyboard.current;

        if (k.escapeKey.wasPressedThisFrame)
        {
            Cancelar();
            return;
        }

        if (k.downArrowKey.wasPressedThisFrame) AgregarCarne();
        if (k.leftArrowKey.wasPressedThisFrame) AgregarLechuga();
        if (k.rightArrowKey.wasPressedThisFrame) AgregarJitomate();
        if (k.upArrowKey.wasPressedThisFrame) PresionarPan();
    }

    void PresionarPan()
    {
        // Primera vez: pan de abajo
        if (!tienePanAbajo)
        {
            if (microondas.PanesEnRecipiente < 1)
            {
                Aviso("No hay pan preparado.");
                return;
            }

            tienePanAbajo = true;
            Apilar(panAbajoVisual);
            Log("Pan de abajo puesto.");
            return;
        }

        // Segunda vez: cierra la hamburguesa
        Cerrar();
    }

    void AgregarCarne()
    {
        if (!tienePanAbajo)
        {
            Aviso("Primero pon el pan de abajo (flecha arriba).");
            return;
        }

        if (estufa.CarnesCocinadas - carnesApiladas <= 0)
        {
            Aviso("No hay carne preparada.");
            return;
        }

        if (!HayVisual(carnesVisuales, carnesApiladas))
        {
            Aviso("Ya no caben más carnes en la pila.");
            return;
        }

        Apilar(carnesVisuales[carnesApiladas]);
        carnesApiladas++;
        Log("Carne apilada (" + carnesApiladas + ").");
    }

    void AgregarLechuga()
    {
        if (!tienePanAbajo)
        {
            Aviso("Primero pon el pan de abajo (flecha arriba).");
            return;
        }

        if (tabla.tina.PiezasActuales - lechugasApiladas <= 0)
        {
            Aviso("No hay lechuga preparada.");
            return;
        }

        if (!HayVisual(lechugasVisuales, lechugasApiladas))
        {
            Aviso("Ya no caben más lechugas en la pila.");
            return;
        }

        Apilar(lechugasVisuales[lechugasApiladas]);
        lechugasApiladas++;
        Log("Lechuga apilada (" + lechugasApiladas + ").");
    }

    void AgregarJitomate()
    {
        if (!tienePanAbajo)
        {
            Aviso("Primero pon el pan de abajo (flecha arriba).");
            return;
        }

        if (tabla.colador.PiezasActuales - jitomatesApiladas <= 0)
        {
            Aviso("No hay jitomate preparado.");
            return;
        }

        if (!HayVisual(jitomatesVisuales, jitomatesApiladas))
        {
            Aviso("Ya no caben más jitomates en la pila.");
            return;
        }

        Apilar(jitomatesVisuales[jitomatesApiladas]);
        jitomatesApiladas++;
        Log("Jitomate apilado (" + jitomatesApiladas + ").");
    }

    // Menú: Sencilla, Normal y Doble. Cualquier otra combinación no se puede cerrar.
    bool ReconocerReceta(out TipoHamburguesa tipo)
    {
        tipo = TipoHamburguesa.Sencilla;

        if (carnesApiladas == 1 && lechugasApiladas == 0 && jitomatesApiladas == 0)
        {
            tipo = TipoHamburguesa.Sencilla;
            return true;
        }

        if (carnesApiladas == 1 && lechugasApiladas == 1 && jitomatesApiladas == 1)
        {
            tipo = TipoHamburguesa.Normal;
            return true;
        }

        if (carnesApiladas == 2 && lechugasApiladas == 1 && jitomatesApiladas == 1)
        {
            tipo = TipoHamburguesa.Doble;
            return true;
        }

        return false;
    }

    void Cerrar()
    {
        if (carnesApiladas < 1)
        {
            Aviso("La hamburguesa necesita al menos una carne.");
            return;
        }

        // Solo se cierra si coincide con una hamburguesa del menú
        if (!ReconocerReceta(out TipoHamburguesa tipo))
        {
            Aviso("Esa combinación no está en el menú. Sencilla: 1 carne. " +
                  "Normal: 1 carne, lechuga y jitomate. " +
                  "Doble: 2 carnes, lechuga y jitomate.");
            return;
        }
                if (clientes != null && !clientes.HayPedido(tipo))
        {
            Aviso("Nadie pidió una hamburguesa " + tipo + " ahora. Mira la lista de pedidos.");
            return;
        }

        Apilar(panArribaVisual);

        // Hasta aquí no se había gastado nada: ahora sí se descuentan
        microondas.TomarPanCocinado();

        for (int i = 0; i < carnesApiladas; i++)
            estufa.TomarCarneCocinada();

        if (lechugasApiladas > 0) tabla.tina.Tomar(lechugasApiladas);
        if (jitomatesApiladas > 0) tabla.colador.Tomar(jitomatesApiladas);

        // La hamburguesa terminada se pasa al plato
        MoverPilaAlPlato();

        hamburguesa = new Hamburguesa
        {
            tipo = tipo,
            carnes = carnesApiladas,
            lechugas = lechugasApiladas,
            jitomates = jitomatesApiladas
        };
        hamburguesaLista = true;

        Log("¡Hamburguesa " + tipo + " lista en el plato!");

        Terminar();
    }

    // Al cerrar, la hamburguesa se mueve de la mesa de armado al plato
    void MoverPilaAlPlato()
    {
        if (platoEnMesa == null)
            return;

        platoEnMesa.SetActive(true);
        Bounds plato = LimitesDe(platoEnMesa);

        Vector3 destino = new Vector3(plato.center.x, plato.max.y, plato.center.z);
        Vector3 mover = destino - puntoBase.position;

        foreach (GameObject capa in capasEnPila)
            capa.transform.position += mover;
    }

    void Cancelar()
    {
        if (platos != null)
            platos.DevolverPlatoLimpio();

        OcultarTodo();
        if (microondas != null)
            microondas.RestaurarVisualesContenedor();

        Terminar();
        Log("Armado cancelado: no se gastó ningún ingrediente.");
    }

    void Terminar()
    {
        activa = false;
        Clientes_responde.MostrarGuiaArmadoGlobal(false);
        // Se reanuda un frame después para que Esc no lo lea también la cámara
        StartCoroutine(ReanudarEnSiguienteFrame());
    }

    IEnumerator ReanudarEnSiguienteFrame()
    {
        yield return null;
        CambiarScripts(true);
    }

    void CambiarScripts(bool encendidos)
    {
        if (scriptsAPausar == null)
            return;

        foreach (MonoBehaviour script in scriptsAPausar)
        {
            if (script != null)
                script.enabled = encendidos;
        }
    }

    // ==================================================
    // PARA LOS CLIENTES (más adelante)
    // ==================================================

    public bool TomarHamburguesa(out Hamburguesa resultado)
    {
        if (!hamburguesaLista)
        {
            resultado = default;
            return false;
        }

        resultado = hamburguesa;
        hamburguesaLista = false;

        // El plato se va con la hamburguesa y vuelve sucio
        if (platos != null)
            platos.EnviarPlatoSucio();

        OcultarTodo();
        return true;
    }

    // ==================================================
    // PILA VISUAL
    // ==================================================

    // Apoya el objeto sobre la pila sin importar dónde tenga su pivote o su escala
    void Apilar(GameObject obj)
    {
        if (obj == null)
            return;

        obj.SetActive(true);
        capasEnPila.Add(obj);
        Bounds b = LimitesDe(obj);

        Vector3 mover = new Vector3(
            puntoBase.position.x - b.center.x,
            alturaActual - b.min.y,
            puntoBase.position.z - b.center.z
        );

        obj.transform.position += mover;
        alturaActual = b.max.y + mover.y;
    }

    Bounds LimitesDe(GameObject obj)
    {
        Renderer[] renderers = obj.GetComponentsInChildren<Renderer>();

        if (renderers.Length == 0)
            return new Bounds(obj.transform.position, Vector3.zero);

        Bounds b = renderers[0].bounds;

        for (int i = 1; i < renderers.Length; i++)
            b.Encapsulate(renderers[i].bounds);

        return b;
    }

    bool HayVisual(GameObject[] lista, int indice)
    {
        return lista != null && indice < lista.Length && lista[indice] != null;
    }

    void OcultarTodo()
    {
        capasEnPila.Clear();

        if (platoEnMesa != null) platoEnMesa.SetActive(false);
        if (panAbajoVisual != null) panAbajoVisual.SetActive(false);
        if (panArribaVisual != null) panArribaVisual.SetActive(false);

        ApagarLista(carnesVisuales);
        ApagarLista(lechugasVisuales);
        ApagarLista(jitomatesVisuales);

        tienePanAbajo = false;
        carnesApiladas = 0;
        lechugasApiladas = 0;
        jitomatesApiladas = 0;
        alturaActual = puntoBase != null ? puntoBase.position.y : 0f;
    }

    void ApagarLista(GameObject[] lista)
    {
        if (lista == null)
            return;

        foreach (GameObject obj in lista)
        {
            if (obj != null)
                obj.SetActive(false);
        }
    }

}