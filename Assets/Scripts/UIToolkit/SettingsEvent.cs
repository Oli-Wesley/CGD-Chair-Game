using System.Collections;
using UnityEngine;
using UnityEngine.UIElements;

public class SettingsEvent : MonoBehaviour
{
    private UIDocument _document;

    private void OnEnable()
    {
        //get UI Document
        _document = GetComponent<UIDocument>();
    }


    void Update()
    {
        
    }
}
