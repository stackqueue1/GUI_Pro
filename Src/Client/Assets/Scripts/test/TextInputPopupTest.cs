using UnityEngine;

public sealed class TextInputPopupTest : MonoBehaviour
{
    public TextInputPopupType type;
    private static string nickname = "Player";
    public void Open()
    {
        var popup = TextInputPopup.Show(type, type == TextInputPopupType.ChangeName ? nickname : "",
            value => value.Length > 16 ? "Use up to 16 characters." : null);
        popup.OnSubmit += value =>
        {
            var done = popup.WaitForResult();
            if (string.Equals(value, "Admin", System.StringComparison.OrdinalIgnoreCase))
            {
                done("That name is already in use.");
                return;
            }
            nickname = value;
            done(null);
        };
    }
}
