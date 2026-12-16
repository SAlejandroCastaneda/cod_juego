// Controla los quemadores, el ciclo de sartenes y la coccion de la carne.
// Este componente debe estar en el objeto de la estufa y espera que el jugador
// use las teclas 1-4 para los quemadores y Q para colocar/retirar un sarten.
using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;

/// <summary>
/// Coordina el estado completo de la estufa:
/// quemadores, sartenes limpios/sucios y carne cocinada o quemada.
/// </summary>
public class Estufa_responde : MonoBehaviour, IInteractuar, ITextoInteraccion, IRangoInteraccion
{
    [Header("Configuracion de Quemadores y Sartenes")]
    /// <summary>Objetos visuales correspondientes a los cuatro quemadores.</summary>
    public GameObject[] quemadores;
    public GameObject[] sartenesEnEstufa;
    public float distanciaMaxima = 3.0f;
    public float DistanciaMaximaInteraccion => distanciaMaxima;
    public string TextoInteraccion => "E: Carne desde el refrigerador | 1-4: Quemadores | Q: Usar sartén";

    [Header("Sartenes limpios en el area de secado")]
    public GameObject[] sartenesEnSecado = new GameObject[4];

    [Header("Sartenes sucios en la tina")]
    public GameObject[] sartenesSuciosEnTina = new GameObject[4];

    [Header("Contadores del ciclo")]
    public int totalSartenes = 4;
    public int sartenesLimpiosDisponibles = 4;
    public int sartenesSucios = 0;

    [Header("Estado inicial")]
    public int limpiosAlInicio = 4; 
    [Header("Carne")]
    public float tiempoCoccion = 5f;
    public float tiempoTolerancia = 3f;
     public float tiempoQuemada = 5f;

    [Header("Recipiente de carne cocinada")]
    public int capacidadCarne = 4;
    public GameObject[] carnesCocinadasVisuales;  

    [Header("Carne en los sartenes (opcional, uno por quemador)")]
    public GameObject[] carnesEnSarten;
     public GameObject[] carnesCocinadasEnSarten;
    public GameObject[] carnesQuemadasEnSarten;  

    private Transform playerTransform; 
    private bool[] flamaEncendida;
    private bool[] sartenColocado;
    private enum EstadoCarne { Ninguna, Cocinando, Lista, Quemada }
    private EstadoCarne[] estadoCarne;
    private float[] temporizadorCarne;
    private int carnesEnRecipiente = 0;

    private int quemadorSeleccionado = 0;
void Start()
    {
        GameObject playerObj =
            GameObject.FindGameObjectWithTag("Player");

        if (playerObj != null)
            playerTransform = playerObj.transform;

        int n = quemadores != null ? quemadores.Length : 0;

        flamaEncendida = new bool[n];
        sartenColocado = new bool[n];
        estadoCarne = new EstadoCarne[n];
        temporizadorCarne = new float[n];

        // 1. Apagar todos los quemadores y sartenes en la estufa
        for (int i = 0; i < n; i++)
        {
            if (quemadores[i] != null)
                quemadores[i].SetActive(false);

            MostrarSarten(i, false);
            MostrarCarneEnSarten(i, false, false);
             MostrarCarneCocinada(i, false);
        }

        // 2. Estado inicial: en total solo existen 'totalSartenes' sartenes.
        //    Los de la estufa ya quedaron apagados arriba; el resto se reparte
        //    entre el area de secado (limpios) y la tina (sucios).
        int limpiosIniciales = Mathf.Clamp(limpiosAlInicio, 0, totalSartenes);
        int suciosIniciales = totalSartenes - limpiosIniciales;

        if (sartenesEnSecado != null)
        {
            for (int i = 0; i < sartenesEnSecado.Length; i++)
            {
                if (sartenesEnSecado[i] != null)
                    sartenesEnSecado[i].SetActive(i < limpiosIniciales);
            }
        }

        if (sartenesSuciosEnTina != null)
        {
            for (int i = 0; i < sartenesSuciosEnTina.Length; i++)
            {
                if (sartenesSuciosEnTina[i] != null)
                    sartenesSuciosEnTina[i].SetActive(i < suciosIniciales);
            }
        }
        carnesEnRecipiente = 0;
        ActualizarVisualCarnes();
        ValidarConfiguracion();

        ActualizarContadores();
        VerificarConsistencia();
    }
    // Revisa que los tres grupos esten bien armados:
    // mismo tamano que totalSartenes, sin huecos y sin repetir objetos.
    void ValidarConfiguracion()
    {
        ValidarGrupo(sartenesEnEstufa, "Sartenes En Estufa");
        ValidarGrupo(sartenesEnSecado, "Sartenes En Secado");
        ValidarGrupo(sartenesSuciosEnTina, "Sartenes Sucios En Tina");

        HashSet<GameObject> vistos = new();
        RevisarRepetidos(sartenesEnEstufa, "Sartenes En Estufa", vistos);
        RevisarRepetidos(sartenesEnSecado, "Sartenes En Secado", vistos);
        RevisarRepetidos(sartenesSuciosEnTina, "Sartenes Sucios En Tina", vistos);
    }

