using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Events;
using UnityEngine.EventSystems;
using Object = UnityEngine.Object;

// Builds the 13 popup prefabs from the demo art panels, binds the popup
// scripts, wires PopupHost and the 13 test buttons under
// Canvas/Lobby/TestButtons/Viewport/Content, then optionally enters play
// mode and clicks every button to verify the popups open and close.
//
// Menu: Tools > Popup Integration > Build Popups and Test Buttons
//       Tools > Popup Integration > Build and Verify (Play Mode)
// Batch: -executeMethod PopupIntegration.BuildBatch
public static class PopupIntegration
{
    const string Art = "Assets/Prefabs/Prefabs_DemoScene_Panels/";
    const string Out = "Assets/Resources/UI/Popup/";
    public const string ScenePath = "Assets/Levels/MainInterface.scene";
    public static readonly string[] Names = { "Popup_Checking", "ErrorNetwork", "Popup_Update", "Popup_EUALPrivacy", "Rate", "Ad_Remove", "Equipment_Popup_AddSlot", "Popup_Name", "Popup_ChangeName", "Popup_Setting_Language", "Popup_RewardGet", "LevelUp", "Character_SuperPassive" };
    static readonly string[] Yes = { "Button_Ok", "Button_Ok", "Button_Update", "Button_Ok", "Button_Rate", "Button_Price_Dollar", "Button_Cost" };
    static readonly string[] No = { null, null, "Button_Later", "Button_Terms", "Button_Maybe", "Button_Later", "Button_AD" };
    static PopupChoice[] languages;
    static PopupReward[][] rewards = new PopupReward[3][];

    // Strips duplicate test components and stale persistent listeners so a
    // re-run repairs buttons damaged by earlier runs or manual edits.
    static void CleanButton(GameObject obj)
    {
        foreach (var c in obj.GetComponents<MonoBehaviour>())
            if (c is ActionPopupTest || c is TextInputPopupTest || c is SingleChoicePopupTest || c is ResultPopupTest)
                Object.DestroyImmediate(c);
        var b = obj.GetComponent<Button>();
        if (b) while (b.onClick.GetPersistentEventCount() > 0) UnityEventTools.RemovePersistentListener(b.onClick, 0);
    }

