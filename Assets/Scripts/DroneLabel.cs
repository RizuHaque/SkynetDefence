using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class DroneLabel : MonoBehaviour
{
    public Image icon; // Assign in the inspector
    public TMP_Text labelText; // Assign in the inspector
    public RectTransform rectTransform;

    public Image[] childImages;

    void Start()
    {
        rectTransform = GetComponent<RectTransform>();
    }

    public void SetLabel(string text, Color color)
    {
        foreach (var childImage in childImages)
        {
            childImage.color = color;
        }
        labelText.text = text;
    }

    public void SetIcon(Sprite sprite)
    {
        icon.sprite = sprite;
    }

    public void SetPosition(Vector3 screenPos)
    {
        if(!rectTransform) rectTransform = GetComponent<RectTransform>();
        // Convert screen position to local position in the canvas
        rectTransform.position = screenPos;
    }
}