    void ValidarGrupo(GameObject[] grupo, string nombre)
    {
        int largo = grupo != null ? grupo.Length : 0;

        if (largo != totalSartenes)
        {
            Debug.LogWarning(
                "Estufa_responde: '" + nombre + "' deberia tener " +
                totalSartenes + " elementos y tiene " + largo + "."
            );
        }

        if (grupo == null)
            return;

        for (int i = 0; i < grupo.Length; i++)
        {
            if (grupo[i] == null)
            {
                Debug.LogWarning(
                    "Estufa_responde: '" + nombre + "' tiene vacio el elemento " + i + "."
                );
            }
        }
    }

    void RevisarRepetidos(GameObject[] grupo, string nombre, HashSet<GameObject> vistos)
    {
        if (grupo == null)
            return;

        foreach (GameObject objeto in grupo)
        {
            if (objeto == null)
                continue;

            if (!vistos.Add(objeto))
            {
                Debug.LogWarning(
                    "Estufa_responde: el objeto '" + objeto.name +
                    "' esta asignado en mas de un grupo (se repite en '" + nombre +
                    "'). Cada sarten debe estar en un solo grupo."
                );
            }
        }
    }

    void Update()
    {
    ActualizarCoccion();
        if (Keyboard.current == null || playerTransform == null)
            return;

        float distancia = Vector3.Distance(
            transform.position,
            playerTransform.position
        );

        if (distancia > distanciaMaxima)
            return;

        if (Keyboard.current.digit1Key.wasPressedThisFrame)
            SeleccionarYToggleFlama(0);

        if (Keyboard.current.digit2Key.wasPressedThisFrame)
            SeleccionarYToggleFlama(1);

        if (Keyboard.current.digit3Key.wasPressedThisFrame)
            SeleccionarYToggleFlama(2);

        if (Keyboard.current.digit4Key.wasPressedThisFrame)
            SeleccionarYToggleFlama(3);

        if (Keyboard.current.qKey.wasPressedThisFrame)
            UsarSarten();
    }

    public void Interactuar()
    {
        Clientes_responde.MostrarAvisoGlobal("La carne se manda desde el refrigerador.");
    }

    // ==================================================
    // QUEMADORES
    // ==================================================

    void SeleccionarYToggleFlama(int index)
    {
        if (quemadores == null ||
            index < 0 ||
            index >= quemadores.Length ||
            quemadores[index] == null)
            return;

        quemadorSeleccionado = index;

        if (flamaEncendida[index])
        {
            // Si tiene sartén, primero debe haber espacio
            // para dejarlo en la tina de sucios.
            if (sartenColocado[index])
            {
                int espacioSucio = BuscarEspacioSucioLibre();

                if (espacioSucio < 0)
                {
                    Avisar("La tina está llena. No puedes retirar el sartén.");
                    return;
                }

                RetirarSartenComoSucio(index);
            }

            flamaEncendida[index] = false;
            quemadores[index].SetActive(false);
        }
        else
        {
            flamaEncendida[index] = true;
            quemadores[index].SetActive(true);
        }

        Debug.Log(
            "Quemador " + (index + 1) +
            ": " +
            (flamaEncendida[index] ? "Encendido" : "Apagado")
        );

        ActualizarContadores();
        VerificarConsistencia();
    }

    // ==================================================
    // COLOCAR SARTEN CON Q
    // ==================================================

