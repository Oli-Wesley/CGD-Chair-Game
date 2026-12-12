using System.Collections;
using UnityEngine;
using UnityEngine.UIElements;

public class MainMenuEvent : MonoBehaviour
{
    private UIDocument _document;

    private Button _startButton;
    private Button _settingButton;
    private Button _creditButton;
    private Button _quitButton;


    private void OnEnable()
    {
        //get UI Document
        _document = GetComponent<UIDocument>();


        _startButton = _document.rootVisualElement.Q("StartButton") as Button;
        _settingButton = _document.rootVisualElement.Q("SettingButton") as Button;
        _creditButton = _document.rootVisualElement.Q("CreditButton") as Button;
        _quitButton = _document.rootVisualElement.Q("QuitButton") as Button;

        Register(_startButton);
        Register(_settingButton);
        Register(_creditButton);
        Register(_quitButton);


    }

    private void Start()
    {
        //focus on the button when start
        _startButton.Focus();
    }

    private void OnDisable()
    {
        Unregister(_startButton);
        Unregister(_settingButton);
        Unregister(_creditButton);
        Unregister(_quitButton);

    }


    private void OnButtonClick(ClickEvent evt)
    {
        //pass in the name of the event target that is casted as a button
        ButtonSwitch((evt.currentTarget as Button).name);
    }

    private void OnButtonSubmit(NavigationSubmitEvent evt)
    {
        ButtonSwitch((evt.currentTarget as Button).name);
    }

    private void Register(Button button)
    {
        button.RegisterCallback<ClickEvent>(OnButtonClick);
        button.RegisterCallback<NavigationSubmitEvent>(OnButtonSubmit);
    }

    private void Unregister(Button button)
    {
        button.UnregisterCallback<ClickEvent>(OnButtonClick);
        button.UnregisterCallback<NavigationSubmitEvent>(OnButtonSubmit);
    }

    //hand;es what happens after OnClick of a button
    private void ButtonSwitch(string buttonName)
    {
      switch(buttonName)
        {
            case "StartButton":
                Debug.Log("Start Game");
                //direct logic call here, NEEDS CHANGE THE LOGIC HANDLE IN GAMESTATEMANAGER
                GameStateManager.instance.changeToPlayerSelect();
                break;
            case "SettingButton":
                Debug.Log("Open Settings");

                break;
            case "CreditButton":
                Debug.Log("Open Credits");

                break;
            case "QuitButton":
                Debug.Log("Quit Game");

                break;
        }
    }

}
