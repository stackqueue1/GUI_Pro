using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class LoadingManager : MonoBehaviour
{
    public GameObject UITitle;
    public Button btnFacebook;
    public Button btnGuest;
    public Button btnStart;
    public GameObject UILoading;
    public GameObject UILogin;

    public Slider sliderBar;
    public TextMeshProUGUI sliderNumber;
    private void Start()
    {
        log4net.Config.XmlConfigurator.ConfigureAndWatch(new System.IO.FileInfo("log4net.xml"));
        UnityLogger.Init();
        Common.Log.Init("Unity");
        Common.Log.Info("LoadingManager Start");

        // 初始状态
        UITitle.SetActive(true);
        UILoading.SetActive(false);
        UILogin.SetActive(false);
        // 设置按钮状态
        btnFacebook.gameObject.SetActive(false);
        btnGuest.gameObject.SetActive(false);
        btnStart.gameObject.SetActive(true);

        btnStart.onClick.AddListener(OnStartClick);
        
    }
    private void OnStartClick()
    {
        StartCoroutine(StartLoading());
    }

    IEnumerator StartLoading()
    {

        this.SetSliderNumber(0);
        UILoading.SetActive(true);
        UITitle.SetActive(false);

        // 初始化所有的Manager

        
        for (float i = 0; i < 100; i ++)
        {
            i += UnityEngine.Random.Range(0.5f, 1.5f);
            this.SetSliderNumber((int)i);
            yield return new WaitForEndOfFrame();
        }
        this.SetSliderNumber(100);

        yield return new WaitForEndOfFrame();

        UILoading.SetActive(false);
        UITitle.SetActive(true);
        // 设置按钮状态
        btnFacebook.gameObject.SetActive(true);
        btnGuest.gameObject.SetActive(true);
        btnStart.gameObject.SetActive(false);

        UILogin.SetActive(true);
        yield return null;

    }
    void SetSliderNumber(int value)
    {
        this.sliderBar.value = value / 100.0f;
        this.sliderNumber.text = value.ToString() + "%";
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