    void UsarSarten()
    {
        // Prioridad: colocar en el primer quemador encendido
        // y libre, empezando por el quemador 1.
        int quemadorLibre = BuscarQuemadorLibre();

        if (quemadorLibre >= 0)
        {
            ColocarSarten(quemadorLibre);
            return;
        }

        // Si no hay ningun quemador encendido y libre,
        // Q permite retirar el del quemador seleccionado.
        if (quemadorSeleccionado >= 0 &&
            quemadorSeleccionado < sartenColocado.Length &&
            sartenColocado[quemadorSeleccionado])
        {
            RetirarSartenComoSucio(quemadorSeleccionado);
            ActualizarContadores();
            VerificarConsistencia();
            return;
        }

        Debug.Log(
            "No hay quemadores encendidos y libres, " +
            "ni un sarten en el quemador seleccionado para retirar."
        );
    }

    int BuscarQuemadorLibre()
    {
        if (quemadores == null || sartenColocado == null)
            return -1;

        // Siempre recorre 1, 2, 3 y 4 en ese orden.
        for (int i = 0; i < quemadores.Length; i++)
        {
            if (i >= flamaEncendida.Length ||
                i >= sartenColocado.Length)
                break;

            if (quemadores[i] != null &&
                flamaEncendida[i] &&
                !sartenColocado[i])
            {
                return i;
            }
        }

        return -1;
    }

    void ColocarSarten(int index)
    {
        if (index < 0 ||
            index >= sartenColocado.Length ||
            !flamaEncendida[index] ||
            sartenColocado[index])
            return;

        int espacioSecado = BuscarSartenLimpioEnSecado();

        if (espacioSecado < 0)
        {
            Avisar("No hay sartenes limpios en el área de secado.");
            return;
        }

        // El sartén sale del área de secado.
        sartenesEnSecado[espacioSecado].SetActive(false);

        sartenColocado[index] = true;

        MostrarSarten(index, true);

        Debug.Log(
            "Sarten colocado automaticamente en el quemador " +
            (index + 1)
        );

        ActualizarContadores();
        VerificarConsistencia();
    }

    int BuscarSartenLimpioEnSecado()
    {
        if (sartenesEnSecado == null)
            return -1;

        for (int i = 0; i < sartenesEnSecado.Length; i++)
        {
            if (sartenesEnSecado[i] != null &&
                sartenesEnSecado[i].activeSelf)
            {
                return i;
            }
        }

        return -1;
    }

    // ==================================================
    // RETIRAR SARTEN Y MANDARLO A LA TINA
    // ==================================================

    void RetirarSartenComoSucio(int index)
    {
        if (index < 0 ||
            index >= sartenColocado.Length ||
            !sartenColocado[index])
            return;

        int espacioSucio = BuscarEspacioSucioLibre();

        if (espacioSucio < 0)
        {
            Avisar("La tina de sucios está llena.");
            return;
        }

        sartenColocado[index] = false;
        MostrarSarten(index, false);
        QuitarCarne(index);

        sartenesSuciosEnTina[espacioSucio].SetActive(true);

        Debug.Log(
            "Sarten retirado del quemador " + (index + 1) +
            " y colocado en la tina de sucios."
        );

        ActualizarContadores();
        VerificarConsistencia();
    }

    int BuscarEspacioSucioLibre()
    {
        if (sartenesSuciosEnTina == null)
            return -1;

        for (int i = 0; i < sartenesSuciosEnTina.Length; i++)
        {
            if (sartenesSuciosEnTina[i] != null &&
                !sartenesSuciosEnTina[i].activeSelf)
            {
                return i;
            }
        }

        return -1;
    }

    // ==================================================
    // LAVADO Y REGRESO AL SECADO
    // ==================================================

    public bool HaySartenesSucios()
    {
        return BuscarSartenSucioActivo() >= 0;
    }

    int BuscarSartenSucioActivo()
    {
        if (sartenesSuciosEnTina == null)
            return -1;

        for (int i = 0; i < sartenesSuciosEnTina.Length; i++)
        {
            if (sartenesSuciosEnTina[i] != null &&
                sartenesSuciosEnTina[i].activeSelf)
            {
                return i;
            }
        }

        return -1;
    }

