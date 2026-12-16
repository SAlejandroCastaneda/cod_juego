using UnityEngine;

public class Estante_responde : MonoBehaviour
{
    [Header("Existencias")]
    public int lechugas = 3;
    public int jitomates = 3;
    public int panes = 4;
    [Header("Modelos en el estante (opcional)")]
    public GameObject[] lechugasVisuales;
    public GameObject[] jitomatesVisuales;
        public GameObject[] panesVisuales;

    void Start()
    {
        ActualizarVisual();
    }

    public int Cantidad(TablaResponder.TipoObj tipo)
    {
        return tipo == TablaResponder.TipoObj.Lechuga ? lechugas : jitomates;
    }

    // Resta uno. Devuelve false si ya no quedan.
    public bool Tomar(TablaResponder.TipoObj tipo)
    {
        if (Cantidad(tipo) <= 0)
        {
            Debug.LogWarning("[Estante] Ya no quedan existencias de " + tipo + ".");
            return false;
        }

        if (tipo == TablaResponder.TipoObj.Lechuga)
            lechugas--;
        else
            jitomates--;

        Debug.Log("[Estante] Tomaste " + tipo + ". Quedan " + Cantidad(tipo) + ".");
        ActualizarVisual();
        return true;
    }

    // Suma existencias (para cuando el modo de noche reponga ingredientes)
    public void Agregar(TablaResponder.TipoObj tipo, int cantidad)
    {
        if (cantidad <= 0)
            return;

        if (tipo == TablaResponder.TipoObj.Lechuga)
            lechugas += cantidad;
        else
            jitomates += cantidad;

        Debug.Log("[Estante] Agregaste " + cantidad + " de " + tipo +
                  ". Ahora hay " + Cantidad(tipo) + ".");
        ActualizarVisual();
    }

    void ActualizarVisual()
    {
        MostrarPrimeros(lechugasVisuales, lechugas);
        MostrarPrimeros(jitomatesVisuales, jitomates);
         MostrarPrimeros(panesVisuales, panes);
    }

    // Enciende tantos modelos como existencias haya
    void MostrarPrimeros(GameObject[] modelos, int cantidad)
    {
        if (modelos == null)
            return;

        for (int i = 0; i < modelos.Length; i++)
        {
            if (modelos[i] != null)
                modelos[i].SetActive(i < cantidad);
        }
    }    public bool TomarPan()
    {
        if (panes <= 0)
        {
            Debug.LogWarning("[Estante] Ya no quedan panes.");
            return false;
        }

        panes--;
        Debug.Log("[Estante] Tomaste un pan. Quedan " + panes + ".");
        ActualizarVisual();
        return true;
    }

    public void AgregarPan(int cantidad)
    {
        if (cantidad <= 0)
            return;

        panes += cantidad;
        ActualizarVisual();
    }
}