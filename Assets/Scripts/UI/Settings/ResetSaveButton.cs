using UnityEngine;

public class ResetSaveButton : MonoBehaviour
{
    public void OnClickedReset()
    {
        SaveManager.Instance.ResetSaveData();
        GetComponentInParent<Popup>().Close();
    }
}