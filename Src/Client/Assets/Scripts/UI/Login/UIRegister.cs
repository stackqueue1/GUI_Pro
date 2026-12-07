using Assets.Scripts.Services;
using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class UIRegister : MonoBehaviour
{
    public TMP_InputField emailText;
    public TMP_InputField nameText;
    public TMP_InputField passwordText;

    public Button btnRegister;

    void Start()
    {
        UserService.Instance.OnRegister += this.OnRegisterResponse;
        btnRegister.onClick.AddListener(OnRegisterClick);
    }
    void OnRegisterResponse(SkillBridge.Message.Result result, string msg)
    {
        if(result == SkillBridge.Message.Result.Failed)
        {
            ActionPopup.Show(ActionPopupType.Maintenance, title: "Sign Up", message: "User already exists");
        }
        else
        {
            ActionPopup.Show(ActionPopupType.Maintenance, title: "Sign Up", message: "Registration successful");
        }
        emailText.text = "";
        nameText.text = "";
        passwordText.text = "";

    }

    void OnRegisterClick()
    {
        string email = emailText.text;
        string name = nameText.text;
        string password = passwordText.text;
        if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password) || string.IsNullOrEmpty(name))
        {
            ActionPopup.Show(ActionPopupType.Maintenance, title: "Sign Up", message: "Email, name, or password cannot be empty");
            return;
        }
        if (!Regex.IsMatch(email, @"\A[^@\s]+@[^@\s.]+(?:\.[^@\s.]+)+\z"))
        {
            ActionPopup.Show(ActionPopupType.Maintenance, title: "Sign Up", message: "Please enter a valid email address, e.g., name@example.com");
            return;
        }
        // ×¢²áÂß¼­
        UserService.Instance.SendRegister(email, name, password);
    }
}
