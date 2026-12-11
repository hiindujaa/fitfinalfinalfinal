using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

public class ClickDebug : MonoBehaviour
{
    void Update()
    {
        var m = Mouse.current;
        if (m == null || !m.leftButton.wasPressedThisFrame) return;
        Vector2 pos = m.position.ReadValue();

        // 1. What UI is under the mouse?
        var hits = new List<RaycastResult>();
        if (EventSystem.current != null)
            EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = pos }, hits);
        string ui = hits.Count == 0 ? "nothing" : "";
        foreach (var h in hits) ui += h.gameObject.name + " | ";
        Debug.Log("CLICK UI: " + ui);

        // 2. What 3D object does the click hit?
        var cam = ChemBench.ChemBenchApp.MainCamera;
        if (cam == null) { Debug.Log("CLICK 3D: no camera"); return; }
        if (Physics.Raycast(cam.ScreenPointToRay(pos), out var hit, 10f))
            Debug.Log("CLICK 3D: " + hit.collider.name + " (parent: " + hit.collider.transform.root.name + ")");
        else
            Debug.Log("CLICK 3D: nothing");
    }
}