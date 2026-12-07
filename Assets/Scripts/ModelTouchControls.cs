using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.EnhancedTouch;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;

/// <summary>
/// Touch interaction for the currently selected AR model.
/// Attach this component to MarineLifeContainer. Drag with one finger to
/// rotate the active biota and pinch with two fingers to zoom in or out.
/// Touches that begin over UI are ignored so buttons and scroll views remain usable.
/// </summary>
public class ModelTouchControls : MonoBehaviour
{
    [Header("Rotation")]
    [SerializeField, Min(0f)] private float rotationSpeed = 0.25f;

    [Header("Zoom")]
    [SerializeField, Min(1f)] private float minimumZoom = 0.6f;
    [SerializeField, Min(1f)] private float maximumZoom = 2.5f;
    [SerializeField, Min(0f)] private float pinchSensitivity = 1f;

    private readonly HashSet<int> touchesStartedOverUi = new HashSet<int>();
    private Transform selectedModel;
    private Vector3 modelBaseScale;
    private float zoom = 1f;
    private float previousPinchDistance;

    private void OnEnable()
    {
        EnhancedTouchSupport.Enable();
        touchesStartedOverUi.Clear();
        previousPinchDistance = 0f;
    }

    private void OnDisable()
    {
        touchesStartedOverUi.Clear();
        previousPinchDistance = 0f;
        EnhancedTouchSupport.Disable();
    }

    private void Update()
    {
        Transform activeModel = FindActiveModel();
        if (activeModel != selectedModel)
            SetSelectedModel(activeModel);

        if (selectedModel == null)
            return;

        UpdateTouchBlockList();
        var activeTouches = Touch.activeTouches;

        if (activeTouches.Count >= 2)
        {
            HandlePinch(activeTouches[0], activeTouches[1]);
            return;
        }

        previousPinchDistance = 0f;
        if (activeTouches.Count == 1)
            HandleRotation(activeTouches[0]);
    }

    private Transform FindActiveModel()
    {
        for (int i = 0; i < transform.childCount; i++)
        {
            Transform child = transform.GetChild(i);
            if (child.gameObject.activeInHierarchy)
                return child;
        }
        return null;
    }

    private void SetSelectedModel(Transform model)
    {
        selectedModel = model;
        zoom = 1f;
        previousPinchDistance = 0f;
        if (selectedModel != null)
            modelBaseScale = selectedModel.localScale;
    }

    private void UpdateTouchBlockList()
    {
        foreach (var touch in Touch.activeTouches)
        {
            int id = touch.touchId;
            if (touch.phase == UnityEngine.InputSystem.TouchPhase.Began && IsOverUi(id))
                touchesStartedOverUi.Add(id);

            if (touch.phase == UnityEngine.InputSystem.TouchPhase.Ended ||
                touch.phase == UnityEngine.InputSystem.TouchPhase.Canceled)
                touchesStartedOverUi.Remove(id);
        }
    }

    private void HandleRotation(Touch touch)
    {
        if (touchesStartedOverUi.Contains(touch.touchId) ||
            touch.phase != UnityEngine.InputSystem.TouchPhase.Moved)
            return;

        Vector2 delta = touch.delta;
        selectedModel.Rotate(Vector3.up, -delta.x * rotationSpeed, Space.World);
        selectedModel.Rotate(Vector3.right, delta.y * rotationSpeed, Space.World);
    }

    private void HandlePinch(Touch first, Touch second)
    {
        if (touchesStartedOverUi.Contains(first.touchId) ||
            touchesStartedOverUi.Contains(second.touchId))
        {
            previousPinchDistance = 0f;
            return;
        }

        float distance = Vector2.Distance(first.screenPosition, second.screenPosition);
        if (previousPinchDistance > 0f && distance > 0f)
        {
            float ratio = distance / previousPinchDistance;
            zoom = Mathf.Clamp(zoom * Mathf.Pow(ratio, pinchSensitivity), minimumZoom, maximumZoom);
            selectedModel.localScale = modelBaseScale * zoom;
        }
        previousPinchDistance = distance;
    }

    private static bool IsOverUi(int touchId)
    {
        EventSystem eventSystem = EventSystem.current;
        return eventSystem != null && eventSystem.IsPointerOverGameObject(touchId);
    }
}
