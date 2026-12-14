
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem.EnhancedTouch;
using UnityEngine.UI;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

// Utilizamos el nuevo Input System de Unity 6
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;

// Version del profesor (Guia 4) ampliada para la Evaluacion "Operacion Bomba".
// Las lineas agregadas estan marcadas con "OPERACION BOMBA".
public class ColocarTableroEnMesa : MonoBehaviour
{
    [Header("Realidad Aumentada")]
    [SerializeField] private ARRaycastManager raycastManager;
    [SerializeField] private ARPlaneManager planeManager;
    [SerializeField] private GameObject tableroPrefab;

    [Header("Botones de la interfaz")]
    [SerializeField] private Button botonBloquear;
    [SerializeField] private Button botonAtacar;
    [SerializeField] private Button botonDejarBomba; // OPERACION BOMBA
    [SerializeField] private TMP_Text etiquetaBloqueo;
    [SerializeField] private TMP_Text textoEstado;

    private GameObject tableroActual;
    private ControlAtaqueCastillo controladorAtaque;
    private ControlOperacionBomba controladorBombas; // OPERACION BOMBA

    private bool tableroBloqueado = false;

    private static readonly List<ARRaycastHit> impactos =
        new List<ARRaycastHit>();

    // Activar entrada tactil moderna
    private void OnEnable()
    {
        EnhancedTouchSupport.Enable();
        ActualizarInterfaz();
    }

    private void OnDisable()
    {
        EnhancedTouchSupport.Disable();
        MostrarVisualesPlanos(true);
    }

    private void Update()
    {
        // Si el tablero esta bloqueado, no moverlo
        if (tableroBloqueado)
            return;

        if (Touch.activeTouches.Count == 0)
            return;

        var toque = Touch.activeTouches[0];

        // Solo detectar el inicio del toque
        if (toque.phase !=
            UnityEngine.InputSystem.TouchPhase.Began)
            return;

        // Evitar colocar el tablero al tocar los botones
        if (TocoBoton(botonBloquear, toque.screenPosition) ||
            TocoBoton(botonAtacar, toque.screenPosition) ||
            TocoBoton(botonDejarBomba, toque.screenPosition)) // OPERACION BOMBA
        {
            return;
        }

        if (raycastManager == null || tableroPrefab == null)
        {
            Debug.LogError(
                "AR: Faltan referencias de Raycast o Tablero."
            );
            return;
        }

        bool encontroMesa = raycastManager.Raycast(
            toque.screenPosition,
            impactos,
            TrackableType.PlaneWithinPolygon
        );

        if (!encontroMesa || impactos.Count == 0)
        {
            Debug.Log("AR: No se encontro superficie.");
            return;
        }

        Vector3 posicion = impactos[0].pose.position;

        if (tableroActual == null)
        {
            // Crear tablero una sola vez
            tableroActual = Instantiate(
                tableroPrefab,
                posicion,
                Quaternion.identity
            );

            controladorAtaque =
                tableroActual.GetComponent<ControlAtaqueCastillo>();

            // OPERACION BOMBA: el tablero instanciado trae su propio deposito.
            controladorBombas =
                tableroActual.GetComponent<ControlOperacionBomba>();

            Debug.Log("AR: Tablero colocado correctamente.");
        }
        else
        {
            // Reposicionar tablero
            tableroActual.transform.position = posicion;

            Debug.Log("AR: Tablero reposicionado.");
        }

        ActualizarInterfaz();
    }

    // Ocultar todas las mallas mientras este bloqueado,
    // incluso si ARCore detecta nuevos planos
    private void LateUpdate()
    {
        if (tableroBloqueado)
        {
            MostrarVisualesPlanos(false);
        }
    }

    // BOTON 1: BLOQUEAR / DESBLOQUEAR
    public void AlternarBloqueo()
    {
        if (tableroActual == null)
        {
            Mensaje("Primero debes colocar el tablero.");
            return;
        }

        tableroBloqueado = !tableroBloqueado;

        MostrarVisualesPlanos(!tableroBloqueado);

        if (tableroBloqueado)
        {
            Mensaje("Tablero bloqueado.");
        }
        else
        {
            Mensaje("Tablero desbloqueado.");
        }

        ActualizarInterfaz();
    }

