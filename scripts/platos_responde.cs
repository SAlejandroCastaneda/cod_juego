using UnityEngine;

// Lleva el conteo de platos limpios, sucios y en uso, y mantiene sus modelos visuales actualizados.
public class Platos_responde : MonoBehaviour
{
    [Header("Platos")]
    public int totalPlatos = 4;
    [Tooltip("Cuántos empiezan limpios; el resto empieza sucio")]
    public int limpiosAlInicio = 4;

    [Header("Modelos (uno por plato, desactivados en la escena)")]
    public GameObject[] platosLimpiosVisuales;   // donde se guardan los limpios
    public GameObject[] platosSuciosVisuales;    // junto al lavabo

    private int limpios = 0; // Platos limpios disponibles.
    private int sucios = 0;  // Platos que esperan ser lavados.
    private int enUso = 0;   // Platos retirados para preparar pedidos.

    // Valores de solo lectura para que otros componentes consulten el inventario.
    public int Limpios => limpios;
    public int Sucios => sucios;
    public bool HayPlatoLimpio => limpios > 0;
    public bool HayPlatosSucios => sucios > 0;

    void Start()
    {
        // Establece el inventario inicial y actualiza los modelos de la escena.
        limpios = Mathf.Clamp(limpiosAlInicio, 0, totalPlatos);
        sucios = totalPlatos - limpios;
        enUso = 0;
        ActualizarVisual();
    }

    // La estación de armado toma un plato limpio para empezar
    public bool TomarPlatoLimpio()
    {
        // Si hay disponibilidad, pasa un plato de limpio a en uso.
        if (limpios <= 0)
        {
            Debug.LogWarning("[Platos] No quedan platos limpios.");
            return false;
        }

        limpios--;
        enUso++;
        ActualizarVisual();
        Debug.Log("[Platos] Plato tomado. Limpios: " + limpios);
        return true;
    }

    // Si cancelas el armado, el plato vuelve limpio
    public void DevolverPlatoLimpio()
    {
        // Devuelve al inventario limpio un plato que estuviera en uso.
        if (enUso <= 0)
            return;

        enUso--;
        limpios++;
        ActualizarVisual();
        Debug.Log("[Platos] Plato devuelto limpio. Limpios: " + limpios);
    }

    // Al entregar la hamburguesa, el plato queda sucio
    public void EnviarPlatoSucio()
    {
        // Pasa un plato de en uso a sucio al completar la entrega.
        if (enUso <= 0)
            return;

        enUso--;
        sucios++;
        ActualizarVisual();
        Debug.Log("[Platos] Plato sucio. Sucios: " + sucios);
    }

    // El lavabo llama a esto: un plato sucio pasa a limpio
    public bool LavarPlato()
    {
        // Si hay platos sucios, lava uno y lo devuelve al inventario limpio.
        if (sucios <= 0)
        {
            Debug.LogWarning("[Platos] No hay platos sucios.");
            return false;
        }

        sucios--;
        limpios++;
        ActualizarVisual();
        Debug.Log("[Platos] Plato lavado. Limpios: " + limpios + ", sucios: " + sucios);
        return true;
    }

    void ActualizarVisual()
    {
        // Sincroniza las cantidades del inventario con los modelos de cada zona.
        MostrarPrimeros(platosLimpiosVisuales, limpios);
        MostrarPrimeros(platosSuciosVisuales, sucios);
    }

    void MostrarPrimeros(GameObject[] modelos, int cantidad)
    {
        // Activa los primeros modelos según la cantidad y desactiva los restantes.
        if (modelos == null)
            return;

        for (int i = 0; i < modelos.Length; i++)
        {
            if (modelos[i] != null)
                modelos[i].SetActive(i < cantidad);
        }
    }
}