    public bool HayEspacioSecado()
    {
        if (sartenesEnSecado == null)
            return false;

        for (int i = 0; i < sartenesEnSecado.Length; i++)
        {
            if (sartenesEnSecado[i] != null &&
                !sartenesEnSecado[i].activeSelf)
            {
                return true;
            }
        }

        return false;
    }

    int BuscarEspacioSecadoLibre()
    {
        if (sartenesEnSecado == null)
            return -1;

        for (int i = 0; i < sartenesEnSecado.Length; i++)
        {
            if (sartenesEnSecado[i] != null &&
                !sartenesEnSecado[i].activeSelf)
            {
                return i;
            }
        }

        return -1;
    }

    public bool ReciclarSartenLavado()
    {
        int espacioSucio = BuscarSartenSucioActivo();
        int espacioSecado = BuscarEspacioSecadoLibre();

        if (espacioSucio < 0)
        {
            Avisar("No hay ningún sartén sucio en la tina.");
            return false;
        }

        if (espacioSecado < 0)
        {
            Avisar("No hay espacio libre en el área de secado.");
            return false;
        }

        // Desaparece de la tina.
        sartenesSuciosEnTina[espacioSucio].SetActive(false);

        // Aparece limpio en el area de secado.
        sartenesEnSecado[espacioSecado].SetActive(true);

        Debug.Log(
            "Sarten lavado: ahora esta disponible en el area de secado."
        );

        ActualizarContadores();
        VerificarConsistencia();

        return true;
    }

    // ==================================================
    // VISIBILIDAD Y CONTADORES
    // ==================================================

    void MostrarSarten(int index, bool visible)
    {
        if (sartenesEnEstufa != null &&
            index >= 0 &&
            index < sartenesEnEstufa.Length &&
            sartenesEnEstufa[index] != null)
        {
            sartenesEnEstufa[index].SetActive(visible);
        }
    }

    void ActualizarContadores()
    {
        sartenesLimpiosDisponibles = ContarActivos(sartenesEnSecado);
        sartenesSucios = ContarActivos(sartenesSuciosEnTina);

        sartenesLimpiosDisponibles = Mathf.Max(
            0,
            sartenesLimpiosDisponibles
        );

        sartenesSucios = Mathf.Max(0, sartenesSucios);
    }

    int ContarActivos(GameObject[] objetos)
    {
        if (objetos == null)
            return 0;

        int cantidad = 0;

        foreach (GameObject objeto in objetos)
        {
            if (objeto != null && objeto.activeSelf)
                cantidad++;
        }

        return cantidad;
    }

    public int SartenesEnEstufa()
    {
        if (sartenColocado == null)
            return 0;

        int cuenta = 0;

        foreach (bool colocado in sartenColocado)
        {
            if (colocado)
                cuenta++;
        }

        return cuenta;
    }

    public void VerificarConsistencia()
    {
        int totalContabilizado =
            sartenesLimpiosDisponibles +
            sartenesSucios +
            SartenesEnEstufa();

        if (totalContabilizado != totalSartenes)
        {
            Debug.LogWarning(
                "Contadores desincronizados: limpios " +
                sartenesLimpiosDisponibles +
                " + sucios " + sartenesSucios +
                " + en estufa " + SartenesEnEstufa() +
                " = " + totalContabilizado +
                ". Total esperado: " + totalSartenes
            );
        }
    }

    // ==================================================
    // CARNE
    // ==================================================

    // El refrigerador llama a esto. Devuelve true si coloca carne cruda
    // en el primer quemador encendido que tenga un sartén libre.
    public bool PonerCarneCruda()
    {
        if (quemadores == null || estadoCarne == null)
        {
            Avisar("La estufa no está lista para recibir carne.");
            return false;
        }

        for (int i = 0; i < quemadores.Length; i++)
        {
            // Comprueba todos los arreglos antes de leerlos para evitar
            // excepciones si una configuración asignó menos elementos.
            if (i >= flamaEncendida.Length ||
                i >= sartenColocado.Length ||
                i >= temporizadorCarne.Length)
                break;

            if (flamaEncendida[i] && sartenColocado[i] &&
                estadoCarne[i] == EstadoCarne.Ninguna)
            {
                estadoCarne[i] = EstadoCarne.Cocinando;
                temporizadorCarne[i] = 0f;
                MostrarCarneEnSarten(i, true, false);
                Debug.Log("Carne puesta a cocinar en el quemador " + (i + 1));
                return true;
            }
        }

        Avisar("No hay un quemador encendido con sartén vacío para colocar carne.");
        return false;
    }

