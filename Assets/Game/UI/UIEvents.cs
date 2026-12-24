using UnityEngine;
using UnityEngine.Events;
using TMPro;
using Unity.VisualScripting;

public class UIEvents : MonoBehaviour
{
    public UnityEvent<float> OnUpdateWood = new();
    public UnityEvent<float> OnUpdateCoal = new();
    public UnityEvent<float> OnUpdateSteel = new();
    public UnityEvent<float> OnUpdateOil = new();
    public UnityEvent<float> OnUpdateGas = new();
    public UnityEvent<float> OnUpdateMoney = new();
    public UnityEvent<bool> OnVictory = new();


    [SerializeField] private TextMeshProUGUI woodText;
    [SerializeField] private TextMeshProUGUI coalText;
    [SerializeField] private TextMeshProUGUI moneyText;
    [SerializeField] private TextMeshProUGUI oilText;
    [SerializeField] private TextMeshProUGUI gasText;

    [SerializeField] private GameObject WinUI;
    [SerializeField] private GameObject LoseUI;

    private void Start()
    {
        OnUpdateWood.AddListener(UpdateWoodUI);
        OnUpdateCoal.AddListener(UpdateCoalUI);
        OnUpdateSteel.AddListener(UpdateSteelUI);
        OnUpdateOil.AddListener(UpdateOilUI);
        OnUpdateGas.AddListener(UpdateGasUI);
        OnUpdateMoney.AddListener(UpdateMoneyUI);
        OnVictory.AddListener(ShowVictoryUI);
    }

    private void ShowVictoryUI(bool isPlayerWin)
    {
        if (isPlayerWin)
            WinUI.SetActive(true);
        else
            LoseUI.SetActive(true);
    }
    private void UpdateWoodUI(float value) => woodText.text = value.ToString("F0");
    private void UpdateCoalUI(float value) => coalText.text = value.ToString("F0");
    private void UpdateSteelUI(float value) {}// => steelText.text = value.ToString("F0");
    private void UpdateMoneyUI(float value) => moneyText.text = value.ToString("F0");
    private void UpdateOilUI(float value) => oilText.text = value.ToString("F0");
    private void UpdateGasUI(float value) => gasText.text = value.ToString("F0");
}