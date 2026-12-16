using UnityEngine;
using UnityEngine.InputSystem;

public class TablaResponder : MonoBehaviour, IInteractuar, ITextoInteraccion, IRangoInteraccion
{
    [Header("Configuración de la tabla")]
    [Min(1)]
    public int maxObjetos = 1;
    public float distanciaMaxima = 3.0f;

    [Header("Recipientes disponibles")]
    public Contenedor tina;
    public Contenedor colador;

    [Header("Estante de ingredientes")]
    public Estante_responde estante;

    [Header("Visuales en la tabla")]
    public GameObject lechugaEntera;
    public GameObject[] lechugaPiezasTabla;
    public GameObject tomateEntero;
    public GameObject[] tomatePiezasTabla;

    // Tipos de objetos que se pueden cortar
    public enum TipoObj { Lechuga, Tomate }

    private ObjetoColocado[] objetosColocados;
    private Transform playerTransform;
    private bool activa = false;
    public float DistanciaMaximaInteraccion => distanciaMaxima;
    public string TextoInteraccion => activa
        ? "E - Cortar | Z - Lechuga | X - Tomate | R - Devolver"
        : "E - Activar tabla";

    static void Log(string mensaje)
    {
        Debug.Log("[TablaResponder] " + mensaje);
    }

    static void Aviso(string mensaje)
    {
        Debug.LogWarning("[TablaResponder] " + mensaje);
        Clientes_responde.MostrarAvisoGlobal(mensaje);
    }

    // ==================================================
    // OBJETO QUE SE COLOCA EN LA TABLA
    // ==================================================

    [System.Serializable]
    public class ObjetoColocado
    {
        public const int PorcionesAlCortar = 4;

        public TipoObj tipo;

        private bool estaCortado;
        private int porcionesGeneradas;

        public bool EstaCortado => estaCortado;
        public int PorcionesGeneradas => porcionesGeneradas;

        // Ya se cortó y no le quedan piezas por enviar
        public bool EstaVacio => estaCortado && porcionesGeneradas == 0;

        public bool Cortar()
        {
            if (estaCortado)
            {
                Aviso("El objeto " + tipo + " ya fue cortado.");
                return false;
            }

            estaCortado = true;
            porcionesGeneradas = PorcionesAlCortar;
            Log("Objeto " + tipo + " cortado: " + PorcionesAlCortar + " piezas.");
            return true;
        }

        public bool EnviarPorcionesToContainer(int porciones, Contenedor contenedor)
        {
            if (!estaCortado || porciones <= 0 || porciones > porcionesGeneradas)
            {
                Aviso("El objeto " + tipo + " no tiene suficientes porciones cortadas.");
                return false;
            }

            if (contenedor == null || !contenedor.IntentarAceptar(tipo, porciones))
                return false;

            porcionesGeneradas -= porciones;
            Log("Enviadas " + porciones + " piezas de " + tipo +
                " a " + contenedor.nombre + ". Quedan " + porcionesGeneradas + ".");
            return true;
        }

        public override string ToString()
        {
            return "Objeto (" + tipo + ": " + porcionesGeneradas + ")";
        }
    }

    // ==================================================
    // CONTENEDOR (tina, colador, etc.)
    // ==================================================

    [System.Serializable]
    public class Contenedor
    {
        public string nombre;
        [Min(0)]
        public int capacidadMaxima = 4;

        [Tooltip("Si está activo, acepta lechuga y jitomate. Si no, solo el tipo de abajo.")]
        public bool aceptaCualquiera = false;
        public TipoObj tipoAceptado = TipoObj.Lechuga;

        [Tooltip("Una pieza visual por cada pieza que cabe")]
        public GameObject[] piezasVisuales;

        [SerializeField]
        private int piezasActuales;

        public int PiezasActuales => piezasActuales;
        public bool EstaLleno => piezasActuales >= capacidadMaxima;

        public bool IntentarAceptar(TipoObj tipo, int porciones)
        {
            if (porciones <= 0)
            {
                Aviso("Contenedor " + nombre + " no acepta " + porciones + " piezas.");
                return false;
            }

            if (!aceptaCualquiera && tipo != tipoAceptado)
            {
                Aviso("Contenedor " + nombre + " solo acepta " + tipoAceptado + ".");
                return false;
            }

            if (piezasActuales + porciones > capacidadMaxima)
            {
                Aviso("Contenedor " + nombre + " no tiene espacio: lleva " +
                      piezasActuales + " de " + capacidadMaxima + ".");
                return false;
            }

            piezasActuales += porciones;
            ActualizarVisual();
            Log("Contenedor " + nombre + " recibió " + porciones +
                " piezas (" + piezasActuales + "/" + capacidadMaxima + ").");
            return true;
        }

