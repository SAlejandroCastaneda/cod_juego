using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

[RequireComponent(typeof(UIDocument))]
public class MenuPrincipal_responde : MonoBehaviour
{
    [Header("Escena del juego (debe estar en Build Profiles)")]
    public string escenaJuego = "hamburguers";

    private Button botonNuevoJuego;
    private Button botonContinuar;
    private Button botonAjustes;
    private Button botonSalir;
    private Button botonControles;
    private Button botonCerrarControles;
    private VisualElement panelAjustes;
    private VisualElement panelControles;
    private bool ajustesAbiertos;
    private bool controlesAbiertos;

    void OnEnable()
    {
        // El menú necesita el mouse libre y el tiempo corriendo
        UnityEngine.Cursor.lockState = CursorLockMode.None;
        UnityEngine.Cursor.visible = true;
        Time.timeScale = 1f;

        bool pantallaCompleta =
            PlayerPrefs.GetInt("menu_pantalla_completa", Screen.fullScreen ? 1 : 0) != 0;
        Screen.fullScreen = pantallaCompleta;

        int anchoGuardado = PlayerPrefs.GetInt("menu_resolucion_ancho", 0);
        int altoGuardado = PlayerPrefs.GetInt("menu_resolucion_alto", 0);
        if (anchoGuardado > 0 && altoGuardado > 0)
            Screen.SetResolution(anchoGuardado, altoGuardado, pantallaCompleta);

        VisualElement raiz = GetComponent<UIDocument>().rootVisualElement;
        VisualElement sombra = raiz.Q<VisualElement>(className: "main-menu-shade");
        if (sombra != null)
            sombra.pickingMode = PickingMode.Ignore;

        // Se buscan por el nombre que les pusiste en UI Builder
        botonNuevoJuego = raiz.Q<Button>("Nuevo_juegoboton");
        botonContinuar = raiz.Q<Button>("Continuarboton");
        botonAjustes = raiz.Q<Button>("Ajustesboton");
        botonSalir = raiz.Q<Button>("Salirboton");
        botonControles = raiz.Q<Button>("Controlesboton");
        botonCerrarControles = raiz.Q<Button>("ControlesCerrar");
        panelControles = raiz.Q<VisualElement>("ControlesPanel");

        if (panelControles != null)
            panelControles.style.display = DisplayStyle.None;
        else
            Debug.LogWarning("[Menu] No encontré el panel 'ControlesPanel'.");

        if (botonNuevoJuego != null)
        {
            botonNuevoJuego.clicked += NuevoJuego;
            botonNuevoJuego.Focus();
        }
        else
            Debug.LogWarning("[Menu] No encontré el botón 'Nuevo_juegoboton'.");

        if (botonContinuar != null)
        {
            // Todavía no hay guardado: queda desactivado y atenuado
            botonContinuar.SetEnabled(false);
            botonContinuar.style.opacity = 0.4f;
            botonContinuar.tooltip = "No hay partidas guardadas todavía.";
        }
        else
            Debug.LogWarning("[Menu] No encontré el botón 'Continuarboton'.");

        if (botonAjustes != null)
            botonAjustes.clicked += AbrirAjustes;
        else
            Debug.LogWarning("[Menu] No encontré el botón 'Ajustesboton'.");

        if (botonSalir != null)
            botonSalir.clicked += Salir;
        else
            Debug.LogWarning("[Menu] No encontré el botón 'Salirboton'.");

        if (botonControles != null)
            botonControles.clicked += AbrirControles;
        else
            Debug.LogWarning("[Menu] No encontré el botón 'Controlesboton'.");

        if (botonCerrarControles != null)
            botonCerrarControles.clicked += CerrarControles;
        else
            Debug.LogWarning("[Menu] No encontré el botón 'ControlesCerrar'.");

        CrearPanelAjustes(raiz);
    }

    void OnDisable()
    {
        if (botonNuevoJuego != null) botonNuevoJuego.clicked -= NuevoJuego;
        if (botonAjustes != null) botonAjustes.clicked -= AbrirAjustes;
        if (botonSalir != null) botonSalir.clicked -= Salir;
        if (botonControles != null) botonControles.clicked -= AbrirControles;
        if (botonCerrarControles != null) botonCerrarControles.clicked -= CerrarControles;

        if (panelAjustes != null)
        {
            panelAjustes.RemoveFromHierarchy();
            panelAjustes = null;
        }

        ajustesAbiertos = false;
        controlesAbiertos = false;
        if (panelControles != null)
            panelControles.style.display = DisplayStyle.None;
        PlayerPrefs.Save();
    }

    void Update()
    {
        if (Keyboard.current == null || !Keyboard.current.escapeKey.wasPressedThisFrame)
            return;

        if (ajustesAbiertos)
        {
            CerrarAjustes();
        }
        else if (controlesAbiertos)
        {
            CerrarControles();
        }
    }

    // ==================================================
    // BOTONES
    // ==================================================

    void NuevoJuego()
    {
        Debug.Log("[Menu] Cargando " + escenaJuego + "...");
        SceneManager.LoadScene(escenaJuego);
    }

