using UnityEngine;
using UnityEngine.InputSystem;
using Tipo = EstacionArmado_responde.TipoHamburguesa;

// Se pone en el objeto Jugador. Recuerda qué hamburguesa lleva (si lleva alguna)
// y enciende su modelo en la mano. Solo cabe una hamburguesa a la vez.
public class ManosJugador : MonoBehaviour
{
    [Header("Modelos en la mano (hijos de la mano, apagados en la escena)")]
    public GameObject manoSencilla;
    public GameObject manoNormal;
    public GameObject manoDoble;

    [Header("Tirar la hamburguesa")]
    public bool permitirTirar = true;

    private bool llevando = false;
    private Tipo tipoLlevado;

    public bool LlevaHamburguesa => llevando;
    public Tipo TipoLlevado => tipoLlevado;

    public bool PuedeTomar(Tipo tipo)
    {
        return !llevando && ObtenerModelo(tipo) != null;
    }

    void Start()
    {
        ActualizarVisual();
    }

    void Update()
    {
        // G: tira la hamburguesa (por si el cliente ya se fue y nadie la espera)
        if (permitirTirar && llevando &&
            Keyboard.current != null &&
            Keyboard.current.gKey.wasPressedThisFrame)
        {
            Tirar();
        }
    }

    // Devuelve false si ya llevaba una hamburguesa
    public bool Tomar(Tipo tipo)
    {
        if (!PuedeTomar(tipo))
            return false;

        llevando = true;
        tipoLlevado = tipo;
        ActualizarVisual();
        return true;
    }

    // La mano queda vacía (por ejemplo, al entregarla)
    public bool Soltar()
    {
        if (!llevando)
            return false;

        llevando = false;
        ActualizarVisual();
        return true;
    }

    public void Tirar()
    {
        if (!llevando)
            return;

        Debug.Log("[Manos] Tiraste la hamburguesa " + tipoLlevado + ".");
        Soltar();
    }

    void ActualizarVisual()
    {
        Encender(manoSencilla, llevando && tipoLlevado == Tipo.Sencilla);
        Encender(manoNormal, llevando && tipoLlevado == Tipo.Normal);
        Encender(manoDoble, llevando && tipoLlevado == Tipo.Doble);
    }

    GameObject ObtenerModelo(Tipo tipo)
    {
        switch (tipo)
        {
            case Tipo.Sencilla:
                return manoSencilla;
            case Tipo.Normal:
                return manoNormal;
            case Tipo.Doble:
                return manoDoble;
            default:
                return null;
        }
    }

    void Encender(GameObject objeto, bool encendido)
    {
        if (objeto != null)
            objeto.SetActive(encendido);
    }
}