    void Avisar(string mensaje)
    {
        Debug.LogWarning("[Estufa] " + mensaje);
        Clientes_responde.MostrarAvisoGlobal(mensaje);
    }

    void ActualizarCoccion()
    {
        if (estadoCarne == null)
            return;

        for (int i = 0; i < estadoCarne.Length; i++)
        {
            // Evita operaciones fuera de rango si los arreglos no tienen
            // exactamente la misma cantidad de elementos.
            if (i >= temporizadorCarne.Length)
                break;

            switch (estadoCarne[i])
            {
                case EstadoCarne.Cocinando:
                    temporizadorCarne[i] += Time.deltaTime;

                    if (temporizadorCarne[i] >= tiempoCoccion)
                    {
                        temporizadorCarne[i] = 0f;
                        estadoCarne[i] = EstadoCarne.Lista;
                        MostrarCarneEnSarten(i, false, false);
                        MostrarCarneCocinada(i, true);
                        Debug.Log("Carne lista en el quemador " + (i + 1));
                    }
                    break;

                case EstadoCarne.Lista:
                    if (carnesEnRecipiente < capacidadCarne)
                    {
                        carnesEnRecipiente++;
                        ActualizarVisualCarnes();
                        QuitarCarne(i);
                        Debug.Log("Carne cocinada enviada al recipiente (" +
                                  carnesEnRecipiente + "/" + capacidadCarne + ")");
                    }
                    else
                    {
                        // Sin espacio en el recipiente: comienza la tolerancia.
                        // Al agotarse, la carne pasa a quemada y el sartén se retira.
                        temporizadorCarne[i] += Time.deltaTime;

                        if (temporizadorCarne[i] >= tiempoTolerancia)
                        {
                            estadoCarne[i] = EstadoCarne.Quemada;
                            MostrarCarneEnSarten(i, false, true);
                            MostrarCarneCocinada(i, false);
                            Avisar("¡Se quemó la carne del quemador " + (i + 1) + "!");
                        }
                    }
                    break;

                                case EstadoCarne.Quemada:
                    temporizadorCarne[i] += Time.deltaTime;

                    // Pasada la penalización, el sartén va a la tina (si no hay espacio, espera)
                    if (temporizadorCarne[i] >= tiempoQuemada && BuscarEspacioSucioLibre() >= 0)
                        RetirarSartenComoSucio(i);
                    break;
            }
        }
    }

    void QuitarCarne(int index)
    {
        if (estadoCarne == null || index < 0 || index >= estadoCarne.Length)
            return;

        estadoCarne[index] = EstadoCarne.Ninguna;
        temporizadorCarne[index] = 0f;
        MostrarCarneEnSarten(index, false, false);
                MostrarCarneCocinada(index, false);
    }

    // Para el armado de la hamburguesa (más adelante)
    public int CarnesCocinadas => carnesEnRecipiente;
    public bool TomarCarneCocinada()
    
    {
        if (carnesEnRecipiente <= 0)
            return false;

        carnesEnRecipiente--;
        ActualizarVisualCarnes();
        return true;
    }

    void MostrarCarneEnSarten(int index, bool cruda, bool quemada)
    {
        ActivarEn(carnesEnSarten, index, cruda);
        ActivarEn(carnesQuemadasEnSarten, index, quemada);
    }

    void ActivarEn(GameObject[] lista, int index, bool valor)
    {
        if (lista != null && index >= 0 && index < lista.Length && lista[index] != null)
            lista[index].SetActive(valor);
    }

    void ActualizarVisualCarnes()
    {
        if (carnesCocinadasVisuales == null)
            return;

        for (int i = 0; i < carnesCocinadasVisuales.Length; i++)
        {
            if (carnesCocinadasVisuales[i] != null)
                carnesCocinadasVisuales[i].SetActive(i < carnesEnRecipiente);
        }
    }    void MostrarCarneCocinada(int index, bool visible)
    {
        ActivarEn(carnesCocinadasEnSarten, index, visible);
    }
}