        public void Vaciar()
        {
            piezasActuales = 0;
            ActualizarVisual();
        }
        public bool Tomar(int cantidad)
        {
            if (cantidad <= 0 || cantidad > piezasActuales)
                return false;

            piezasActuales -= cantidad;
            ActualizarVisual();
            return true;
        }
        private void ActualizarVisual()
        {
            if (piezasVisuales == null)
                return;

            for (int i = 0; i < piezasVisuales.Length; i++)
            {
                if (piezasVisuales[i] != null)
                    piezasVisuales[i].SetActive(i < piezasActuales);
            }
        }

        public override string ToString()
        {
            return "[" + nombre + " - " + piezasActuales + "/" + capacidadMaxima + "]";
        }
    }

    // ==================================================
    // INICIO
    // ==================================================

    private void Awake()
    {
        objetosColocados = new ObjetoColocado[Mathf.Max(1, maxObjetos)];

        if (tina != null) tina.Vaciar();
        if (colador != null) colador.Vaciar();

        ActualizarVisualTabla();
    }

    private void Start()
    {
        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");

        if (playerObj != null)
            playerTransform = playerObj.transform;
    }

    // ==================================================
    // MÉTODOS PRINCIPALES
    // ==================================================

    // Crea un objeto nuevo del tipo pedido
    public ObjetoColocado GetObjetos(TipoObj tipo)
    {
        Log("Creando " + tipo);
        return new ObjetoColocado { tipo = tipo };
    }

    public bool Colocar(ObjetoColocado obj)
    {
        if (obj == null)
        {
            Aviso("Intentas colocar un objeto nulo.");
            return false;
        }

        for (int i = 0; i < objetosColocados.Length; i++)
        {
            if (objetosColocados[i] == null)
            {
                objetosColocados[i] = obj;
                ActualizarVisualTabla();
                Log("Objeto " + obj.tipo + " colocado en la tabla.");
                return true;
            }
        }

        Aviso("La tabla está llena.");
        return false;
    }

    // Devuelve 4 si cortó, -1 si no se pudo
    public int Cortar()
    {
        int indice = IndiceObjetoActual();

        if (indice < 0)
        {
            Aviso("No hay objetos a cortar.");
            return -1;
        }

        bool corto = objetosColocados[indice].Cortar();
        ActualizarVisualTabla();
        return corto ? ObjetoColocado.PorcionesAlCortar : -1;
    }

    public bool EnviarPorcionesToContainer(int porciones, Contenedor contenedor)
    {
        int indice = IndiceObjetoActual();

        if (indice < 0)
        {
            Aviso("No hay objetos en la tabla.");
            return false;
        }

        ObjetoColocado obj = objetosColocados[indice];

        if (!obj.EnviarPorcionesToContainer(porciones, contenedor))
            return false;

        // Si ya no quedan piezas, la tabla se libera
        if (obj.EstaVacio)
        {
            objetosColocados[indice] = null;
            Log("La tabla quedó libre.");
        }

        ActualizarVisualTabla();
        return true;
    }

    public bool Ocupado()
    {
        return IndiceObjetoActual() >= 0;
    }

    // Primer objeto que haya en la tabla (-1 si está vacía)
    private int IndiceObjetoActual()
    {
        if (objetosColocados == null)
            return -1;

        for (int i = 0; i < objetosColocados.Length; i++)
        {
            if (objetosColocados[i] != null)
                return i;
        }

        return -1;
    }

    // ==================================================
    // VISUALES DE LA TABLA
    // ==================================================

    private void ActualizarVisualTabla()
    {
        ObjetoColocado obj = null;
        int indice = IndiceObjetoActual();

        if (indice >= 0)
            obj = objetosColocados[indice];

        MostrarTipo(TipoObj.Lechuga, obj, lechugaEntera, lechugaPiezasTabla);
        MostrarTipo(TipoObj.Tomate, obj, tomateEntero, tomatePiezasTabla);
    }

