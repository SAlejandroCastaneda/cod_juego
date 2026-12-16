using UnityEngine;
using UnityEngine.InputSystem;

public class CamaraShooterCocina : MonoBehaviour
{
    [Header("Objetivo")]
    public Transform objetivo;          // El objeto Jugador (con CharacterController)
    public float alturaOjos = 1.5f;     // Altura de los ojos medida desde los pies

    [Header("Posición de la cámara (respecto a los ojos)")]
    // X = hombro (derecha +), Y = arriba, Z = hacia atrás (negativo)
    public Vector3 offset = new Vector3(0.5f, 0.3f, -2.5f);

    [Header("Línea de enfoque")]
    public float distanciaEnfoque = 10f; // Qué tan lejos, frente a los ojos, está el punto que mira la cámara
    public bool mostrarLinea = true;     // Dibuja la línea (se ve en Scene, y en Game con Gizmos activado)

    [Header("Sensibilidad del Mouse")]
    public float sensibilidadX = 2.0f;
    public float sensibilidadY = 2.0f;
    public float limiteMinY = -30f;
    public float limiteMaxY = 50f;

    [Header("Campo de Visión (FOV)")]
    public float fovFijo = 60f;

    private float rotacionX = 0f;
    private float rotacionY = 0f;
    private Camera camaraComp;
    private readonly RaycastHit[] impactosCamara = new RaycastHit[16];
    private float distanciaCamaraActual = -1f;
    private float velocidadSuavizadoCamara;

    void Start()
    {
        camaraComp = GetComponent<Camera>();
        if (camaraComp != null)
        {
            camaraComp.fieldOfView = fovFijo;
        }

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        if (objetivo != null)
        {
            rotacionX = objetivo.eulerAngles.y;
        }

        distanciaCamaraActual = offset.magnitude;
    }

    void LateUpdate()
    {
        if (objetivo == null) return;

        // Escape libera o vuelve a bloquear el cursor
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            bool estabaBloqueado = Cursor.lockState == CursorLockMode.Locked;
            Cursor.lockState = estabaBloqueado ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = estabaBloqueado;
        }

        if (camaraComp != null && camaraComp.fieldOfView != fovFijo)
        {
            camaraComp.fieldOfView = fovFijo;
        }

        // Solo se lee el mouse cuando el cursor está bloqueado
        if (Mouse.current != null && Cursor.lockState == CursorLockMode.Locked)
        {
            Vector2 delta = Mouse.current.delta.ReadValue();
            rotacionX += delta.x * sensibilidadX * 0.1f;
            rotacionY -= delta.y * sensibilidadY * 0.1f;
            rotacionY = Mathf.Clamp(rotacionY, limiteMinY, limiteMaxY);
        }

        // 1. El personaje mira hacia donde apunta la cámara (solo en horizontal)
        objetivo.rotation = Quaternion.Euler(0, rotacionX, 0);

        // 2. Rotación completa de la mira (horizontal + vertical)
        Quaternion rotacionMira = Quaternion.Euler(rotacionY, rotacionX, 0);

        // 3. Ojos del personaje y punto de enfoque frente a ellos
        Vector3 ojos = objetivo.position + Vector3.up * alturaOjos;
        Vector3 puntoEnfoque = ojos + rotacionMira * Vector3.forward * distanciaEnfoque;

        // 4. La cámara se acerca si un objeto bloquea la posición deseada.
        Vector3 desplazamientoCamara = rotacionMira * offset;
        float distanciaDeseada = desplazamientoCamara.magnitude;
        if (distanciaDeseada > 0.001f)
        {
            Vector3 direccionCamara = desplazamientoCamara / distanciaDeseada;
            int cantidadImpactos = Physics.SphereCastNonAlloc(
                ojos,
                0.2f,
                direccionCamara,
                impactosCamara,
                distanciaDeseada,
                Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore
            );

            float distanciaLibre = distanciaDeseada;
            for (int i = 0; i < cantidadImpactos; i++)
            {
                Collider obstaculo = impactosCamara[i].collider;
                if (obstaculo == null || obstaculo.transform.root == objetivo.root)
                    continue;

                distanciaLibre = Mathf.Min(distanciaLibre, impactosCamara[i].distance);
            }

            if (distanciaLibre < distanciaDeseada)
            {
                distanciaCamaraActual = Mathf.Max(0.1f, distanciaLibre - 0.05f);
                velocidadSuavizadoCamara = 0f;
            }
            else
            {
                distanciaCamaraActual = Mathf.SmoothDamp(
                    distanciaCamaraActual,
                    distanciaDeseada,
                    ref velocidadSuavizadoCamara,
                    0.15f
                );
            }

            transform.position = ojos + direccionCamara * distanciaCamaraActual;
        }
        transform.LookAt(puntoEnfoque);

        if (mostrarLinea)
        {
            Debug.DrawLine(ojos, puntoEnfoque, Color.red);
        }
    }

}