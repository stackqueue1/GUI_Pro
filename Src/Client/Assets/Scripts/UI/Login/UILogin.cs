using Assets.Scripts.Services;
using SkillBridge.Message;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
public class UILogin : MonoBehaviour
{

    public TMP_InputField emailText;
    public TMP_InputField passwordText;

    public Button btnLogin;
    
    public Toggle rememberPasswordToggle;


    void Start()
    {
        emailText.SetTextWithoutNotify(PlayerPrefs.GetString("Email", ""));
        passwordText.SetTextWithoutNotify(PlayerPrefs.GetString("Password", ""));
        UserService.Instance.OnLogin += this.OnLoginResponse;
        btnLogin.onClick.AddListener(OnLoginClick);
    }

    private void OnLoginResponse(Result res, string msg)
    {
        if (res == Result.Failed)
        {
            ActionPopup.Show(ActionPopupType.Maintenance, title: "Login", message: msg);
            emailText.text = "";
            passwordText.text = "";
        }
        else
        {
            if(rememberPasswordToggle.isOn)
            {
                PlayerPrefs.SetString("Email", emailText.text);
                PlayerPrefs.SetString("Password", passwordText.text);
            }
            else
            {
                PlayerPrefs.DeleteKey("Email");
                PlayerPrefs.DeleteKey("Password");
            }
            SceneManager.Instance.LoadScene("MainInterface"); 
        }
    }

    void OnLoginClick()
    {
        string email = emailText.text;
        string password = passwordText.text;
        if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password))
        {
            ActionPopup.Show(ActionPopupType.Maintenance, title: "Login", message: "Please enter both email and password.");
            return;
        }
        if (!Regex.IsMatch(email, @"\A[^@\s]+@[^@\s.]+(?:\.[^@\s.]+)+\z"))
        {
            ActionPopup.Show(ActionPopupType.Maintenance, title: "Login", message: "Please enter a valid email address.");
            return;
        }
        // µÇÂ¼Âß¼­
        UserService.Instance.SendLogin(email, password);
        this.gameObject.SetActive(false);

    }
}