    private void MostrarTipo(TipoObj tipo, ObjetoColocado obj,
                             GameObject entero, GameObject[] piezas)
    {
        bool esEste = obj != null && obj.tipo == tipo;

        if (entero != null)
            entero.SetActive(esEste && !obj.EstaCortado);

        if (piezas == null)
            return;

        int cantidad = (esEste && obj.EstaCortado) ? obj.PorcionesGeneradas : 0;

        for (int i = 0; i < piezas.Length; i++)
        {
            if (piezas[i] != null)
                piezas[i].SetActive(i < cantidad);
        }
    }

    // ==================================================
    // PROXIMIDAD
    // ==================================================

    private bool JugadorCerca()
    {
        if (playerTransform == null)
            return false;

        Vector3 diferencia = transform.position - playerTransform.position;
        return diferencia.sqrMagnitude <= distanciaMaxima * distanciaMaxima;
    }

    // ==================================================
    // TECLAS Z / X / R (solo con la tabla activa)
    // ==================================================

    private void Update()
    {
        if (!activa || Keyboard.current == null)
            return;

        // Si el jugador se aleja, la tabla se desactiva sola
        if (!JugadorCerca())
        {
            activa = false;
            Log("Tabla desactivada: te alejaste.");
            Clientes_responde.MostrarGuiaTablaGlobal(false);
            Clientes_responde.MostrarAvisoGlobal("Tabla apagada: te alejaste.");
            return;
        }

        if (Keyboard.current.zKey.wasPressedThisFrame)
            ColocarSiLibre(TipoObj.Lechuga);

        if (Keyboard.current.xKey.wasPressedThisFrame)
            ColocarSiLibre(TipoObj.Tomate);

        if (Keyboard.current.rKey.wasPressedThisFrame)
            DevolverAlEstante();
    }

    private void ColocarSiLibre(TipoObj tipo)
    {
        if (Ocupado())
        {
            Aviso("Ya hay un objeto en la tabla.");
            return;
        }

        // Si hay estante, toma una existencia; si no quedan, no coloca
        if (estante != null && !estante.Tomar(tipo))
        {
            string ingrediente = tipo == TipoObj.Lechuga ? "lechuga" : "jitomate";
            Aviso("No hay " + ingrediente + " disponible.");
            return;
        }

        // Si por algún motivo no se pudo colocar, se regresa al estante
        if (!Colocar(GetObjetos(tipo)) && estante != null)
            estante.Agregar(tipo, 1);
    }

    // R: quita lo que haya en la tabla y lo regresa entero al estante
    private void DevolverAlEstante()
    {
        int indice = IndiceObjetoActual();

        if (indice < 0)
        {
            Aviso("No hay nada en la tabla para devolver.");
            return;
        }

        ObjetoColocado obj = objetosColocados[indice];

        if (estante != null)
            estante.Agregar(obj.tipo, 1);

        objetosColocados[indice] = null;
        ActualizarVisualTabla();
        Log("Devolviste " + obj.tipo + " al estante.");
    }

    // ==================================================
    // INTERACCIÓN (tecla E con el rayo)
    // ==================================================

    public void Interactuar()
    {
        if (!JugadorCerca())
        {
            Aviso("Estás muy lejos de la tabla.");
            return;
        }

        // 1. Tabla inactiva: se activa
        if (!activa)
        {
            activa = true;
            Log("Tabla activa: Z = lechuga, X = jitomate, R = devolver, E = cortar y enviar.");
            Clientes_responde.MostrarGuiaTablaGlobal(true);
            Clientes_responde.MostrarAvisoGlobal("Tabla encendida.");
            return;
        }

        int indice = IndiceObjetoActual();

        // 2. Activa pero vacía: se desactiva
        if (indice < 0)
        {
            activa = false;
            Log("Tabla desactivada.");
            Clientes_responde.MostrarGuiaTablaGlobal(false);
            Clientes_responde.MostrarAvisoGlobal("Tabla apagada.");
            return;
        }

        // 3. Con objeto: corta (si hace falta) y envía al recipiente
        CortarYEnviar(objetosColocados[indice]);
    }

    private void CortarYEnviar(ObjetoColocado obj)
    {
        if (!obj.EstaCortado && Cortar() < 0)
            return;

        Contenedor destino = obj.tipo == TipoObj.Lechuga ? tina : colador;
        EnviarPorcionesToContainer(obj.PorcionesGeneradas, destino);
    }
}   