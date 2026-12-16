using UnityEngine;
using UnityEngine.InputSystem; // Nuevo Input System

public class MovimientoJugador : MonoBehaviour
{
    private CharacterController controller;
    private Animator anim;

    [Header("Configuración de Movimiento")]
    public float velocidadMovimiento = 4f;
    public float gravedad = -9.81f;
    private Vector3 velocidadVertical;

    [Header("Dirección de referencia")]
    public Transform camara; // Si está vacío, se busca sola al empezar

    [System.Obsolete]
    void Start()
    {
        controller = GetComponent<CharacterController>();
        anim = GetComponentInChildren<Animator>();

        if (anim == null)
        {
            Debug.LogWarning("No se encontró Animator en los hijos de " + gameObject.name);
        }

        // Buscamos la cámara que sigue al jugador
        if (camara == null)
        {
            CamaraShooterCocina cam = FindFirstObjectByType<CamaraShooterCocina>();
            if (cam != null)
            {
                camara = cam.transform;
            }
            else if (Camera.main != null)
            {
                camara = Camera.main.transform;
            }
        }

        if (camara == null)
        {
            Debug.LogWarning("MovimientoJugador: no se encontró la cámara. Arrastra Camara_jugador al campo Camara.");
        }
    }

    void Update()
    {
        float lateral = 0f;   // A = -1, D = +1
        float frontal = 0f;   // S = -1, W = +1

        if (Keyboard.current != null)
        {
            if (Keyboard.current.wKey.isPressed) frontal += 1f;
            if (Keyboard.current.sKey.isPressed) frontal -= 1f;
            if (Keyboard.current.dKey.isPressed) lateral += 1f;
            if (Keyboard.current.aKey.isPressed) lateral -= 1f;
        }

        // Direcciones tomadas de la cámara, aplanadas para no subir ni bajar al mirar arriba o abajo
        Vector3 adelante = transform.forward;
        Vector3 derecha = transform.right;

        if (camara != null)
        {
            adelante = camara.forward;
            adelante.y = 0f;
            adelante.Normalize();

            derecha = camara.right;
            derecha.y = 0f;
            derecha.Normalize();
        }

        Vector3 direccion = derecha * lateral + adelante * frontal;
        direccion = Vector3.ClampMagnitude(direccion, 1f); // evita ir más rápido en diagonal

        if (controller != null)
        {
            if (controller.isGrounded && velocidadVertical.y < 0)
            {
                velocidadVertical.y = -2f;
            }
            velocidadVertical.y += gravedad * Time.deltaTime;

            Vector3 mover = direccion * velocidadMovimiento + velocidadVertical;
            controller.Move(mover * Time.deltaTime);
        }

        if (anim != null)
        {
            float magnitud = Mathf.Clamp01(new Vector2(lateral, frontal).magnitude);
            anim.SetFloat("Velocidad", magnitud);
        }
    }
}