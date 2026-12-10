using UnityEngine;
using UnityEngine.UIElements;

public class MainMenuEvent : MonoBehaviour
{
    private UIDocument _document;

    private Button _button;


    private void Awake()
    {
        _document = GetComponent<UIDocument>();
        _button = _document.rootVisualElement.Q("StartButton") as Button;
        _button.RegisterCallback<ClickEvent>(OnPlayGameClick);
        _button.RegisterCallback<NavigationSubmitEvent>(OnPlayGameSubmit);

    }

    private void Start()
    {
        _button.Focus();
    }

    private void OnDisable()
    {
        _button.UnregisterCallback<ClickEvent>(OnPlayGameClick);
        _button.UnregisterCallback<NavigationSubmitEvent>(OnPlayGameSubmit);
    }


    private void OnPlayGameClick(ClickEvent evt)
    {
        Debug.Log("Play Game Button Clicked");
    }

    private void OnPlayGameSubmit(NavigationSubmitEvent evt)
    {
        Debug.Log("Play Game Button Submitted");
    }



}
