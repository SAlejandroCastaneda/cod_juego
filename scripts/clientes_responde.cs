    using System.Collections;
    using System.Collections.Generic;
    using UnityEngine;
    using UnityEngine.SceneManagement;
    using UnityEngine.UIElements;
    using Tipo = EstacionArmado_responde.TipoHamburguesa;

    public class Clientes_responde : MonoBehaviour
    {
        [Header("HUD (el UIDocument de 'Interfaz jugador')")]
        public UIDocument interfaz;
        [Tooltip("Nombre del Label del dinero en UI Builder")]
        public string nombreDinero = "Dinero";
        [Tooltip("Nombres de los papeles de pedido en UI Builder")]
        public string[] nombresPedidos = { "Pedido1", "Pedido2", "Pedido3", "Pedido4" };
        public int tamanoTexto = 26;

        [Header("El día (tutorial): un cliente por cada pedido de la lista")]
        public Tipo[] pedidosDelDia = { Tipo.Sencilla, Tipo.Normal, Tipo.Sencilla, Tipo.Doble };
        public float retrasoInicial = 3f;
        public float intervaloLlegada = 20f;
        [Tooltip("Cuántos pedidos pueden esperar a la vez (uno por papel)")]
        public int maxPedidosSimultaneos = 3;

        [Header("Menú: una fila por tipo de hamburguesa")]
        public DatosHamburguesa[] menu =
        {
            new DatosHamburguesa { tipo = Tipo.Sencilla, nombre = "Sencilla", descripcion = "Carne", pago = 10, paciencia = 60f },
            new DatosHamburguesa { tipo = Tipo.Normal, nombre = "Normal", descripcion = "Carne, lechuga y jitomate", pago = 20, paciencia = 60f },
            new DatosHamburguesa { tipo = Tipo.Doble, nombre = "Doble", descripcion = "2 carnes, lechuga y jitomate", pago = 30, paciencia = 60f }
        };

        [Header("Clientes 3D (opcional)")]
        [Tooltip("Lista de prefabs de NPCs (cada uno con ClienteRestaurante en su raíz)")]
        public GameObject[] prefabsClientes = new GameObject[0];
        [Tooltip("Evita que salga dos veces seguidas el mismo prefab cuando hay más de uno")]
        public bool evitarRepetirSeguidos = true;
        [Tooltip("Máximo de clientes que pueden estar entrando o sentados dentro a la vez")]
        [Min(1)] public int maxClientesAdentro = 3;
        public RutaCliente[] rutasLlegada = new RutaCliente[0];
        public MesaCliente[] mesas = new MesaCliente[0];

        [Header("Peatones en la calle (ambiente)")]
        public RutaCalle[] rutasCalle = new RutaCalle[0];
        public float intervaloPeaton = 7f;
        [Min(0)] public int maxPeatonesSimultaneos = 4;

        [Header("Seguros contra clientes atorados")]
        [Tooltip("Segundos máximos para que un cliente llegue a su mesa")]
        public float tiempoMaxLlegada = 60f;
        [Tooltip("Segundos máximos para que un cliente despedido salga del restaurante")]
        public float tiempoMaxSalida = 30f;

        [Header("Fin del día")]
        public string escenaMenu = "menu_principal";

        [Header("Depuración")]
        [Tooltip("Muestra en la Console los mensajes normales del juego (pedidos, entregas, avisos)")]
        public bool mostrarMensajes = true;
        [System.Serializable]
        public class DatosHamburguesa
        {
            public Tipo tipo;
            public string nombre = "Sencilla";
            public string descripcion = "Carne";
            public int pago = 10;
            public float paciencia = 60f;
        }

        private class Pedido
        {
            public Tipo tipo;
            public float tiempoRestante;
            public float tiempoInicial;
            public float siguienteAviso;
            public ClienteRestaurante cliente;
        }

        [System.Serializable]
        public class RutaCliente
        {
            public Transform puntoAparicion;
            public Transform[] puntosRuta = new Transform[0];
            [Tooltip("Opcional: mesas/sillas de esta ruta. Si queda vacío, usa las mesas libres más cercanas al final de la ruta.")]
            public MesaCliente[] mesasAsociadas = new MesaCliente[0];
        }

        [System.Serializable]
        public class RutaCalle
        {
            public Transform puntoAparicion;
            public Transform[] puntosCalle = new Transform[0];
        }

        [System.Serializable]
        public class MesaCliente
        {
            public Transform puntoAsiento;
            public Transform puntoFrenteSilla;
            public Transform silla;
        }

        private class ClienteActivo
        {
            public Tipo tipo;
            public MesaCliente mesa;
            public bool sentado;
            public bool despedido;
            public float cronometro;
        }

        private class Papel
        {
            public VisualElement raiz;
            public Label titulo;
            public Label detalle;
            public VisualElement barra;
        }

        private List<Pedido> pendientes = new List<Pedido>();
        private Dictionary<ClienteRestaurante, ClienteActivo> clientesActivos =
            new Dictionary<ClienteRestaurante, ClienteActivo>();
        private HashSet<ClienteRestaurante> peatonesActivos = new HashSet<ClienteRestaurante>();
        private List<ClienteRestaurante> clientesAEliminar = new List<ClienteRestaurante>();
        private readonly DatosHamburguesa datosPorDefecto = new DatosHamburguesa();
        private Papel[] papeles;
        private Label dineroLabel;
        private VisualElement raizHud;
        private VisualElement avisoHudRoot;
        private Label avisoHudLabel;
        private VisualElement guiaArmadoRoot;
        private VisualElement guiaTablaRoot;
        private Coroutine rutinaAvisoHud;
        private bool guiaArmadoVisible;
        private bool guiaTablaSolicitada;

        private int llegados = 0;
        private int clientesGenerados = 0;
        private int entregados = 0;
        private int perdidos = 0;
        private int dinero = 0;
        private int dineroInicial = 0;
        private int ultimoIndicePrefab = -1;
        private List<int> bolsaPrefabs = new List<int>();
        private List<int> bolsaPeatones = new List<int>();
        private int ultimoIndicePeaton = -1;
        private float temporizadorLlegada = 0f;
        private float temporizadorPeaton = 0f;
        private bool diaTerminado = false;
        private bool modoClientes3D = false;
        private bool hudSucio = true;

        public bool HayPedidos => pendientes.Count > 0 && !diaTerminado;

        void Start()
        {
            Time.timeScale = 1f;

            dinero = DatosPartida.dinero;
            dineroInicial = dinero;

            if (!Application.CanStreamedLevelBeLoaded(escenaMenu))
            {
                Debug.LogWarning("[Clientes] La escena '" + escenaMenu + "' no está en Build Profiles " +
                                "(Build Settings) o el nombre no coincide. El botón del final no podrá volver al menú.");
            }

            raizHud = interfaz != null ? interfaz.rootVisualElement : null;

            if (raizHud == null)
            {
                Debug.LogWarning("[Clientes] Falta asignar la Interfaz (UIDocument). " +
                                "El juego funciona, pero sin HUD.");
            }
            else
            {
                avisoHudRoot = raizHud.Q<VisualElement>("AvisoJuego");
                avisoHudLabel = raizHud.Q<Label>("TextoAvisoJuego");
                guiaArmadoRoot = raizHud.Q<VisualElement>("GuiaArmado");
                guiaTablaRoot = raizHud.Q<VisualElement>("GuiaTabla");

                if (avisoHudRoot == null || avisoHudLabel == null)
                    Debug.LogWarning("[Clientes] Falta AvisoJuego o TextoAvisoJuego en el HUD.", this);
                else
                    avisoHudRoot.style.display = DisplayStyle.None;

                if (guiaArmadoRoot == null)
                    Debug.LogWarning("[Clientes] Falta GuiaArmado en el HUD.", this);
                else
                    guiaArmadoRoot.style.display = DisplayStyle.None;

                if (guiaTablaRoot == null)
                    Debug.LogWarning("[Clientes] Falta GuiaTabla en el HUD.", this);
                else
                    guiaTablaRoot.style.display = DisplayStyle.None;

                dineroLabel = raizHud.Q<Label>(nombreDinero);
                if (dineroLabel == null)
                    Debug.LogWarning("[Clientes] No encontré el Label '" + nombreDinero + "'.");

                papeles = new Papel[nombresPedidos.Length];

                for (int i = 0; i < nombresPedidos.Length; i++)
                {
                    VisualElement elemento = raizHud.Q<VisualElement>(nombresPedidos[i]);

                    if (elemento != null)
                        papeles[i] = CrearPapel(elemento);
                    else
                        Debug.LogWarning("[Clientes] No encontré el papel '" + nombresPedidos[i] + "'.");
                }
            }

            modoClientes3D = ConfiguracionClientes3DValida();

            temporizadorLlegada = intervaloLlegada - retrasoInicial;
            temporizadorPeaton = intervaloPeaton * 0.5f;

            ActualizarDinero();
            ActualizarPapeles();
        }

        public static void MostrarAvisoGlobal(string mensaje, float duracion = 4f)
        {
            Clientes_responde controlador =
                UnityEngine.Object.FindAnyObjectByType<Clientes_responde>();

            if (controlador == null)
            {
                Debug.LogWarning("[HUD] " + mensaje);
                return;
            }

            controlador.MostrarAvisoHUD(mensaje, duracion);
        }

        public static void MostrarGuiaArmadoGlobal(bool mostrar)
        {
            Clientes_responde controlador =
                UnityEngine.Object.FindAnyObjectByType<Clientes_responde>();

            if (controlador == null)
            {
                if (mostrar)
                    Debug.LogWarning("[HUD] No se encontró Clientes_responde para mostrar la guía de armado.");
                return;
            }

            controlador.MostrarGuiaArmado(mostrar);
        }

        public static void MostrarGuiaTablaGlobal(bool mostrar)
        {
            Clientes_responde controlador =
                UnityEngine.Object.FindAnyObjectByType<Clientes_responde>();

            if (controlador == null)
            {
                if (mostrar)
                    Debug.LogWarning("[HUD] No se encontró Clientes_responde para mostrar la guía de la tabla.");
                return;
            }

            controlador.MostrarGuiaTabla(mostrar);
        }

        public void MostrarAvisoHUD(string mensaje, float duracion = 4f)
        {
            if (avisoHudRoot == null || avisoHudLabel == null)
            {
                Debug.LogWarning("[Clientes] No se puede mostrar el aviso: faltan elementos del HUD.", this);
                return;
            }

            if (rutinaAvisoHud != null)
                StopCoroutine(rutinaAvisoHud);

            avisoHudLabel.text = mensaje;
            avisoHudRoot.style.display = DisplayStyle.Flex;
            rutinaAvisoHud = StartCoroutine(OcultarAvisoHUD(Mathf.Clamp(duracion, 3f, 5f)));
        }

        public void MostrarGuiaArmado(bool mostrar)
        {
            guiaArmadoVisible = mostrar;

            if (guiaArmadoRoot == null)
            {
                if (mostrar)
                    Debug.LogWarning("[Clientes] No se puede mostrar la guía: falta GuiaArmado en el HUD.", this);
                return;
            }

            ActualizarVisibilidadGuias();
        }

        public void MostrarGuiaTabla(bool mostrar)
        {
            guiaTablaSolicitada = mostrar;

            if (guiaTablaRoot == null)
            {
                if (mostrar)
                    Debug.LogWarning("[Clientes] No se puede mostrar la guía: falta GuiaTabla en el HUD.", this);
                return;
            }

            ActualizarVisibilidadGuias();
        }

        void ActualizarVisibilidadGuias()
        {
            if (guiaArmadoRoot != null)
                guiaArmadoRoot.style.display = guiaArmadoVisible ? DisplayStyle.Flex : DisplayStyle.None;

            if (guiaTablaRoot != null)
                guiaTablaRoot.style.display =
                    guiaTablaSolicitada && !guiaArmadoVisible
                        ? DisplayStyle.Flex
                        : DisplayStyle.None;
        }

        IEnumerator OcultarAvisoHUD(float duracion)
        {
            yield return new WaitForSecondsRealtime(duracion);

            if (avisoHudRoot != null)
                avisoHudRoot.style.display = DisplayStyle.None;

            rutinaAvisoHud = null;
        }

        Papel CrearPapel(VisualElement raiz)
        {
            Papel papel = new Papel { raiz = raiz };

            VisualElement contenido = new VisualElement();
            contenido.pickingMode = PickingMode.Ignore;
            contenido.style.position = Position.Absolute;
            contenido.style.left = 0;
            contenido.style.right = 0;
            contenido.style.top = 0;
            contenido.style.bottom = 0;
            contenido.style.paddingLeft = 14;
            contenido.style.paddingRight = 14;
            contenido.style.paddingTop = 14;
            contenido.style.paddingBottom = 14;
            contenido.style.justifyContent = Justify.SpaceBetween;
            contenido.style.alignItems = Align.Center;
            contenido.AddToClassList("order-content");

            Color tinta = new Color(0.18f, 0.1f, 0.05f);

            papel.titulo = new Label();
            papel.titulo.AddToClassList("order-title");
            papel.titulo.style.fontSize = tamanoTexto;
            papel.titulo.style.color = tinta;
            papel.titulo.style.width = Length.Percent(100f);
            papel.titulo.style.unityTextAlign = TextAnchor.MiddleCenter;
            papel.titulo.style.unityFontStyleAndWeight = FontStyle.Bold;

            papel.detalle = new Label();
            papel.detalle.AddToClassList("order-detail");
            papel.detalle.style.fontSize = Mathf.RoundToInt(tamanoTexto * 0.7f);
            papel.detalle.style.color = tinta;
            papel.detalle.style.width = Length.Percent(100f);
            papel.detalle.style.unityTextAlign = TextAnchor.MiddleCenter;
            papel.detalle.style.whiteSpace = WhiteSpace.Normal;

            VisualElement fondoBarra = new VisualElement();
            fondoBarra.AddToClassList("timer-track");
            fondoBarra.style.width = Length.Percent(78f);
            fondoBarra.style.height = 9;
            fondoBarra.style.alignSelf = Align.Center;
            fondoBarra.style.backgroundColor = new Color(0.34f, 0.29f, 0.23f, 0.45f);

            papel.barra = new VisualElement();
            papel.barra.AddToClassList("timer-fill");
            papel.barra.style.height = Length.Percent(100f);
            papel.barra.style.width = Length.Percent(100f);
            fondoBarra.Add(papel.barra);

            contenido.Add(papel.titulo);
            contenido.Add(papel.detalle);
            contenido.Add(fondoBarra);
            raiz.Add(contenido);

            return papel;
        }

        void Update()
        {
            if (diaTerminado)
                return;

            ActualizarPeatonesCalle();

            int capacidad = papeles != null
                ? Mathf.Min(maxPedidosSimultaneos, papeles.Length)
                : maxPedidosSimultaneos;

            int topeAdentro = Mathf.Max(1, Mathf.Min(capacidad, maxClientesAdentro));

            bool quedanClientes = modoClientes3D
                ? clientesGenerados < pedidosDelDia.Length
                : llegados < pedidosDelDia.Length;
            bool hayCapacidad = modoClientes3D
                ? clientesActivos.Count < topeAdentro && HayMesaLibre()
                : pendientes.Count < capacidad;

            if (quedanClientes && hayCapacidad)
            {
                temporizadorLlegada += Time.deltaTime;

                if (temporizadorLlegada >= intervaloLlegada)
                {
                    temporizadorLlegada = 0f;
                    NuevoPedido();
                }
            }

            for (int i = pendientes.Count - 1; i >= 0; i--)
            {
                Pedido pedido = pendientes[i];
                pedido.tiempoRestante -= Time.deltaTime;

                while (pedido.siguienteAviso > 0f &&
                    pedido.tiempoRestante <= pedido.siguienteAviso)
                {
                    Registrar("[Clientes] ¡Aviso! El pedido de hamburguesa " +
                            NombreDe(pedido.tipo) + " sigue pendiente. Quedan menos de " +
                            Mathf.CeilToInt(pedido.siguienteAviso) + " segundos.");
                    pedido.siguienteAviso -= 10f;
                }

                if (pedido.tiempoRestante <= 0f)
                {
                    Registrar("[Clientes] Un cliente se fue sin su hamburguesa " +
                            NombreDe(pedido.tipo) + ".");
                    pendientes.RemoveAt(i);
                    perdidos++;
                    hudSucio = true;
                    DespedirCliente(pedido.cliente);
                }
            }

            if (diaTerminado)
                return;

            VigilarClientes();
            ActualizarPapeles();
            ComprobarFinDelDia();
        }

        void ActualizarPeatonesCalle()
        {
            if (!modoClientes3D || rutasCalle == null || rutasCalle.Length == 0 || maxPeatonesSimultaneos <= 0)
                return;

                    // Quita los peatones que se destruyeron sin avisar
            peatonesActivos.RemoveWhere(p => p == null);

            if (peatonesActivos.Count >= maxPeatonesSimultaneos)
                return;

            temporizadorPeaton += Time.deltaTime;
            if (temporizadorPeaton < intervaloPeaton)
                return;

            temporizadorPeaton = 0f;

            List<RutaCalle> rutasValidas = new List<RutaCalle>();
            for (int i = 0; i < rutasCalle.Length; i++)
            {
                RutaCalle r = rutasCalle[i];
                if (r != null && r.puntoAparicion != null && r.puntosCalle != null && r.puntosCalle.Length > 0)
                    rutasValidas.Add(r);
            }

            if (rutasValidas.Count == 0)
                return;

            GameObject prefab = ElegirPrefabPeaton();
            if (prefab == null)
                return;

            RutaCalle rutaElegida = rutasValidas[Random.Range(0, rutasValidas.Count)];
            GameObject objeto = Instantiate(
                prefab,
                rutaElegida.puntoAparicion.position,
                rutaElegida.puntoAparicion.rotation
            );

            ClienteRestaurante peaton = objeto.GetComponent<ClienteRestaurante>();
            if (peaton == null)
            {
                Destroy(objeto);
                return;
            }

            peatonesActivos.Add(peaton);
            peaton.Salio += LiberarPeaton;
            peaton.IniciarPaseoCalle(rutaElegida.puntoAparicion, rutaElegida.puntosCalle);
        }

        void LiberarPeaton(ClienteRestaurante peaton)
        {
            peatonesActivos.Remove(peaton);
            if (peaton != null)
                peaton.Salio -= LiberarPeaton;
        }

        void LimpiarPeatonesAlFinalizar()
        {
            foreach (ClienteRestaurante peaton in peatonesActivos)
            {
                if (peaton != null)
                {
                    peaton.Salio -= LiberarPeaton;
                    Destroy(peaton.gameObject);
                }
            }
            peatonesActivos.Clear();
        }

            // Solo comprueba; no saca nada de la baraja
        bool HayPrefabValido()
        {
            if (prefabsClientes == null)
                return false;

            for (int i = 0; i < prefabsClientes.Length; i++)
            {
                if (prefabsClientes[i] != null &&
                    prefabsClientes[i].GetComponent<ClienteRestaurante>() != null)
                    return true;
            }

            return false;
        }

        GameObject ElegirPrefabCliente()
        {
            return ElegirPrefabDe(bolsaPrefabs, ref ultimoIndicePrefab);
        }

        // Los peatones usan su propia baraja para no alterar el orden de los clientes
        GameObject ElegirPrefabPeaton()
        {
            return ElegirPrefabDe(bolsaPeatones, ref ultimoIndicePeaton);
        }

        GameObject ElegirPrefabDe(List<int> bolsa, ref int ultimoIndice)
        {
            if (prefabsClientes == null || prefabsClientes.Length == 0)
                return null;

            List<int> indicesValidos = new List<int>();
            for (int i = 0; i < prefabsClientes.Length; i++)
            {
                if (prefabsClientes[i] != null &&
                    prefabsClientes[i].GetComponent<ClienteRestaurante>() != null)
                {
                    indicesValidos.Add(i);
                }
            }

            if (indicesValidos.Count == 0)
                return null;

            bolsa.RemoveAll(idx => !indicesValidos.Contains(idx));

            if (bolsa.Count == 0)
            {
                bolsa.AddRange(indicesValidos);

                for (int i = bolsa.Count - 1; i > 0; i--)
                {
                    int j = Random.Range(0, i + 1);
                    (bolsa[i], bolsa[j]) = (bolsa[j], bolsa[i]);
                }

                if (evitarRepetirSeguidos && bolsa.Count > 1 && bolsa[0] == ultimoIndice)
                    (bolsa[0], bolsa[1]) = (bolsa[1], bolsa[0]);
            }

            int elegido = bolsa[0];
            bolsa.RemoveAt(0);
            ultimoIndice = elegido;
            return prefabsClientes[elegido];
        }
        void NuevoPedido()
        {
            if (modoClientes3D)
            {
                CrearCliente3D();
                return;
            }

            Tipo tipo = pedidosDelDia[llegados];
            llegados++;

            float paciencia = DatosDe(tipo).paciencia;

            pendientes.Add(new Pedido
            {
                tipo = tipo,
                tiempoRestante = paciencia,
                tiempoInicial = paciencia,
                siguienteAviso = paciencia - 10f
            });
            hudSucio = true;

            Registrar("[Clientes] Nuevo pedido: " + NombreDe(tipo) +
                    " (" + llegados + "/" + pedidosDelDia.Length + ")");
        }

        bool ConfiguracionClientes3DValida()
        {
            bool hayConfiguracion = (prefabsClientes != null && prefabsClientes.Length > 0) ||
                                    (rutasLlegada != null && rutasLlegada.Length > 0) ||
                                    (mesas != null && mesas.Length > 0);

            if (!hayConfiguracion)
                return false;

            bool valida = true;

            if (ElegirPrefabCliente() == null)
            {
                Debug.LogError("[Clientes] Asigna al menos un prefab válido con ClienteRestaurante en su objeto raíz. " +
                            "Se conservará el modo de pedidos sin clientes 3D.");
                valida = false;
            }

            if (rutasLlegada == null || rutasLlegada.Length == 0)
            {
                Debug.LogError("[Clientes] Asigna al menos una ruta de llegada. " +
                            "Se conservará el modo de pedidos sin clientes 3D.");
                valida = false;
            }
            else
            {
                for (int i = 0; i < rutasLlegada.Length; i++)
                {
                    if (rutasLlegada[i] == null || rutasLlegada[i].puntoAparicion == null)
                    {
                        Debug.LogError("[Clientes] La ruta " + i + " no tiene punto de aparición.");
                        valida = false;
                        continue;
                    }

                    if (rutasLlegada[i].puntosRuta == null)
                        continue;

                    for (int j = 0; j < rutasLlegada[i].puntosRuta.Length; j++)
                    {
                        if (rutasLlegada[i].puntosRuta[j] == null)
                        {
                            Debug.LogError("[Clientes] La ruta " + i +
                                        " tiene un waypoint vacío en la posición " + j + ".");
                            valida = false;
                        }
                    }
                }
            }

            if (mesas == null || mesas.Length == 0)
            {
                Debug.LogError("[Clientes] Asigna las mesas y sus puntos de asiento. " +
                            "Se conservará el modo de pedidos sin clientes 3D.");
                valida = false;
            }
            else
            {
                for (int i = 0; i < mesas.Length; i++)
                {
                    if (mesas[i] == null || mesas[i].puntoAsiento == null)
                    {
                        Debug.LogError("[Clientes] La mesa " + i + " no tiene punto de asiento.");
                        valida = false;
                    }
                }
            }

            return valida;
        }

        List<MesaCliente> ObtenerMesasLibresParaRuta(RutaCliente ruta)
        {
            List<MesaCliente> candidatas = new List<MesaCliente>();

            bool tieneMesasPropias = ruta.mesasAsociadas != null && ruta.mesasAsociadas.Length > 0;
            if (tieneMesasPropias)
            {
                for (int i = 0; i < ruta.mesasAsociadas.Length; i++)
                {
                    MesaCliente mesa = ruta.mesasAsociadas[i];
                    if (mesa != null && mesa.puntoAsiento != null && !MesaOcupada(mesa))
                        candidatas.Add(mesa);
                }
                return candidatas;
            }

            foreach (MesaCliente mesa in mesas)
            {
                if (mesa != null && mesa.puntoAsiento != null && !MesaOcupada(mesa))
                    candidatas.Add(mesa);
            }

            return candidatas;
        }

        RutaCliente ElegirRutaConEspacio()
        {
            List<RutaCliente> disponibles = new List<RutaCliente>();

            for (int i = 0; i < rutasLlegada.Length; i++)
            {
                RutaCliente ruta = rutasLlegada[i];
                if (ruta != null && ruta.puntoAparicion != null && ObtenerMesasLibresParaRuta(ruta).Count > 0)
                    disponibles.Add(ruta);
            }

            if (disponibles.Count == 0)
                return null;

            return disponibles[Random.Range(0, disponibles.Count)];
        }

        MesaCliente ElegirMesaMasCercana(RutaCliente ruta, List<MesaCliente> mesasLibres)
        {
            Vector3 puntoFinalRuta = ruta.puntoAparicion.position;
            if (ruta.puntosRuta != null && ruta.puntosRuta.Length > 0)
            {
                for (int i = ruta.puntosRuta.Length - 1; i >= 0; i--)
                {
                    if (ruta.puntosRuta[i] != null)
                    {
                        puntoFinalRuta = ruta.puntosRuta[i].position;
                        break;
                    }
                }
            }

            MesaCliente mejorMesa = mesasLibres[0];
            float mejorDistanciaSqr = (mejorMesa.puntoAsiento.position - puntoFinalRuta).sqrMagnitude;

            for (int i = 1; i < mesasLibres.Count; i++)
            {
                float distSqr = (mesasLibres[i].puntoAsiento.position - puntoFinalRuta).sqrMagnitude;
                if (distSqr < mejorDistanciaSqr)
                {
                    mejorDistanciaSqr = distSqr;
                    mejorMesa = mesasLibres[i];
                }
            }

            return mejorMesa;
        }

        void CrearCliente3D()
        {
            RutaCliente ruta = ElegirRutaConEspacio();
            if (ruta == null)
                return;

            List<MesaCliente> mesasLibres = ObtenerMesasLibresParaRuta(ruta);
            if (mesasLibres.Count == 0)
                return;

            GameObject prefabElegido = ElegirPrefabCliente();
            if (prefabElegido == null)
                return;

            MesaCliente mesaAsignada = ElegirMesaMasCercana(ruta, mesasLibres);
            Tipo tipo = pedidosDelDia[clientesGenerados];

            GameObject objeto = Instantiate(
                prefabElegido,
                ruta.puntoAparicion.position,
                ruta.puntoAparicion.rotation
            );
            ClienteRestaurante cliente = objeto.GetComponent<ClienteRestaurante>();

            if (cliente == null)
            {
                Debug.LogError("[Clientes] El prefab instanciado no contiene ClienteRestaurante.");
                Destroy(objeto);
                return;
            }

            clientesActivos.Add(cliente, new ClienteActivo
            {
                tipo = tipo,
                mesa = mesaAsignada
            });
            cliente.SeSento += RegistrarPedidoAlSentarse;
            cliente.Salio += LiberarCliente;
            cliente.Iniciar(
                ruta.puntoAparicion,
                ruta.puntosRuta,
                mesaAsignada.puntoAsiento,
                mesaAsignada.silla,
                mesaAsignada.puntoFrenteSilla
            );

            clientesGenerados++;
            Registrar("[Clientes] Cliente " + NombreDe(tipo) + " en camino a una mesa (" +
                    clientesGenerados + "/" + pedidosDelDia.Length + ").");
        }

            bool HayMesaLibre()
        {
            if (rutasLlegada == null)
                return false;

            for (int i = 0; i < rutasLlegada.Length; i++)
            {
                RutaCliente ruta = rutasLlegada[i];

                if (ruta == null || ruta.puntoAparicion == null)
                    continue;

                bool tieneMesasPropias = ruta.mesasAsociadas != null && ruta.mesasAsociadas.Length > 0;

                if (HayMesaLibreEn(tieneMesasPropias ? ruta.mesasAsociadas : mesas))
                    return true;
            }

            return false;
        }

        bool HayMesaLibreEn(MesaCliente[] lista)
        {
            if (lista == null)
                return false;

            for (int i = 0; i < lista.Length; i++)
            {
                MesaCliente mesa = lista[i];

                if (mesa != null && mesa.puntoAsiento != null && !MesaOcupada(mesa))
                    return true;
            }

            return false;
        }

        // Se compara por el punto de asiento: las copias de una misma mesa en listas distintas cuentan como la misma
        bool MesaOcupada(MesaCliente mesa)
        {
            if (mesa == null)
                return false;

            foreach (ClienteActivo cliente in clientesActivos.Values)
            {
                if (cliente.mesa != null && cliente.mesa.puntoAsiento == mesa.puntoAsiento)
                    return true;
            }

            return false;
        }
        void RegistrarPedidoAlSentarse(ClienteRestaurante cliente)
        {
            if (diaTerminado || !clientesActivos.ContainsKey(cliente))
                return;

            ClienteActivo clienteActivo = clientesActivos[cliente];
            clienteActivo.sentado = true;
            clienteActivo.cronometro = 0f;

            float paciencia = DatosDe(clienteActivo.tipo).paciencia;

            pendientes.Add(new Pedido
            {
                tipo = clienteActivo.tipo,
                tiempoRestante = paciencia,
                tiempoInicial = paciencia,
                siguienteAviso = paciencia - 10f,
                cliente = cliente
            });
            llegados++;
            hudSucio = true;

            Registrar("[Clientes] Nuevo pedido: " + NombreDe(clienteActivo.tipo) +
                    " (" + llegados + "/" + pedidosDelDia.Length + ")");
            ActualizarPapeles();
        }

        void LiberarCliente(ClienteRestaurante cliente)
        {
            if (!clientesActivos.Remove(cliente))
                return;

            if (cliente != null)
            {
                cliente.SeSento -= RegistrarPedidoAlSentarse;
                cliente.Salio -= LiberarCliente;
            }

            ComprobarFinDelDia();
        }

        void DespedirCliente(ClienteRestaurante cliente)
        {
            if (cliente == null)
                return;

            ClienteActivo datos;
            if (clientesActivos.TryGetValue(cliente, out datos))
            {
                datos.despedido = true;
                datos.cronometro = 0f;
            }

            cliente.Despedir();
        }

        // ==================================================
        // SEGUROS: clientes atorados o destruidos sin avisar
        // ==================================================

        void VigilarClientes()
        {
            if (clientesActivos.Count == 0)
                return;

            clientesAEliminar.Clear();

            foreach (KeyValuePair<ClienteRestaurante, ClienteActivo> par in clientesActivos)
            {
                ClienteRestaurante cliente = par.Key;
                ClienteActivo datos = par.Value;

                if (cliente == null)
                {
                    clientesAEliminar.Add(cliente);
                    continue;
                }

                datos.cronometro += Time.deltaTime;

                if (!datos.sentado && datos.cronometro > tiempoMaxLlegada)
                    clientesAEliminar.Add(cliente);
                else if (datos.despedido && datos.cronometro > tiempoMaxSalida)
                    clientesAEliminar.Add(cliente);
            }

            for (int i = 0; i < clientesAEliminar.Count; i++)
                ForzarSalida(clientesAEliminar[i]);
        }

        void ForzarSalida(ClienteRestaurante cliente)
        {
            ClienteActivo datos;
            bool existia = clientesActivos.TryGetValue(cliente, out datos);

            clientesActivos.Remove(cliente);

            if (cliente != null)
            {
                cliente.SeSento -= RegistrarPedidoAlSentarse;
                cliente.Salio -= LiberarCliente;
            }

            for (int i = pendientes.Count - 1; i >= 0; i--)
            {
                if (ReferenceEquals(pendientes[i].cliente, cliente))
                {
                    pendientes.RemoveAt(i);
                    perdidos++;
                    hudSucio = true;
                }
            }

            if (existia && !datos.sentado)
                perdidos++;

            Debug.LogWarning("[Clientes] Se retiró a un cliente atorado o destruido para que el día pueda terminar.");

            if (cliente != null)
                Destroy(cliente.gameObject);

            ActualizarPapeles();
            ComprobarFinDelDia();
        }

        // ==================================================
        // PARA LA ESTACIÓN DE ARMADO
        // ==================================================

        public bool HayPedido(Tipo tipo)
        {
            if (diaTerminado)
                return false;

            foreach (Pedido pedido in pendientes)
            {
                if (pedido.tipo == tipo)
                    return true;
            }

            return false;
        }

        public bool Entregar(Tipo tipo)
        {
            if (diaTerminado)
                return false;

            for (int i = 0; i < pendientes.Count; i++)
            {
                if (pendientes[i].tipo != tipo)
                    continue;

                Pedido pedidoEntregado = pendientes[i];
                int pago = DatosDe(tipo).pago;
                int propina = CalcularPropina(pedidoEntregado);
                dinero += pago + propina;
                entregados++;
                pendientes.RemoveAt(i);
                hudSucio = true;

                DespedirCliente(pedidoEntregado.cliente);

                Registrar("[Clientes] ¡Entregada! " + NombreDe(tipo) + ": +" + pago +
                        " monedas + " + propina + " de propina. Total: " + dinero);

                ActualizarDinero();
                ActualizarPapeles();
                ComprobarFinDelDia();
                return true;
            }

            return false;
        }

        int CalcularPropina(Pedido pedido)
        {
            if (pedido.tiempoInicial <= 0f)
                return 0;

            float fraccionRestante = Mathf.Clamp01(pedido.tiempoRestante / pedido.tiempoInicial);
            int quintosRestantes = Mathf.CeilToInt(fraccionRestante * 5f);
            return Mathf.Clamp(quintosRestantes * 2, 0, 10);
        }

        // ==================================================
        // MENÚ (tabla del Inspector)
        // ==================================================

        DatosHamburguesa DatosDe(Tipo tipo)
        {
            if (menu != null)
            {
                for (int i = 0; i < menu.Length; i++)
                {
                    if (menu[i] != null && menu[i].tipo == tipo)
                        return menu[i];
                }
            }

            Debug.LogError("[Clientes] El menú no tiene una fila para el tipo " + tipo + ".");
            return datosPorDefecto;
        }

        string NombreDe(Tipo tipo)
        {
            return DatosDe(tipo).nombre;
        }

        string DescripcionDe(Tipo tipo)
        {
            return DatosDe(tipo).descripcion;
        }

        // ==================================================
        // HUD
        // ==================================================

        void ActualizarDinero()
        {
            if (dineroLabel != null)
                dineroLabel.text = dinero.ToString();
        }

        Pedido PedidoEnPapel(int indice)
        {
            return indice >= 0 && indice < pendientes.Count
                ? pendientes[indice]
                : null;
        }

        void ActualizarPapeles()
        {
            if (papeles == null)
                return;

            for (int i = 0; i < papeles.Length; i++)
            {
                Papel papel = papeles[i];

                if (papel == null)
                    continue;

                Pedido pedido = PedidoEnPapel(i);

                if (pedido == null)
                {
                    if (hudSucio)
                        papel.raiz.style.visibility = Visibility.Hidden;

                    continue;
                }

                if (hudSucio)
                {
                    papel.raiz.style.visibility = Visibility.Visible;
                    papel.titulo.text = NombreDe(pedido.tipo);
                    papel.detalle.text = DescripcionDe(pedido.tipo);
                }

                float fraccion = pedido.tiempoInicial > 0f
                    ? Mathf.Clamp01(pedido.tiempoRestante / pedido.tiempoInicial)
                    : 0f;

                papel.barra.style.width = Length.Percent(fraccion * 100f);
                papel.barra.style.backgroundColor = Color.Lerp(
                    new Color(0.8f, 0.1f, 0.1f),
                    new Color(0.3f, 0.7f, 0.2f),
                    fraccion
                );
            }

            hudSucio = false;
        }

        // ==================================================
        // FIN DEL DÍA
        // ==================================================

        void ComprobarFinDelDia()
        {
            if (diaTerminado)
                return;

            if (entregados + perdidos >= pedidosDelDia.Length &&
                pendientes.Count == 0 &&
                (!modoClientes3D || clientesActivos.Count == 0))
                TerminarDia();
        }

        void TerminarDia()
        {
            diaTerminado = true;
            DatosPartida.dinero = dinero;
            LimpiarPeatonesAlFinalizar();

            Registrar("[Clientes] Fin del día. Atendidos: " + entregados + "/" +
                    pedidosDelDia.Length + ", perdidos: " + perdidos +
                    ", monedas: " + dinero);

            MostrarResumen();
        }

        void MostrarResumen()
        {
            if (raizHud == null)
            {
                Debug.LogError("[Clientes] El día terminó, pero no hay HUD para mostrar el resumen. " +
                            "Se vuelve al menú.");
                VolverAlMenu();
                return;
            }

            VisualElement panel = new VisualElement();
            panel.style.position = Position.Absolute;
            panel.style.left = 0;
            panel.style.right = 0;
            panel.style.top = 0;
            panel.style.bottom = 0;
            panel.style.backgroundColor = new Color(0f, 0f, 0f, 0.88f);
            panel.style.alignItems = Align.Center;
            panel.style.justifyContent = Justify.Center;

            panel.Add(CrearTexto("Fin del día", 56, true));
            panel.Add(CrearTexto("Clientes atendidos: " + entregados + " de " + pedidosDelDia.Length, 32, false));
            panel.Add(CrearTexto("Clientes perdidos: " + perdidos, 32, false));
            panel.Add(CrearTexto("Ganaste " + (dinero - dineroInicial) + " monedas hoy", 32, false));
            panel.Add(CrearTexto("Total: " + dinero + " monedas", 32, false));

            Button volver = new Button(VolverAlMenu);
            volver.text = "Volver al menú";
            volver.style.marginTop = 40;
            volver.style.paddingLeft = 30;
            volver.style.paddingRight = 30;
            volver.style.paddingTop = 8;
            volver.style.paddingBottom = 8;
            volver.style.fontSize = 28;
            volver.style.color = Color.white;
            volver.style.backgroundColor = new Color(0.75f, 0.1f, 0.1f);
            volver.style.unityFontStyleAndWeight = FontStyle.BoldAndItalic;
            panel.Add(volver);

            raizHud.Add(panel);

            UnityEngine.Cursor.lockState = UnityEngine.CursorLockMode.None;
            UnityEngine.Cursor.visible = true;
            Time.timeScale = 0f;
        }

        Label CrearTexto(string texto, int tamano, bool negrita)
        {
            Label label = new Label(texto);
            label.style.fontSize = tamano;
            label.style.color = Color.white;
            label.style.marginBottom = 12;

            if (negrita)
                label.style.unityFontStyleAndWeight = FontStyle.BoldAndItalic;

            return label;
        }

        void VolverAlMenu()
        {
            if (!Application.CanStreamedLevelBeLoaded(escenaMenu))
            {
                Debug.LogError("[Clientes] No se puede cargar la escena '" + escenaMenu + "'. " +
                            "Agrégala en Build Profiles (Build Settings) o corrige el nombre en 'Escena Menu'.");
                return;
            }

            Time.timeScale = 1f;
            SceneManager.LoadScene(escenaMenu);
        }

        void Registrar(string mensaje)
        {
            if (mostrarMensajes)
                Debug.Log(mensaje);
        }
    }