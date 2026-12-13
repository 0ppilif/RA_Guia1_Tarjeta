using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

// Asignar al objeto raiz del PREFAB TableroBatalla (junto a ControlAtaqueCastillo).
// Cada llamada a DejarBomba() crea una bomba NUEVA en el deposito del jugador,
// la lleva en arco hasta el destino junto al castillo enemigo y la deja ahi.
public class ControlOperacionBomba : MonoBehaviour
{
    [Header("Deposito y destino (hijos de TableroBatalla)")]
    [SerializeField] private GameObject bombaPrefab;
    [SerializeField] private Transform puntoSalidaBomba;
    [SerializeField] private Transform puntoDestinoBomba;

    [Header("Trayectoria")]
    [SerializeField] private float duracionViaje = 1.2f;
    [SerializeField] private float alturaArco = 0.15f;

    [Header("Acumulacion en el destino")]
    [SerializeField] private float separacion = 0.045f;
    [SerializeField] private int columnas = 3;
    [SerializeField] private int filas = 2;
    [SerializeField] private float alturaCapa = 0.04f;

    private int bombasCreadas;

    public int BombasCreadas => bombasCreadas;

    private void Update()
    {
        // PC: B deja una bomba (igual que T ataca en ControlAtaqueCastillo).
        if (Keyboard.current != null &&
            Keyboard.current.bKey.wasPressedThisFrame)
        {
            DejarBomba();
        }
    }

    public bool DejarBomba()
    {
        if (bombaPrefab == null || puntoSalidaBomba == null ||
            puntoDestinoBomba == null)
        {
            Debug.LogError("BOMBA: Asigna Bomba Prefab, Punto Salida y Punto Destino.");
            return false;
        }

        // Origen y destino en coordenadas LOCALES del tablero:
        // si el tablero se mueve, la trayectoria se mueve con el.
        Vector3 origen = transform.InverseTransformPoint(puntoSalidaBomba.position);
        Vector3 destino = transform.InverseTransformPoint(puntoDestinoBomba.position) +
                          DesplazamientoPara(bombasCreadas);

        // Nueva instancia, hija del tablero (no del XR Origin ni de la camara).
        GameObject bomba = Instantiate(bombaPrefab, transform);
        bombasCreadas++;
        bomba.name = "BombaAR_" + bombasCreadas.ToString("00");
        bomba.transform.localPosition = origen;
        bomba.transform.localRotation = Quaternion.identity;

        StartCoroutine(MoverBomba(bomba.transform, origen, destino));
        Debug.Log("BOMBA: " + bomba.name + " creada en el deposito.");
        return true;
    }

    // Cada bomba ocupa su propia casilla: columnas en X, filas en Z,
    // y al llenar la cuadricula se apila una capa mas arriba.
    private Vector3 DesplazamientoPara(int indice)
    {
        int porCapa = Mathf.Max(1, columnas * filas);
        int capa = indice / porCapa;
        int resto = indice % porCapa;
        int columna = resto % Mathf.Max(1, columnas);
        int fila = resto / Mathf.Max(1, columnas);

        float x = (columna - (columnas - 1) * 0.5f) * separacion;
        float z = (fila - (filas - 1) * 0.5f) * separacion;
        float medio = (capa % 2) * separacion * 0.5f; // capas intercaladas

        return new Vector3(x + medio, capa * alturaCapa, z + medio);
    }

    // Interpolacion por codigo: avanza en linea recta (Lerp) y suma un arco
    // con Sin(). Solo cambia localPosition de la bomba, nunca la del tablero.
    private IEnumerator MoverBomba(Transform bomba, Vector3 origen, Vector3 destino)
    {
        float t = 0f;

        while (t < 1f)
        {
            if (bomba == null)
                yield break;

            t += Time.deltaTime / Mathf.Max(0.01f, duracionViaje);
            float avance = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t));

            Vector3 posicion = Vector3.Lerp(origen, destino, avance);
            posicion.y += Mathf.Sin(avance * Mathf.PI) * alturaArco;
            bomba.localPosition = posicion;

            yield return null;
        }

        // Queda fija en su casilla y NO se destruye: por eso se acumulan.
        bomba.localPosition = destino;
        Debug.Log("BOMBA: " + bomba.name + " llego al destino.");
    }
}
