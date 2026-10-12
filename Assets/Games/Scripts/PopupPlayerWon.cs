using UnityEngine;

public class PopupPlayerWon : MonoBehaviour
{
    [SerializeField] private VictoryVFXController victoryVFXController;
    [SerializeField] private TMPro.TextMeshProUGUI playerWonText;

    private void Start()
    {
        victoryVFXController.gameObject.SetActive(true);
        victoryVFXController.PlayVictoryVFX();
    }

    public void Initialize(string playerName, int playerScore)
    {
        playerWonText.text = $"Player {playerName} won the game with a score of {playerScore}!";
    }

    public void OnPlayAgainButtonClicked()
    {
        GameManager.Instance.RestartGame();
    }

}