    static RectTransform Node(Transform parent, string name)
    {
        var go = new GameObject(name, typeof(RectTransform)); go.layer = 5;
        var rect = (RectTransform)go.transform; rect.SetParent(parent, false); return rect;
    }
    static void Stretch(RectTransform r) { r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero; }
    static void Assign(Object obj, string prop, Object value)
    {
        var so = new SerializedObject(obj); so.FindProperty(prop).objectReferenceValue = value; so.ApplyModifiedPropertiesWithoutUndo();
    }
    static Transform Find(Transform root, string name) => root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == name);
    static T Comp<T>(Transform root, string name) where T : Component => Find(root, name)?.GetComponent<T>();
    static Button Btn(Transform root, string name)
    {
        var t = Find(root, name); if (!t) return null;
        var b = t.GetComponent<Button>() ?? t.gameObject.AddComponent<Button>();
        b.targetGraphic = t.GetComponent<Graphic>(); b.interactable = true; b.enabled = true; return b;
    }
    static Button Hit(Transform parent, string name, bool behind)
    {
        var r = Node(parent, name); Stretch(r); if (behind) r.SetAsFirstSibling(); var img = r.gameObject.AddComponent<Image>(); img.color = Color.clear;
        var b = r.gameObject.AddComponent<Button>(); b.targetGraphic = img; b.transition = Selectable.Transition.None; return b;
    }
    static TextMeshProUGUI Label(RectTransform r, string text, float size)
    {
        var l = r.gameObject.AddComponent<TextMeshProUGUI>(); l.text = text; l.fontSize = size; l.alignment = TextAlignmentOptions.Center; l.raycastTarget = false; return l;
    }

    static void Wire(int i, GameObject root)
    {
        var t = root.transform; PopupBase ui;
        if (i < 7)
        {
            var a = root.AddComponent<UIActionPopup>(); ui = a;
            var yes = Btn(t, Yes[i]); var no = No[i] != null ? Btn(t, No[i]) : null;
            Assign(a, "yesButton", yes); Assign(a, "noButton", no); Assign(a, "infoButton", Btn(t, "Button_Info"));
            Assign(a, "yesLabel", yes.GetComponentInChildren<TMP_Text>(true)); if (no) Assign(a, "noLabel", no.GetComponentInChildren<TMP_Text>(true));
            Assign(a, "messageLabel", Comp<TMP_Text>(t, i == 1 || i == 4 ? "Text_Message2" : i == 5 ? "Text_Message" : "Text_Info"));
            Assign(a, "illustrationImage", Comp<Image>(t, i == 1 ? "Icon_Error" : "Icon_AdRemove"));
        }
        else if (i < 9)
        {
            var a = root.AddComponent<UITextInputPopup>(); ui = a;
            var b = Btn(t, i == 7 ? "Button_Ok" : "Button_Cost"); Assign(a, "submitButton", b); Assign(a, "submitLabel", b.GetComponentInChildren<TMP_Text>(true));
            var input = Find(t, "InputField_NickName"); var field = input.GetComponent<TMP_InputField>() ?? input.gameObject.AddComponent<TMP_InputField>();
            field.textViewport = (RectTransform)Find(input, "Text_Area"); field.textComponent = Comp<TMP_Text>(input, "Text"); field.placeholder = Comp<TMP_Text>(input, "Placeholder");
            field.targetGraphic = input.GetComponent<Image>(); field.interactable = true; Assign(a, "input", field);
            Assign(a, "helpLabel", Comp<TMP_Text>(t, "Text_Info")); Assign(a, "costImage", Comp<Image>(t, "Gem"));
            var toast = Find(t, "Toast_Popup"); if (toast) toast.gameObject.SetActive(false);
        }
        else if (i == 9)
        {
            var a = root.AddComponent<UISingleChoicePopup>(); ui = a;
            var grid = Find(t, "Flags"); var flags = grid.Cast<Transform>().ToArray();
            languages = flags.Select(f => { var sprite = f.GetComponent<Image>().sprite; string key = sprite.name.Split('_').Last(); return new PopupChoice { id = key, label = key, icon = sprite }; }).ToArray();
            var row = flags[0]; row.SetParent(t, false); row.name = "LanguageTemplate"; var rowUI = row.gameObject.AddComponent<PopupItemView>();
            Assign(rowUI, "icon", row.GetComponent<Image>()); Assign(rowUI, "optionButton", Btn(row, row.name)); Assign(rowUI, "checkmark", Find(row, "Icon_check").gameObject);
            row.gameObject.SetActive(false); foreach (var f in flags.Skip(1)) Object.DestroyImmediate(f.gameObject);
            Assign(a, "content", grid); Assign(a, "itemPrefab", rowUI);
        }
        else
        {
            var a = root.AddComponent<UIResultPopup>(); ui = a;
            var cont = i == 12 ? Hit(t, "TapToContinue", false) : Btn(t, i == 10 ? "Button_Ok" : "Button_Continue"); Assign(a, "continueButton", cont);
            if (i == 12)
            {
                Assign(a, "heroImage", Comp<Image>(t, "Image")); Assign(a, "descriptionLabel", Comp<TMP_Text>(t, "Text_Info"));
                var so = new SerializedObject(a); so.FindProperty("inputDelay").floatValue = .35f; so.FindProperty("closeOnEscape").boolValue = false; so.ApplyModifiedPropertiesWithoutUndo();
            }
            else
            {
                RectTransform grid, row; Image icon; TMP_Text amount; TMP_Text badge = null;
                if (i == 10)
                {
                    row = (RectTransform)Find(t, "IconFrame"); grid = Node(row.parent, "RewardItems"); grid.anchoredPosition = row.anchoredPosition; grid.sizeDelta = row.sizeDelta;
                    var layout = grid.gameObject.AddComponent<HorizontalLayoutGroup>(); layout.childAlignment = TextAnchor.MiddleCenter; layout.childForceExpandWidth = layout.childForceExpandHeight = false; layout.childControlWidth = layout.childControlHeight = false;
                    var sr = row.GetComponentInChildren<SpriteRenderer>(true); var ir = Node(row, "Gold"); ir.SetAsFirstSibling(); ir.anchoredPosition = new Vector2(0, 30); ir.sizeDelta = new Vector2(190, 141); icon = ir.gameObject.AddComponent<Image>(); icon.sprite = sr.sprite; icon.preserveAspect = true; Object.DestroyImmediate(sr.gameObject);
                    amount = row.GetComponentInChildren<TMP_Text>(true); rewards[0] = new[] { new PopupReward { id = "gold", icon = icon.sprite, displayValue = "1,000" } };
                }
                else
                {
                    grid = (RectTransform)Find(t, "RewardItems"); var rows = grid.Cast<Transform>().ToArray();
                    rewards[1] = rows.Select(x => new PopupReward { id = Comp<Image>(x, "Icon").sprite.name, icon = Comp<Image>(x, "Icon").sprite, displayValue = Comp<TMP_Text>(x, "Text_Value").text, badge = Find(x, "Bonus").gameObject.activeSelf ? "BONUS" : null }).ToArray();
                    row = (RectTransform)rows[0]; icon = Comp<Image>(row, "Icon"); amount = Comp<TMP_Text>(row, "Text_Value"); badge = Comp<TMP_Text>(row, "Text_Bonus");
                    foreach (var other in rows.Skip(1)) Object.DestroyImmediate(other.gameObject);
                    Assign(a, "badgeLabel", Comp<TMP_Text>(t, "Text_Level")); Assign(a, "heroImage", Comp<Image>(t, "Image_LevelUp"));
                }
                row.SetParent(t, false); row.name = "RewardTemplate"; var rowUI = row.gameObject.AddComponent<PopupItemView>(); Assign(rowUI, "icon", icon); Assign(rowUI, "label", amount); Assign(rowUI, "badge", badge);
                row.gameObject.SetActive(false); Assign(a, "rewardContent", grid); Assign(a, "rewardPrefab", rowUI);
            }
        }
        var title = Comp<TMP_Text>(t, "Text_Title") ?? Comp<TMP_Text>(t, "Text_Message1");
        if (i == 10) title = Find(t, "Label_Rewards").GetComponentInChildren<TMP_Text>(true);
        if (i == 11) title = Comp<TMP_Text>(t, "Text_LevelUp!"); if (i == 12) title = Comp<TMP_Text>(t, "Text_Message");
        Assign(ui, "titleLabel", title); Assign(ui, "closeButton", Btn(t, "Button_Close")); Assign(ui, "backdropButton", Hit(t, "InputShield", true));
        if (i < 10)
        {
            var e = Node(t, "ErrorMessage"); e.anchorMin = e.anchorMax = new Vector2(.5f, .92f); e.sizeDelta = new Vector2(1800, 86); var l = Label(e, "", 40); l.color = new Color(1f, .78f, .54f); Assign(ui, "errorLabel", l); e.gameObject.SetActive(false);
        }
        foreach (var panel in root.GetComponentsInChildren<LayerLab.CasualGame.Panel>(true)) Object.DestroyImmediate(panel);
        Stretch((RectTransform)t); root.SetActive(true);
    }

    [MenuItem("Tools/Popup Integration/1. Build Popups and Test Buttons")]
    public static void BuildFromMenu() { Run(verify: false); }

    [MenuItem("Tools/Popup Integration/2. Build and Verify (Play Mode)")]
    public static void BuildAndVerify() { Run(verify: true); }

    // Batch entry: Unity -batchmode -projectPath <this project> -executeMethod PopupIntegration.BuildBatch
    public static void BuildBatch() { Run(verify: true); }

    static void Run(bool verify)
    {
        try
        {
            // Fully qualified: the project has its own global SceneManager class.
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if (scene.path != ScenePath) scene = EditorSceneManager.OpenScene(ScenePath);
            var lobby = GameObject.Find("Canvas/Lobby").transform;
            Canvas canvas; PopupHost host;
            var existingCanvas = GameObject.Find("PopupCanvas");
            if (existingCanvas)
            {
                // Reuse the host from a previous run so the build is idempotent.
                canvas = existingCanvas.GetComponent<Canvas>(); host = existingCanvas.GetComponent<PopupHost>();
            }
            else
            {
                canvas = Node(null, "PopupCanvas").gameObject.AddComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 100;
                var scaler = canvas.gameObject.AddComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(2560, 1440); scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
                canvas.gameObject.AddComponent<GraphicRaycaster>(); host = canvas.gameObject.AddComponent<PopupHost>();
            }
            Assign(host, "background", lobby.GetComponent<CanvasGroup>() ?? lobby.gameObject.AddComponent<CanvasGroup>());
            host.actions = new ActionPopup.Binding[7]; host.inputs = new TextInputPopup.Binding[2]; host.choices = new SingleChoicePopup.Binding[1]; host.results = new ResultPopup.Binding[3];
            var content = lobby.Find("TestButtons/Viewport/Content") as RectTransform;
            if (!content)
            {
                var panel = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/TestButtons.prefab"), lobby, false);
                panel.name = "TestButtons"; content = (RectTransform)panel.transform.Find("Viewport/Content");
            }
            var panelRoot = content.parent.parent;
            if (!panelRoot.GetComponent<PopupTestPanelLayout>()) panelRoot.gameObject.AddComponent<PopupTestPanelLayout>();
            var scroll = panelRoot.GetComponent<ScrollRect>(); scroll.scrollSensitivity = 80;
            var grid = content.GetComponent<GridLayoutGroup>() ?? content.gameObject.AddComponent<GridLayoutGroup>();
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount; grid.constraintCount = 1;
            var seed = content.Find(Names[0]);
            // Remove buttons left by previous runs so re-running never duplicates them.
            for (int c = content.childCount - 1; c >= 0; c--)
            {
                var child = content.GetChild(c);
                if (seed && child == seed) continue;
                if (Array.IndexOf(Names, child.name) >= 0) Object.DestroyImmediate(child.gameObject);
            }
            GameObject templateSource = seed ? seed.gameObject : null;
            if (!templateSource)
            {
                // No seed button in the panel: build a minimal button so the list can still be populated.
                templateSource = new GameObject("ButtonTemplate", typeof(RectTransform), typeof(Image), typeof(Button));
                templateSource.layer = 5;
                templateSource.GetComponent<Image>().color = new Color(0.2f, 0.25f, 0.35f, 0.9f);
                var tr = Node(templateSource.transform, "Text (TMP)"); Stretch(tr);
                var tl = Label(tr, "", 21); tl.color = Color.white;
            }
            var cleanTemplate = Object.Instantiate(templateSource);
            if (!seed) Object.DestroyImmediate(templateSource);
            for (int i = 0; i < Names.Length; i++)
            {
                string name = Names[i]; var orig = AssetDatabase.LoadAssetAtPath<GameObject>(Art + name + ".prefab"); var clone = Object.Instantiate(orig); clone.name = name;
                Wire(i, clone); var saved = PrefabUtility.SaveAsPrefabAsset(clone, Out + name + ".prefab"); Object.DestroyImmediate(clone);
                var obj = i == 0 && seed ? seed.gameObject : Object.Instantiate(cleanTemplate, content, false); obj.name = name; obj.SetActive(true);
                CleanButton(obj);
                var button = obj.GetComponent<Button>(); if (!button) button = obj.AddComponent<Button>();
                var layout = obj.GetComponent<LayoutElement>() ?? obj.AddComponent<LayoutElement>(); layout.minHeight = layout.preferredHeight = 36;
                var text = obj.GetComponentInChildren<TMP_Text>(true);
                if (!text) { var tr = Node(obj.transform, "Text (TMP)"); Stretch(tr); text = Label(tr, "", 21); text.color = Color.white; text.raycastTarget = false; }
                text.rectTransform.anchorMin = Vector2.zero; text.rectTransform.anchorMax = Vector2.one; text.rectTransform.offsetMin = text.rectTransform.offsetMax = Vector2.zero;
                text.enableAutoSizing = true; text.fontSizeMin = 10; text.fontSizeMax = 21; text.text = name;
                if (i < 7) { host.actions[i] = new ActionPopup.Binding { type = (ActionPopupType)i, prefab = saved.GetComponent<UIActionPopup>() }; var test = obj.AddComponent<ActionPopupTest>(); test.type = (ActionPopupType)i; UnityEventTools.AddPersistentListener(button.onClick, test.Open); }
                else if (i < 9) { host.inputs[i - 7] = new TextInputPopup.Binding { type = (TextInputPopupType)(i - 7), prefab = saved.GetComponent<UITextInputPopup>() }; var test = obj.AddComponent<TextInputPopupTest>(); test.type = (TextInputPopupType)(i - 7); UnityEventTools.AddPersistentListener(button.onClick, test.Open); }
                else if (i == 9) { host.choices[0] = new SingleChoicePopup.Binding { prefab = saved.GetComponent<UISingleChoicePopup>() }; var test = obj.AddComponent<SingleChoicePopupTest>(); test.languages = languages; UnityEventTools.AddPersistentListener(button.onClick, test.Open); }
                else { host.results[i - 10] = new ResultPopup.Binding { type = (ResultPopupType)(i - 10), prefab = saved.GetComponent<UIResultPopup>() }; var test = obj.AddComponent<ResultPopupTest>(); test.type = (ResultPopupType)(i - 10); test.rewards = rewards[i - 10]; UnityEventTools.AddPersistentListener(button.onClick, test.Open); }
            }
            Object.DestroyImmediate(cleanTemplate);
            EditorSceneManager.MarkSceneDirty(scene); if (!EditorSceneManager.SaveScene(scene)) throw new Exception("Scene save failed");
            AssetDatabase.SaveAssets();
            if (verify)
            {
                SessionState.SetBool("PopupCheck", true); EditorApplication.EnterPlaymode();
            }
            else if (!Application.isBatchMode)
            {
                EditorUtility.DisplayDialog("Popup Integration",
                    "Built 13 popup prefabs in Assets/Resources/UI/Popup and wired 13 test buttons under Canvas/Lobby/TestButtons.\n\nScene saved. Use menu item 2 to verify in Play Mode.", "OK");
            }
        }
        catch (Exception e) { Report(null, e); }
    }

    [InitializeOnLoadMethod] static void Arm() { EditorApplication.playModeStateChanged += s => { if (s == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool("PopupCheck", false)) EditorApplication.delayCall += Verify; }; }

    static void Verify()
    {
        SessionState.SetBool("PopupCheck", false);
        try
        {
            var content = GameObject.Find("Canvas/Lobby/TestButtons/Viewport/Content").transform;
            var host = Object.FindObjectOfType<PopupHost>();
            foreach (string name in Names)
            {
                var b = content.Find(name).GetComponent<Button>(); var scroll = content.GetComponentInParent<ScrollRect>(); Canvas.ForceUpdateCanvases();
                var viewport = scroll.viewport; var rect = (RectTransform)b.transform;
                var local = viewport.InverseTransformPoint(rect.TransformPoint(rect.rect.center));
                float travel = scroll.content.rect.height - viewport.rect.height;
                if (travel > 0) scroll.verticalNormalizedPosition = Mathf.Clamp01(scroll.verticalNormalizedPosition + (local.y - viewport.rect.center.y) / travel);
                Canvas.ForceUpdateCanvases(); var pos = RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center));
                var pd = new PointerEventData(EventSystem.current) { position = pos, button = PointerEventData.InputButton.Left };
                var hits = new List<RaycastResult>(); EventSystem.current.RaycastAll(pd, hits);
                if (hits.Count == 0 || hits[0].gameObject.GetComponentInParent<Button>() != b) throw new Exception("Button raycast failed " + name + " at " + pos + " screen " + Screen.width + "x" + Screen.height + " hit " + (hits.Count > 0 ? hits[0].gameObject.name : "none"));
                ExecuteEvents.ExecuteHierarchy(hits[0].gameObject, pd, ExecuteEvents.pointerClickHandler);
                var open = host.GetComponentsInChildren<PopupBase>(true).Where(p => p.gameObject.activeSelf).ToArray();
                if (open.Length != 1) throw new Exception("Expected exactly one open popup for " + name + ", found " + open.Length);
                var v = open[0];
                if (v.name != name + "(Clone)") throw new Exception("Wrong popup for " + name + ": " + v.name);
                if (v is UISingleChoicePopup && v.GetComponentsInChildren<PopupItemView>().Length != content.Find(name).GetComponent<SingleChoicePopupTest>().languages.Length) throw new Exception("Missing languages");
                if (name == "LevelUp" && v.GetComponentsInChildren<PopupItemView>().Length != 3) throw new Exception("Missing rewards");
                if (name == "Popup_RewardGet" && v.GetComponentsInChildren<PopupItemView>().Length != 1) throw new Exception("Missing gold");
                if (v is UIActionPopup) { var yes = (Button)new SerializedObject(v).FindProperty("yesButton").objectReferenceValue; yes.onClick.Invoke(); }
                else if (v is UITextInputPopup) { var field = v.GetComponentInChildren<TMP_InputField>(); field.text = "Admin"; var submit = (Button)new SerializedObject(v).FindProperty("submitButton").objectReferenceValue; submit.onClick.Invoke(); if (!v.gameObject.activeSelf) throw new Exception("Validation failed"); field.text = name; submit.onClick.Invoke(); }
                else if (v is UISingleChoicePopup) { v.GetComponentsInChildren<PopupItemView>()[1].GetComponent<Button>().onClick.Invoke(); }
                else if (name == "Character_SuperPassive") { v.Close(); }
                else { ((Button)new SerializedObject(v).FindProperty("continueButton").objectReferenceValue).onClick.Invoke(); }
                if (v.gameObject.activeSelf) throw new Exception("Popup failed to close: " + name);
            }
            Report("PASS 13", null);
        }
        catch (Exception e) { Report(null, e); }
    }

    static void Report(string ok, Exception err)
    {
        // Always persist the result so it can be checked from outside the editor.
        string outcome = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "popup-outcome.txt"));
        try { File.WriteAllText(outcome, ok ?? err.ToString()); } catch { }
        if (Application.isBatchMode)
        {
            EditorApplication.Exit(ok != null ? 0 : 1);
        }
        else
        {
            if (EditorApplication.isPlaying) EditorApplication.ExitPlaymode();
            if (ok != null) Debug.Log("[PopupIntegration] " + ok + " - all 13 popups opened and closed correctly. Result written to " + outcome);
            else { Debug.LogException(err); Debug.LogError("[PopupIntegration] FAILED: " + err.Message + " - result written to " + outcome); }
        }
    }
}

// Unattended entry point: when popup-auto-run.flag exists at the project root,
// the next editor domain reload repairs the bindings and verifies all 13 popups
// automatically, then deletes the flag so it only ever runs once.
[InitializeOnLoad]
public static class PopupAutoRun
{
    static PopupAutoRun() { EditorApplication.delayCall += Tick; }

    static string Flag => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "popup-auto-run.flag"));

    static void Tick()
    {
        if (!File.Exists(Flag)) return;
        if (EditorApplication.isPlayingOrWillChangePlaymode) { EditorApplication.delayCall += Tick; return; }
        try { File.Delete(Flag); } catch { return; }
        Debug.Log("[PopupIntegration] Auto-run flag detected: rebuilding and verifying all 13 popups.");
        try { PopupIntegration.BuildAndVerify(); }
        catch (Exception e) { Debug.LogException(e); }
    }
}