    void Salir()
    {
        Debug.Log("[Menu] Cerrando el juego.");
        PlayerPrefs.Save();
        Application.Quit();
    }

    void AbrirControles()
    {
        if (panelControles != null)
        {
            panelControles.style.display = DisplayStyle.Flex;
            controlesAbiertos = true;
            if (botonCerrarControles != null)
                botonCerrarControles.Focus();
        }
    }

    void CerrarControles()
    {
        if (panelControles != null)
        {
            panelControles.style.display = DisplayStyle.None;
            controlesAbiertos = false;
            if (botonControles != null)
                botonControles.Focus();
        }
    }

    void AbrirAjustes()
    {
        if (panelAjustes != null)
        {
            panelAjustes.style.display = DisplayStyle.Flex;
            ajustesAbiertos = true;
        }
    }

    void CerrarAjustes()
    {
        if (panelAjustes != null)
        {
            panelAjustes.style.display = DisplayStyle.None;
            ajustesAbiertos = false;
            PlayerPrefs.Save();
            if (botonAjustes != null)
                botonAjustes.Focus();
        }
    }

    // ==================================================
    // PANEL DE AJUSTES (se crea por código, sin tocar UI Builder)
    // ==================================================

    void CrearPanelAjustes(VisualElement raiz)
    {
        panelAjustes = new VisualElement();
        panelAjustes.AddToClassList("settings-overlay");
        panelAjustes.style.display = DisplayStyle.None;

        VisualElement tarjetaAjustes = new VisualElement();
        tarjetaAjustes.AddToClassList("settings-card");

        Label titulo = new Label("Ajustes");
        titulo.AddToClassList("settings-title");

        // Volumen general: se guarda para la próxima vez
        float volumenGuardado = PlayerPrefs.GetFloat("volumen", 1f);
        AudioListener.volume = volumenGuardado;

        Slider volumen = new Slider("Volumen general", 0f, 1f);
        volumen.value = volumenGuardado;
        volumen.AddToClassList("settings-control");
        volumen.labelElement.style.color = Color.white;
        volumen.RegisterValueChangedCallback(evento =>
        {
            AudioListener.volume = evento.newValue;
            PlayerPrefs.SetFloat("volumen", evento.newValue);
        });

        Toggle pantallaCompleta = new Toggle("Pantalla completa");
        pantallaCompleta.value = Screen.fullScreen;
        pantallaCompleta.AddToClassList("settings-control");
        pantallaCompleta.labelElement.style.color = Color.white;
        pantallaCompleta.RegisterValueChangedCallback(evento =>
        {
            Screen.fullScreen = evento.newValue;
            PlayerPrefs.SetInt("menu_pantalla_completa", evento.newValue ? 1 : 0);
        });

        List<Resolution> resoluciones = new List<Resolution>();
        List<string> opcionesResolucion = new List<string>();
        int indiceResolucionActual = 0;
        DropdownField selectorResolucion = null;
        Label sinResoluciones = null;

        foreach (Resolution resolucion in Screen.resolutions)
        {
            string opcion = resolucion.width + " x " + resolucion.height;
            if (opcionesResolucion.Contains(opcion))
                continue;

            opcionesResolucion.Add(opcion);
            resoluciones.Add(resolucion);

            if (resolucion.width == Screen.width && resolucion.height == Screen.height)
                indiceResolucionActual = opcionesResolucion.Count - 1;
        }

        if (opcionesResolucion.Count > 0)
        {
            selectorResolucion =
                new DropdownField("Resolución", opcionesResolucion, indiceResolucionActual);
            selectorResolucion.AddToClassList("settings-control");
            selectorResolucion.labelElement.style.color = Color.white;
            selectorResolucion.RegisterValueChangedCallback(evento =>
            {
                int indice = opcionesResolucion.IndexOf(evento.newValue);
                if (indice < 0 || indice >= resoluciones.Count)
                    return;

                Resolution seleccionada = resoluciones[indice];
                Screen.SetResolution(seleccionada.width, seleccionada.height, Screen.fullScreen);
                PlayerPrefs.SetInt("menu_resolucion_ancho", seleccionada.width);
                PlayerPrefs.SetInt("menu_resolucion_alto", seleccionada.height);
            });
        }
        else
        {
            sinResoluciones = new Label("No se encontraron resoluciones disponibles.");
            sinResoluciones.AddToClassList("settings-control");
        }

        Button volver = new Button(CerrarAjustes)
        {
            text = "Volver"
        };
        volver.AddToClassList("menu-button");
        volver.AddToClassList("settings-close-button");

        tarjetaAjustes.Add(titulo);
        tarjetaAjustes.Add(volumen);
        tarjetaAjustes.Add(pantallaCompleta);
        if (selectorResolucion != null)
            tarjetaAjustes.Add(selectorResolucion);
        else if (sinResoluciones != null)
            tarjetaAjustes.Add(sinResoluciones);
        tarjetaAjustes.Add(volver);
        panelAjustes.Add(tarjetaAjustes);
        raiz.Add(panelAjustes);
    }
}