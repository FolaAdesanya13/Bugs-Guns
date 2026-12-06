using TMPro;
using UnityEngine;

public class WaveHUD : MonoBehaviour
{
    [SerializeField] private TMP_Text waveText;
    [SerializeField] private TMP_Text enemiesText;
    [SerializeField] private TMP_Text stateText;

    public void UpdateWaveInfo(int waveNumber, int enemiesRemaining, WaveState state)
    {
        if (waveText != null)
        {
            waveText.text = $"Wave: {waveNumber}";
        }

        if (enemiesText != null)
        {
            enemiesText.text = $"Enemies: {enemiesRemaining}";
        }

        if (stateText != null)
        {
            stateText.text = state.ToString();
        }
    }

    private void Awake()
    {
        if (waveText == null || enemiesText == null || stateText == null)
        {
            Debug.LogWarning("Assign all three text fields on WaveHUD.", this);
        }
    }
}