    // BOTON 2: ATACAR
    public void Atacar()
    {
        if (tableroActual == null)
        {
            Mensaje("Primero debes colocar el tablero.");
            return;
        }

        if (!tableroBloqueado)
        {
            Mensaje("Bloquea el tablero antes de atacar.");
            return;
        }

        if (controladorAtaque == null)
        {
            Mensaje("No se encontro ControlAtaqueCastillo.");
            return;
        }

        bool ataqueEjecutado =
            controladorAtaque.IntentarAtaque();

        if (ataqueEjecutado)
        {
            Mensaje("Ataque ejecutado.");
        }
        else
        {
            Mensaje("Espera que termine la animacion.");
        }
    }

    // OPERACION BOMBA - BOTON 3: DEJAR BOMBA
    // Funciona con el tablero bloqueado o desbloqueado; solo exige que exista.
    public void DejarBomba()
    {
        if (tableroActual == null)
        {
            Mensaje("Primero debes colocar el tablero.");
            return;
        }

        if (controladorBombas == null)
        {
            Mensaje("No se encontro ControlOperacionBomba.");
            return;
        }

        if (controladorBombas.ZonaLlena)
        {
            Mensaje("Zona de destino llena: " +
                    controladorBombas.BombasCreadas + " bombas en el tablero.");
        }
        else if (controladorBombas.DejarBomba())
        {
            Mensaje("Bomba enviada. Total en el tablero: " +
                    controladorBombas.BombasCreadas + " de " +
                    controladorBombas.MaximoBombas);
        }
        else
        {
            Mensaje("No se pudo crear la bomba.");
        }

        ActualizarInterfaz();
    }

    // Detectar solamente el area de cada boton
    private bool TocoBoton(Button boton, Vector2 posicion)
    {
        if (boton == null || !boton.gameObject.activeInHierarchy)
            return false;

        RectTransform rect =
            boton.GetComponent<RectTransform>();

        Canvas canvas = boton.GetComponentInParent<Canvas>();

        Camera camaraUI = null;

        if (canvas != null &&
            canvas.renderMode != RenderMode.ScreenSpaceOverlay)
        {
            camaraUI = canvas.worldCamera;
        }

        return RectTransformUtility.RectangleContainsScreenPoint(
            rect,
            posicion,
            camaraUI
        );
    }

    // Mostrar u ocultar todos los planos detectados
    private void MostrarVisualesPlanos(bool mostrar)
    {
        if (planeManager == null)
            return;

        foreach (ARPlane plano in planeManager.trackables)
        {
            Renderer[] renderers =
                plano.GetComponentsInChildren<Renderer>(true);

            foreach (Renderer render in renderers)
            {
                render.enabled = mostrar;
            }
        }
    }

    // Actualizar estado visual de los controles
    private void ActualizarInterfaz()
    {
        if (botonAtacar != null)
        {
            botonAtacar.interactable =
                tableroActual != null && tableroBloqueado;
        }

        // OPERACION BOMBA: disponible apenas existe el tablero,
        // hasta que la zona de destino se llena.
        if (botonDejarBomba != null)
        {
            botonDejarBomba.interactable = tableroActual != null &&
                (controladorBombas == null || !controladorBombas.ZonaLlena);
        }

        if (etiquetaBloqueo != null)
        {
            etiquetaBloqueo.text =
                tableroBloqueado ? "Desbloquear" : "Bloquear";
        }

        if (textoEstado != null && tableroActual == null)
        {
            textoEstado.text =
                "Busca una superficie y toca para colocar el tablero.";
        }
    }

    private void Mensaje(string mensaje)
    {
        Debug.Log("AR: " + mensaje);

        if (textoEstado != null)
        {
            textoEstado.text = mensaje;
        }
    }
}
