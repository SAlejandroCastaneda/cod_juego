using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ClienteRestaurante : MonoBehaviour
{
    public enum ModoRecorrido
    {
        ClienteMesa,
        PaseoCalle
    }

    [Header("Movimiento")]
    public float velocidad = 2f;
    public float velocidadGiro = 540f;
    public float distanciaLlegada = 0.12f;
    [Header("Colisión")]
    [Min(0.1f)] public float radioColision = 0.35f;
    [Min(0.5f)] public float alturaColision = 1.8f;
    [Min(0.01f)] public float radioProximidadAsiento = 0.35f;
    [Tooltip("Si está activo, camina hasta el punto de asiento; si no, se desliza desde el último waypoint")]
    public bool caminarHastaElAsiento = true;
    public float duracionAlineacionAsiento = 0.25f;
    public float duracionAnimacionSentarse = 1f;
    public float duracionAnimacionLevantarse = 1f;
    [Tooltip("Qué tan adelante de la silla se para antes de sentarse")]
    public float distanciaFrenteSilla = 1.2f;

    [Header("Orientación según la silla")]
    public Transform sillaReferencia;
    public float offsetRotacionYEnSilla = 0f;

    [Header("Risa (mientras está sentado)")]
    public string parametroReir = "Reir";
    public float intervaloMinimoRisa = 4f;
    public float intervaloMaximoRisa = 9f;
    [Range(0f, 1f)] public float probabilidadRisa = 0.7f;

    [Header("Animator (opcionales)")]
    public Animator animador;
    public string parametroVelocidad = "Velocidad";
    public string parametroSentado = "Sentado";

    public event Action<ClienteRestaurante> SeSento;
    public event Action<ClienteRestaurante> Salio;

    private ModoRecorrido modoActual = ModoRecorrido.ClienteMesa;
    private Transform puntoAparicion;
    private Transform[] puntosRuta;
    private Transform puntoAsiento;
    private Transform puntoFrenteSilla;
    private Transform puntoAproximacion;
    private Transform[] destinos;
    private int indiceDestino;
    private bool moviendose;
    private bool estaSentado;
    private bool saliendo;
    private bool salidaNotificada;
    private bool tieneParametroVelocidad;
    private bool tieneParametroSentado;
    private bool tieneParametroReir;
    private Coroutine rutinaRisa;
    private Coroutine rutinaSentado;
    private CharacterController controlador;

    void Awake()
    {
        controlador = GetComponent<CharacterController>();
        if (controlador == null)
            controlador = gameObject.AddComponent<CharacterController>();

        controlador.radius = radioColision;
        controlador.height = Mathf.Max(alturaColision, radioColision * 2f);
        controlador.center = new Vector3(0f, controlador.height * 0.5f, 0f);

        if (animador == null)
            animador = GetComponentInChildren<Animator>();

        if (animador == null)
        {
            Debug.LogWarning("[Cliente 3D] No hay Animator; el cliente se moverá sin animaciones.", this);
        }
        else
        {
            tieneParametroVelocidad = TieneParametro(parametroVelocidad, AnimatorControllerParameterType.Float);
            tieneParametroSentado = TieneParametro(parametroSentado, AnimatorControllerParameterType.Bool);
            tieneParametroReir = TieneParametro(parametroReir, AnimatorControllerParameterType.Trigger);

            if (!tieneParametroVelocidad)
                Debug.LogWarning("[Cliente 3D] El Animator necesita el parámetro Float '" +
                                 parametroVelocidad + "' para cambiar entre caminar y estar quieto.", this);

            if (!tieneParametroSentado)
                Debug.LogWarning("[Cliente 3D] El Animator necesita el parámetro Bool '" +
                                 parametroSentado + "' para las animaciones de sentarse y levantarse.", this);

            if (!tieneParametroReir)
                Debug.LogWarning("[Cliente 3D] El Animator necesita el parámetro Trigger '" +
                                 parametroReir + "' para reírse mientras está sentado.", this);
        }
    }

    public void Iniciar(
        Transform spawn,
        Transform[] waypoints,
        Transform asiento,
        Transform silla = null,
        Transform puntoFrente = null)
    {
        modoActual = ModoRecorrido.ClienteMesa;
        saliendo = false;
        salidaNotificada = false;
        estaSentado = false;
        puntoAparicion = spawn;
        puntosRuta = waypoints ?? new Transform[0];
        puntoAsiento = asiento;
        puntoFrenteSilla = puntoFrente;
        puntoAproximacion = puntoFrenteSilla != null ? puntoFrenteSilla : puntoAsiento;

        if (silla != null)
            sillaReferencia = silla;

        EstablecerSentado(false);

        List<Transform> recorrido = new List<Transform>(puntosRuta);
        if (caminarHastaElAsiento && puntoAsiento != null)
            recorrido.Add(puntoAproximacion);

        ComenzarRecorrido(recorrido.ToArray());
    }

    public void IniciarPaseoCalle(Transform spawn, Transform[] waypointsCalle)
    {
        modoActual = ModoRecorrido.PaseoCalle;
        saliendo = true;
        salidaNotificada = false;
        estaSentado = false;
        puntoAparicion = spawn;
        puntosRuta = waypointsCalle ?? new Transform[0];
        puntoAsiento = null;
        puntoFrenteSilla = null;
        puntoAproximacion = null;

        EstablecerSentado(false);
        ComenzarRecorrido(puntosRuta);
    }

    // Punto en el piso, delante de la silla (según la flecha azul)
    Vector3 PosicionFrenteSilla()
    {
        if (puntoFrenteSilla != null)
        {
            Vector3 posicion = puntoFrenteSilla.position;
            posicion.y = transform.position.y;
            return posicion;
        }

        Vector3 frente = ObtenerRotacionSentado() * Vector3.forward;
        frente.y = 0f;
        return PosicionSentado() + frente.normalized * distanciaFrenteSilla;
    }

    // Lugar donde se sienta: X y Z del asiento, a la altura del piso
    Vector3 PosicionSentado()
    {
        Vector3 posicion = puntoAsiento.position;
        posicion.y = transform.position.y;
        return posicion;
    }

    Vector3 PosicionDe(Transform punto)
    {
        return punto == puntoAsiento || punto == puntoFrenteSilla
            ? PosicionFrenteSilla()
            : punto.position;
    }

    IEnumerator Mover(Vector3 meta, Quaternion rotacion, float duracion)
    {
        Vector3 posicionInicial = transform.position;
        Quaternion rotacionInicial = transform.rotation;
        float tiempo = 0f;

        while (tiempo < duracion)
        {
            tiempo += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, tiempo / duracion);
            Vector3 siguientePosicion = Vector3.Lerp(posicionInicial, meta, t);
            MoverConColision(siguientePosicion - transform.position);
            transform.rotation = Quaternion.Slerp(rotacionInicial, rotacion, t);
            yield return null;
        }

        MoverConColision(meta - transform.position);
        transform.rotation = rotacion;
    }

    void Update()
    {
        if (!moviendose || destinos == null)
            return;

        while (indiceDestino < destinos.Length && destinos[indiceDestino] == null)
            indiceDestino++;

        if (indiceDestino >= destinos.Length)
        {
            LlegarAlDestino();
            return;
        }

        Transform destino = destinos[indiceDestino];
        Vector3 direccion = PosicionDe(destino) - transform.position;
        direccion.y = 0f;
        float distancia = direccion.magnitude;

        float umbralLlegada = destino == puntoAproximacion
            ? Mathf.Max(0.01f, radioProximidadAsiento)
            : distanciaLlegada;

        if (distancia <= umbralLlegada)
        {
            indiceDestino++;
            if (indiceDestino >= destinos.Length)
                LlegarAlDestino();
            return;
        }

        Vector3 direccionHorizontal = direccion;
        direccionHorizontal.y = 0f;
        if (direccionHorizontal.sqrMagnitude > 0.001f)
        {
            Quaternion rotacion = Quaternion.LookRotation(direccionHorizontal);
            transform.rotation = Quaternion.RotateTowards(
                transform.rotation,
                rotacion,
                velocidadGiro * Time.deltaTime
            );
        }

        MoverConColision(direccion.normalized * Mathf.Min(velocidad * Time.deltaTime, distancia));
        EstablecerVelocidad(1f);
    }

    void MoverConColision(Vector3 desplazamiento)
    {
        if (controlador != null && controlador.enabled)
            controlador.Move(desplazamiento);
        else
            transform.position += desplazamiento;
    }

    public void Despedir()
    {
        if (modoActual == ModoRecorrido.PaseoCalle)
            return;

        if (saliendo || salidaNotificada)
            return;

        saliendo = true;
        bool estabaSentado = estaSentado;
        estaSentado = false;
        DetenerRisa();

        if (rutinaSentado != null)
        {
            StopCoroutine(rutinaSentado);
            rutinaSentado = null;
        }

        StopAllCoroutines();
        moviendose = false;
        EstablecerVelocidad(0f);
        EstablecerSentado(false);
        StartCoroutine(LevantarseYSalir(estabaSentado));
    }

    IEnumerator LevantarseYSalir(bool estabaSentado)
    {
        // Mientras se levanta, da el paso al frente
        if (estabaSentado && puntoAsiento != null)
            yield return Mover(PosicionFrenteSilla(), transform.rotation, duracionAnimacionLevantarse);
        else if (duracionAnimacionLevantarse > 0f)
            yield return new WaitForSeconds(duracionAnimacionLevantarse);

        List<Transform> recorrido = new List<Transform>();
        if (puntosRuta != null)
        {
            for (int i = puntosRuta.Length - 1; i >= 0; i--)
                recorrido.Add(puntosRuta[i]);
        }
        if (puntoAparicion != null)
            recorrido.Add(puntoAparicion);

        ComenzarRecorrido(recorrido.ToArray());
    }

    void ComenzarRecorrido(Transform[] recorrido)
    {
        destinos = recorrido;
        indiceDestino = 0;
        moviendose = destinos != null && destinos.Length > 0;
        EstablecerVelocidad(moviendose ? 1f : 0f);

        if (!moviendose)
            LlegarAlDestino();
    }

    Quaternion ObtenerRotacionSentado()
    {
        Quaternion rotacionBase = sillaReferencia != null
            ? sillaReferencia.rotation
            : (puntoAsiento != null ? puntoAsiento.rotation : transform.rotation);

        if (Mathf.Abs(offsetRotacionYEnSilla) > 0.001f)
            rotacionBase *= Quaternion.Euler(0f, offsetRotacionYEnSilla, 0f);

        return rotacionBase;
    }

    void LlegarAlDestino()
    {
        moviendose = false;
        EstablecerVelocidad(0f);

        if (saliendo || modoActual == ModoRecorrido.PaseoCalle)
        {
            if (salidaNotificada)
                return;

            salidaNotificada = true;
            Salio?.Invoke(this);
            Destroy(gameObject);
            return;
        }

        if (rutinaSentado != null)
            StopCoroutine(rutinaSentado);

        rutinaSentado = StartCoroutine(AlinearASientoYReclamar());
    }

    IEnumerator AlinearASientoYReclamar()
    {
        Quaternion rotacionObjetivo = ObtenerRotacionSentado();

        // 1. Se gira delante de la silla, de espaldas a ella
        if (puntoAsiento != null)
            yield return Mover(PosicionFrenteSilla(), rotacionObjetivo, duracionAlineacionAsiento);
        else
            transform.rotation = rotacionObjetivo;

        // 2. Empieza la animación y retrocede hasta el asiento
        estaSentado = true;
        EstablecerSentado(true);

        if (puntoAsiento != null)
            yield return Mover(PosicionSentado(), rotacionObjetivo, duracionAnimacionSentarse);
        else if (duracionAnimacionSentarse > 0f)
            yield return new WaitForSeconds(duracionAnimacionSentarse);

        IniciarRisa();

        SeSento?.Invoke(this);
        rutinaSentado = null;
    }

    void IniciarRisa()
    {
        DetenerRisa();
        if (animador != null && tieneParametroReir)
            rutinaRisa = StartCoroutine(RutinaRisaSentado());
    }

    void DetenerRisa()
    {
        if (rutinaRisa != null)
        {
            StopCoroutine(rutinaRisa);
            rutinaRisa = null;
        }

        if (animador != null && tieneParametroReir)
            animador.ResetTrigger(parametroReir);
    }

    IEnumerator RutinaRisaSentado()
    {
        while (estaSentado && !saliendo)
        {
            float espera = UnityEngine.Random.Range(
                Mathf.Min(intervaloMinimoRisa, intervaloMaximoRisa),
                Mathf.Max(intervaloMinimoRisa, intervaloMaximoRisa)
            );
            yield return new WaitForSeconds(espera);

            if (estaSentado && !saliendo && UnityEngine.Random.value <= probabilidadRisa)
            {
                animador.SetTrigger(parametroReir);
            }
        }
    }

    void EstablecerVelocidad(float valor)
    {
        if (animador != null && tieneParametroVelocidad)
            animador.SetFloat(parametroVelocidad, valor);
    }

    void EstablecerSentado(bool sentado)
    {
        if (animador != null && tieneParametroSentado)
            animador.SetBool(parametroSentado, sentado);
    }

    bool TieneParametro(string nombre, AnimatorControllerParameterType tipo)
    {
        if (string.IsNullOrEmpty(nombre) || animador == null)
            return false;

        foreach (AnimatorControllerParameter parametro in animador.parameters)
        {
            if (parametro.name == nombre && parametro.type == tipo)
                return true;
        }

        return false;
    }
}